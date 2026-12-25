// Interact feature, player side (IPlayerFeature). Local player: sphere-casts from the view camera, hovers/holds/interacts with the
// IInteractable in front. Knows nothing about UI, items or the controller: UI listens to the events; blocked = context.IsActionBlocked.
// To extend: implement IInteractable (or derive InteractableBase) on a world object. It stays a NetworkBehaviour because
// InteractableBase commands pass it to the server.
using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;
using FriendSloppy.Audio;
using FriendSloppy.Input;
using FriendSloppy.PlayerFeatures;

namespace FriendSloppy.Features.Interact
{
    public class PlayerInteract : NetworkBehaviour, IPlayerFeature
    {
        [Tooltip("How far (meters) from the camera something can be interacted with.")]
        public float raycastDistance = 3f;
        [Tooltip("Radius of the aiming sphere: bigger = easier to hit small things.")]
        public float raycastRadius = 0.1f;
        [Tooltip("Extra distance behind the first solid hit in which interactables still count.")]
        public float raycastBlockThreshold = 0.5f;
        [Tooltip("Layers the aim ray hits (interactables AND things that block it, e.g. walls).")]
        public LayerMask raycastLayer = -1;
        public IInteractable TargetInteractable;

        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private PlayerContext _context;
        private Camera _camera;
        private float _holdInteractTimer;
        private Vector3 _targetPoint; // where the aim ray touched the target
        private Vector3 _targetNormal; // surface normal there
        private bool _hasHold;

        /// <summary>Raised when the targeted interactable (or its data) changes; null means nothing is targeted.</summary>
        public event Action<IInteractable> OnTargetInteractableChanged;

        /// <summary>Raised every frame while a target is set: hold progress 0..1 (0 when not holding).</summary>
        public event Action<float> OnHoldProgressChanged;

        /// <summary>Raised when the player presses an interactable that asks for the hand press animation (button, lever...) with free hands.</summary>
        public event Action<Transform> OnWorldObjectInteracted;

        /// <summary>Server check: a blocked (staggered, handcuffed) player interacts with nothing, whatever the client asked.</summary>
        public bool IsBlockedOnServer => _context != null && _context.IsActionBlocked;

        // ---- IPlayerFeature ----

        public void Init(PlayerContext context)
        {
            _context = context;
            if (!context.IsLocal)
            {
                enabled = false;
                return;
            }

            _camera = context.ViewCamera;
            context.ViewCameraChanged += OnViewCameraChanged;
            InputEvents.OnInteractEvent += OnInteractEvent;
        }

        public void Shutdown()
        {
            if (_context == null) return;

            if (_context.IsLocal)
            {
                _context.ViewCameraChanged -= OnViewCameraChanged;
                InputEvents.OnInteractEvent -= OnInteractEvent;
                // No commands here: the client is stopping. Just forget the target.
                if (TargetInteractable != null) TargetInteractable.OnInteractableChanged -= OnTargetInteractableDataChangedHandler;
                TargetInteractable = null;
            }

            _context = null;
        }

        private void OnDisable()
        {
            // Feature switched off: drop the current target so no hover outline / prompt stays behind.
            if (_context != null && _context.IsLocal) SetTargetInteractable(null);
        }

        private void OnViewCameraChanged(Camera camera) => _camera = camera;

        private void Update()
        {
            if (_context == null || !_context.IsLocal) return;

            if (_context.IsActionBlocked)
            {
                SetTargetInteractable(null);
                return;
            }

            RaycastInteractable();
            HoldInteract();
            UpdateHoldProgress();
        }

        private void RaycastInteractable()
        {
            if (_camera == null) return;

            Transform cam = _camera.transform;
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
                        // distance 0 = the sphere started inside the collider and the hit has no point
                        _targetPoint = hit.distance > 0f ? hit.point : hit.transform.position;
                        _targetNormal = hit.distance > 0f ? hit.normal : -cam.forward;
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

            if (TargetInteractable != null)
            {
                // The target can already be destroyed (scene change); it takes no commands then.
                if (!(TargetInteractable is UnityEngine.Object target) || target) TargetInteractable.OnHoverExit(this);
                TargetInteractable.OnInteractableChanged -= OnTargetInteractableDataChangedHandler;
            }

            TargetInteractable = interactable;

            if (TargetInteractable != null)
            {
                TargetInteractable.OnInteractableChanged += OnTargetInteractableDataChangedHandler;
                TargetInteractable.OnHover(this);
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
            if (!enabled || _context == null) return;

            if (!performed)
            {
                ResetInteract();
                return;
            }

            if (_context.IsActionBlocked || TargetInteractable == null) return;
            if (!TargetInteractable.IsInteractable || !TargetInteractable.MeetRequirements || TargetInteractable.HoldInteract) return;

            if (!_context.HandsBusy && TargetInteractable is MonoBehaviour targetBehaviour
                && (TargetInteractable is not InteractableBase interactableBase || interactableBase.PlaysPressAnimation))
            {
                OnWorldObjectInteracted?.Invoke(targetBehaviour.transform);
            }

            ReachForTarget();
            ClickTarget();

            TargetInteractable?.OnInteract(this);
        }

        // Purely visual: a free hand touches the pressed thing, on this screen at once and on the others through the server.
        private void ReachForTarget()
        {
            object owner = _context.HandsOwner;
            if (owner != null && owner is not IRightHandClaim) return; // grabbing, emoting...
            if (TargetInteractable is InteractableBase pressed && !pressed.PlaysPressAnimation) return;

            bool leftHand = owner != null;
            IHandReach hands = _context.Get<IHandReach>();
            if (hands != null && hands.Reach(_targetPoint, _targetNormal, leftHand)) CmdReach(_targetPoint, _targetNormal, leftHand);
        }

        [Command]
        private void CmdReach(Vector3 point, Vector3 normal, bool leftHand)
        {
            if ((point - transform.position).sqrMagnitude > HandReachLimit.Distance * HandReachLimit.Distance) return;
            RpcReach(point, normal, leftHand);
        }

        [ClientRpc(includeOwner = false)]
        private void RpcReach(Vector3 point, Vector3 normal, bool leftHand) => _context?.Get<IHandReach>()?.Reach(point, normal, leftHand);

        // The click of a button, for every button at once: here at once, for the others through the server.
        private void ClickTarget()
        {
            if (TargetInteractable is not InteractableBase { ClicksOnPress: true }) return;

            GameSfx.Play(GameSfx.ButtonPress, _targetPoint);
            CmdClick(_targetPoint);
        }

        [Command]
        private void CmdClick(Vector3 point)
        {
            if ((point - transform.position).sqrMagnitude > 100f) return;
            RpcClick(point);
        }

        [ClientRpc(includeOwner = false)]
        private void RpcClick(Vector3 point) => GameSfx.Play(GameSfx.ButtonPress, point);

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
