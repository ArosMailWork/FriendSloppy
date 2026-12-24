// One folding cabinet door: two leaves of equal width, one hinged on the cabinet side, the other on the first. Shut, they
// lie flat over the cells; opening, they fold together (the free edge runs along the cabinet front) and the folded pair
// swings out beside the cabinet. Visual only: no colliders, so it never pushes a player or catches the aim.
using UnityEngine;

namespace FriendSloppy.Features.Wardrobe
{
    public class WardrobeDoor : MonoBehaviour
    {
        [SerializeField] private Transform fold;          // second leaf, hinged at the far edge of the first (this object)
        [SerializeField] private float side = 1f;         // +1 = hinged on local +X (the viewer's left), -1 = on -X
        [SerializeField] private float openAngle = 35f;   // degrees the folded door stands forward of the cabinet front

        /// <summary>0 = shut, 1 = fully open.</summary>
        public void Pose(float open)
        {
            // Angle of the first leaf, from "pointing outward" (0) over "pointing forward" (90) to "pointing inward" (180).
            float angle = Mathf.Lerp(180f, openAngle, open);
            float bend = Mathf.Min(180f, 2f * (180f - angle)); // fully folded from 90 degrees on

            transform.localRotation = Quaternion.Euler(0f, side > 0f ? -angle : angle - 180f, 0f);
            fold.localRotation = Quaternion.Euler(0f, -side * bend, 0f);
        }
    }
}
