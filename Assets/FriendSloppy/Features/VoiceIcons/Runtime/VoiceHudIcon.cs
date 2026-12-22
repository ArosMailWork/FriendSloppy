// VoiceIcons: your own microphone state in the screen corner: green = you are transmitting, grey = open mic idle / push-to-talk not held,
// red + slash = you muted yourself. Hidden until the voice system is ready. Builds its own overlay canvas; add the component to any object.
using FriendSloppy.Voice;
using UnityEngine;
using UnityEngine.UI;

namespace FriendSloppy.Features.VoiceIcons
{
    public class VoiceHudIcon : MonoBehaviour
    {
        [SerializeField] private Vector2 margin = new Vector2(24f, 24f);   // distance from the bottom-left corner (reference pixels)
        [SerializeField] private float size = 56f;                         // icon edge (reference pixels)
        [SerializeField] private Color speakingColor = new Color(0.35f, 1f, 0.45f, 1f);
        [SerializeField] private Color idleColor = new Color(1f, 1f, 1f, 0.45f);
        [SerializeField] private Color mutedColor = new Color(1f, 0.3f, 0.3f, 1f);

        private Image _image;

        private void Awake()
        {
            var canvasGo = new GameObject("VoiceHudCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var iconGo = new GameObject("Mic", typeof(RectTransform));
            iconGo.transform.SetParent(canvasGo.transform, false);
            var rt = (RectTransform)iconGo.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = margin;
            rt.sizeDelta = new Vector2(size, size);
            _image = iconGo.AddComponent<Image>();
            _image.raycastTarget = false;
            _image.enabled = false;
        }

        private void Update()
        {
            VoiceChatManager m = VoiceChatManager.Current;
            bool visible = m != null && m.IsReady;
            if (_image.enabled != visible) _image.enabled = visible;
            if (!visible) return;

            if (m.Settings.muteSelf)
            {
                _image.sprite = VoiceIconSprites.MicOff;
                _image.color = mutedColor;
                return;
            }

            _image.sprite = VoiceIconSprites.Mic;
            _image.color = m.IsLocalSpeaking ? speakingColor : idleColor;
        }
    }
}
