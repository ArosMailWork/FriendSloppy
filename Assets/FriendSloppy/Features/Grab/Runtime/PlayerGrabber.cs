// Grab feature - player side. IPlayerFeature on the player prefab: HOLD right mouse (Grab action) = carry, release = drop,
// HOLD Throw key while carrying = charge, release = throw (tap = small throw).
// The prop is held at one fixed distance (farther only for a prop too big for it). TryAim is the shared crosshair aim.
// E (Interact) on a staggered player/dummy = pick them up and carry them hands-free of the mouse; E again = put down.
// Weight slows the holder (smoothly), a very heavy load stops sprinting and lowers jumps, and walking away from a prop that
// lags behind fades to zero. With several holders a release is only a vote: we stay holding until the server resolves it.
// Local player only: it aims, asks the server (CmdRequestGrab), then streams the hold target (CmdUpdateHold). The server simulates the prop.
using FriendSloppy.Input;
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.Grab
{
    public class PlayerGrabber : MonoBehaviour, IPlayerFeature, IThrowCharge
    {
        [Header("Aim")]
        [Tooltip("How far (meters) from the camera a prop can be picked up.")]
        [SerializeField] private float grabRange = 4f;
        [Tooltip("Radius of the aiming sphere: bigger = easier to hit small props.")]
        [SerializeField] private float grabRadius = 0.25f;
        [Tooltip("Layers the aim ray hits (props AND the things that should block it, e.g. walls).")]
        [SerializeField] private LayerMask aimMask = ~0;

        [Header("Hold distance (meters in front of the camera, no player control)")]
        [Tooltip("Where a dragged prop is held, unless the prop has its own value (Grabbable).")]
        [SerializeField] private float holdDistance = 2f;
        [Tooltip("Room kept between the camera and the far side of the prop's bounds: big props are held farther.")]
        [SerializeField] private float holdClearance = 0.6f;
        [Tooltip("Farthest a big prop is pushed out.")]
        [SerializeField] private float maxHoldDistance = 3.5f;

        [Header("Carrying a staggered friend (a long body dragging on the floor would count as resting on the ground)")]
        [Tooltip("A carried body is held this many meters above the aim point.")]
        [SerializeField] private float bodyLift = 0.5f;

        [Header("Carry with E (staggered players/dummies)")]
        [Tooltip("On: Interact on a staggered body picks it up without holding any button.")]
        [SerializeField] private bool carryWithInteract = true;
        [Tooltip("How far (meters) from the camera a body can be picked up with Interact.")]
        [SerializeField] private float carryRange = 3f;
        [Tooltip("Where the carried body is held, from the eyes: x = right, y = up, z = forward (turns with the body, not with pitch).")]
        [SerializeField] private Vector3 carryOffset = new Vector3(0.45f, -0.35f, 1.1f);

        [Header("Weight")]
        [Tooltip("On: the heavier the share of one holder, the slower that holder moves.")]
        [SerializeField] private bool slowByLoad = true;
        [Tooltip("Jump height factor (velocity) while dragging something too heavy to lift.")]
        [SerializeField, Range(0f, 1f)] private float heavyJumpMultiplier = 0.6f;
        [Tooltip("Seconds for the speed to follow a change of the load (grab, helper joins or lets go).")]
        [SerializeField] private float speedBlendSeconds = 0.2f;

        [Header("Network + throw")]
        [Tooltip("How many times per second the hold target is sent to the server.")]
        [SerializeField] private float sendRate = 20f;
        [Tooltip("Seconds of holding the throw key for a full-strength throw.")]
        [SerializeField] private float chargeTime = 1.2f;
        [Tooltip("Seconds to wait before grabbing again after a drop.")]
        [SerializeField] private float regrabCooldown = 0.25f;
        [Tooltip("Seconds to wait for the server's answer before giving up on a grab request.")]
        [SerializeField] private float requestTimeout = 2f;

        private enum State { Idle, Pending, Holding }

        /// <summary>The local player's grabber (null before it spawns). The HUD reads it.</summary>
        public static PlayerGrabber Local { get; private set; }

        public bool IsHolding => _state == State.Holding && _target != null;
        public Grabbable HeldProp => IsHolding ? _target : null;
        /// <summary>Throw charge 0..1 while the throw key is held or a joint throw is pending (the voted charge), else 0.</summary>
        public float Charge01 => IsVoting ? _voteCharge : _charging ? Mathf.Clamp01((Time.time - _chargeStart) / Mathf.Max(chargeTime, 0.01f)) : 0f;
        public bool IsCharging => _charging || IsVoting;
        private bool IsVoting => _voteUntil > 0f;

        private PlayerContext _context;
        private State _state;
        private Grabbable _target;        // pending or held prop
        private Grabbable _lastRequested; // safety net: released if a late server grant arrives after we gave up
        private float _lastRequestedUntil;
        private float _distance;
        private float _stateStartTime;
        private float _cooldownUntil;
        private bool _carrying;            // picked up with E: no button held
        private Vector3 _anchorLocal;
        private float _restDistance;       // horizontal holder-to-grab-point distance that counts as "keeping up"
        private float _loadSpeed = 1f;     // current speed factor of the load
        private bool _targetIsBody;       // a staggered player/dummy: held by the middle, above the aim point
        private float _nextSend;
        private bool _charging;
        private float _chargeStart;
        private float _voteCharge;
        private float _voteUntil; // > 0 while a joint throw waits for the server
        private const float VoteReplyMargin = 1f; // give up waiting this long after the window (the server normally answers)
        private readonly RaycastHit[] _hits = new RaycastHit[32]; // generous: a dropped nearest hit could be the wall

        // ---- IPlayerFeature ----

        public void Init(PlayerContext context)
        {
            _context = context;
            if (!context.IsLocal) return;

            Local = this;
            InputEvents.OnGrabEvent += OnGrab;
            InputEvents.OnThrowItemEvent += OnThrow;
            InputEvents.OnInteractEvent += OnInteract;
            context.HandsChanged += OnHandsChanged;
            context.BlockedChanged += OnBlockedChanged;
        }

        public void Shutdown()
        {
            if (_context == null) return;
            if (_context.IsLocal)
            {
                if (Local == this) Local = null;
                InputEvents.OnGrabEvent -= OnGrab;
                InputEvents.OnThrowItemEvent -= OnThrow;
                InputEvents.OnInteractEvent -= OnInteract;
                _context.HandsChanged -= OnHandsChanged;
                _context.BlockedChanged -= OnBlockedChanged;
                if (_state != State.Idle) Drop();
            }
            _context = null;
        }

        private void OnDisable() => Shutdown();

        // ---- input ----

        private void OnGrab(bool pressed)
        {
            if (pressed) TryGrab();
            else if (_state != State.Idle && !_carrying) Drop(keepVote: true); // Holding: let go. Pending: give up, a late grant is released by the safety net in Update
        }

        private void OnInteract(bool pressed)
        {
            if (!pressed) return;
            if (_state == State.Idle) TryCarry();
            else if (_carrying) Drop();
        }

        // While grabbing, the throw key belongs to the grab (the inventory owns it only while an Item is in the hand: hands lock).
        private void OnThrow(bool pressed)
        {
            if (pressed)
            {
                if (_state != State.Holding || _target == null || IsVoting) return;
                _charging = true;
                _chargeStart = Time.time;
            }
            else if (_charging)
            {
                ThrowNow();
            }
        }

        private void OnHandsChanged(object owner)
        {
            if (_state != State.Idle && owner != (object)this) Drop();
        }

        private void OnBlockedChanged(bool blocked)
        {
            if (blocked && _state != State.Idle) Drop();
        }

        // ---- grab flow ----

        private void TryGrab()
        {
            if (AimAtGrabbable(out Grabbable prop, out RaycastHit hit)) Request(prop, hit, carry: false);
        }

        private void TryCarry()
        {
            if (!carryWithInteract || !enabled || !AimAtGrabbable(out Grabbable prop, out RaycastHit hit)) return;
            if (hit.distance > carryRange || prop.IsHeld || !prop.TryGetComponent(out IStaggerable _)) return;
            ICarryVeto veto = _context.Get<ICarryVeto>();
            if (veto != null && veto.BlocksCarry(prop.gameObject)) return;
            Request(prop, hit, carry: true);
        }

        private bool AimAtGrabbable(out Grabbable prop, out RaycastHit hit)
        {
            prop = null;
            hit = default;
            if (_context == null || _state != State.Idle || Time.time < _cooldownUntil) return false;
            if (_context.HandsBusy || _context.IsActionBlocked || _context.ViewPoint == null) return false;
            if (InputEvents.ActiveLayer != InputLayer.Default) return false;
            if (!TryAim(grabRange, out hit)) return false;

            prop = hit.collider.GetComponentInParent<Grabbable>();
            return prop != null && prop.CanBeGrabbed;
        }

        private void Request(Grabbable prop, RaycastHit hit, bool carry)
        {
            if (!_context.TryClaimHands(this)) return;
            _carrying = carry;

            _state = State.Pending;
            _target = prop;
            _lastRequested = prop;
            _lastRequestedUntil = Time.time + requestTimeout + 1f;
            _stateStartTime = Time.time;
            _targetIsBody = prop.TryGetComponent(out IStaggerable _);
            _anchorLocal = prop.transform.InverseTransformPoint(_targetIsBody ? prop.Body.worldCenterOfMass : hit.point);
            if (carry) prop.CmdRequestCarry(_anchorLocal);
            else prop.CmdRequestGrab(_anchorLocal);
        }

        /// <summary>What the local player's crosshair is on within range, aimed exactly like a grab (walls block it). No allocations.</summary>
        public bool TryAim(float range, out RaycastHit hit)
        {
            hit = default;
            return _context != null && _context.ViewPoint != null && AimAtProp(_context.ViewPoint, range, out hit);
        }

        // The prop exactly under the crosshair wins; otherwise the fat aim sphere helps with near misses. Without the thin ray first,
        // the sphere snags on something lying just below the line of sight (a dropped bat) and the grab does nothing.
        private bool AimAtProp(Transform view, float range, out RaycastHit best)
        {
            int count = Physics.RaycastNonAlloc(view.position, view.forward, _hits, range, aimMask, QueryTriggerInteraction.Ignore);
            if (NearestHit(count, out best) && best.collider.GetComponentInParent<Grabbable>() != null) return true;

            count = Physics.SphereCastNonAlloc(view.position, grabRadius, view.forward, _hits, range, aimMask, QueryTriggerInteraction.Ignore);
            return NearestHit(count, out best);
        }

        // Nearest hit that is not our own body (players can be grabbed too, so the aim mask may include the Player layer).
        private bool NearestHit(int count, out RaycastHit best)
        {
            best = default;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                RaycastHit h = _hits[i];
                if (h.distance <= 0f || h.distance >= bestDistance || h.collider.transform.IsChildOf(_context.Root.transform)) continue;
                best = h;
                bestDistance = h.distance;
            }
            return bestDistance < float.MaxValue;
        }

        private void Update()
        {
            if (_context == null || !_context.IsLocal) return;
            uint me = _context.Identity.netId;

            // Safety net: a grant that arrived after we cancelled/timed out must not leave us holding the prop.
            if (_state == State.Idle && _lastRequested != null)
            {
                if (_lastRequested.IsHeldBy(me)) { _lastRequested.CmdRelease(false); _lastRequested = null; }
                else if (Time.time > _lastRequestedUntil) _lastRequested = null;
            }

            switch (_state)
            {
                case State.Pending:
                    if (_target == null || Time.time - _stateStartTime > requestTimeout) Drop();
                    else if (_target.IsHeldBy(me)) BeginHold();
                    break;
                case State.Holding:
                    // Server dropped us (too far, despawn, ...) or the input layer changed (the release event may be lost).
                    if (_target == null || !_target.IsHeldBy(me)) EndHold();
                    else if (InputEvents.ActiveLayer != InputLayer.Default) Drop();
                    else
                    {
                        if (IsVoting && Time.time > _voteUntil) _voteUntil = 0f;
                        ApplyWeight();
                        SendTarget();
                    }
                    break;
            }
        }

        private void BeginHold()
        {
            _state = State.Holding;
            _stateStartTime = Time.time;
            _charging = false;
            float preferred = _target.HoldDistanceOverride > 0f ? _target.HoldDistanceOverride : holdDistance;
            _distance = CarryRules.HoldDistance(preferred, PropRadius(_target), holdClearance, maxHoldDistance);
            _restDistance = Mathf.Max(FromAnchor().magnitude, _distance);
        }

        // Half diagonal of the box around the prop's solid colliders. Only called when a hold starts.
        private static float PropRadius(Grabbable prop)
        {
            var bounds = new Bounds();
            bool any = false;
            foreach (Collider part in prop.GetComponentsInChildren<Collider>())
            {
                if (part.isTrigger) continue;
                if (any) bounds.Encapsulate(part.bounds);
                else bounds = part.bounds;
                any = true;
            }
            return bounds.extents.magnitude;
        }

        // Every frame while holding, so a helper joining or leaving counts at once. EndHold undoes all of it.
        private void ApplyWeight()
        {
            float mass = _target.Body.mass;
            int holders = _target.HolderCount;
            float wanted = !slowByLoad ? 1f
                : _targetIsBody ? CarryRules.BodySpeedMultiplier(mass, holders, _target.HolderStrength)
                : CarryRules.SpeedMultiplier(mass, holders);
            _loadSpeed = Mathf.MoveTowards(_loadSpeed, wanted, Time.deltaTime / Mathf.Max(speedBlendSeconds, 0.01f));
            _context.SetSpeedMultiplier(this, _loadSpeed);

            bool dragging = !_targetIsBody && _target.IsDragged;
            _context.SetSprintBlocked(this, slowByLoad && dragging);
            _context.SetJumpMultiplier(this, slowByLoad && dragging ? heavyJumpMultiplier : 1f);

            Vector3 away = FromAnchor();
            float distance = away.magnitude;
            float allowed = _targetIsBody || distance < 0.01f ? 1f : CarryRules.AwayAllowed(distance, _restDistance);
            _context.SetMoveFade(this, allowed < 1f ? away / distance : Vector3.zero, allowed);
        }

        // Horizontal vector from the grab point to the holder.
        private Vector3 FromAnchor()
        {
            Vector3 away = _context.Root.transform.position - _target.transform.TransformPoint(_anchorLocal);
            away.y = 0f;
            return away;
        }

        private void SendTarget()
        {
            if (Time.unscaledTime < _nextSend) return;
            _nextSend = Time.unscaledTime + 1f / Mathf.Max(sendRate, 1f);
            Transform view = _context.ViewPoint;
            if (_carrying)
            {
                _target.CmdUpdateHold(view.position + Quaternion.Euler(0f, view.eulerAngles.y, 0f) * carryOffset);
                return;
            }
            Vector3 lift = _targetIsBody ? Vector3.up * bodyLift : Vector3.zero;
            _target.CmdUpdateHold(view.position + view.forward * _distance + lift);
        }

        // ---- releasing ----

        private void ThrowNow()
        {
            Grabbable prop = _target;
            float charge = Charge01;
            _charging = false;
            if (_state != State.Holding || prop == null || _context == null) return;
            prop.CmdThrow(_context.ViewPoint.forward, charge);

            if (prop.HolderCount > 1) // joint throw: keep holding until the server resolves it
            {
                _voteCharge = charge;
                _voteUntil = Time.time + prop.ThrowWindow + VoteReplyMargin;
                return;
            }
            _lastRequested = null;
            prop.CmdRelease(keepVote: true); // no-op after an instant throw; covers another holder we have not seen yet
            EndHold();
        }

        /// <summary>The server did not throw (not enough voters): still holding, may charge again.</summary>
        public void OnThrowFailed(Grabbable prop)
        {
            if (prop == _target) _voteUntil = 0f;
        }

        // Let go (also cancels a pending request).
        private void Drop(bool keepVote = false)
        {
            // NetworkClient.active: we may be dropping because this client is disconnecting (the server removes the holder itself).
            if (_state == State.Holding && _target != null && NetworkClient.active) { _target.CmdRelease(keepVote); _lastRequested = null; }
            EndHold();
        }

        private void EndHold()
        {
            _charging = false;
            _voteUntil = 0f;
            _state = State.Idle;
            _target = null;
            _carrying = false;
            _loadSpeed = 1f;
            _context?.SetSpeedMultiplier(this, 1f); // free at once
            _context?.SetSprintBlocked(this, false);
            _context?.SetJumpMultiplier(this, 1f);
            _context?.SetMoveFade(this, Vector3.zero, 1f);
            _cooldownUntil = Time.time + regrabCooldown;
            _context?.ReleaseHands(this);
        }

#if UNITY_EDITOR
        // Shows the hold point (selected player): sphere at the current/default distance in front of the view.
        private void OnDrawGizmosSelected()
        {
            Transform view = _context != null && _context.ViewPoint != null ? _context.ViewPoint : transform;
            float distance = _state == State.Holding ? _distance : holdDistance;
            Gizmos.color = _state == State.Holding ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(view.position + view.forward * distance, 0.15f);
            Gizmos.DrawLine(view.position, view.position + view.forward * grabRange);
        }
#endif
    }
}
