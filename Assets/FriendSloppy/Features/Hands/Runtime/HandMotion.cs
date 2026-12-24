// Procedural hand motion (idle breathing, stride bob, look sway, move tilt, jump/land) added on top of the Animator pose in LateUpdate.
// Position + rotation only: hands NEVER change scale. Offsets are never accumulated (see Apply).
// Gestures overlay locomotion: while one plays only breath + walk bob are scaled by gestureMotionWeight (sway/tilt/air stay full). Works on every copy: only uses root position + camera rotation.
// Extend: add a new layer = one more offset added into Evaluate(); tunables live in the settings classes below.
using System;
using FriendSloppy.PlayerFeatures;
using UnityEngine;

namespace FriendSloppy.Features.Hands
{
    [Serializable] public class BreathSettings
    {
        public float period = 3.5f;       // seconds per breath
        public float height = 0.008f;     // up/down travel (m)
        public float tilt = 1.5f;         // pitch rock (degrees)
    }

    [Serializable] public class WalkSettings
    {
        public float strideLength = 1.7f;  // metres per full left+right cycle (phase follows distance, so it syncs with steps)
        public float fullSpeed = 5f;       // speed (m/s) where the bob reaches full amplitude (walk speed)
        public float sprintSpeed = 8f;     // speed (m/s) where the sprint multiplier is fully applied
        public float sprintMultiplier = 1.6f; // amplitude multiplier at sprint speed
        public Vector3 amplitude = new Vector3(0.025f, 0.02f, 0.035f); // x sway, y figure-8 dip, z fore/aft swing (m)
        public float roll = 6f;            // roll swing (degrees)
        public float easeIn = 8f;          // how fast amplitude follows speed (1/s, higher = snappier start/stop)
    }

    [Serializable] public class SwaySettings
    {
        public float gain = 0.0025f;       // metres of lag per degree turned
        public float max = 0.07f;          // clamp of the lag offset (m)
        public float settleTime = 0.12f;   // critically damped return time (s)
        public float rotation = 120f;      // degrees of tilt per metre of lag
    }

    [Serializable] public class TiltSettings
    {
        public float gain = 0.004f;        // metres of offset per m/s^2 of acceleration (hands trail the motion)
        public float roll = 1.2f;          // degrees of roll per m/s^2 of sideways acceleration
        public float maxAccel = 15f;       // acceleration clamp (m/s^2)
        public float follow = 10f;         // smoothing speed (1/s)
    }

    [Serializable] public class AirSettings
    {
        public float groundCheck = 1.15f;  // ray length from the view point; eye is ~0.85 m above the ground (0.55 m crouched)
        public float lift = 0.03f;         // hands float up this much while airborne (m)
        public float landKick = 0.08f;    // downward spring speed per m/s of fall speed (m/s)
        public float minFall = 2f;         // slower falls give no landing dip (m/s)
        public float stiffness = 140f;     // spring stiffness
        public float damping = 9f;         // spring damping (lower = more bounce)
    }

    [DefaultExecutionOrder(100)] // after the controller has turned the ViewPoint, so a reaching hand stays on its world point
    public class HandMotion : MonoBehaviour
    {
        [Header("Master")]
        [SerializeField] private float gestureFade = 8f; // how fast the breath/walk scale blends in/out around gestures (1/s)
        [SerializeField, Range(0f, 1f)] private float gestureMotionWeight = 0.5f; // breath + walk bob strength while a gesture plays (1 = unchanged, 0 = off)
        [Header("Layers")]
        [SerializeField] private BreathSettings breath = new BreathSettings();
        [SerializeField] private WalkSettings walk = new WalkSettings();
        [SerializeField] private SwaySettings sway = new SwaySettings();
        [SerializeField] private TiltSettings tilt = new TiltSettings();
        [SerializeField] private AirSettings air = new AirSettings();

        private PlayerHands _hands;
        private Transform _root;
        private readonly Transform[] _hand = new Transform[2];     // 0 = left, 1 = right
        // What Apply wrote last frame (pose + offset) and the offset itself: lets Apply recover the pure base pose when the Animator did not rewrite the transform.
        private readonly Vector3[] _writtenPos = new Vector3[2], _offsetPos = new Vector3[2];
        private readonly Quaternion[] _writtenRot = { Quaternion.identity, Quaternion.identity }, _offsetRot = { Quaternion.identity, Quaternion.identity };

        private Vector3 _lastRootPos, _smoothVel, _lastLocalVel, _tilt;
        private float _speed, _phase, _walkAmp, _gesture, _lastYaw, _lastPitch;
        private Vector2 _swayOffset, _swayVel;
        private float _airY, _airVel, _peakFall;
        private bool _airborne, _ready;
        private Vector3 _swingPos;                       // right hand only, set by SetSwingOffset
        private Quaternion _swingRot = Quaternion.identity;

        // Press reach, one per hand so that changing hands lets the other one finish its way back.
        private readonly bool[] _reaching = new bool[2];
        private readonly Vector3[] _reachPoint = new Vector3[2], _reachNormal = new Vector3[2]; // world space, on the surface
        private readonly float[] _reachStart = new float[2], _reachTravel = new float[2];
        private readonly Vector3[] _reachFrom = new Vector3[2], _reach = new Vector3[2]; // at the press / now, on top of the pose

        public bool IsReaching => _reaching[0] || _reaching[1];
        public bool RightHandSwinging => _swingPos != Vector3.zero || _swingRot != Quaternion.identity;

        public void StartReach(Vector3 worldPoint, Vector3 normal, bool leftHand)
        {
            int i = leftHand ? 0 : 1;
            _reaching[i] = true;
            _reachPoint[i] = worldPoint;
            _reachNormal[i] = normal;
            _reachTravel[i] = HandReach.TravelTime(Vector3.Distance(transform.position, worldPoint));
            _reachFrom[i] = _reach[i]; // zero for a resting hand
            _reachStart[i] = Time.time;
        }

        public void StopReach()
        {
            _reaching[0] = _reaching[1] = false;
            _reach[0] = _reach[1] = Vector3.zero;
        }

        public void Init(PlayerHands hands, Transform root)
        {
            _hands = hands;
            _root = root;
            _hand[0] = hands.LeftHand;
            _hand[1] = hands.RightHand;
            for (int i = 0; i < 2; i++) { _writtenPos[i] = _hand[i].localPosition; _writtenRot[i] = _hand[i].localRotation; } // no offset applied yet
            _lastRootPos = root.position;
            _lastYaw = transform.eulerAngles.y;
            _lastPitch = transform.eulerAngles.x;
            _gesture = 0f;
            _ready = true;
        }

        /// <summary>Extra right hand pose (weapon swing), added on top of every layer until set again.</summary>
        public void SetSwingOffset(Vector3 position, Quaternion rotation)
        {
            _swingPos = position;
            _swingRot = rotation;
        }

        private static float Damp(float rate, float dt) => 1f - Mathf.Exp(-rate * dt);

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (!_ready || dt <= 0f || !_hands.enabled) return;

            UpdateKinematics(dt);
            _gesture = Mathf.MoveTowards(_gesture, _hands.IsGesturePlaying ? 1f : 0f, gestureFade * dt);
            float mul = Mathf.Lerp(1f, gestureMotionWeight, Mathf.SmoothStep(0f, 1f, _gesture)); // scale for breath + walk bob

            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1f : -1f; // left = +1, right = -1: opposite phase
                Evaluate(side, i, mul, out Vector3 pos, out Vector3 rot);
                Apply(i, pos, rot);
            }
        }

        /// <summary>Reads root movement + camera rotation and advances every layer's shared state.</summary>
        private void UpdateKinematics(float dt)
        {
            // Velocity from position delta (remote copies are kinematic). Teleports (> 40 m/s) are ignored.
            Vector3 vel = (_root.position - _lastRootPos) / dt;
            _lastRootPos = _root.position;
            if (vel.sqrMagnitude > 1600f) vel = _smoothVel;
            _smoothVel = Vector3.Lerp(_smoothVel, vel, Damp(12f, dt));

            // Walk: phase advances by distance (smoothed speed keeps it running while the amplitude fades out).
            Vector3 flat = new Vector3(_smoothVel.x, 0f, _smoothVel.z);
            _speed = flat.magnitude;
            _phase += _speed * dt / Mathf.Max(0.1f, walk.strideLength) * Mathf.PI * 2f;
            _walkAmp = Mathf.Lerp(_walkAmp, Mathf.SmoothStep(0f, 1f, _speed / Mathf.Max(0.1f, walk.fullSpeed)), Damp(walk.easeIn, dt));

            // Look sway: turning pushes the hands the opposite way, then a critically damped spring brings them back.
            Vector3 euler = transform.eulerAngles;
            float yawDelta = Mathf.DeltaAngle(_lastYaw, euler.y);
            float pitchDelta = Mathf.DeltaAngle(_lastPitch, euler.x);
            _lastYaw = euler.y;
            _lastPitch = euler.x;
            _swayOffset += new Vector2(-yawDelta, pitchDelta) * sway.gain;
            _swayOffset = Vector2.ClampMagnitude(_swayOffset, sway.max);
            _swayOffset = Vector2.SmoothDamp(_swayOffset, Vector2.zero, ref _swayVel, sway.settleTime, Mathf.Infinity, dt);

            // Move tilt: acceleration in the player's local axes (x strafe, z forward), smoothed.
            Vector3 localVel = _root.InverseTransformDirection(flat);
            Vector3 accel = Vector3.ClampMagnitude((localVel - _lastLocalVel) / dt, tilt.maxAccel);
            _lastLocalVel = localVel;
            _tilt = Vector3.Lerp(_tilt, accel, Damp(tilt.follow, dt));

            UpdateAir(dt);
        }

        /// <summary>Jump/land: ground raycast from the view point. Landing kicks a spring by fall speed.</summary>
        private void UpdateAir(float dt)
        {
            bool grounded = Physics.Raycast(transform.position, Vector3.down, air.groundCheck, ~0, QueryTriggerInteraction.Ignore);
            if (!grounded) _peakFall = Mathf.Max(_peakFall, -_smoothVel.y);
            else if (_airborne && _peakFall > air.minFall) _airVel -= _peakFall * air.landKick; // downward spring speed
            if (grounded) _peakFall = 0f;
            _airborne = !grounded;

            // Semi-implicit Euler spring toward `lift` (airborne) or 0; step capped so a hitch cannot blow it up.
            float step = Mathf.Min(dt, 0.033f);
            float target = _airborne ? air.lift : 0f;
            _airVel += (air.stiffness * (target - _airY) - air.damping * _airVel) * step;
            _airY += _airVel * step;
        }

        /// <summary>Sum of all layers for one hand: local position offset and euler rotation offset (degrees).</summary>
        private void Evaluate(float side, int index, float mul, out Vector3 pos, out Vector3 rot)
        {
            // 1) idle breathing, hands out of phase; fades while walking
            float b = Time.time * Mathf.PI * 2f / Mathf.Max(0.1f, breath.period) + (index == 0 ? 0f : 1.9f);
            float calm = (1f - _walkAmp) * mul;
            pos = new Vector3(0f, Mathf.Sin(b) * breath.height * calm, 0f);
            rot = new Vector3(Mathf.Sin(b + 0.8f) * breath.tilt * calm, 0f, 0f);

            // 2) stride bob: figure-8 (x = sin p, y = sin 2p), arms swing opposite, bigger when sprinting
            float p = _phase + (index == 0 ? 0f : Mathf.PI);
            float sprint = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(walk.fullSpeed, walk.sprintSpeed, _speed));
            float amp = _walkAmp * mul * Mathf.Lerp(1f, walk.sprintMultiplier, sprint);
            pos += new Vector3(Mathf.Sin(p) * walk.amplitude.x, Mathf.Sin(2f * p) * walk.amplitude.y, Mathf.Cos(p) * walk.amplitude.z) * amp;
            rot.z += Mathf.Sin(p) * walk.roll * amp;

            // 3) look sway (same for both hands) with a little counter-rotation
            pos += new Vector3(_swayOffset.x, _swayOffset.y, 0f);
            rot += new Vector3(-_swayOffset.y, _swayOffset.x, -_swayOffset.x * 0.5f) * sway.rotation;

            // 4) move tilt: hands trail strafe/forward acceleration
            pos += new Vector3(-_tilt.x, 0f, -_tilt.z) * tilt.gain;
            rot += new Vector3(_tilt.z * tilt.roll * 0.5f, 0f, _tilt.x * tilt.roll);

            // 5) jump/land spring
            pos.y += _airY;
        }

        /// <summary>
        /// Sets pose = base + offset, never accumulating. Base = what the Animator wrote this frame; if the transform still holds exactly what we wrote
        /// last frame (Animator off, or it skipped the property) the old offset is removed first. Scale is never touched.
        /// </summary>
        private void Apply(int i, Vector3 pos, Vector3 rot)
        {
            Transform h = _hand[i];
            Vector3 basePos = h.localPosition;
            if (basePos == _writtenPos[i]) basePos -= _offsetPos[i];
            Quaternion baseRot = h.localRotation;
            if (baseRot == _writtenRot[i]) baseRot *= Quaternion.Inverse(_offsetRot[i]);

            _offsetRot[i] = Quaternion.Euler(rot);
            if (i == 1) { pos += _swingPos; _offsetRot[i] *= _swingRot; }
            if (_reaching[i]) pos = Reach(i, basePos, pos);
            _offsetPos[i] = pos;
            h.localPosition = _writtenPos[i] = basePos + pos;
            h.localRotation = _writtenRot[i] = baseRot * _offsetRot[i];
        }

        // Blends this hand's offset toward the pressed point (hand space = this transform, whose origin is the eye).
        private Vector3 Reach(int i, Vector3 basePos, Vector3 offset)
        {
            float time = Time.time - _reachStart[i];
            if (time >= HandReach.Duration(_reachTravel[i]) || (i == 1 && RightHandSwinging))
            {
                _reaching[i] = false;
                _reach[i] = Vector3.zero;
                return offset;
            }

            float radius = _hand[i].lossyScale.x * 0.5f; // the hand is a unit sphere (diameter 1), scaled
            Vector3 center = HandReach.Center(_reachPoint[i], _reachNormal[i], radius);
            Vector3 target = _hand[i].parent.InverseTransformPoint(center);
            target = Vector3.ClampMagnitude(target, HandReachLimit.Distance); // hand space origin is the eye
            _reach[i] = HandReach.Offset(_reachFrom[i], target - basePos - offset, time, _reachTravel[i]);
            return offset + _reach[i];
        }
    }
}
