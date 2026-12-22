using System;
using System.Collections;
using FriendSloppy.Audio;
using Mirror;
using UnityEngine;
using FriendSloppy.Core;
using FriendSloppy.Input;

namespace FriendSloppy.Interaction
{
    public class PlayerInventory : NetworkBehaviour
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

        [SyncVar(hook = nameof(OnHoldingItemChanged))]
        public Item holdingItem;

        public readonly SyncList<Item> Pockets = new SyncList<Item>();

        [Header("Settings")]
        public uint inventorySlotCount;

        public GameEvent localOnInventoryUpdate;

        [SerializeField] private SFXLoopComponent throwSfxLoopComponent;

        private IItemThrowSettings _ps;
        private Rigidbody _rigidbody;
        private Coroutine _throwRoutine;
        private float _currentThrowPercentage;
        private bool _isThrowCancelled;
        private bool _localAlreadyThrown;

        private void Awake()
        {
            // Resources/PlayerSettings is the player settings asset; it implements IItemThrowSettings.
            _ps = Resources.Load<ScriptableObject>("PlayerSettings") as IItemThrowSettings;
            if (_ps == null) Debug.LogError("[PlayerInventory] Resources/PlayerSettings is missing or does not implement IItemThrowSettings.");
            _rigidbody = GetComponent<Rigidbody>();
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            for (int i = 0; i < inventorySlotCount; i++) Pockets.Add(null);
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            Pockets.Callback += OnPocketsChanged;

            if (!isLocalPlayer)
            {
                enabled = false;
            }
        }

        public override void OnStopClient()
        {
            base.OnStopClient();
            Pockets.Callback -= OnPocketsChanged;
        }

        private void OnEnable()
        {
            InputEvents.OnThrowItemEvent += OnThrowItemEvent;
            InputEvents.OnItemSelectEvent += OnItemSelectEvent;
            InputEvents.OnZoomEvent += OnZoomEvent;
        }

        private void OnDisable()
        {
            InputEvents.OnThrowItemEvent -= OnThrowItemEvent;
            InputEvents.OnItemSelectEvent -= OnItemSelectEvent;
            InputEvents.OnZoomEvent -= OnZoomEvent;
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
            if (!holdingItem || holdingItem != item) return;
            holdingItem = null;
        }

        [Server]
        public Item ServerDropHoldingItem()
        {
            if (!holdingItem) return null;

            holdingItem.ServerDrop();
            return holdingItem;
        }

        [Server]
        public void ServerThrowItemRandomly(Vector3 holderVelocity) =>
            ServerThrowItem(
                holderVelocity,
                (UnityEngine.Random.insideUnitSphere + Vector3.up).normalized,
                _ps.MaxItemThrowForce,
                _ps.MaxItemThrowTorque
            );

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

        private void OnItemSelectEvent(int index)
        {
            if (index <= 0 || index > Pockets.Count) return;
            CmdSelectSlot(index - 1);
        }

        [Command]
        private void CmdSelectSlot(int slot)
        {
            if (slot < 0 || slot >= Pockets.Count) return;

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

        private void OnZoomEvent(bool isPressed)
        {
            if (!isPressed) return;
            if (_throwRoutine != null) _isThrowCancelled = true;

            StopThrowRoutine();
        }

        private void OnThrowItemEvent(bool isPressed)
        {
            if (!holdingItem || _localAlreadyThrown) return;

            if (isPressed)
            {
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
            float force = Mathf.Lerp(_ps.MinItemThrowForce, _ps.MaxItemThrowForce, _currentThrowPercentage);
            float torque = Mathf.Lerp(_ps.MinItemThrowTorque, _ps.MaxItemThrowTorque, _currentThrowPercentage);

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
            throwSfxLoopComponent.LoopSFX(false);
            OnThrowChargeChanged?.Invoke(0f);
        }

        [Command]
        private void CmdOnItemThrown(float force, Item item)
        {
            if (!IsFinite(force)) return;

            RpcOnItemThrown(Mathf.Clamp(force, _ps.MinItemThrowForce, _ps.MaxItemThrowForce), item);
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
            throwSfxLoopComponent.LoopSFX(true);
            _currentThrowPercentage = 0f;
            OnThrowChargeChanged?.Invoke(0f);

            float percentage = 0f;
            while (percentage < 1f)
            {
                percentage = Mathf.Clamp01(percentage + Time.deltaTime / _ps.ItemThrowDuration);
                _currentThrowPercentage = Mathf.InverseLerp(_ps.ThrowThreshold / _ps.ItemThrowDuration, 1f, percentage);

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

            velocity = Vector3.ClampMagnitude(velocity, _ps.MaxThrowInheritedVelocity);
            force = Mathf.Clamp(force, _ps.MinItemThrowForce, _ps.MaxItemThrowForce);
            torque = Mathf.Clamp(torque, _ps.MinItemThrowTorque, _ps.MaxItemThrowTorque);
            ServerThrowItem(velocity, direction.normalized, force, torque);
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static bool IsFinite(Vector3 value) => IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);

        [Server]
        private void ServerThrowItem(Vector3 velocity, Vector3 direction, float force, float torque)
        {
            if (!holdingItem) return;

            Item currentItem = holdingItem;
            float totalMass = currentItem.Mass + _ps.ConstantMass;
            Vector3 throwVelocity = velocity + direction * force / totalMass;
            Vector3 angularVelocity = UnityEngine.Random.insideUnitSphere * torque / totalMass;
            currentItem.ServerThrow(throwPosition.position, throwPosition.rotation, throwVelocity, angularVelocity);
        }
    }
}
