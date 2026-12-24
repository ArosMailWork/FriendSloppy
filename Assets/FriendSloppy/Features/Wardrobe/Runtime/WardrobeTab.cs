// A category tab: E opens that slot's first page. Wardrobe clones one template tab per CosmeticSlot, so a new slot gets
// a tab without a rebuild; a slot without an icon shows its first letter.
using FriendSloppy.Features.Cosmetics;
using FriendSloppy.Features.Interact;
using TMPro;
using UnityEngine;

namespace FriendSloppy.Features.Wardrobe
{
    [RequireComponent(typeof(BoxCollider))]
    public class WardrobeTab : WardrobeInteractable
    {
        [SerializeField] private Wardrobe wardrobe;
        [SerializeField] private Renderer plate;
        [SerializeField] private SpriteRenderer icon;
        [SerializeField] private TMP_Text letter;          // used when there is no icon
        [SerializeField] private Material selectedMaterial; // plate of the open tab

        private const float Gap = 0.012f;     // free space between two tabs
        private const float IconShare = 0.8f; // icon size relative to the smaller side of the plate

        private static readonly Color SelectedInk = new Color(0.12f, 0.08f, 0.05f); // icon / letter on the bright plate

        private Material _normalMaterial;

        public CosmeticSlot Slot { get; private set; }

        public void Setup(CosmeticSlot slot, float width, Sprite sprite)
        {
            Slot = slot;
            _normalMaterial = plate.sharedMaterial;

            Vector3 size = plate.transform.localScale;
            size.x = width - Gap;
            plate.transform.localScale = size;
            var box = GetComponent<BoxCollider>();
            box.size = new Vector3(size.x, box.size.y, box.size.z);

            float iconSize = Mathf.Min(size.x, size.y) * IconShare;
            icon.sprite = sprite;
            if (sprite != null)
                icon.transform.localScale = Vector3.one * (iconSize / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
            letter.text = sprite == null ? slot.ToString().Substring(0, 1) : "";

            name = "Tab " + slot;
            InteractableName = slot.ToString();
            TooltipMessage = "Press [E] to open";
            SetOutlineTarget(plate.gameObject);
        }

        public void SetSelected(bool selected)
        {
            plate.sharedMaterial = selected ? selectedMaterial : _normalMaterial;
            icon.color = letter.color = selected ? SelectedInk : Color.white;
        }

        public override void OnInteract(PlayerInteract playerInteract) => wardrobe.Select(Slot);
    }
}
