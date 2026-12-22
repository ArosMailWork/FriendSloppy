// Server-side stagger trigger: when a heavy rigidbody flying INTO this object (thrown or swung prop, a flung player) hits it, it calls
// ServerStagger on the IStaggerable next to it. Only the other body's own speed counts, so walking into a resting prop never staggers.
// Put it on anything with an IStaggerable (the player, test dummies). Tune the serialized fields; other triggers just call ServerStagger.
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Player
{
    public class StaggerImpactDetector : MonoBehaviour
    {
        [Tooltip("Minimum momentum (mass x the prop's speed toward us, kg*m/s) to stagger. 5 kg box thrown at 8 m/s = 40.")]
        [SerializeField] private float momentumThreshold = 35f;
        [Tooltip("The prop itself must come at us at least this fast (m/s): slowly pushed, dragged, rolling or resting props never stagger.")]
        [SerializeField] private float minPropSpeed = 3f;
        [Tooltip("A prop this player carries, or let go of / threw less than this many seconds ago, never staggers them.")]
        [SerializeField] private float ownPropGrace = 0.5f;
        [Tooltip("Knock speed (m/s) = momentum x this, clamped below.")]
        [SerializeField] private float knockPerMomentum = 0.08f;
        [SerializeField] private float minKnockSpeed = 3f;
        [SerializeField] private float maxKnockSpeed = 9f;
        [Tooltip("Extra upward share of the knock so the body lifts off the floor.")]
        [SerializeField] private float upBias = 0.35f;
        [Tooltip("Seconds after an impact stagger before another impact can trigger one (the explicit ServerStagger call has no cooldown).")]
        [SerializeField] private float cooldown = 1f;
        [Tooltip("Stagger length for impacts (0 = the target's default).")]
        [SerializeField] private float duration;

        private IStaggerable _target;
        private IGrabGate _ownGate;
        private NetworkIdentity _identity;
        private Rigidbody _rb;
        private Vector3 _ownVelocity; // our velocity going into the current physics step
        private float _nextAllowed;

        private void Awake()
        {
            _target = GetComponent<IStaggerable>();
            _ownGate = GetComponent<IGrabGate>();
            _identity = GetComponentInParent<NetworkIdentity>();
            _rb = GetComponent<Rigidbody>();
        }

        // Runs before the physics step. A kinematic body (the server's copy of a remote player) adds nothing to the relative velocity.
        private void FixedUpdate() => _ownVelocity = _rb != null && !_rb.isKinematic ? _rb.linearVelocity : Vector3.zero;

        private void OnCollisionEnter(Collision collision)
        {
            if (_target == null || _identity == null || !_identity.isServer || Time.time < _nextAllowed) return;
            if (_ownGate != null && _ownGate.CanBeGrabbed) return; // already staggered

            Rigidbody other = collision.rigidbody;
            if (other == null || other.isKinematic) return;

            // Walking into each other is fine: a standing player/dummy only counts as a projectile while staggered (flung by a grabber).
            // (IGrabGate.CanBeGrabbed means "staggered" on those.)
            IGrabGate otherGate = other.GetComponent<IGrabGate>();
            if (otherGate != null && !otherGate.CanBeGrabbed) return;

            IHandledProp handled = other.GetComponent<IHandledProp>();
            if (handled != null && handled.IsHandledBy(_identity.netId, ownPropGrace)) return;

            // relativeVelocity = other - ours, both before the solve (rb.linearVelocity here is already after it). Adding ours back
            // leaves the other body's own velocity; the contact normal points from it to us.
            float speed = Vector3.Dot(collision.relativeVelocity + _ownVelocity, collision.GetContact(0).normal);
            float momentum = other.mass * speed;
            if (speed < minPropSpeed || momentum < momentumThreshold) return;

            Vector3 direction = transform.position - other.position;
            direction.y = 0f;
            direction = direction.sqrMagnitude < 0.0001f ? -collision.relativeVelocity : direction.normalized;
            direction = (direction.normalized + Vector3.up * upBias).normalized;

            _nextAllowed = Time.time + cooldown;
            _target.ServerStagger(direction * Mathf.Clamp(momentum * knockPerMomentum, minKnockSpeed, maxKnockSpeed), duration);
        }
    }
}
