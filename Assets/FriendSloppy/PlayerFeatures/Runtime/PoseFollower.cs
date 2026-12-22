// Copies another transform's world position and rotation (never scale), after that transform's scripts have moved it.
// Used to make a grip socket follow a visible hand without parenting under it: add the component and set target.
using UnityEngine;

namespace FriendSloppy.PlayerFeatures
{
    [DefaultExecutionOrder(100)] // LateUpdate after the Animator and default-order scripts that pose the target (e.g. HandMotion)
    public class PoseFollower : MonoBehaviour
    {
        [Tooltip("Transform to follow. Empty = stay where placed.")]
        public Transform target;

        private void LateUpdate()
        {
            if (target) transform.SetPositionAndRotation(target.position, target.rotation);
        }
    }
}
