// Clothes wardrobe: one icon tab per cosmetic slot, pages of items inside it, look at an item to try it on (only you), E to wear / take off.
// Everything is local to this player (page, marks, preview); wearing syncs through PlayerCosmetics. Content comes from
// the catalogue and slot list at runtime, so a new entry or slot appears without a scene rebuild. More cells = more
// cell objects in the list. Remove: delete Features/Wardrobe and the builder lines. Docs: .claude/features/wardrobe.md
using System.Collections.Generic;
using FriendSloppy.Features.Cosmetics;
using FriendSloppy.PlayerFeatures;
using TMPro;
using UnityEngine;

namespace FriendSloppy.Features.Wardrobe
{
    public class Wardrobe : MonoBehaviour
    {
        [SerializeField] private CosmeticCatalog catalog;
        [SerializeField] private WardrobeCell[] cells;
        [SerializeField] private Transform cellsRoot; // squeezed sideways while a page turns
        [SerializeField] private TMP_Text title;
        [SerializeField] private WardrobeTab tabTemplate; // inactive, cloned once per slot
        [SerializeField] private float tabsWidth = 0.98f; // meters shared by all tabs
        [SerializeField] private Sprite[] icons;          // real art by slot index; empty = drawn icon

        private const float FlipTime = 0.2f;

        private readonly List<List<CosmeticItem>> _items = new List<List<CosmeticItem>>(); // per slot
        private readonly List<WardrobeTab> _tabs = new List<WardrobeTab>();
        private WardrobePages _pages;
        private PlayerCosmetics _player; // the local player, null until spawned
        private WardrobeCell _hovered;
        private float _flipped = FlipTime;

        public CosmeticSlot Category => (CosmeticSlot)(_pages?.Category ?? 0);
        public int Page => _pages?.Page ?? 0; // within the category
        public int PageCount => _pages?.PageCount ?? 0;

        private void Start()
        {
            var counts = new int[CosmeticLook.SlotCount];
            for (int slot = 0; slot < counts.Length; slot++)
            {
                _items.Add(catalog.items.FindAll(i => i != null && i.slot == (CosmeticSlot)slot));
                counts[slot] = _items[slot].Count;
            }

            _pages = new WardrobePages(counts, cells.Length);
            BuildTabs();
            ShowPage();
        }

        private void OnEnable() => PlayerFeatureHost.LocalPlayerReady += OnLocalPlayerReady;

        private void OnDisable()
        {
            PlayerFeatureHost.LocalPlayerReady -= OnLocalPlayerReady;
            if (_player != null)
            {
                _player.CancelPreview();
                _player.LookChanged -= RefreshWorn;
            }

            _player = null;
            _hovered = null;
        }

        private void OnLocalPlayerReady(PlayerFeatureHost host)
        {
            if (_player != null) _player.LookChanged -= RefreshWorn;
            _player = host.Context.Get<PlayerCosmetics>();
            if (_player == null) return;

            _player.LookChanged += RefreshWorn;
            RefreshWorn();
        }

        public void Flip(int step)
        {
            if (_pages == null) return;

            _pages.Flip(step);
            _flipped = 0f;
            ShowPage();
        }

        public void Select(CosmeticSlot slot)
        {
            if (_pages == null) return;

            _pages.Select((int)slot);
            _flipped = 0f;
            ShowPage();
        }

        /// <summary>Wear the item, or take it off when it is the one already worn.</summary>
        public void Toggle(CosmeticItem item)
        {
            if (_player == null || item == null) return;

            if (_player.Look.Get(item.slot) == item.id) _player.Unequip(item.slot);
            else _player.Equip(item.slot, item.id);
        }

        private void Update()
        {
            UpdatePreview();
            if (_flipped >= FlipTime || cellsRoot == null) return;

            _flipped += Time.deltaTime;
            cellsRoot.localScale = new Vector3(Mathf.Lerp(0.05f, 1f, _flipped / FlipTime), 1f, 1f);
        }

        // The preview follows CHANGES of the aimed cell, so taking an item off does not put its preview straight back.
        private void UpdatePreview()
        {
            WardrobeCell hovered = null;
            foreach (WardrobeCell cell in cells)
                if (cell.IsBeingHovered && cell.Item != null) hovered = cell;

            if (hovered == _hovered) return;

            _hovered = hovered;
            if (_player == null) return;

            _player.CancelPreview();
            if (hovered != null) _player.Preview(hovered.Item.slot, hovered.Item.id);
        }

        private void BuildTabs()
        {
            float width = tabsWidth / CosmeticLook.SlotCount;
            for (int slot = 0; slot < CosmeticLook.SlotCount; slot++)
            {
                WardrobeTab tab = Instantiate(tabTemplate, tabTemplate.transform.parent);
                // The viewer looks against +Z, so their left is local +X.
                tab.transform.localPosition += Vector3.right * (((CosmeticLook.SlotCount - 1) * 0.5f - slot) * width);
                tab.gameObject.SetActive(true);

                Sprite icon = icons != null && slot < icons.Length ? icons[slot] : null;
                tab.Setup((CosmeticSlot)slot, width, icon != null ? icon : WardrobeIcons.Get((CosmeticSlot)slot));
                _tabs.Add(tab);
            }
        }

        private void ShowPage()
        {
            List<CosmeticItem> items = _items[_pages.Category];
            for (int i = 0; i < cells.Length; i++)
                cells[i].Show(_pages.First + i < items.Count ? items[_pages.First + i] : null);

            foreach (WardrobeTab tab in _tabs) tab.SetSelected(tab.Slot == Category);
            if (title != null) title.text = $"{Category}\n<size=55%>page {Page + 1} / {PageCount}</size>";

            RefreshWorn();
        }

        private void RefreshWorn()
        {
            foreach (WardrobeCell cell in cells)
                if (cell.Item != null)
                    cell.SetWorn(_player != null && _player.Look.Get(cell.Item.slot) == cell.Item.id);
        }
    }
}
