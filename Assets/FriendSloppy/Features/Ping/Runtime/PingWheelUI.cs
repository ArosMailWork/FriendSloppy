// Radial ping wheel on the HUD canvas: one slot per PlayerPing.WheelTypes, highlights the selected one, names it in the centre.
// Put it on an always-active canvas object; `root` (a child) is toggled. Delete it to lose only the wheel visuals.
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FriendSloppy.Features.Ping
{
    public class PingWheelUI : MonoBehaviour
    {
        private const float Radius = 170f;        // distance of the slot centres from the wheel centre (canvas units)
        private const float SlotSize = 96f;       // slot diameter
        private const float SelectedScale = 1.25f; // size multiplier of the highlighted slot
        private const float IdleAlpha = 0.6f;     // opacity of the slots that are not selected
        private const string CancelText = "Cancel"; // centre text with nothing selected

        [Tooltip("Child object toggled with the wheel. Must NOT be the object holding this component.")]
        [SerializeField] private RectTransform root;
        [Tooltip("Text in the centre naming the selected type.")]
        [SerializeField] private TMP_Text centerText;
        [Tooltip("Font of the slot labels. Empty = TMP default.")]
        [SerializeField] private TMP_FontAsset font;

        private readonly List<Image> _slots = new List<Image>();
        private readonly Dictionary<PingShapes.Shape, Sprite> _sprites = new Dictionary<PingShapes.Shape, Sprite>();
        private PlayerPing _ping;

        private void Awake() => SetVisible(false);

        private void OnEnable()
        {
            PlayerPing.LocalWheelOpened += OnOpened;
            PlayerPing.LocalWheelClosed += OnClosed;
        }

        private void OnDisable()
        {
            PlayerPing.LocalWheelOpened -= OnOpened;
            PlayerPing.LocalWheelClosed -= OnClosed;
            Unbind();
        }

        private void OnOpened(PlayerPing ping)
        {
            Unbind();
            _ping = ping;
            _ping.SelectionChanged += Refresh;
            if (_slots.Count == 0) Build();
            Refresh(-1);
            SetVisible(true);
        }

        private void OnClosed(PlayerPing ping)
        {
            if (ping == _ping) Unbind();
        }

        private void Unbind()
        {
            if (_ping != null) _ping.SelectionChanged -= Refresh;
            _ping = null;
            SetVisible(false);
        }

        private void SetVisible(bool visible)
        {
            if (root != null) root.gameObject.SetActive(visible);
        }

        private void Build()
        {
            if (root == null) return;

            int count = _ping.WheelTypes.Count;
            for (int i = 0; i < count; i++)
            {
                PingType type = _ping.WheelTypes[i];
                float angle = 2f * Mathf.PI * i / count; // slot 0 on top, clockwise (matches PlayerPing.OnAim)

                Image back = NewImage("Slot " + type.Label, root, SlotSize, PingShapes.Disc);
                back.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * Radius;
                back.color = type.Color;
                NewImage("Icon", back.transform, SlotSize * 0.65f, type.Icon);
                _slots.Add(back);

                var label = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                label.transform.SetParent(back.transform, false);
                label.rectTransform.sizeDelta = new Vector2(220f, 30f);
                label.rectTransform.anchoredPosition = new Vector2(0f, -SlotSize * 0.5f - 18f);
                if (font != null) label.font = font;
                label.fontSize = 22f;
                label.alignment = TextAlignmentOptions.Center;
                label.raycastTarget = false;
                label.text = type.Label;
            }
        }

        private Image NewImage(string name, Transform parent, float size, PingShapes.Shape shape)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.rectTransform.sizeDelta = new Vector2(size, size);
            image.sprite = PingShapes.GetSprite(_sprites, shape);
            image.raycastTarget = false;
            return image;
        }

        private void Refresh(int selected)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                bool on = i == selected;
                Color color = _ping.WheelTypes[i].Color;
                color.a = on ? 1f : IdleAlpha;
                _slots[i].color = color;
                _slots[i].rectTransform.localScale = Vector3.one * (on ? SelectedScale : 1f);
            }

            if (centerText != null) centerText.text = selected >= 0 ? _ping.WheelTypes[selected].Label : CancelText;
        }
    }
}
