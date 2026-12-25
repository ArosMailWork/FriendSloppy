// RoomReset pure rules (no scene access, covered by EditMode tests): who belongs to a room and the shared button cooldown.
using UnityEngine;

namespace FriendSloppy.Features.RoomReset
{
    public static class RoomVolume
    {
        /// <summary>Point, centre and size are all in the room's local space. The faces count as inside.</summary>
        public static bool Contains(Vector3 point, Vector3 center, Vector3 size)
        {
            Vector3 offset = point - center;
            return Mathf.Abs(offset.x) <= size.x * 0.5f && Mathf.Abs(offset.y) <= size.y * 0.5f && Mathf.Abs(offset.z) <= size.z * 0.5f;
        }
    }

    public struct Cooldown
    {
        private float _readyAt;

        /// <summary>True (and starts the cooldown) if <paramref name="now"/> is past the previous one.</summary>
        public bool TryUse(float now, float seconds)
        {
            if (now < _readyAt) return false;

            _readyAt = now + seconds;
            return true;
        }
    }
}
