// Horizontal swing curve: the hand orbits a virtual shoulder pivot (tilted axis) right to left while the weapon trails on the wrist.
// Pure math in view space (x right, y up, z forward): Evaluate(time) -> hand offset + rotation from the rest pose. Tune the key poses below;
// a new phase = one more key + time (the monotone spline keeps the velocity continuous).
using System;
using UnityEngine;

namespace FriendSloppy.Features.Weapons
{
    [Serializable]
    public class HorizontalSwing
    {
        [Serializable]
        public struct Pose
        {
            [Tooltip("Hand angle on the orbit around the pivot (deg, + = right).")] public float angle;
            [Tooltip("Orbit radius (m).")] public float radius;
            [Tooltip("Hand height above the pivot (m).")] public float height;
            [Tooltip("How far the weapon head trails behind the hand angle (deg, + = still to the right, - = whipped past).")] public float wristLag;
            [Tooltip("Weapon elevation (deg, 0 = horizontal, + = head up).")] public float elevation;

            public Pose(float angle, float radius, float height, float wristLag, float elevation)
            {
                this.angle = angle; this.radius = radius; this.height = height; this.wristLag = wristLag; this.elevation = elevation;
            }
        }

        /// <summary>Right hand rest position assumed when the holder has no hand rig.</summary>
        public static readonly Vector3 DefaultRest = new Vector3(0.22f, -0.22f, 0.4f);

        [Header("Orbit")]
        [Tooltip("Virtual shoulder the hand circles around (view space, m).")]
        public Vector3 pivot = new Vector3(0.14f, -0.18f, 0.1f);
        [Tooltip("Tilt of the orbit plane (deg): x = front dips down, z = right side higher.")]
        public Vector2 axisTilt = new Vector2(0f, 7f);
        [Tooltip("Distance from the grip to the weapon head (m): the hit moment is when this point crosses the screen centre.")]
        public float headDistance = 0.65f;

        [Header("Key poses (the rest pose is taken from the hand and the grip)")]
        [Tooltip("End of the wind-up: hand right and back, weapon cocked behind.")]
        public Pose windUp = new Pose(38f, 0.42f, 0.03f, 48f, 40f);
        [Tooltip("End of the strike, just past the centre.")]
        public Pose strikeEnd = new Pose(-32f, 0.45f, 0.05f, -40f, 6f);
        [Tooltip("End of the follow-through: overshoot to the left with a small dip.")]
        public Pose followEnd = new Pose(-48f, 0.43f, 0.01f, -28f, 4f);

        [Header("Phase times (s)")]
        [Tooltip("Ease out to the cocked pose.")] public float windUpTime = 0.13f;
        [Tooltip("Accelerating sweep.")] public float strikeTime = 0.13f;
        [Tooltip("Overshoot and slow down.")] public float followTime = 0.12f;
        [Tooltip("Ease back to rest.")] public float recoverTime = 0.17f;

        [Header("Eases")]
        [Tooltip("Speed at the end of the strike relative to its average speed (1 = steady, 2 = strongly accelerating).")]
        [Range(1f, 2.5f)] public float strikeSnap = 1.7f;
        [Tooltip("Extra downward arc while recovering (m).")]
        public float recoverDip = 0.04f;

        private const int KeyCount = 5;

        public float Duration => windUpTime + strikeTime + followTime + recoverTime;

        /// <summary>Time of the swing at which the weapon head crosses the screen centre (inside the strike).</summary>
        public float HitTime(Vector3 restHand, Vector3 gripEuler)
        {
            float from = windUpTime, to = windUpTime + strikeTime;
            for (int i = 0; i < 16; i++)
            {
                float mid = (from + to) * 0.5f;
                Sample(mid, restHand, gripEuler, out Vector3 hand, out Vector3 axis);
                if (hand.x + axis.x * headDistance > 0f) from = mid;
                else to = mid;
            }
            return to;
        }

        /// <summary>Hand offset (position and rotation, view space) from the rest pose at <paramref name="time"/>; zero/identity at both ends.</summary>
        public void Evaluate(float time, Vector3 restHand, Vector3 gripEuler, out Vector3 offset, out Quaternion rotation)
        {
            Sample(time, restHand, gripEuler, out Vector3 hand, out Vector3 axis);
            offset = hand - restHand;

            Vector3 restAxis = Quaternion.Euler(gripEuler) * Vector3.up;
            rotation = AxisRotation(axis) * Quaternion.Inverse(AxisRotation(restAxis));
        }

        // Hand position and weapon axis (unit) in view space.
        private void Sample(float time, Vector3 restHand, Vector3 gripEuler, out Vector3 hand, out Vector3 axis)
        {
            Quaternion orbit = Quaternion.Euler(axisTilt.x, 0f, axisTilt.y);
            Pose rest = RestPose(orbit, restHand, gripEuler);

            int key = 0;
            float local = Mathf.Max(0f, time);
            while (key < KeyCount - 2 && local > KeyTime(key))
            {
                local -= KeyTime(key);
                key++;
            }
            float duration = Mathf.Max(0.01f, KeyTime(key));
            float u = Mathf.Clamp01(local / duration);

            Pose a = KeyPose(key, rest), b = KeyPose(key + 1, rest);
            Pose p = new Pose(
                Spline(key, u, a.angle, b.angle, rest, x => x.angle),
                Spline(key, u, a.radius, b.radius, rest, x => x.radius),
                Spline(key, u, a.height, b.height, rest, x => x.height),
                Spline(key, u, a.wristLag, b.wristLag, rest, x => x.wristLag),
                Spline(key, u, a.elevation, b.elevation, rest, x => x.elevation));

            if (key == KeyCount - 2)
            {
                float s = Mathf.Sin(u * Mathf.PI);
                p.height -= recoverDip * s * s; // lower arc, zero speed at both ends
            }

            float angle = p.angle * Mathf.Deg2Rad;
            hand = pivot + orbit * new Vector3(Mathf.Sin(angle) * p.radius, p.height, Mathf.Cos(angle) * p.radius);
            float yaw = (p.angle + p.wristLag) * Mathf.Deg2Rad, pitch = p.elevation * Mathf.Deg2Rad;
            axis = new Vector3(Mathf.Cos(pitch) * Mathf.Sin(yaw), Mathf.Sin(pitch), Mathf.Cos(pitch) * Mathf.Cos(yaw));
        }

        private Pose RestPose(Quaternion orbit, Vector3 restHand, Vector3 gripEuler)
        {
            Vector3 local = Quaternion.Inverse(orbit) * (restHand - pivot);
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            Vector3 axis = Quaternion.Euler(gripEuler) * Vector3.up;
            return new Pose(angle, new Vector2(local.x, local.z).magnitude, local.y,
                Mathf.Atan2(axis.x, axis.z) * Mathf.Rad2Deg - angle, Mathf.Asin(Mathf.Clamp(axis.y, -1f, 1f)) * Mathf.Rad2Deg);
        }

        private static Quaternion AxisRotation(Vector3 axis) =>
            Quaternion.Euler(0f, Mathf.Atan2(axis.x, axis.z) * Mathf.Rad2Deg, 0f) *
            Quaternion.Euler(Mathf.Acos(Mathf.Clamp(axis.y, -1f, 1f)) * Mathf.Rad2Deg, 0f, 0f);

        private float KeyTime(int segment) => segment switch { 0 => windUpTime, 1 => strikeTime, 2 => followTime, _ => recoverTime };

        private Pose KeyPose(int index, Pose rest) => index switch { 1 => windUp, 2 => strikeEnd, 3 => followEnd, _ => rest };

        // Cubic Hermite. Speed is zero at every key except the end of the strike, so the only fast key is crossed without a kink.
        private float Spline(int key, float u, float from, float to, Pose rest, Func<Pose, float> channel)
        {
            float d = Mathf.Max(0.01f, KeyTime(key));
            float m0 = key == 2 ? StrikeEndSpeed(rest, channel) : 0f;
            float m1 = key == 1 ? StrikeEndSpeed(rest, channel) : 0f;
            float u2 = u * u, u3 = u2 * u;
            return (2f * u3 - 3f * u2 + 1f) * from + (u3 - 2f * u2 + u) * d * m0 +
                   (-2f * u3 + 3f * u2) * to + (u3 - u2) * d * m1;
        }

        // Keeps the strike accelerating without overshooting the follow-through (limit 3x its average speed).
        private float StrikeEndSpeed(Pose rest, Func<Pose, float> channel)
        {
            float strike = (channel(KeyPose(2, rest)) - channel(KeyPose(1, rest))) / Mathf.Max(0.01f, strikeTime);
            float follow = (channel(KeyPose(3, rest)) - channel(KeyPose(2, rest))) / Mathf.Max(0.01f, followTime);
            if (strike * follow <= 0f) return 0f;
            return Mathf.Sign(strike) * Mathf.Min(Mathf.Abs(strike) * strikeSnap, Mathf.Abs(follow) * 3f);
        }
    }
}
