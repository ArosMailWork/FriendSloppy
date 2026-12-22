using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;
using FriendSloppy.Input;

namespace FriendSloppy.Interaction
{
    /// <summary>
    /// Local-player raycast that finds an <see cref="IInteractable"/> in front of the camera and drives
    /// hover / hold / interact on it. It knows nothing about UI or cursors: presentation code subscribes to the events.
    /// </summary>
    public class PlayerInteract : NetworkBehaviour
    {
        public float raycastDistance = 3f;
        public float raycastRadius = 0.1f;
        public float raycastBlockThreshold = 0.5f;
        public LayerMask raycastLayer = -1;
        public IInteractable TargetInteractable;

        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private float _holdInteractTimer;
        private bool _hasHold;
        private PlayerInventory _pi;
        private IInteractionBlocker _blocker;
        private bool _isLocked;
        private Item _currentlyHoveredItem;

        /// <summary>Camera the interaction ray starts from. Set by the composition root (App) for the local player.</summary>
        public Camera ViewCamera { get; set; }

        /// <summary>Raised when the targeted interactable (or its data) changes; null means nothing is targeted.</summary>
        public event Action<IInteractable> OnTargetInteractableChanged;

        /// <summary>Raised every frame while a target is set: hold progress 0..1 (0 when not holding).</summary>
        public event Action<float> OnHoldProgressChanged;

        /// <summary>Raised when an <see cref="Item"/> with a SpawnableSO becomes the hover target (price / description UI).</summary>
        public event Action<Item> OnItemHoverStarted;

        /// <summary>Raised when the previously hovered item is no longer the target.</summary>
        public event Action<Item> OnItemHoverEnded;

        /// <summary>Raised when the player presses a non-item interactable (button, lever...). Used for the hand press animation.</summary>
        public event Action<Transform> OnWorldObjectInteracted;

        private bool IsLocked
        {
            get
            {
                bool locked = _pi.holdingItem || (_blocker != null && _blocker.IsInteractionBlocked);
                if (_isLocked == locked) return _isLocked;

                _isLocked = locked;
                if (!_isLocked) return _isLocked;

                SetTargetInteractable(null);
                return _isLocked;
            }
        }

        private void Awake()
        {
            _blocker = GetComponent<IInteractionBlocker>();
            _pi = GetComponent<PlayerInventory>();
        }

        private void OnEnable() => InputEvents.OnInteractEvent += OnInteractEvent;

        private void OnDisable() => InputEvents.OnInteractEvent -= OnInteractEvent;

        public override void OnStartClient()
        {
            base.OnStartClient();
            if (!isLocalPlayer) enabled = false;
        }

        private void Update()
        {
            if (IsLocked) return;

            RaycastInteractable();
            HoldInteract();
            UpdateHoldProgress();
        }

        private void RaycastInteractable()
        {
            if (ViewCamera == null) return;

            Transform cam = ViewCamera.transform;
            int hitCount = Physics.SphereCastNonAlloc(
                new Ray(cam.position, cam.forward),
                raycastRadius,
                _hits,
                raycastDistance,
                raycastLayer
            );

            Array.Sort(_hits, 0, hitCount, Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance)));

            IInteractable bestInteractable = null;
            float bestAngle = float.MaxValue;
            float blockDistance = raycastDistance + 1f;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _hits[i];
                if (hit.transform == transform) continue;
                if (hit.distance > blockDistance + raycastBlockThreshold) break;

                if (hit.transform.TryGetComponent(out IInteractable interactable))
                {
                    Vector3 toTarget = hit.transform.position - cam.position;
                    float angle = Vector3.Angle(cam.forward, toTarget);
                    if (angle < bestAngle)
                    {
                        bestAngle = angle;
                        bestInteractable = interactable;
                    }
                }

                if (!hit.collider.isTrigger && blockDistance >= raycastDistance)
                {
                    blockDistance = hit.distance;
                }
            }

            SetTargetInteractable(bestInteractable);
        }

        private void SetTargetInteractable(IInteractable interactable)
        {
            if (TargetInteractable == interactable) return;

            if (_currentlyHoveredItem != null)
            {
                Item previousItem = _currentlyHoveredItem;
                _currentlyHoveredItem = null;
                OnItemHoverEnded?.Invoke(previousItem);
            }

            if (TargetInteractable != null)
            {
                TargetInteractable.OnHoverExit(this);
                TargetInteractable.OnInteractableChanged -= OnTargetInteractableDataChangedHandler;
            }

            TargetInteractable = interactable;

            if (TargetInteractable != null)
            {
                TargetInteractable.OnInteractableChanged += OnTargetInteractableDataChangedHandler;
                TargetInteractable.OnHover(this);
            }

            if (interactable is Item item && item.spawnableSo != null)
            {
                _currentlyHoveredItem = item;
                OnItemHoverStarted?.Invoke(item);
            }

            ResetInteract();
            OnTargetInteractableChanged?.Invoke(TargetInteractable);
        }

        private void OnTargetInteractableDataChangedHandler(IInteractable interactable)
        {
            TargetInteractable?.OnHoverExit(this);
            TargetInteractable?.OnHover(this);
            OnTargetInteractableChanged?.Invoke(interactable);
        }

        private void HoldInteract()
        {
            if (!InputEvents.IsInteractPressed) return;
            if (TargetInteractable == null) return;
            if (!TargetInteractable.IsInteractable || !TargetInteractable.MeetRequirements || !TargetInteractable.HoldInteract) return;
            if (_hasHold) return;

            if (_holdInteractTimer < TargetInteractable.HoldDuration)
            {
                _holdInteractTimer += Time.deltaTime;
                TargetInteractable?.OnHold(this);
                if (TargetInteractable != null)
                {
                    TargetInteractable.HoldProgress = Mathf.Clamp01(_holdInteractTimer / TargetInteractable.HoldDuration);
                }

                return;
            }

            _hasHold = true;
            _holdInteractTimer = 0f;
            TargetInteractable?.OnHoldExit(this);
            TargetInteractable?.OnInteract(this);
        }

        private void UpdateHoldProgress()
        {
            if (TargetInteractable == null) return;

            bool holding = TargetInteractable.IsBeingHold && TargetInteractable.HoldInteract;
            OnHoldProgressChanged?.Invoke(holding ? TargetInteractable.HoldProgress : 0f);
        }

        private void OnInteractEvent(bool performed)
        {
            if (!performed)
            {
                ResetInteract();
                return;
            }

            if (TargetInteractable == null) return;
            if (!TargetInteractable.IsInteractable || !TargetInteractable.MeetRequirements || TargetInteractable.HoldInteract) return;

            if (!_pi.holdingItem && TargetInteractable is not Item && TargetInteractable is MonoBehaviour targetBehaviour)
            {
                OnWorldObjectInteracted?.Invoke(targetBehaviour.transform);
            }

            TargetInteractable?.OnInteract(this);
        }

        private void ResetInteract()
        {
            _holdInteractTimer = 0f;
            _hasHold = false;
            TargetInteractable?.OnHoldExit(this);

            if (TargetInteractable != null)
            {
                OnHoldProgressChanged?.Invoke(0f);
            }
        }
    }
}
