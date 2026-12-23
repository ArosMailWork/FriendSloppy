// Pure geometry of a flat mirror (unit tested). Mirror local space: origin = centre of the glass, +z = into the room,
// size = (width along x, height along y).
using UnityEngine;

namespace FriendSloppy.Features.PlanarMirror
{
    public static class MirrorMath
    {
        /// <summary>True when an eye (mirror local) is in front of the glass and close enough.</summary>
        public static bool CanSee(Vector3 localEye, float maxDistance) =>
            localEye.z > 0f && localEye.sqrMagnitude <= maxDistance * maxDistance;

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
