// A wardrobe door used as a page button: E flips one page (step -1 or +1) and the door swings once.
using FriendSloppy.Features.Interact;
using UnityEngine;

namespace FriendSloppy.Features.Wardrobe
{
    public class WardrobeDoor : WardrobeInteractable
    {
        [SerializeField] private Wardrobe wardrobe;
        [SerializeField] private Transform hinge;
        [SerializeField] private int step = 1;            // -1 = previous page, +1 = next page
        [SerializeField] private float swingAngle = 18f;  // degrees, sign = direction

        private const float SwingTime = 0.25f;

        private Quaternion _rest;
        private float _swung = SwingTime;

        private void Awake()
        {
            _rest = hinge.localRotation;
            InteractableName = step < 0 ? "Previous page" : "Next page";
            TooltipMessage = "Press [E] to flip";
            SetOutlineTarget(gameObject);
        }

        public override void OnInteract(PlayerInteract playerInteract)
        {
            _swung = 0f;
            wardrobe.Flip(step);
        }

        private void Update()
        {
            if (_swung >= SwingTime) return;

            _swung += Time.deltaTime;
            float angle = swingAngle * Mathf.Sin(Mathf.Clamp01(_swung / SwingTime) * Mathf.PI);
            hinge.localRotation = _rest * Quaternion.Euler(0f, angle, 0f);
        }
    }
}
