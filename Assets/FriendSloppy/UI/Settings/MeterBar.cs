// Live level bar of a SettingType.Meter row: reads SettingDef.Level every frame. With a Marker (threshold >= 0) it draws a thin line
// there and the part of the level above it in green.
using FriendSloppy.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace FriendSloppy.UI.Settings
{
    internal class MeterBar : MonoBehaviour
    {
        private static readonly Color Over = new Color(0.35f, 1f, 0.45f, 1f);    // above the threshold
        private static readonly Color Under = new Color(0.55f, 0.6f, 0.68f, 1f); // below the threshold

        private SettingDef _def;
        private Image _fill, _over, _marker;

        public static MeterBar Create(Transform parent, SettingDef def)
        {
            Image back = UiKit.Box(parent, "Meter", new Color(1f, 1f, 1f, 0.12f));
            var bar = back.gameObject.AddComponent<MeterBar>();
            bar._def = def;
            bar._fill = UiKit.Box(back.transform, "Fill", UiKit.Accent);
            bar._over = UiKit.Box(back.transform, "Over", Over);
            bar._marker = UiKit.Box(back.transform, "Marker", Color.white);
            // Anchors alone move them; the marker keeps a fixed width and sticks out above and below the bar.
            bar._fill.rectTransform.sizeDelta = bar._over.rectTransform.sizeDelta = Vector2.zero;
            bar._marker.rectTransform.sizeDelta = new Vector2(3f, 12f);
            bar.Update();
            return bar;
        }

        private void Update()
        {
            float level = Mathf.Clamp01(_def.Level?.Invoke() ?? 0f);
            float threshold = _def.Marker?.Invoke() ?? -1f;
            bool marked = threshold >= 0f;

            _fill.color = marked ? Under : UiKit.Accent;
            Span(_fill, 0f, marked ? Mathf.Min(level, threshold) : level);
            Span(_over, threshold, marked ? Mathf.Max(level, threshold) : threshold);
            _over.enabled = marked && level >= threshold;

            _marker.enabled = marked;
            Span(_marker, threshold, threshold);
        }

        // Horizontal slice of the bar, as fractions of its width. Unity skips unchanged values, so an idle bar costs nothing.
        private static void Span(Image image, float from, float to)
        {
            RectTransform r = image.rectTransform;
            r.anchorMin = new Vector2(from, 0f);
            r.anchorMax = new Vector2(to, 1f);
        }
    }
}
