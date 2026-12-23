// Optional "move the holding hand" seam (implemented by Hands, used by Weapons): position/rotation offset only, never scale.
using UnityEngine;

namespace FriendSloppy.PlayerFeatures
{
    public interface IHandSwing
    {
        /// <summary>Right hand position without any offset (HandsRoot / view space); swings are computed from it.</summary>
        Vector3 SwingRestPosition { get; }

        /// <summary>Offset of the right hand on top of its normal pose, until set again (zero/identity = none). False = no hand to move.</summary>
        bool SetSwingOffset(Vector3 position, Quaternion rotation);
    }
}
