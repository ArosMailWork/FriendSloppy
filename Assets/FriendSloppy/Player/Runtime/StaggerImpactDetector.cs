// Server-side stagger trigger: when a heavy, fast rigidbody (thrown or swung prop, a flung player) hits this object, it calls ServerStagger on
// the IStaggerable next to it. Momentum = mass * relative speed; below the threshold nothing happens (small balls, gentle bumps).
// Put it on anything with an IStaggerable (the player, test dummies). Tune the serialized fields; other triggers just call ServerStagger.
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Player
{
    public class StaggerImpactDetector : MonoBehaviour
    {
        [Tooltip("Minimum momentum (mass x relative speed, kg*m/s) to stagger. 5 kg box thrown at 8 m/s = 40.")]
        [SerializeField] private float momentumThreshold = 35f;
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
        private float _nextAllowed;

        private void Awake()
        {
            _target = GetComponent<IStaggerable>();
            _ownGate = GetComponent<IGrabGate>();
            _identity = GetComponentInParent<NetworkIdentity>();
        }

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

            float momentum = other.mass * collision.relativeVelocity.magnitude;
            if (momentum < momentumThreshold) return;

            Vector3 direction = transform.position - other.position;
            direction.y = 0f;
            direction = direction.sqrMagnitude < 0.0001f ? -collision.relativeVelocity : direction.normalized;
            direction = (direction.normalized + Vector3.up * upBias).normalized;

            _nextAllowed = Time.time + cooldown;
            _target.ServerStagger(direction * Mathf.Clamp(momentum * knockPerMomentum, minKnockSpeed, maxKnockSpeed), duration);
        }
    }
}
