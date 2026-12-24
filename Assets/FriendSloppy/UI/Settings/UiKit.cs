// Tiny UGUI builders shared by the menu files (panel, label, button, slider, toggle) + the look (colors, FadePanel).
// To restyle the menus change the colors below or the two fonts on MenuStyle; no sprites needed (UGUI default sprite + tint).
using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace FriendSloppy.UI.Settings
{
    /// <summary>Fades a panel (CanvasGroup) in/out with unscaled time and deactivates it at the end.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class FadePanel : MonoBehaviour
    {
        private const float Speed = 8f; // alpha per second
        private CanvasGroup _group;
        private bool _show;

        public bool Shown => _show;
        private CanvasGroup Group => _group != null ? _group : _group = GetComponent<CanvasGroup>();

        public void Show(bool show, bool instant = false)
        {
            _show = show;
            Group.blocksRaycasts = show;
            Group.interactable = show;
            if (show) gameObject.SetActive(true);
            if (instant)
            {
                Group.alpha = show ? 1f : 0f;
                if (!show) gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            float target = _show ? 1f : 0f;
            Group.alpha = Mathf.MoveTowards(Group.alpha, target, Speed * Time.unscaledDeltaTime);
            if (!_show && Group.alpha <= 0f) gameObject.SetActive(false);
        }
    }

    public static class UiKit
    {
        public static readonly Color Dim = new Color(0f, 0f, 0f, 0.6f);
        public static readonly Color Panel = new Color(0.07f, 0.08f, 0.11f, 0.94f);
        public static readonly Color DialogPanel = new Color(0.14f, 0.16f, 0.22f, 0.98f);
        public static readonly Color Row = new Color(1f, 1f, 1f, 0.05f);
        public static readonly Color ButtonColor = new Color(0.2f, 0.23f, 0.3f, 1f);
        public static readonly Color Accent = new Color(0.3f, 0.6f, 0.95f, 1f);
        public static readonly Color Danger = new Color(0.75f, 0.28f, 0.28f, 1f);
        public static readonly Color TextColor = new Color(0.93f, 0.95f, 0.98f, 1f);
        public static readonly Color Muted = new Color(0.65f, 0.7f, 0.78f, 1f);
        public static readonly Color Warning = new Color(1f, 0.7f, 0.3f, 1f);

        /// <summary>Size every canvas is designed for.</summary>
        public static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

        /// <summary>The one scaling rule for game canvases: the whole reference area always fits, wider or taller screens get extra room.</summary>
        public static void ScaleCanvas(GameObject canvas)
        {
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = canvas.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        public static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Place(RectTransform r, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            r.anchorMin = anchorMin; r.anchorMax = anchorMax; r.offsetMin = offsetMin; r.offsetMax = offsetMax;
        }

        public static void Stretch(RectTransform r) => Place(r, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        public static void Center(RectTransform r, Vector2 size)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = size;
            r.anchoredPosition = Vector2.zero;
        }

        public static Image Box(Transform parent, string name, Color color)
        {
            RectTransform r = NewRect(name, parent);
            var img = r.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        /// <summary>Full-screen dimmed overlay with a CanvasGroup + FadePanel (starts hidden).</summary>
        public static FadePanel Overlay(Transform parent, string name)
        {
            Image img = Box(parent, name, Dim);
            Stretch(img.rectTransform);
            img.gameObject.AddComponent<CanvasGroup>().alpha = 0f;
            var fade = img.gameObject.AddComponent<FadePanel>();
            img.gameObject.SetActive(false);
            return fade;
        }

        public static void Size(Component c, float width, float height, float flexWidth = 0f)
        {
            var le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            if (width >= 0f) le.preferredWidth = width;
            if (height >= 0f) le.preferredHeight = height;
            le.flexibleWidth = flexWidth;
        }

        public static T Layout<T>(GameObject go, float spacing, int padding = 0) where T : HorizontalOrVerticalLayoutGroup
        {
            var g = go.AddComponent<T>();
            g.spacing = spacing;
            g.padding = new RectOffset(padding, padding, padding, padding);
            g.childControlWidth = g.childControlHeight = true;
            g.childForceExpandWidth = g.childForceExpandHeight = false;
            return g;
        }

        public static TMP_Text Label(Transform parent, string text, TMP_FontAsset font, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            RectTransform r = NewRect("Text", parent);
            var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Ellipsis;
            return t;
        }

        /// <summary>Button with tinted hover/pressed colors and a centred label (the label is returned through <paramref name="label"/>).</summary>
        public static Button MakeButton(Transform parent, string text, TMP_FontAsset font, float fontSize, Color color,
            UnityAction onClick, out TMP_Text label)
        {
            Image img = Box(parent, text, color);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            Tint(b, color);
            img.gameObject.AddComponent<UiSound>();
            if (onClick != null) b.onClick.AddListener(onClick);
            label = Label(img.transform, text, font, fontSize, TextColor, TextAlignmentOptions.Center);
            Stretch(label.rectTransform);
            return b;
        }

        /// <summary>Sets hover/pressed colors as multipliers of a base color (also used to re-colour a selected tab).</summary>
        public static void Tint(Button b, Color baseColor)
        {
            b.targetGraphic.color = Color.white;
            ColorBlock c = b.colors;
            c.normalColor = baseColor;
            c.highlightedColor = Color.Lerp(baseColor, Color.white, 0.18f);
            c.selectedColor = baseColor;
            c.pressedColor = Color.Lerp(baseColor, Color.black, 0.25f);
            c.disabledColor = new Color(baseColor.r, baseColor.g, baseColor.b, 0.4f);
            c.colorMultiplier = 1f;
            // Apply once with no fade so the button never cross-fades from white (new) or from its old tint.
            c.fadeDuration = 0f;
            b.colors = c;
            c.fadeDuration = 0.08f; // soft hover / pressed transitions from here on
            b.colors = c;
        }

        /// <summary>One-line text field with a dimmed placeholder.</summary>
        public static TMP_InputField MakeInput(Transform parent, string placeholder, TMP_FontAsset font, float fontSize)
        {
            Image bg = Box(parent, "Input", new Color(1f, 1f, 1f, 0.1f));
            bg.gameObject.SetActive(false); // TMP_InputField must find its texts when it is first enabled
            var input = bg.gameObject.AddComponent<TMP_InputField>();
            input.targetGraphic = bg;
            bg.gameObject.AddComponent<UiSound>();

            RectTransform area = NewRect("Text Area", bg.transform);
            Place(area, Vector2.zero, Vector2.one, new Vector2(18f, 4f), new Vector2(-18f, -4f));
            area.gameObject.AddComponent<RectMask2D>();
            var hint = (TextMeshProUGUI)Label(area, placeholder, font, fontSize, Muted);
            var text = (TextMeshProUGUI)Label(area, "", font, fontSize, TextColor);
            foreach (TextMeshProUGUI t in new[] { hint, text })
            {
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.overflowMode = TextOverflowModes.Overflow;
                Stretch(t.rectTransform);
            }

            input.textViewport = area;
            input.textComponent = text;
            input.placeholder = hint;
            input.fontAsset = font != null ? font : text.font;
            input.pointSize = fontSize;
            bg.gameObject.SetActive(true);
            return input;
        }

        public static Slider MakeSlider(Transform parent, float min, float max)
        {
            RectTransform root = NewRect("Slider", parent);
            var slider = root.gameObject.AddComponent<Slider>();
            root.gameObject.AddComponent<UiSound>();

            Image bg = Box(root, "Background", new Color(1f, 1f, 1f, 0.12f));
            Place(bg.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -4f), new Vector2(0f, 4f));

            RectTransform fillArea = NewRect("Fill Area", root);
            Place(fillArea, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -4f), new Vector2(0f, 4f));
            Image fill = Box(fillArea, "Fill", Accent);
            fill.rectTransform.sizeDelta = new Vector2(10f, 0f);

            RectTransform handleArea = NewRect("Handle Slide Area", root);
            Place(handleArea, Vector2.zero, Vector2.one, new Vector2(10f, 0f), new Vector2(-10f, 0f));
            Image handle = Box(handleArea, "Handle", Color.white);
            handle.rectTransform.sizeDelta = new Vector2(20f, 0f);
            handle.rectTransform.anchorMin = new Vector2(0f, 0f);
            handle.rectTransform.anchorMax = new Vector2(0f, 1f);

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = min; slider.maxValue = max;
            return slider;
        }

        public static Toggle MakeToggle(Transform parent)
        {
            Image bg = Box(parent, "Toggle", new Color(1f, 1f, 1f, 0.15f));
            var toggle = bg.gameObject.AddComponent<Toggle>();
            bg.gameObject.AddComponent<UiSound>();
            Image check = Box(bg.transform, "Check", Accent);
            Place(check.rectTransform, Vector2.zero, Vector2.one, new Vector2(6f, 6f), new Vector2(-6f, -6f));
            toggle.targetGraphic = bg;
            toggle.graphic = check;
            return toggle;
        }
    }
}
