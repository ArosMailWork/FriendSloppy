// The item in a player's hand nudges loose props it touches. Server only, no colliders are switched on (so the holder, the camera
// and other players are never affected). Add the component to an Item; its own (disabled) colliders give the shape.
using FriendSloppy.Features.HandItems;
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.ItemPush
{
    [RequireComponent(typeof(Item))]
    public class HeldItemPush : MonoBehaviour
    {
        [SerializeField] private float maxSpeed = 1.5f;     // fastest a prop is nudged (m/s); keep below the 3 m/s that can stagger
        [SerializeField] private float fullPushMass = 5f;   // props up to this mass get the full nudge, heavier ones less (kg)
        [SerializeField] private float ignoreMass = 30f;    // heavier props are not nudged at all (kg)
        [SerializeField] private float margin = 0.05f;      // how far outside the item's surface still counts as touching (m)

        private const float TeleportSpeed = 20f; // faster item movement is a re-equip or a teleport, not a push

        private static readonly Collider[] Touching = new Collider[16];
        private Item _item;
        private Collider[] _shapes;
        private Vector3 _lastPosition;
        private bool _hasLast;

        private void Awake()
        {
            _item = GetComponent<Item>();
            _shapes = GetComponentsInChildren<Collider>(true);
        }

        private void FixedUpdate()
        {
            if (!NetworkServer.active || !_item.GetIsBeingHeld() || _item.isInPocket || _shapes.Length == 0)
            {
                _hasLast = false;
                return;
            }

            Vector3 position = Center(_shapes[0]);
            Vector3 velocity = _hasLast ? (position - _lastPosition) / Time.fixedDeltaTime : Vector3.zero;
            _lastPosition = position;
            _hasLast = true;

            float speed = velocity.magnitude;
            if (speed < 0.2f || speed > TeleportSpeed) return;

            PlayerFeatureHost holder = GetComponentInParent<PlayerFeatureHost>(); // the item is parented to the hand
            Transform eye = holder != null && holder.Context != null ? holder.Context.ViewPoint : null;

            foreach (Collider shape in _shapes)
            {
                if (shape.isTrigger) continue;
                int count = Overlap(shape);
                for (int i = 0; i < count; i++) Nudge(Touching[i], position, velocity, eye);
            }
        }

        private void Nudge(Collider other, Vector3 from, Vector3 velocity, Transform eye)
        {
            Rigidbody body = other.attachedRigidbody;
            if (body == null || body.isKinematic || body.mass > ignoreMass) return;
            // Players, dummies and other staggerable things are left alone.
            if (body.GetComponent<PlayerFeatureHost>() != null || body.GetComponent<IStaggerable>() != null) return;

            Vector3 direction = Vector3.ProjectOnPlane(body.worldCenterOfMass - from, Vector3.up).normalized;
            float wanted = PushMath.NudgeSpeed(Vector3.Dot(velocity, direction), body.mass, maxSpeed, fullPushMass);
            float missing = wanted - Vector3.Dot(body.linearVelocity, direction);
            if (wanted <= 0f || missing <= 0f) return;
            if (eye != null && PushMath.BehindWall(eye.position, body.worldCenterOfMass)) return;

            // Written directly, not AddForce: an item with several colliders must see its own nudge and not add it twice in one step.
            body.linearVelocity += direction * missing;
        }

        // Collider.bounds is empty while the collider is disabled, so the shape is read from its own numbers.
        private static Vector3 Center(Collider shape)
        {
            switch (shape)
            {
                case SphereCollider sphere: return shape.transform.TransformPoint(sphere.center);
                case CapsuleCollider capsule: return shape.transform.TransformPoint(capsule.center);
                case BoxCollider box: return shape.transform.TransformPoint(box.center);
                default: return shape.transform.position;
            }
        }

        private int Overlap(Collider shape)
        {
            Transform t = shape.transform;
            Vector3 s = t.lossyScale;
            Vector3 scale = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            float largest = Mathf.Max(scale.x, scale.y, scale.z);

            switch (shape)
            {
                case SphereCollider sphere:
                    return Physics.OverlapSphereNonAlloc(Center(shape), sphere.radius * largest + margin, Touching, ~0, QueryTriggerInteraction.Ignore);
                case CapsuleCollider capsule:
                    Vector3 axis = capsule.direction == 0 ? Vector3.right : capsule.direction == 1 ? Vector3.up : Vector3.forward;
                    float radius = capsule.radius * largest;
                    float half = Mathf.Max(0f, capsule.height * 0.5f * Mathf.Abs(Vector3.Dot(scale, axis)) - radius);
                    Vector3 offset = t.TransformDirection(axis) * half;
                    Vector3 center = Center(shape);
                    return Physics.OverlapCapsuleNonAlloc(center - offset, center + offset, radius + margin, Touching, ~0, QueryTriggerInteraction.Ignore);
                case BoxCollider box:
                    Vector3 extents = Vector3.Scale(box.size, scale) * 0.5f + Vector3.one * margin;
                    return Physics.OverlapBoxNonAlloc(Center(shape), extents, Touching, t.rotation, ~0, QueryTriggerInteraction.Ignore);
                default:
                    return 0; // other collider kinds do not push
            }
        }
    }
}
