// The loading screen picture, built by code: dark background, map name, progress bar, "Loading...". Driven by
// NetworkLoadingBridge. Extend: more lines or art = more children in Create.
using FriendSloppy.UI.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FriendSloppy.Game
{
    public class LoadingOverlay : MonoBehaviour
    {
        private const int SortingOrder = 1000; // above HUD and menus
        private static readonly Color Background = new Color(0.05f, 0.06f, 0.09f, 1f);
        private static readonly Color BarBack = new Color(1f, 1f, 1f, 0.15f);
        private static readonly Color BarFill = new Color(1f, 0.75f, 0.2f, 1f);

        private CanvasGroup _group;
        private TMP_Text _title;
        private RectTransform _fill;

        public float Alpha
        {
            get => _group.alpha;
            set => _group.alpha = value;
        }

        public string Title { set => _title.text = value; }

        /// <summary>0..1.</summary>
        public float Progress
        {
            get => _fill.anchorMax.x;
            set => _fill.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
        }

        /// <summary>A hidden overlay under <paramref name="parent"/>: it lives as long as the parent does.</summary>
        public static LoadingOverlay Create(Transform parent)
        {
            var go = new GameObject("LoadingOverlay", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            UiKit.ScaleCanvas(go);

            var overlay = go.AddComponent<LoadingOverlay>();
            overlay._group = go.GetComponent<CanvasGroup>();

            RectTransform cover = Box(go.transform, "Background", Background);
            cover.anchorMin = Vector2.zero;
            cover.anchorMax = Vector2.one;
            cover.sizeDelta = Vector2.zero;

            overlay._title = Label(go.transform, "Map", 72f, 90f);
            RectTransform bar = Box(go.transform, "Bar", BarBack);
            bar.sizeDelta = new Vector2(600f, 24f);
            bar.anchoredPosition = new Vector2(0f, -30f);
            overlay._fill = Box(bar, "Fill", BarFill);
            overlay._fill.anchorMin = Vector2.zero;
            overlay._fill.sizeDelta = Vector2.zero;
            Label(go.transform, "Loading", 36f, -100f).text = "Loading...";

            go.SetActive(false);
            return overlay;
        }

        private static RectTransform Box(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return (RectTransform)go.transform;
        }

        private static TMP_Text Label(Transform parent, string name, float size, float y)
        {
            var go = new GameObject(name, typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<TMP_Text>();
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.rectTransform.sizeDelta = new Vector2(1200f, size * 1.5f);
            text.rectTransform.anchoredPosition = new Vector2(0f, y);
            return text;
        }
    }
}
