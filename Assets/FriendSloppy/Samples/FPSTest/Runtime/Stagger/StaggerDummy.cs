// Sample helper (FPS test scene only): a capsule NPC to try stagger + grab alone. Server simulated like a grab prop (clients kinematic).
// Stands upright; ServerStagger knocks it into a tumble, after the duration it rights itself. Grabbable only while staggered (IGrabGate),
// and it gets up only on the ground (StaggerRecovery). Impacts come from a StaggerImpactDetector next to it (added by the builder).
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Samples.FPSTest
{
    [RequireComponent(typeof(Rigidbody))]
    public class StaggerDummy : NetworkBehaviour, IStaggerable, IGrabGate, IRoomResettable
    {
        [Tooltip("Seconds staggered when ServerStagger is called with duration 0.")]
        [SerializeField] private float defaultDuration = 3f;
        [Tooltip("After the last grabber lets go, wait this long before getting up.")]
        [SerializeField] private float recoverDelayAfterRelease = 1f;
        [Tooltip("Degrees per second the dummy turns upright when it gets up.")]
        [SerializeField] private float rightingSpeed = 360f;
        [SerializeField] private float tumbleSpin = 5f;

        [SyncVar] private bool _staggered;

        public bool IsStaggered => _staggered;
        public bool CanBeGrabbed => _staggered;

        private Rigidbody _rb;
        private bool _held, _righting;
        private Quaternion _upright;
        private float _endTime, _lastHeldTime = float.NegativeInfinity;
        private readonly GroundContact _ground = new GroundContact(); // server

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }

        [Server]
        public void ServerStagger(Vector3 impulse, float duration)
        {
            _endTime = Mathf.Max(_endTime, Time.time + (duration > 0f ? duration : defaultDuration));
            if (!_staggered) _ground.Reset();
            _staggered = true;
            _righting = false;
            _rb.constraints = RigidbodyConstraints.None;
            _rb.AddForce(impulse, ForceMode.VelocityChange);
            _rb.AddTorque(Vector3.Cross(Vector3.up, impulse) * 0.5f + Random.onUnitSphere * tumbleSpin, ForceMode.VelocityChange);
        }

        /// <summary>A room reset ends the stagger at once, so the dummy is put back standing.</summary>
        public void ServerOnRoomReset()
        {
            _staggered = _righting = false;
            _endTime = 0f;
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }

        public void ServerHeldChanged(bool held)
        {
            _held = held;
            if (!held) _lastHeldTime = Time.time;
        }

        private void OnCollisionStay(Collision collision)
        {
            if (isServer && _staggered) _ground.Report(collision);
        }

        private void Update()
        {
            if (!isServer || !_staggered) return;
            if (_held) _lastHeldTime = Time.time;
            if (!StaggerRecovery.CanGetUp(Time.time, _endTime, _held, _lastHeldTime, recoverDelayAfterRelease, _ground.Seconds)) return;

            _staggered = false; // grab gate closes now
            _upright = Upright.Nearest(_rb.rotation);
            _righting = true;
        }

        private void FixedUpdate()
        {
            if (!isServer) return;
            if (_staggered)
            {
                _ground.Step(Time.fixedDeltaTime);
                _rb.WakeUp(); // a sleeping body reports no contacts
            }
            if (!_righting) return;

            // Turn upright along the shortest arc, then stand again.
            _rb.angularVelocity = Vector3.zero;
            _rb.MoveRotation(Quaternion.RotateTowards(_rb.rotation, _upright, rightingSpeed * Time.fixedDeltaTime));
            if (Quaternion.Angle(_rb.rotation, _upright) < 1f)
            {
                _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
                _righting = false;
            }
        }
    }
}
