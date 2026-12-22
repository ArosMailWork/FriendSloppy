// Grab feature - player side. IPlayerFeature on the player prefab: left mouse = grab/carry/drop, Throw key = throw, scroll = distance.
// Local player only: it looks for a Grabbable, asks the server (CmdRequestGrab) and, once the server hands over authority,
// simulates the prop with a spring toward the hold point. To tune the feel change the serialized fields below.
using System.Collections.Generic;
using FriendSloppy.Input;
using FriendSloppy.PlayerFeatures;
using UnityEngine;

namespace FriendSloppy.Features.Grab
{
    public class PlayerGrabber : MonoBehaviour, IPlayerFeature
    {
        [Header("Aim")]
        [Tooltip("How far (meters) from the camera a prop can be picked up.")]
        [SerializeField] private float grabRange = 4f;
        [Tooltip("Radius of the aiming sphere: bigger = easier to hit small props.")]
        [SerializeField] private float grabRadius = 0.25f;
        [Tooltip("Layers the aim ray hits (props AND the things that should block it, e.g. walls).")]
        [SerializeField] private LayerMask aimMask = ~0;

        [Header("Hold distance (meters in front of the camera)")]
        [SerializeField] private float minDistance = 1f;
        [SerializeField] private float maxDistance = 3.5f;
        [Tooltip("Meters added/removed per scroll notch.")]
        [SerializeField] private float scrollStep = 0.35f;

        [Header("Spring (ForceMode.Acceleration)")]
        [Tooltip("Pull strength toward the hold point (1/s^2). Higher = stiffer.")]
        [SerializeField] private float spring = 80f;
        [Tooltip("1 = no bounce, lower = bouncier.")]
        [SerializeField] private float dampingRatio = 1f;
        [Tooltip("Props this heavy (kg) or lighter get the full spring; heavier ones are weaker, so they lag and sag more.")]
        [SerializeField] private float referenceMass = 2f;
        [Tooltip("Heaviest props never get less than this fraction of the spring.")]
        [SerializeField] private float minMassScale = 0.1f;
        [Tooltip("Carried prop speed limit (m/s) relative to the world.")]
        [SerializeField] private float maxSpeed = 12f;
        [Tooltip("Spin damping per second while held (0 = none, 5 = strong).")]
        [SerializeField] private float angularDamping = 6f;

        [Header("Release")]
        [Tooltip("Drop automatically when the prop is this far (meters) from the hold point (stuck behind a wall).")]
        [SerializeField] private float breakDistance = 2.5f;
        [Tooltip("Seconds after grabbing in which the break distance is ignored.")]
        [SerializeField] private float breakGraceTime = 0.5f;
        [Tooltip("Throw speed (m/s) for a prop of referenceMass; heavier props are thrown slower.")]
        [SerializeField] private float throwSpeed = 12f;
        [Tooltip("Seconds to wait before grabbing again after a drop.")]
        [SerializeField] private float regrabCooldown = 0.25f;
        [Tooltip("Seconds to wait for the server's answer before giving up on a grab request.")]
        [SerializeField] private float requestTimeout = 2f;

        private enum State { Idle, Pending, Holding }

        private PlayerContext _context;
        private State _state;
        private Grabbable _target;       // pending or held prop
        private Grabbable _lastRequested; // safety net: dropped if a late server grant arrives after we gave up
        private float _distance;
        private float _stateStartTime;
        private float _cooldownUntil;
        private float _pendingHitDistance;
        private Collider[] _playerColliders;
        private readonly List<Collider> _ignoredPropColliders = new List<Collider>();

        // ---- IPlayerFeature ----

        public void Init(PlayerContext context)
        {
            _context = context;
            if (!context.IsLocal) return;

            _playerColliders = context.Root.GetComponentsInChildren<Collider>();
            InputEvents.OnUseItemEvent += OnUseItem;
            InputEvents.OnThrowItemEvent += OnThrow;
            InputEvents.OnScrollEvent += OnScroll;
            context.HandsChanged += OnHandsChanged;
            context.BlockedChanged += OnBlockedChanged;
        }

        public void Shutdown()
        {
            if (_context == null) return;
            if (_context.IsLocal)
            {
                InputEvents.OnUseItemEvent -= OnUseItem;
                InputEvents.OnThrowItemEvent -= OnThrow;
                InputEvents.OnScrollEvent -= OnScroll;
                _context.HandsChanged -= OnHandsChanged;
                _context.BlockedChanged -= OnBlockedChanged;
                if (_state == State.Holding) Drop(false);
                else if (_state == State.Pending) EndRequest();
            }
            _context = null;
        }

        private void OnDisable() => Shutdown();

        // ---- input ----

        private void OnUseItem(bool pressed)
        {
            if (pressed) TryGrab();
            else if (_state == State.Holding) Drop(false);
            else if (_state == State.Pending) EndRequest(); // late grant is dropped by the safety net in Update
        }

        private void OnThrow(bool pressed)
        {
            if (pressed && _state == State.Holding) Drop(true);
        }

        private void OnScroll(int direction)
        {
            if (_state != State.Holding) return;
            _distance = Mathf.Clamp(_distance + direction * scrollStep, minDistance, maxDistance);
        }

        private void OnHandsChanged(object owner)
        {
            if (_state != State.Idle && owner != (object)this) Drop(false);
        }

        private void OnBlockedChanged(bool blocked)
        {
            if (blocked && _state != State.Idle) Drop(false);
        }

        // ---- grab flow ----

        private void TryGrab()
        {
            if (_context == null || _state != State.Idle || Time.time < _cooldownUntil) return;
            if (_context.HandsBusy || _context.IsActionBlocked || _context.ViewPoint == null) return;
            if (InputEvents.ActiveLayer != InputLayer.Default) return;

            Transform view = _context.ViewPoint;
            if (!Physics.SphereCast(view.position, grabRadius, view.forward, out RaycastHit hit, grabRange, aimMask, QueryTriggerInteraction.Ignore)) return;

            Grabbable prop = hit.collider.GetComponentInParent<Grabbable>();
            if (prop == null || !prop.CanBeGrabbed || prop.IsHeld) return;
            if (!_context.TryClaimHands(this)) return;

            _state = State.Pending;
            _target = prop;
            _lastRequested = prop;
            _stateStartTime = Time.time;
            _pendingHitDistance = hit.distance;
            prop.CmdRequestGrab();
        }

        private void Update()
        {
            if (_context == null || !_context.IsLocal) return;

            // Safety net: a grant that arrived after we cancelled/timed out must not leave the prop stuck in our hands.
            if (_state == State.Idle && _lastRequested != null && _lastRequested.isOwned)
            {
                ReleaseUnattended(_lastRequested);
                _lastRequested = null;
            }

            switch (_state)
            {
                case State.Pending:
                    if (_target == null || Time.time - _stateStartTime > requestTimeout) EndRequest();
                    else if (_target.isOwned) BeginHold();
                    break;
                case State.Holding:
                    // Server took the prop away (despawn, disconnect handling) or input layer changed (mouse-up may be lost).
                    if (_target == null || !_target.isOwned) EndHold();
                    else if (InputEvents.ActiveLayer != InputLayer.Default) Drop(false);
                    break;
            }
        }

        private void BeginHold()
        {
            _state = State.Holding;
            _stateStartTime = Time.time;
            float preferred = _target.HoldDistanceOverride > 0f ? _target.HoldDistanceOverride : _pendingHitDistance;
            _distance = Mathf.Clamp(preferred, minDistance, maxDistance);

            // Held prop must not push the player around.
            foreach (Collider propCollider in _target.GetComponentsInChildren<Collider>())
            {
                foreach (Collider playerCollider in _playerColliders)
                    if (playerCollider != null) Physics.IgnoreCollision(propCollider, playerCollider, true);
                _ignoredPropColliders.Add(propCollider);
            }
        }

        private void FixedUpdate()
        {
            if (_state != State.Holding || _target == null || _context == null) return;
            Rigidbody body = _target.Body;
            if (body.isKinematic) return; // authority arrived but the prop has not switched to simulation yet

            Transform view = _context.ViewPoint;
            Vector3 error = view.position + view.forward * _distance - body.worldCenterOfMass;
            if (Time.time - _stateStartTime > breakGraceTime && error.magnitude > breakDistance)
            {
                Drop(false);
                return;
            }

            // Heavier props get a weaker spring: they lag behind and sag under gravity.
            float massScale = Mathf.Clamp(referenceMass / Mathf.Max(body.mass, 0.0001f), minMassScale, 1f);
            float k = spring * _target.CarryStrength * massScale;
            float c = 2f * Mathf.Sqrt(k) * dampingRatio;

            // Damp against the player's own velocity so carrying while running feels right.
            Vector3 anchorVelocity = _context.Body != null ? _context.Body.linearVelocity : Vector3.zero;
            Vector3 velocity = body.linearVelocity;
            body.AddForce(k * error - c * (velocity - anchorVelocity), ForceMode.Acceleration);

            Vector3 after = body.linearVelocity;
            if (after.sqrMagnitude > maxSpeed * maxSpeed) body.linearVelocity = after.normalized * maxSpeed;
            body.angularVelocity *= Mathf.Clamp01(1f - angularDamping * Time.fixedDeltaTime);
        }

        // ---- releasing ----

        // Hand the prop back to the server with the state we simulated; throwIt adds an impulse along the view.
        private void Drop(bool throwIt)
        {
            Grabbable prop = _target;
            if (prop != null && prop.isOwned)
            {
                Rigidbody body = prop.Body;
                Vector3 velocity = body.linearVelocity;
                if (throwIt && _context != null && _context.ViewPoint != null)
                {
                    float massScale = Mathf.Clamp(referenceMass / Mathf.Max(body.mass, 0.0001f), minMassScale, 1f);
                    velocity += _context.ViewPoint.forward * (throwSpeed * massScale);
                    body.linearVelocity = velocity;
                }
                prop.CmdRelease(body.position, body.rotation, velocity, body.angularVelocity);
            }
            EndHold();
        }

        // Prop arrived in our hands while we were not holding: give it straight back.
        private void ReleaseUnattended(Grabbable prop)
        {
            Rigidbody body = prop.Body;
            prop.CmdRelease(body.position, body.rotation, body.linearVelocity, body.angularVelocity);
        }

        private void EndHold()
        {
            _lastRequested = null; // a normal drop is already handled; ownership message may still be in flight
            foreach (Collider propCollider in _ignoredPropColliders)
            {
                if (propCollider == null) continue;
                foreach (Collider playerCollider in _playerColliders)
                    if (playerCollider != null) Physics.IgnoreCollision(propCollider, playerCollider, false);
            }
            _ignoredPropColliders.Clear();
            EndRequest();
        }

        private void EndRequest()
        {
            _state = State.Idle;
            _target = null;
            _cooldownUntil = Time.time + regrabCooldown;
            _context?.ReleaseHands(this);
        }

#if UNITY_EDITOR
        // Shows the hold point (selected player): sphere at the current/default distance in front of the view.
        private void OnDrawGizmosSelected()
        {
            Transform view = _context != null && _context.ViewPoint != null ? _context.ViewPoint : transform;
            float distance = _state == State.Holding ? _distance : maxDistance;
            Gizmos.color = _state == State.Holding ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(view.position + view.forward * distance, 0.15f);
            Gizmos.DrawLine(view.position, view.position + view.forward * grabRange);
        }
#endif
    }
}
