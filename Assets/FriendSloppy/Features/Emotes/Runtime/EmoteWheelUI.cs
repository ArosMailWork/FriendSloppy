// Radial emote wheel (screen-space canvas). Builds one slot per emote of the local player's library when the wheel opens, highlights
// the selected one and shows its name in the centre. Plug-in: put it on an always-active canvas object and assign `root` (a child that
// is toggled; it must not be this object). Delete the component to lose only the wheel (the emotes still work with no UI).
// Extend: change the colours/sizes below, or replace this component with another UI that listens to PlayerEmotes events.
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FriendSloppy.Features.Emotes
{
    public class EmoteWheelUI : MonoBehaviour
    {
        [Tooltip("Child object toggled on/off with the wheel. Slots are created under it. Must NOT be the object holding this component.")]
        [SerializeField] private RectTransform root;
        [Tooltip("Text in the centre showing the selected emote name.")]
        [SerializeField] private TMP_Text centerText;
        [Tooltip("Font for the slot name labels created in code. Empty = TMP default.")]
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private float radius = 200f;      // distance of the slot centres from the wheel centre (canvas units)
        [SerializeField] private float slotSize = 110f;    // slot width/height
        [SerializeField] private float selectedScale = 1.2f; // size multiplier of the highlighted slot
        [SerializeField] private Color normalColor = new Color(0f, 0f, 0f, 0.55f);
        [SerializeField] private Color selectedColor = new Color(1f, 0.8f, 0.2f, 0.9f);

        private readonly List<RectTransform> _slots = new List<RectTransform>();
        private readonly List<Image> _backs = new List<Image>();
        private PlayerEmotes _emotes;

        private void Awake() => SetVisible(false);

        private void OnEnable()
        {
            PlayerEmotes.LocalWheelOpened += OnOpened;
            PlayerEmotes.LocalWheelClosed += OnClosed;
        }

        private void OnDisable()
        {
            PlayerEmotes.LocalWheelOpened -= OnOpened;
            PlayerEmotes.LocalWheelClosed -= OnClosed;
            Unbind();
        }

        private void OnOpened(PlayerEmotes emotes)
        {
            Unbind();
            _emotes = emotes;
            _emotes.SelectionChanged += Refresh;
            Build(emotes.Library);
            Refresh(-1);
            SetVisible(true);
        }

        private void OnClosed(PlayerEmotes emotes)
        {
            if (emotes == _emotes) Unbind();
        }

        private void Unbind()
        {
            if (_emotes != null) _emotes.SelectionChanged -= Refresh;
            _emotes = null;
            SetVisible(false);
        }

        private void SetVisible(bool visible)
        {
            if (root != null) root.gameObject.SetActive(visible);
        }

        private void Build(EmoteLibrarySO library)
        {
            foreach (RectTransform old in _slots) if (old != null) Destroy(old.gameObject);
            _slots.Clear();
            _backs.Clear();
            if (root == null || library == null) return;

            for (int i = 0; i < library.Count; i++)
            {
                float angle = 2f * Mathf.PI * i / library.Count; // slot 0 on top, clockwise (matches PlayerEmotes.PickSlot)
                var slot = new GameObject("Slot" + i, typeof(RectTransform), typeof(Image));
                slot.transform.SetParent(root, false);
                var rect = (RectTransform)slot.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(slotSize, slotSize);
                rect.anchoredPosition = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radius;
                var back = slot.GetComponent<Image>();
                back.raycastTarget = false;
                _slots.Add(rect);
                _backs.Add(back);

                EmoteSO emote = library.Get(i);
                if (emote != null && emote.icon != null) AddIcon(rect, emote.icon);
                else AddLabel(rect, emote != null ? emote.displayName : "?");
            }
        }

        private void AddIcon(RectTransform parent, Sprite sprite)
        {
            var go = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            Stretch((RectTransform)go.transform, 10f);
        }

        private void AddLabel(RectTransform parent, string text)
        {
            var go = new GameObject("Name", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var label = go.GetComponent<TextMeshProUGUI>();
            label.text = text;
            if (font != null) label.font = font;
            label.fontSize = 24f;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            Stretch((RectTransform)go.transform, 4f);
        }

        private static void Stretch(RectTransform rect, float margin)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(margin, margin);
            rect.offsetMax = new Vector2(-margin, -margin);
        }

        private void Refresh(int selected)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                bool on = i == selected;
                _backs[i].color = on ? selectedColor : normalColor;
                _slots[i].localScale = Vector3.one * (on ? selectedScale : 1f);
            }

            if (centerText == null) return;

            EmoteSO emote = _emotes != null && _emotes.Library != null ? _emotes.Library.Get(selected) : null;
            centerText.text = emote != null ? emote.displayName : "";
        }
    }
}
