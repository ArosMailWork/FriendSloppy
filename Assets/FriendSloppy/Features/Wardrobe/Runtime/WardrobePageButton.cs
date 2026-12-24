// A fixed "<" / ">" button on the title board: E flips one page (step -1 or +1). It never moves, so it stays easy to aim
// at while the doors are animating.
using FriendSloppy.Features.Interact;
using UnityEngine;

namespace FriendSloppy.Features.Wardrobe
{
    public class WardrobePageButton : WardrobeInteractable
    {
        [SerializeField] private Wardrobe wardrobe;
        [SerializeField] private int step = 1; // -1 = previous page, +1 = next page

        private void Awake()
        {
            InteractableName = step < 0 ? "Previous page" : "Next page";
            TooltipMessage = "Press [E] to flip";
            SetOutlineTarget(gameObject);
        }

        public override void OnInteract(PlayerInteract playerInteract) => wardrobe.Flip(step);
    }
}
