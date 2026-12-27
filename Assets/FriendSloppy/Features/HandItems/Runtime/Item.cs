// HandItems feature: a pick-up-able world object (InteractableBase). E picks it into one of the holder's two slots, left mouse = OnUseItem
// (override in a derived item), Throw/drop/slot logic lives in PlayerInventory. Derive from it for real items; server validates all commands.
using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using FriendSloppy.Audio;
using Mirror;
// using MoreMountains.Feedbacks;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Serialization;
using FriendSloppy.Core;
using FriendSloppy.Features.Interact;
using FriendSloppy.Input;
using FriendSloppy.PlayerFeatures;

namespace FriendSloppy.Features.HandItems
{
    public class Item : InteractableBase
    {
        [Header("References")]
        public SpawnableSO spawnableSo;
        public Transform modelTransform;
        public GameObject handRig;
        public SkinnedMeshRenderer handMesh;
        // public MMF_Player onHandFb;
        // public MMF_Player onDropFb;
        public ParticleSystem onThrowVfx;

        [Header("Grip (where the hand holds this item)")]
        [Tooltip("Point of the item that lands on the hand, in the item root's local units. (0,0,0) = the item's origin. Re-equip to see a change in Play.")]
        public Vector3 gripPoint;
        [Tooltip("Rotation of the item in the hand (euler, relative to the hand). The item turns around the grip point.")]
        [FormerlySerializedAs("holdEuler")]
        public Vector3 gripEuler;

        [Header("Item Actions")]
        public List<ItemAction> itemActions;

        [Range(0f, 1f)]
        public float slowPercent;

        [SyncVar(hook = nameof(OnHolderChanged))]
        protected PlayerInventory Holder;

        [HideInInspector]
        public bool isInPocket;

        // Plug-in hooks (e.g. ItemSounds). Server* events fire on the server only, after the matching virtual hook; no behaviour change.
        public event Action<PlayerInventory> ServerPickedUp;
        public event Action<PlayerInventory> ServerDropped;
        public event Action<PlayerInventory> ServerHandEntered;
        public event Action<PlayerInventory> ServerHandExited;
        /// <summary>Server: a held item is about to be thrown (fires right before the drop it causes).</summary>
        public event Action ServerThrown;
        /// <summary>Client (every client, host included): the holder pressed (true) / released (false) use. Fires once per client.</summary>
        public event Action<bool> UseTriggered;

        protected Rigidbody Rb;

        private readonly List<Collider> _allColliders = new List<Collider>();
        private Vector3 _modelScale = Vector3.one;
        private NetworkRigidbodyUnreliable _nrb;
        // Smooth Sync ships without an asmdef (lives in Assembly-CSharp), so it is looked up by type name.
        private Behaviour _ssm;
        private SFXPhysicsObject _sfxPhysicsObject;
        private string _fallbackInteractName;
        private string _fallbackInteractTooltip;
        private Coroutine _interactLocalizationRoutine;

        [Header("Settings")]
        public virtual bool ShouldShowHoverDescription => true;

        public float Mass { get; private set; }

        /// <summary>True while the item is away in the world although it still occupies its slot (thrown swap stone):
        /// its held model is hidden, the slot cannot be thrown or replaced and the Throw key calls ServerRecall.</summary>
        public virtual bool IsOut => false;

        /// <summary>Server: bring an item that is out back to its slot.</summary>
        public virtual void ServerRecall()
        {
        }

        /// <summary>Scale of the Model as authored (the live one is tweened from zero when the item appears).</summary>
        public Vector3 AuthoredModelScale => _modelScale;

        /// <summary>Pick-up items do not trigger the "press a button" hand animation.</summary>
        public override bool PlaysPressAnimation => false;

        /// <summary>
        /// True if the model should pop in with a scale tween when the item is enabled.
        /// Items whose model must stay as is (e.g. a carried player) override this to false.
        /// </summary>
        protected virtual bool ShowModelOnPickUp => true;

        private Behaviour FindBehaviourByTypeName(string typeName)
        {
            foreach (Behaviour behaviour in GetComponents<Behaviour>())
            {
                if (behaviour != null && behaviour.GetType().Name == typeName) return behaviour;
            }

            return null;
        }

        protected override void OnAwake()
        {
            _fallbackInteractName = InteractableName;
            _fallbackInteractTooltip = TooltipMessage;

            Rb = GetComponent<Rigidbody>();
            Mass = Rb.mass;
            _nrb = GetComponent<NetworkRigidbodyUnreliable>();
            _ssm = FindBehaviourByTypeName("SmoothSyncMirror");
            _sfxPhysicsObject = GetComponent<SFXPhysicsObject>();
    
            if (!modelTransform)
            {
                modelTransform = transform.Find("Model");
            }

            if (modelTransform) _modelScale = modelTransform.localScale; // authored scale: the pickup tween ends here, not at 1

            if (modelTransform && !handRig)
            {
                Transform rigTransform = modelTransform.Find("HandRig");
                handRig = rigTransform ? rigTransform.gameObject : null;
            }

            if (handRig && !handMesh)
            {
                handMesh = handRig.GetComponentInChildren<SkinnedMeshRenderer>();
            }

            Transform feedbacksRoot = transform.Find("Feedbacks");
            // if (!onHandFb)
            // {
            //     onHandFb = feedbacksRoot?.Find("OnHand")?.GetComponent<MMF_Player>();
            // }
            //
            // if (!onDropFb)
            // {
            //     onDropFb = feedbacksRoot?.Find("OnDrop")?.GetComponent<MMF_Player>();
            // }

            if (!onThrowVfx)
            {
                onThrowVfx = feedbacksRoot?.Find("OnThrowVFX")?.GetComponent<ParticleSystem>();
            }

            foreach (Collider collider in GetComponentsInChildren<Collider>(true))
            {
                if (!collider.isTrigger)
                {
                    _allColliders.Add(collider);
                }
            }
        }

        protected void SetEnableColliders(bool isEnabled)
        {
            foreach (Collider collider in _allColliders)
            {
                collider.enabled = isEnabled;
            }
        }

        protected virtual void OnEnable()
        {
            SubscribeToEvents(true);
            ItemInteractLocalization.AddLocaleListener(OnInteractLocaleChanged);
            RefreshInteractLocalization();

            modelTransform.DOKill(false);
            if (ShowModelOnPickUp)
            {
                modelTransform.DOScale(_modelScale, 1f)
                    .From(0f, true, false)
                    .SetEase(Ease.OutElastic, 0f, 0f)
                    .SetUpdate(true);
            }
        }

        protected virtual void OnDisable()
        {
            SubscribeToEvents(false);
            ItemInteractLocalization.RemoveLocaleListener(OnInteractLocaleChanged);

            if (_interactLocalizationRoutine != null)
            {
                StopCoroutine(_interactLocalizationRoutine);
                _interactLocalizationRoutine = null;
            }
        }

        private void OnInteractLocaleChanged(Locale _)
        {
            RefreshInteractLocalization();
        }

        private void RefreshInteractLocalization()
        {
            if (_interactLocalizationRoutine != null)
            {
                StopCoroutine(_interactLocalizationRoutine);
            }

            _interactLocalizationRoutine = StartCoroutine(ApplyInteractLocalization());
        }

        private IEnumerator ApplyInteractLocalization()
        {
            // Without settings nothing below yields, so the English texts are set within OnEnable.
            bool translate = ItemInteractLocalization.IsAvailable;

            string localizedName = null;
            if (translate && ShouldLocalizeInteractName())
            {
                if (spawnableSo != null)
                {
                    yield return ItemInteractLocalization.FetchName(spawnableSo.spawnableID, value => localizedName = value);
                }
                else if (TryGetInteractSlug(out string slug))
                {
                    yield return ItemInteractLocalization.FetchSlugName(slug, value => localizedName = value);
                }
            }

            string localizedTooltip = null;
            if (translate) yield return ItemInteractLocalization.FetchTooltip(_fallbackInteractTooltip, value => localizedTooltip = value);

            if (ShouldLocalizeInteractName() && !string.IsNullOrEmpty(localizedName))
            {
                InteractableName = localizedName;
            }

            if (!string.IsNullOrEmpty(localizedTooltip))
            {
                TooltipMessage = localizedTooltip;
            }
            else if (!string.IsNullOrEmpty(_fallbackInteractTooltip))
            {
                TooltipMessage = _fallbackInteractTooltip;
            }
        }

        protected virtual bool ShouldLocalizeInteractName()
        {
            return false; //test
            //return this is not DebtBag debtBag || debtBag.moneyInBag.IsZero;
        }

        private bool TryGetInteractSlug(out string slug)
        {
            /*
            if (ChessPiece)
            {
                slug = "base_chesspiece";
                return true;
            }

            if (CheckersPiece)
            {
                slug = "checkerspiece";
                return true;
            }

            if (DebtBag)
            {
                slug = "debtbag";
                return true;
            }

            if (this is Basketball)
            {
                slug = "basketball";
                return true;
            }

            if (this is Plush)
            {
                string cleanName = gameObject.name.Replace("(Clone)", "").Trim();
                if (cleanName.StartsWith("Plush - ", StringComparison.OrdinalIgnoreCase))
                {
                    string formatted = cleanName.Substring(8)
                        .Replace(" ", "_")
                        .Replace("-", "_")
                        .ToLowerInvariant();
                    slug = "plush_" + formatted;
                    return true;
                }
            }
            */

            slug = null;
            return false;
        }

        protected virtual void SubscribeToEvents(bool isSubscribed)
        {
            if (isSubscribed)
            {
                InputEvents.OnUseItemEvent += TryUseItem;
                return;
            }

            InputEvents.OnUseItemEvent -= TryUseItem;
        }

        /// <summary>Client that joined after the pick-up (no Rpc is replayed): put the item back in the hand or pocket.</summary>
        public void ClientRestoreHeld(PlayerInventory playerInventory, bool inPocket)
        {
            SetPickedUp(playerInventory);
            if (inPocket) SetHandExit(playerInventory);
            else SetHandEnter(playerInventory);
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            if (isOwned || (!isOwned && isServer && connectionToClient == null))
            {
                Rb.interpolation = RigidbodyInterpolation.Interpolate;
                return;
            }

            Rb.interpolation = RigidbodyInterpolation.None;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            StopTintingHandMesh();
            modelTransform.DOKill(false);
        }

        protected virtual void OnHolderChanged(PlayerInventory oldHolder, PlayerInventory newHolder)
        {
        }

        private void TryUseItem(bool isPressed)
        {
            if (!Holder) return;
            if (!Holder.isLocalPlayer) return;
            if (isInPocket) return;
            if (!Holder.CanUseItem(isPressed)) return;

            OnUseItem(isPressed);
            UseTriggered?.Invoke(isPressed);
            CmdUseItem(isPressed);
        }

        public override void OnInteract(PlayerInteract playerInteract)
        {
            // Hands busy (e.g. grabbing a prop), blocked, or no HandItems on the interactor: do nothing.
            if (!playerInteract.TryGetComponent(out PlayerInventory inventory) || !inventory.CanPickUp) return;

            base.OnInteract(playerInteract);
            if (Holder) return;

            OnLocalPickUp();
        }

        [Server]
        public override void ServerOnInteract(PlayerInteract playerInteract)
        {
            if (!NetworkServer.active)
            {
                Debug.LogWarning("[Server] function 'System.Void Item::ServerOnInteract(PlayerInteract)' called when server was not active");
                return;
            }

            base.ServerOnInteract(playerInteract);
            if (Holder) return;
            if (!playerInteract.TryGetComponent(out PlayerInventory playerInventory)) return;

            if (playerInventory.IsBlockedOnServer || !playerInventory.HasRoom)
            {
                TargetPickUpRefused(playerInventory.connectionToClient);
                return;
            }

            ServerPickup(playerInventory);
        }

        /// <summary>Server: put a free item straight into a slot of a player (starting gift, shop, scene change).</summary>
        [Server]
        public void ServerGiveTo(PlayerInventory playerInventory, int slot)
        {
            if (!Holder) ServerPickup(playerInventory, slot);
        }

        // The client hid the model when it pressed E; show it again.
        [TargetRpc]
        private void TargetPickUpRefused(NetworkConnectionToClient conn)
        {
            if (!Holder && modelTransform) modelTransform.gameObject.SetActive(true);
        }

        [Server]
        public virtual void ServerThrow(Vector3 position, Quaternion rotation, Vector3 velocity, Vector3 angularVelocity)
        {
            if (!NetworkServer.active)
            {
                Debug.LogWarning("[Server] function 'System.Void Item::ServerThrow(UnityEngine.Vector3,UnityEngine.Quaternion,UnityEngine.Vector3,UnityEngine.Vector3)' called when server was not active");
                return;
            }

            if (Holder)
            {
                ServerThrown?.Invoke();
                ServerDrop();
            }

            Rb.Teleport(position, false);
            Rb.Rotate(rotation, false);
            Rb.linearVelocity = velocity;
            Rb.angularVelocity = angularVelocity;
            StartCoroutine(DelayFixedUpdate(velocity));
        }

        private IEnumerator DelayFixedUpdate(Vector3 velocity)
        {
            yield return new WaitForFixedUpdate();
            RpcOnThrow(velocity);
        }

        [ClientRpc]
        private void RpcOnThrow(Vector3 velocity)
        {
            // Optional VFX: an exception inside an Rpc makes Mirror disconnect the client, so never let a missing one throw.
            if (!onThrowVfx) return;

            ParticleSystem.MainModule main = onThrowVfx.main;
            ParticleSystem.MinMaxCurve startSpeed = main.startSpeed;
            startSpeed.constantMax = Mathf.Max(velocity.magnitude, startSpeed.constantMin);
            main.startSpeed = startSpeed;
            onThrowVfx.Play();
        }

        [Server]
        public virtual void ServerTeleport(Vector3 position)
        {
            if (!NetworkServer.active)
            {
                Debug.LogWarning("[Server] function 'System.Void Item::ServerTeleport(UnityEngine.Vector3)' called when server was not active");
                return;
            }

            if (Holder) return;
            Rb.Teleport(position, true);
        }

        [Server]
        public virtual void ServerRotate(Quaternion rotation)
        {
            if (!NetworkServer.active)
            {
                Debug.LogWarning("[Server] function 'System.Void Item::ServerRotate(UnityEngine.Quaternion)' called when server was not active");
                return;
            }

            if (Holder) return;
            Rb.Rotate(rotation, true);
        }

        [Server]
        public void ServerSetEnabled(bool isEnabled)
        {
            if (!NetworkServer.active)
            {
                Debug.LogWarning("[Server] function 'System.Void Item::ServerSetEnabled(System.Boolean)' called when server was not active");
                return;
            }

            if (!isEnabled)
            {
                ServerDrop();
            }

            RpcSetEnabled(isEnabled);
        }

        [ClientRpc]
        private void RpcSetEnabled(bool isEnabled)
        {
            if (gameObject.activeSelf == isEnabled) return;
            gameObject.SetActive(isEnabled);
        }

        public bool GetIsBeingHeld() => Holder;

        [Server]
        private void ServerPickup(PlayerInventory playerInventory, int slot = -1)
        {
            if (!NetworkServer.active)
            {
                Debug.LogWarning("[Server] function 'System.Void Item::ServerPickup(PlayerInventory)' called when server was not active");
                return;
            }

            if (Holder) return;

            Holder = playerInventory;
            if (playerInventory != null)
            {
                playerInventory.ServerAddItem(this, slot);
            }

            SetPickedUp(playerInventory);
            RpcPickup(playerInventory);
            OnPickedUp(playerInventory);
            ServerPickedUp?.Invoke(playerInventory);
            if (playerInventory.holdingItem == this) ServerHandEnter(playerInventory);
            else ServerHandExit(playerInventory); // went into the slot that is not selected
        }

        [ClientRpc]
        private void RpcPickup(PlayerInventory playerInventory)
        {
            if (isServer) return;
            SetPickedUp(playerInventory);
        }

        private void SetPickedUp(PlayerInventory playerInventory)
        {
            Rb.interpolation = RigidbodyInterpolation.None;
            Rb.isKinematic = true;

            if (_nrb)
            {
                _nrb.enabled = false;
            }

            if (_ssm)
            {
                _ssm.enabled = false;
            }

            SetEnableColliders(false);
            IsInteractable = false;
            transform.SetParent(playerInventory.handTransform);

            if (handMesh && playerInventory.TryGetComponent(out _handTint))
            {
                _handTint.HandTintChanged += TintHandMesh;
                TintHandMesh();
            }
        }

        private IHandTint _handTint; // holder's colour while held

        private void TintHandMesh()
        {
            if (_handTint.TryGetHandColor(out Color color)) handMesh.material.SetColor("_Color", color);
        }

        private void StopTintingHandMesh()
        {
            if (_handTint != null) _handTint.HandTintChanged -= TintHandMesh;
            _handTint = null;
        }

        private void OnLocalPickUp()
        {
            modelTransform.gameObject.SetActive(false);
        }

        [Server]
        public void ServerDrop()
        {
            if (!NetworkServer.active)
            {
                Debug.LogWarning("[Server] function 'System.Void Item::ServerDrop()' called when server was not active");
                return;
            }

            if (!Holder) return;

            PlayerInventory previousHolder = Holder;
            Holder = null;
            previousHolder.ServerRemoveItem(this);

            SetDropped(previousHolder);
            RpcDrop(previousHolder);
            OnDropped(previousHolder);
            ServerDropped?.Invoke(previousHolder);
        }

        [ClientRpc]
        private void RpcDrop(PlayerInventory previousHolder)
        {
            if (isServer) return;
            SetDropped(previousHolder);
        }

        private void SetDropped(PlayerInventory previousHolder)
        {
            StopTintingHandMesh();
            isInPocket = false;
            transform.SetParent(null);
            Rb.isKinematic = false;

            if (isOwned || (!isOwned && isServer && connectionToClient == null))
            {
                Rb.interpolation = RigidbodyInterpolation.Interpolate;
            }

            StartCoroutine(MassTween());

            if (_nrb)
            {
                _nrb.enabled = true;
            }

            if (_ssm)
            {
                _ssm.enabled = true;
            }

            if (_sfxPhysicsObject != null)
            {
                _sfxPhysicsObject.SetPlayerThrowCooldown();
            }

            SetEnableColliders(true);
            IsInteractable = true;
            modelTransform.localPosition = Vector3.zero;
            modelTransform.localRotation = Quaternion.identity;
            modelTransform.gameObject.SetActive(true);

            if (handRig)
            {
                handRig.SetActive(false);
                previousHolder.SetPlayerHandsVisible(true);
            }

            // if (onDropFb)
            // {
            //     onDropFb.PlayFeedbacks();
            // }
        }

        private IEnumerator MassTween()
        {
            const float duration = 0.1f;
            float elapsed = 0f;
            float startMass = Mass / 100f;
            Rb.mass = startMass;

            while (elapsed < duration)
            {
                Rb.mass = Mathf.Lerp(startMass, Mass, elapsed / duration);
                yield return new WaitForFixedUpdate();
                elapsed += Time.fixedDeltaTime;
            }

            Rb.mass = Mass;
        }

        public void OnLocalDrop()
        {
            if (modelTransform)
            {
                modelTransform.gameObject.SetActive(false);
            }
        }

        [Server]
        public void ServerHandEnter(PlayerInventory playerInventory)
        {
            if (!NetworkServer.active)
            {
                Debug.LogWarning("[Server] function 'System.Void Item::ServerHandEnter(PlayerInventory)' called when server was not active");
                return;
            }

            if (!Holder || Holder != playerInventory) return;

            SetHandEnter(playerInventory);
            RpcHandEnter(playerInventory);
            OnHandEnter(playerInventory);
            ServerHandEntered?.Invoke(playerInventory);
        }

        [ClientRpc]
        private void RpcHandEnter(PlayerInventory playerInventory)
        {
            if (isServer) return;
            SetHandEnter(playerInventory);
        }

        private void SetHandEnter(PlayerInventory playerInventory)
        {
            isInPocket = false;
            transform.SetParent(playerInventory.handTransform); // coming from a pocket the item is still parented to it
            Quaternion grip = Quaternion.Euler(gripEuler);
            transform.SetLocalPositionAndRotation(-(grip * Vector3.Scale(transform.localScale, gripPoint)), grip); // grip point on the hand
            modelTransform.localPosition = Vector3.zero;
            modelTransform.localRotation = Quaternion.identity;
            modelTransform.gameObject.SetActive(!IsOut);

            if (handRig)
            {
                playerInventory.SetPlayerHandsVisible(false);
                handRig.SetActive(true);
            }

            // if (onHandFb)
            // {
            //     onHandFb.PlayFeedbacks();
            // }
        }

        [Server]
        public void ServerHandExit(PlayerInventory playerInventory)
        {
            if (!NetworkServer.active)
            {
                Debug.LogWarning("[Server] function 'System.Void Item::ServerHandExit(PlayerInventory)' called when server was not active");
                return;
            }

            if (!Holder || Holder != playerInventory) return;

            SetHandExit(playerInventory);
            RpcHandExit(playerInventory);
            OnHandExit(playerInventory);
            ServerHandExited?.Invoke(playerInventory);
        }

        [ClientRpc]
        private void RpcHandExit(PlayerInventory playerInventory)
        {
            if (isServer) return;
            SetHandExit(playerInventory);
        }

        private void SetHandExit(PlayerInventory playerInventory)
        {
            isInPocket = true;
            modelTransform.gameObject.SetActive(false);
            transform.SetParent(playerInventory.pocketTransform);

            if (handRig)
            {
                handRig.SetActive(false);
                playerInventory.SetPlayerHandsVisible(true);
            }
        }

        protected virtual void OnPickedUp(PlayerInventory playerInventory)
        {
        }

        [Server]
        protected virtual void OnDropped(PlayerInventory playerInventory)
        {
            if (!NetworkServer.active)
            {
                Debug.LogWarning("[Server] function 'System.Void Item::OnDropped(PlayerInventory)' called when server was not active");
            }
        }

        [Server]
        protected virtual void OnHandEnter(PlayerInventory holder)
        {
            if (!NetworkServer.active)
            {
                Debug.LogWarning("[Server] function 'System.Void Item::OnHandEnter(PlayerInventory)' called when server was not active");
            }
        }

        [Server]
        protected virtual void OnHandExit(PlayerInventory holder)
        {
            if (!NetworkServer.active)
            {
                Debug.LogWarning("[Server] function 'System.Void Item::OnHandExit(PlayerInventory)' called when server was not active");
            }
        }

        [Command(requiresAuthority = false)]
        private void CmdUseItem(bool isPressed, NetworkConnectionToClient sender = null)
        {
            // Only the connection that owns the holder may use the item.
            if (!Holder || sender == null || Holder.connectionToClient != sender) return;

            RpcUseItem(isPressed);
        }

        [ClientRpc]
        private void RpcUseItem(bool isPressed)
        {
            if (!Holder) return;
            if (Holder.isLocalPlayer) return;

            OnUseItem(isPressed);
            UseTriggered?.Invoke(isPressed);
        }

        protected virtual void OnUseItem(bool isPressed)
        {
        }
    }
}
