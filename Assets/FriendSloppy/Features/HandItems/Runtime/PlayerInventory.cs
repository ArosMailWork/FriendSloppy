// HandItems feature, player side (IPlayerFeature + NetworkBehaviour). One item in the hand (holdingItem) plus pocket slots.
// Local input: slot keys 1/2 (one per pocket) or scroll = swap with a pocket, Throw key = (charged) throw. Left mouse use lives in Item.
// While an item is held it owns the hands lock (context.TryClaimHands) and slows the player (context.SetSpeedMultiplier).
// The server validates slot index and throw numbers. Extend: derive Item for new item behaviour; tune throws in ItemThrowSettings.
using System;
using System.Collections;
using System.Collections.Generic;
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

        [Header("References")]
        public Transform handTransform;
        public Transform pocketTransform;
        public Transform throwPosition;

        [Tooltip("Optional. Player hand rig to hide when holding an item that has its own itemHandRig.")]
        [SerializeField] private GameObject playerHands;

        [Tooltip("Throw tuning. Empty = Resources/ItemThrowSettings, else built-in defaults.")]
        [SerializeField] private ItemThrowSettings throwSettings;

        [SyncVar(hook = nameof(OnHoldingItemChanged))]
        public Item holdingItem;

        public readonly SyncList<Item> Pockets = new SyncList<Item>();

        [Header("Settings")]
        [Tooltip("Number of pocket slots (keys 1..N).")]
        public uint inventorySlotCount;

        public GameEvent localOnInventoryUpdate;

        [SerializeField] private SFXLoopComponent throwSfxLoopComponent;

        private PlayerContext _context;
        private ItemThrowSettings _ps;
        private Rigidbody _rigidbody;
        private Coroutine _throwRoutine;
        private float _currentThrowPercentage;
        private bool _isThrowCancelled;
        private bool _localAlreadyThrown;
        private int _lastSlot = -1;

        /// <summary>The player's context (null until the feature host initialised it).</summary>
        public PlayerContext Context => _context;

        /// <summary>Local checks before taking a new item: feature on, not blocked, hands free (or already ours).</summary>
        public bool CanPickUp => enabled && _context != null && !_context.IsActionBlocked && HandsFreeForUs;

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
            for (int i = 0; i < inventorySlotCount; i++) Pockets.Add(null);
            FriendSloppyNetworkManager.ServerClientDisconnecting += OnServerClientDisconnecting;
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            FriendSloppyNetworkManager.ServerClientDisconnecting -= OnServerClientDisconnecting;
        }

        // Held and pocketed items are children of the player, which is destroyed with its connection: drop them first.
        private void OnServerClientDisconnecting(NetworkConnectionToClient conn)
        {
            if (conn != connectionToClient) return;

            ServerDropHoldingItem();
            foreach (Item item in new List<Item>(Pockets))
                if (item) ServerRemoveItemFromPocket(item);
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            Pockets.Callback += OnPocketsChanged;
            if (isServer) return;

            // Late join: items already held or pocketed (all spawned objects exist by the time OnStartClient runs).
            if (holdingItem) holdingItem.ClientRestoreHeld(this, false);
            foreach (Item item in Pockets)
                if (item) item.ClientRestoreHeld(this, true);
        }

        public override void OnStopClient()
        {
            base.OnStopClient();
            Pockets.Callback -= OnPocketsChanged;
        }

        public void SetPlayerHandsVisible(bool visible)
        {
            if (playerHands != null) playerHands.SetActive(visible);
        }

        [Tooltip("Only call this from Item script!!")]
        [Server]
        public void ServerAddItem(Item item)
        {
            if (holdingItem == item) return;

            if (holdingItem)
            {
                bool stashed = false;
                for (int i = 0; i < Pockets.Count; i++)
                {
                    if (Pockets[i] != null) continue;

                    Pockets[i] = holdingItem;
                    holdingItem = null;
                    Pockets[i].ServerHandExit(this);
                    stashed = true;
                    break;
                }

                if (!stashed) holdingItem.ServerDrop();
            }

            holdingItem = item;
        }

        [Tooltip("Only call this from Item script!!")]
        [Server]
        public void ServerRemoveItem(Item item)
        {
            if (holdingItem == item) holdingItem = null;

            // A pocketed item can be dropped too (room reset): its slot must not keep pointing at it.
            int slot = Pockets.IndexOf(item);
            if (slot >= 0) Pockets[slot] = null;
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
            if (!holdingItem) return;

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

        [Server]
        public void ServerRemoveItemFromPocket(Item item)
        {
            for (int i = 0; i < Pockets.Count; i++)
            {
                if (Pockets[i] != item) continue;

                item.ServerDrop();
                Pockets[i] = null;
            }
        }

        private void OnHoldingItemChanged(Item oldItem, Item newItem)
        {
            RefreshLocalState(newItem);
            if (newItem) OnClientItemPickup?.Invoke(newItem);
            OnInventoryUpdate(oldItem, newItem);
        }

        private void OnPocketsChanged(SyncList<Item>.Operation op, int index, Item oldItem, Item newItem) =>
            OnInventoryUpdate(oldItem, newItem);

        private void OnInventoryUpdate(Item oldItem, Item newItem)
        {
            if (!isLocalPlayer) return;

            if (newItem) _localAlreadyThrown = false;

            localOnInventoryUpdate?.Raise();
            OnLocalInventoryUpdated?.Invoke();
            StopThrowRoutine();

            if (newItem && InputEvents.IsThrowItemPressed) _throwRoutine = StartCoroutine(ThrowRoutine());
        }

        // ---- slot selection (keys / scroll) ----

        private bool CanChangeSlot => enabled && _context != null && !_context.IsActionBlocked && HandsFreeForUs;

        private void OnItemSelectEvent(int index)
        {
            if (!CanChangeSlot) return;
            if (index <= 0 || index > Pockets.Count) return;

            _lastSlot = index - 1;
            CmdSelectSlot(index - 1);
        }

        // Scroll: swap the hand with the next (down) / previous (up) filled pocket slot.
        private void OnScrollEvent(int direction)
        {
            if (!CanChangeSlot || direction == 0 || Pockets.Count == 0) return;

            int step = direction > 0 ? 1 : -1;
            int count = Pockets.Count;
            int slot = _lastSlot;
            for (int i = 0; i < count; i++)
            {
                slot = ((slot + step) % count + count) % count;
                if (Pockets[slot] == null) continue;

                _lastSlot = slot;
                CmdSelectSlot(slot);
                return;
            }
        }

        [Command]
        private void CmdSelectSlot(int slot)
        {
            if (slot < 0 || slot >= Pockets.Count || IsBlockedOnServer) return;

            if (holdingItem == null)
            {
                if (Pockets[slot] == null) return;

                Item selected = Pockets[slot];
                Pockets[slot] = null;
                holdingItem = selected;
                holdingItem.ServerHandEnter(this);
                return;
            }

            ServerOnItemStash?.Invoke();

            if (Pockets[slot] == null)
            {
                Pockets[slot] = holdingItem;
                holdingItem = null;
                Pockets[slot].ServerHandExit(this);
                return;
            }

            Item previousHeld = holdingItem;
            Item pocketItem = Pockets[slot];
            Pockets[slot] = previousHeld;
            holdingItem = pocketItem;
            Pockets[slot].ServerHandExit(this);
            holdingItem.ServerHandEnter(this);
        }

        [ClientRpc]
        private void RpcSetItemParent(Item item, bool active)
        {
            if (active)
            {
                item.transform.SetParent(handTransform);
                item.gameObject.SetActive(true);
                return;
            }

            item.gameObject.SetActive(false);
            item.transform.SetParent(pocketTransform);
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
            if (!enabled || !holdingItem || _localAlreadyThrown) return;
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
            if (direction.sqrMagnitude < 0.0001f) return;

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
            if (!holdingItem) return;

            Item currentItem = holdingItem;
            float totalMass = currentItem.Mass + _ps.constantMass;
            Vector3 throwVelocity = velocity + direction * force / totalMass;
            Vector3 angularVelocity = UnityEngine.Random.insideUnitSphere * torque / totalMass;
            currentItem.ServerThrow(position, rotation, throwVelocity, angularVelocity);
        }
    }
}
