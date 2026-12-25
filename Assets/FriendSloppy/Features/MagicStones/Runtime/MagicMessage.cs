// MagicStones feature: the short line only the user of a stone sees. Builds its own canvas on first use.
using TMPro;
using UnityEngine;

namespace FriendSloppy.Features.MagicStones
{
    public class MagicMessage : MonoBehaviour
    {
        private const float Seconds = 2f;     // how long a message stays
        private const float FontSize = 34f;
        private const float Height = -140f;   // below the screen centre (reference pixels)

        private static MagicMessage _instance;
        private TMP_Text _text;
        private float _until;

        public static void Show(string message)
        {
            if (!_instance) _instance = Create();
            _instance._text.text = message;
            _instance._text.enabled = true;
            _instance._until = Time.unscaledTime + Seconds;
        }

        private static MagicMessage Create()
        {
            var root = new GameObject("MagicMessage", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = root.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var label = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            label.transform.SetParent(root.transform, false);
            label.fontSize = FontSize;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            label.rectTransform.sizeDelta = new Vector2(900f, 60f);
            label.rectTransform.anchoredPosition = new Vector2(0f, Height);

            var message = root.AddComponent<MagicMessage>();
            message._text = label;
            return message;
        }

        private void Update()
        {
            if (_text.enabled && Time.unscaledTime >= _until) _text.enabled = false;
        }
    }
}
