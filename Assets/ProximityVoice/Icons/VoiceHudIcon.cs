// VoiceIcons: your own microphone in the bottom-left corner: red slash + faded = closed, solid = open, green rising from the bottom = how loud
// you are, plus a key cap with the voice key. Hidden until the voice system is ready. Builds its own overlay canvas; add the component to any object.
// The key cap shows what KeyLabel returns: set it from your input code, e.g. VoiceHudIcon.KeyLabel = () => "V";
using System;
using ProximityVoice;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProximityVoice.Icons
{
    public class VoiceHudIcon : MonoBehaviour
    {
        private const float FadeSeconds = 0.1f;          // open <-> closed
        private const float CapHeight = 24f, CapMinWidth = 24f, CapPadding = 12f;

        // Long key names -> what fits on the cap.
        private static readonly string[,] ShortNames =
        {
            { "Left Button", "LMB" }, { "Right Button", "RMB" }, { "Middle Button", "MMB" },
            { "Left ", "L " }, { "Right ", "R " }, { "Control", "Ctrl" }, { "Numpad ", "Num " },
        };

        [SerializeField] private Vector2 margin = new Vector2(24f, 24f);   // distance from the bottom-left corner (reference pixels)
        [SerializeField] private float size = 56f;                         // icon edge (reference pixels)
        [SerializeField] private Color speakingColor = new Color(0.35f, 1f, 0.45f, 1f); // loudness fill
        [SerializeField] private Color idleColor = new Color(1f, 1f, 1f, 0.45f);        // mic while closed
        [SerializeField] private Color mutedColor = new Color(1f, 0.3f, 0.3f, 1f);      // slash
        [SerializeField] private Color openColor = Color.white;                         // mic while open
        [Tooltip("Own art. Empty = the built-in microphone / slash.")]
        [SerializeField] private Sprite micSprite;
        [SerializeField] private Sprite slashSprite;
        [Tooltip("Key label font. Empty = TMP default.")]
        [SerializeField] private TMP_FontAsset font;

        private GameObject _canvas;
        private Image _mic, _fill, _slash;
        private RectTransform _cap;
        private TMP_Text _key;
        private string _label;
        private float _open; // 0 closed .. 1 open

        /// <summary>Name of the voice key for the key cap, read every frame so a rebind shows up (return a cached string).
        /// Null or empty = no key cap.</summary>
        public static Func<string> KeyLabel;

        private void Awake()
        {
            _canvas = new GameObject("VoiceHudCanvas");
            _canvas.transform.SetParent(transform, false);
            var canvas = _canvas.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = _canvas.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            RectTransform root = NewRect("Mic", _canvas.transform, margin, new Vector2(size, size));
            Sprite mic = micSprite != null ? micSprite : VoiceIconSprites.Mic;
            _mic = NewImage("Body", root, mic);
            _fill = NewImage("Level", root, mic);
            _fill.color = speakingColor;
            _fill.type = Image.Type.Filled;
            _fill.fillMethod = Image.FillMethod.Vertical;
            _fill.fillOrigin = (int)Image.OriginVertical.Bottom;
            _fill.fillAmount = 0f;
            _slash = NewImage("Slash", root, slashSprite != null ? slashSprite : VoiceIconSprites.Slash);

            // Key cap on the bottom-right corner; grows to the right for long names.
            _cap = NewRect("Key", root, new Vector2(size - 10f, -6f), new Vector2(CapMinWidth, CapHeight));
            var back = _cap.gameObject.AddComponent<Image>();
            back.sprite = VoiceIconSprites.KeyCap;
            back.type = Image.Type.Sliced;
            back.color = new Color(0.08f, 0.08f, 0.1f, 0.85f);
            back.raycastTarget = false;
            RectTransform text = NewRect("Text", _cap, Vector2.zero, Vector2.zero);
            text.anchorMax = Vector2.one;
            var label = text.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.fontSize = 16f;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            _key = label;

            _canvas.SetActive(false);
        }

        private void Update()
        {
            VoiceChatManager m = VoiceChatManager.Current;
            bool visible = m != null && m.IsReady;
            if (_canvas.activeSelf != visible) _canvas.SetActive(visible);
            if (!visible) return;

            bool open = m.IsMicOpen;
            _open = Mathf.MoveTowards(_open, open ? 1f : 0f, Time.unscaledDeltaTime / FadeSeconds);
            _mic.color = Color.Lerp(idleColor, openColor, _open);
            Color slash = mutedColor;
            slash.a *= 1f - _open;
            _slash.color = slash;

            _fill.fillAmount = VoiceIconSprites.FillAmount(open ? m.MicLevel : 0f, micSprite == null);

            UpdateKey();
        }

        private void UpdateKey()
        {
            string name = KeyLabel?.Invoke() ?? string.Empty;
            if (name == _label) return; // rebuild the text only after a rebind

            _label = name;
            _cap.gameObject.SetActive(name.Length > 0);
            if (name.Length == 0) return;

            for (int i = 0; i < ShortNames.GetLength(0); i++) name = name.Replace(ShortNames[i, 0], ShortNames[i, 1]);
            _key.text = name;
            _cap.sizeDelta = new Vector2(Mathf.Max(CapMinWidth, _key.GetPreferredValues(name).x + CapPadding), CapHeight);
        }

        // Bottom-left anchored rect.
        private static RectTransform NewRect(string name, Transform parent, Vector2 position, Vector2 sizeDelta)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = position;
            rt.sizeDelta = sizeDelta;
            return rt;
        }

        // Image stretched over its parent.
        private static Image NewImage(string name, RectTransform parent, Sprite sprite)
        {
            RectTransform rt = NewRect(name, parent, Vector2.zero, Vector2.zero);
            rt.anchorMax = Vector2.one;
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }
    }
}
