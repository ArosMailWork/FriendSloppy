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

        private void OnEnable()
        {
            PlayerFeatureHost.LocalPlayerReady += OnLocalPlayer;
            _items ??= new InventorySlots<Item>(slots.Length + 1);
            _names ??= new string[slots.Length + 1];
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
        }
    }
}
