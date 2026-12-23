// Pure geometry of a flat mirror (unit tested). Mirror local space: origin = centre of the glass, +z = into the room,
// size = (width along x, height along y).
using UnityEngine;

namespace FriendSloppy.Features.PlanarMirror
{
    public static class MirrorMath
    {
        /// <summary>Distance from an eye (mirror local) to the nearest point of the glass.</summary>
        public static float DistanceToGlass(Vector3 localEye, Vector2 size)
        {
            float x = Mathf.Max(Mathf.Abs(localEye.x) - size.x * 0.5f, 0f);
            float y = Mathf.Max(Mathf.Abs(localEye.y) - size.y * 0.5f, 0f);
            return Mathf.Sqrt(x * x + y * y + localEye.z * localEye.z);
        }

        /// <summary>
        /// How much of the reflection to show, 0..1: full up to fullDistance, fading smoothly to none at offDistance.
        /// Always 0 behind the glass. It depends only on where the eye is, so it cannot flicker at an edge.
        /// </summary>
        public static float ReflectionAmount(Vector3 localEye, Vector2 size, float fullDistance, float offDistance)
        {
            if (localEye.z <= 0f) return 0f;

            float distance = DistanceToGlass(localEye, size);
            if (distance >= offDistance) return 0f;
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(fullDistance, offDistance, distance));
        }

        /// <summary>
        /// The reflected eye looks straight along +z through the glass: everything it sees there is what the real eye sees
        /// in the mirror. Returns that eye and its off-centre frustum, whose near plane is the glass itself.
        /// </summary>
        public static Vector3 ReflectedEye(Vector3 localEye, Vector2 size, out float left, out float right,
            out float bottom, out float top, out float near)
        {
            var eye = new Vector3(localEye.x, localEye.y, -localEye.z);
            near = Mathf.Max(localEye.z, 0.01f);
            left = -size.x * 0.5f - eye.x;
            right = size.x * 0.5f - eye.x;
            bottom = -size.y * 0.5f - eye.y;
            top = size.y * 0.5f - eye.y;
            return eye;
        }
    }
}
