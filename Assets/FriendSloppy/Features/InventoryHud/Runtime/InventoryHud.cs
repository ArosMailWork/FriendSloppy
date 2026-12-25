// Inventory bar of the local player: one box per pocket slot (keys 1-3) and a name tag for the item in the hand. Read-only.
// Put on the HUD canvas and assign the parts (see InventoryHudBuilder); delete the folder + the builder to drop it.
using FriendSloppy.Features.HandItems;
using FriendSloppy.PlayerFeatures;
using UnityEngine;

namespace FriendSloppy.Features.InventoryHud
{
    public class InventoryHud : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private InventoryHudSlot[] slots; // one per pocket, in key order
        [SerializeField] private InventoryHudSlot handTag;

        private readonly ItemPictures _pictures = new ItemPictures();
        private PlayerInventory _inventory;
        private InventorySlots<Item> _items; // index 0..n-1 = pockets, n = hand
        private string[] _names;
        private InventoryHudExtra[] _extras; // same index; created when an item first needs one
        private float _tagHeight;            // authored position of the hand tag

        private void OnEnable()
        {
            PlayerFeatureHost.LocalPlayerReady += OnLocalPlayer;
            _items ??= new InventorySlots<Item>(slots.Length + 1);
            _names ??= new string[slots.Length + 1];
            _items.Reset();
            if (_extras != null) return;
            _extras = new InventoryHudExtra[slots.Length + 1];
            if (handTag) _tagHeight = ((RectTransform)handTag.transform).anchoredPosition.y;
        }

        private void OnDisable()
        {
            PlayerFeatureHost.LocalPlayerReady -= OnLocalPlayer;
            foreach (InventoryHudSlot slot in slots)
                if (slot) slot.StopPop();
            if (root) root.SetActive(false);
        }

        private void OnDestroy() => _pictures.Clear();

        private void OnLocalPlayer(PlayerFeatureHost host)
        {
            _inventory = host.GetComponentInChildren<PlayerInventory>(true);
            _items.Reset();
        }

        // Compared every frame (no allocations): also catches destroyed items and references that resolve late on clients.
        private void LateUpdate()
        {
            bool visible = _inventory;
            bool opened = visible && !root.activeSelf;
            if (root.activeSelf != visible) root.SetActive(visible);
            if (!visible) return;

            for (int i = 0; i <= slots.Length; i++)
            {
                bool isHand = i == slots.Length;
                Item item = isHand ? _inventory.holdingItem : InventorySlots<Item>.Read(_inventory.Pockets, i);
                if (!item) item = null; // destroyed counts as empty

                string itemName = item ? item.InteractableName : null;
                bool changed = _items.Set(i, item);
                if (!changed && !opened && ReferenceEquals(itemName, _names[i])) continue;
                _names[i] = itemName;

                InventoryHudSlot view = isHand ? handTag : slots[i];
                if (isHand) view.gameObject.SetActive(item);
                view.Show(itemName, item ? _pictures.Get(item) : null);
                if (changed && !isHand) view.Pop();
            }

            _items.Commit();
            ShowExtras();
        }

        // Pocket photos sit directly above their box (the hand tag moves up to make room), the hand photo left of the tag.
        private void ShowExtras()
        {
            bool pocketPhoto = false;
            for (int i = 0; i <= slots.Length; i++)
            {
                bool isHand = i == slots.Length;
                Item item = isHand ? _inventory.holdingItem : InventorySlots<Item>.Read(_inventory.Pockets, i);
                var extra = item ? item as IItemHudExtra : null;
                Texture picture = extra?.HudPicture;
                string text = extra?.HudText;
                if (!isHand && picture) pocketPhoto = true;

                if (_extras[i] == null)
                {
                    if (!picture && text == null) continue;
                    InventoryHudSlot view = isHand ? handTag : slots[i];
                    Vector2 anchor = isHand ? new Vector2(0f, 0f) : new Vector2(0.5f, 1f);
                    Vector2 pivot = isHand ? new Vector2(1f, 0f) : new Vector2(0.5f, 0f);
                    Vector2 offset = isHand ? new Vector2(-InventoryHudExtra.Gap, 0f) : new Vector2(0f, InventoryHudExtra.Gap);
                    _extras[i] = new InventoryHudExtra((RectTransform)view.transform, view.Font, anchor, pivot, offset);
                }

                _extras[i].Show(picture, text);
            }

            var tag = (RectTransform)handTag.transform;
            float height = _tagHeight + (pocketPhoto ? InventoryHudExtra.PhotoSize + InventoryHudExtra.Gap : 0f);
            if (!Mathf.Approximately(tag.anchoredPosition.y, height)) tag.anchoredPosition = new Vector2(tag.anchoredPosition.x, height);
        }
    }
}
