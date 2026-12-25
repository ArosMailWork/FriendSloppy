// HandItems feature, player side (IPlayerFeature + NetworkBehaviour). Two slots, one always selected: its item is in the hand.
// Local input: keys 1/2 or scroll = select a slot, Throw key = (charged) throw. Left mouse use lives in Item. Slot rules: SlotRules.
// While an item is held it owns the hands lock (context.TryClaimHands) and slows the player (context.SetSpeedMultiplier).
// The server validates slot index and throw numbers. Extend: derive Item for new item behaviour; tune throws in ItemThrowSettings.
using System;
using System.Collections;
using FriendSloppy.Audio;
using Mirror;
using UnityEngine;
using FriendSloppy.Core;
using FriendSloppy.Input;
using FriendSloppy.Networking;
using FriendSloppy.PlayerFeatures;

namespace FriendSloppy.Features.HandItems
{
    public class PlayerInventory : NetworkBehaviour, IPlayerFeature, IThrowCharge, IRightHandClaim
    {
        public event Action<Item> OnClientItemPickup;
        public event Action<float, Item> OnClientItemThrown;
        public event Action ServerOnItemStash;
        public event Action<float> OnThrowChargeChanged;
        public event Action OnLocalInventoryUpdated;

        /// <summary>Server: an inventory started (also after a scene change, players are spawned again).</summary>
        public static event Action<PlayerInventory> ServerStarted;

        [Header("References")]
        public Transform handTransform;
        public Transform pocketTransform;
        public Transform throwPosition;

        [Tooltip("Optional. Player hand rig to hide when holding an item that has its own itemHandRig.")]
        [SerializeField] private GameObject playerHands;

        [Tooltip("Throw tuning. Empty = Resources/ItemThrowSettings, else built-in defaults.")]
        [SerializeField] private ItemThrowSettings throwSettings;

        // Two SyncVars, not a SyncList: a late joiner resolves them even when the item spawns after the player.
        [SyncVar(hook = nameof(OnSlotChanged))] private Item _slot0;
        [SyncVar(hook = nameof(OnSlotChanged))] private Item _slot1;
        [SyncVar(hook = nameof(OnSelectedChanged))] private int _selected;

        public int SelectedSlot => _selected;

        /// <summary>The item of the selected slot (the one in the hand), null = empty hand.</summary>
        public Item holdingItem => ItemIn(_selected);

        public Item ItemIn(int slot) => slot == 0 ? _slot0 : _slot1;

        /// <summary>False only when both slots are full and the selected one is reserved (nothing can be picked up).</summary>
        public bool HasRoom => PickUpSlot >= 0;

        /// <summary>The empty slot (the selected one first), -1 = both full.</summary>
        public int EmptySlot => SlotRules.EmptySlot(_selected, holdingItem, ItemIn(SlotRules.Other(_selected)));

        private int PickUpSlot => SlotRules.PickUpSlot(_selected, holdingItem, ItemIn(SlotRules.Other(_selected)),
            holdingItem && holdingItem.IsOut);

        public GameEvent localOnInventoryUpdate;

        [SerializeField] private SFXLoopComponent throwSfxLoopComponent;

        private PlayerContext _context;
        private ItemThrowSettings _ps;
        private Rigidbody _rigidbody;
        private Coroutine _throwRoutine;
        private float _currentThrowPercentage;
        private bool _isThrowCancelled;
        private bool _localAlreadyThrown;
        private Item _shownHeld;

        /// <summary>The player's context (null until the feature host initialised it).</summary>
        public PlayerContext Context => _context;

        /// <summary>Local checks before taking a new item: feature on, not blocked, hands free (or already ours), a slot for it.</summary>
        public bool CanPickUp => enabled && _context != null && !_context.IsActionBlocked && HandsFreeForUs && HasRoom;

        /// <summary>Local check before sending "use item": presses are ignored while blocked, releases always pass.</summary>
        public bool CanUseItem(bool isPressed) => enabled && _context != null && (!isPressed || !_context.IsActionBlocked);

        /// <summary>Server check: a blocked (staggered) player gets nothing into the hand, whatever the client asked.</summary>
        public bool IsBlockedOnServer => _context != null && _context.IsActionBlocked;

        private bool HandsFreeForUs => !_context.HandsBusy || _context.HandsOwner == (object)this;

        private void Awake()
        {
            _ps = throwSettings != null ? throwSettings : Resources.Load<ItemThrowSettings>("ItemThrowSettings");
            if (_ps == null)
            {
                Debug.LogWarning("[PlayerInventory] No ItemThrowSettings assigned or in Resources: using built-in defaults.");
                _ps = ScriptableObject.CreateInstance<ItemThrowSettings>();
            }

            _rigidbody = GetComponent<Rigidbody>();
        }

        // ---- IPlayerFeature ----

        public void Init(PlayerContext context)
        {
            _context = context;
            if (context.IsServer) context.ServerKnockedBack += OnServerKnockedBack;
            if (!context.IsLocal) return;

            InputEvents.OnThrowItemEvent += OnThrowItemEvent;
            InputEvents.OnItemSelectEvent += OnItemSelectEvent;
            InputEvents.OnScrollEvent += OnScrollEvent;
            InputEvents.OnGrabEvent += OnGrabEvent;
            RefreshLocalState(holdingItem);
        }

        public void Shutdown()
        {
            if (_context == null) return;

            _context.ServerKnockedBack -= OnServerKnockedBack;
            if (_context.IsLocal)
            {
                InputEvents.OnThrowItemEvent -= OnThrowItemEvent;
                InputEvents.OnItemSelectEvent -= OnItemSelectEvent;
                InputEvents.OnScrollEvent -= OnScrollEvent;
                InputEvents.OnGrabEvent -= OnGrabEvent;
                RefreshLocalState(null);
            }

            _context = null;
        }

        /// <summary>Hands lock + slow-down follow what is in the hand (local player only).</summary>
        private void RefreshLocalState(Item held)
        {
            if (_context == null || !_context.IsLocal) return;

            if (held)
            {
                _context.TryClaimHands(this);
                _context.SetSpeedMultiplier(this, 1f - held.slowPercent);
                return;
            }

            _context.ReleaseHands(this);
            _context.SetSpeedMultiplier(this, 1f);
        }

        private void OnServerKnockedBack(Vector3 velocity) => ServerThrowItemRandomly(velocity);

        public override void OnStartServer()
        {
            base.OnStartServer();
            FriendSloppyNetworkManager.ServerClientDisconnecting += OnServerClientDisconnecting;
            ServerStarted?.Invoke(this);
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            FriendSloppyNetworkManager.ServerClientDisconnecting -= OnServerClientDisconnecting;
        }

        // Slot items are children of the player, which is destroyed with its connection: drop them first.
        private void OnServerClientDisconnecting(NetworkConnectionToClient conn)
        {
            if (conn != connectionToClient) return;

            for (int i = 0; i < SlotRules.Count; i++)
                if (ItemIn(i)) ItemIn(i).ServerDrop();
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            if (isServer) return;

            // Late join: items already in a slot (all spawned objects exist by the time OnStartClient runs).
            for (int i = 0; i < SlotRules.Count; i++)
                if (ItemIn(i)) ItemIn(i).ClientRestoreHeld(this, i != _selected);
        }

        public void SetPlayerHandsVisible(bool visible)
        {
            if (playerHands != null) playerHands.SetActive(visible);
        }

        /// <summary>Only Item calls this. slot = -1: the normal pick-up rule (a full selected slot drops its item).</summary>
        [Server]
        public void ServerAddItem(Item item, int slot = -1)
        {
            if (_slot0 == item || _slot1 == item) return;

            if (slot < 0) slot = PickUpSlot;
            if (slot < 0) return;

            if (ItemIn(slot)) ItemIn(slot).ServerDrop();
            SetSlot(slot, item);
        }

        /// <summary>Only Item calls this. Frees the slot the item was in (any drop path).</summary>
        [Server]
        public void ServerRemoveItem(Item item)
        {
            if (_slot0 == item) SetSlot(0, null);
            else if (_slot1 == item) SetSlot(1, null);
        }

        private void SetSlot(int slot, Item item)
        {
            if (slot == 0) _slot0 = item;
            else _slot1 = item;
        }

        [Server]
        public Item ServerDropHoldingItem()
        {
            if (!holdingItem) return null;

            Item dropped = holdingItem; // ServerDrop clears holdingItem
            dropped.ServerDrop();
            return dropped;
        }

        [Server]
        public void ServerThrowItemRandomly(Vector3 holderVelocity)
        {
            if (!holdingItem || holdingItem.IsOut) return;

            // Knocked out of the hand: it starts where it is held, follows the hit (capped) and pops upwards.
            Transform held = holdingItem.transform;
            ServerThrowItem(
                held.position,
                held.rotation,
                Vector3.ClampMagnitude(holderVelocity, _ps.knockOutMaxVelocity),
                (UnityEngine.Random.insideUnitSphere + Vector3.up).normalized,
                _ps.knockOutForce,
                _ps.maxTorque
            );
        }

        private void OnSlotChanged(Item oldItem, Item newItem) => OnInventoryChanged();

        private void OnSelectedChanged(int oldSlot, int newSlot) => OnInventoryChanged();

        private void OnInventoryChanged()
        {
            Item held = holdingItem;
            bool heldChanged = held != _shownHeld;
            _shownHeld = held;
            if (heldChanged)
            {
                RefreshLocalState(held);
                if (held) OnClientItemPickup?.Invoke(held);
            }

            if (!isLocalPlayer) return;

            localOnInventoryUpdate?.Raise();
            OnLocalInventoryUpdated?.Invoke();
            if (!heldChanged) return;

            if (held) _localAlreadyThrown = false;
            StopThrowRoutine();
            if (held && !held.IsOut && InputEvents.IsThrowItemPressed) _throwRoutine = StartCoroutine(ThrowRoutine());
        }

        // ---- slot selection (keys / scroll) ----

        private bool CanChangeSlot => enabled && _context != null && !_context.IsActionBlocked && HandsFreeForUs;

        private void OnItemSelectEvent(int index)
        {
            if (!CanChangeSlot || index <= 0 || index > SlotRules.Count) return;

            CmdSelectSlot(index - 1);
        }

        private void OnScrollEvent(int direction)
        {
            if (!CanChangeSlot || direction == 0) return;

            CmdSelectSlot(SlotRules.Step(_selected, direction));
        }

        // An empty slot may be selected: the hand is then empty.
        [Command]
        private void CmdSelectSlot(int slot)
        {
            if (slot < 0 || slot >= SlotRules.Count || slot == _selected || IsBlockedOnServer) return;

            Item previous = holdingItem;
            if (previous) ServerOnItemStash?.Invoke();
            _selected = slot;
            if (previous) previous.ServerHandExit(this);
            if (holdingItem) holdingItem.ServerHandEnter(this);
        }

        // Throw key while the held item is out in the world (thrown swap stone): call it back.
        [Command]
        private void CmdRecallItem()
        {
            if (holdingItem && !IsBlockedOnServer) holdingItem.ServerRecall();
        }

        // ---- throwing ----

        public bool IsCharging => _throwRoutine != null;
        public float Charge01 => _throwRoutine != null ? _currentThrowPercentage : 0f;

        // Right mouse cancels a charging throw (free to use: Grab cannot start while an item holds the hands).
        private void OnGrabEvent(bool isPressed)
        {
            if (!isPressed || _throwRoutine == null) return;

            _isThrowCancelled = true;
            StopThrowRoutine();
        }

        private void OnThrowItemEvent(bool isPressed)
        {
            if (!enabled || !holdingItem) return;
            if (holdingItem.IsOut) // the slot cannot be thrown: the key calls the item back
            {
                StopThrowRoutine();
                if (isPressed) CmdRecallItem();
                return;
            }

            if (_localAlreadyThrown) return;
            if (isPressed && _context != null && _context.IsActionBlocked) return;

            if (isPressed)
            {
                _isThrowCancelled = false; // a cancel whose release was lost (item knocked away) must not eat this throw
                if (_throwRoutine != null) StopCoroutine(_throwRoutine);
                _throwRoutine = StartCoroutine(ThrowRoutine());
                return;
            }

            if (_isThrowCancelled)
            {
                _isThrowCancelled = false;
                return;
            }

            if (_throwRoutine == null) return; // the release of a press that only called an item back
            _localAlreadyThrown = true;
            float force = Mathf.Lerp(_ps.minForce, _ps.maxForce, _currentThrowPercentage);
            float torque = Mathf.Lerp(_ps.minTorque, _ps.maxTorque, _currentThrowPercentage);

            StopThrowRoutine();
            holdingItem.OnLocalDrop();
            CmdThrowItem(_rigidbody.linearVelocity, throwPosition.forward, force, torque);
            OnItemThrown(force, holdingItem);
            CmdOnItemThrown(force, holdingItem);
        }

        private void StopThrowRoutine()
        {
            if (_throwRoutine != null) StopCoroutine(_throwRoutine);

            _throwRoutine = null;
            _currentThrowPercentage = 0f;
            if (throwSfxLoopComponent) throwSfxLoopComponent.LoopSFX(false);
            OnThrowChargeChanged?.Invoke(0f);
        }

        [Command]
        private void CmdOnItemThrown(float force, Item item)
        {
            if (!IsFinite(force)) return;

            RpcOnItemThrown(Mathf.Clamp(force, _ps.minForce, _ps.maxForce), item);
        }

        [ClientRpc]
        private void RpcOnItemThrown(float force, Item item)
        {
            if (isLocalPlayer) return;
            OnItemThrown(force, item);
        }

        private void OnItemThrown(float force, Item item) => OnClientItemThrown?.Invoke(force, item);

        private IEnumerator ThrowRoutine()
        {
            if (throwSfxLoopComponent) throwSfxLoopComponent.LoopSFX(true);
            _currentThrowPercentage = 0f;
            OnThrowChargeChanged?.Invoke(0f);

            float percentage = 0f;
            while (percentage < 1f)
            {
                percentage = Mathf.Clamp01(percentage + Time.deltaTime / _ps.chargeDuration);
                _currentThrowPercentage = Mathf.InverseLerp(_ps.chargeThreshold / _ps.chargeDuration, 1f, percentage);

                if (_currentThrowPercentage > 0f) OnThrowChargeChanged?.Invoke(_currentThrowPercentage);

                yield return new WaitForEndOfFrame();
            }
        }

        [Command]
        private void CmdThrowItem(Vector3 velocity, Vector3 direction, float force, float torque)
        {
            // The client decides these numbers, so the server only accepts values the settings allow.
            if (!IsFinite(velocity) || !IsFinite(direction) || !IsFinite(force) || !IsFinite(torque)) return;
            if (direction.sqrMagnitude < 0.0001f || IsBlockedOnServer) return;

            velocity = Vector3.ClampMagnitude(velocity, _ps.maxInheritedVelocity);
            force = Mathf.Clamp(force, _ps.minForce, _ps.maxForce);
            torque = Mathf.Clamp(torque, _ps.minTorque, _ps.maxTorque);
            ServerThrowItem(throwPosition.position, throwPosition.rotation, velocity, direction.normalized, force, torque);
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static bool IsFinite(Vector3 value) => IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);

        [Server]
        private void ServerThrowItem(Vector3 position, Quaternion rotation, Vector3 velocity, Vector3 direction, float force, float torque)
        {
            if (!holdingItem || holdingItem.IsOut) return;

            Item currentItem = holdingItem;
            float totalMass = currentItem.Mass + _ps.constantMass;
            Vector3 throwVelocity = velocity + direction * force / totalMass;
            Vector3 angularVelocity = UnityEngine.Random.insideUnitSphere * torque / totalMass;
            currentItem.ServerThrow(position, rotation, throwVelocity, angularVelocity);
        }
    }
}
