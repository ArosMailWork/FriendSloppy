// Inventory bar of the local player: one box per slot (keys 1/2), the selected one framed. Read-only.
// Put on the HUD canvas and assign the parts (see InventoryHudBuilder); delete the folder + the builder to drop it.
using FriendSloppy.Features.HandItems;
using FriendSloppy.PlayerFeatures;
using UnityEngine;

namespace FriendSloppy.Features.InventoryHud
{
    public class InventoryHud : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private InventoryHudSlot[] slots; // one per inventory slot, in key order

        private readonly ItemPictures _pictures = new ItemPictures();
        private PlayerInventory _inventory;
        private InventorySlots<Item> _items;
        private string[] _names;
        private InventoryHudExtra[] _extras; // same index; created when an item first needs one

        private void OnEnable()
        {
            PlayerFeatureHost.LocalPlayerReady += OnLocalPlayer;
            _items ??= new InventorySlots<Item>(slots.Length);
            _names ??= new string[slots.Length];
            _extras ??= new InventoryHudExtra[slots.Length];
            _items.Reset();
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

            for (int i = 0; i < slots.Length && i < SlotRules.Count; i++)
            {
                Item item = _inventory.ItemIn(i);
                if (!item) item = null; // destroyed counts as empty

                slots[i].SetSelected(i == _inventory.SelectedSlot);
                string itemName = item ? item.InteractableName : null;
                bool changed = _items.Set(i, item);
                if (!changed && !opened && ReferenceEquals(itemName, _names[i])) continue;
                _names[i] = itemName;

                slots[i].Show(itemName, item ? _pictures.Get(item) : null);
                if (changed) slots[i].Pop();
            }

            _items.Commit();
            ShowExtras();
        }

        // The photo of a box sits directly above it, so it never covers the other box.
        private void ShowExtras()
        {
            for (int i = 0; i < slots.Length && i < SlotRules.Count; i++)
            {
                Item item = _inventory.ItemIn(i);
                var extra = item ? item as IItemHudExtra : null;
                Texture picture = extra?.HudPicture;
                string text = extra?.HudText;

                if (_extras[i] == null)
                {
                    if (!picture && text == null) continue;
                    _extras[i] = new InventoryHudExtra((RectTransform)slots[i].transform, slots[i].Font,
                        new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, InventoryHudExtra.Gap));
                }

                _extras[i].Show(picture, text);
            }
        }
    }
}
