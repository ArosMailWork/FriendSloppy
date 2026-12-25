// The extra picture (white-framed photo) and corner text of one inventory box, created from code the first time it is needed.
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FriendSloppy.Features.InventoryHud
{
    public sealed class InventoryHudExtra
    {
        public const float PhotoSize = 84f;  // photo with its frame
        private const float Frame = 3f;      // white border
        public const float Gap = 6f;         // between the box and the photo

        private readonly GameObject _frame;
        private readonly RawImage _photo;
        private readonly TMP_Text _text;

        /// <summary>anchor/pivot/offset place the photo relative to the box.</summary>
        public InventoryHudExtra(RectTransform box, TMP_FontAsset font, Vector2 anchor, Vector2 pivot, Vector2 offset)
        {
            var frame = new GameObject("Photo", typeof(RectTransform), typeof(Image));
            _frame = frame;
            var rect = (RectTransform)frame.transform;
            rect.SetParent(box, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.sizeDelta = Vector2.one * PhotoSize;
            rect.anchoredPosition = offset;
            frame.GetComponent<Image>().raycastTarget = false;

            _photo = new GameObject("Face", typeof(RectTransform)).AddComponent<RawImage>();
            _photo.raycastTarget = false;
            _photo.rectTransform.SetParent(rect, false);
            _photo.rectTransform.anchorMin = Vector2.zero;
            _photo.rectTransform.anchorMax = Vector2.one;
            _photo.rectTransform.offsetMin = Vector2.one * Frame;
            _photo.rectTransform.offsetMax = Vector2.one * -Frame;

            _text = new GameObject("Extra", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            if (font) _text.font = font;
            _text.fontSize = 18f;
            _text.alignment = TextAlignmentOptions.TopRight;
            _text.raycastTarget = false;
            RectTransform label = _text.rectTransform;
            label.SetParent(box, false);
            label.anchorMin = label.anchorMax = label.pivot = Vector2.one;
            label.sizeDelta = new Vector2(70f, 24f);
            label.anchoredPosition = new Vector2(-6f, -4f);
        }

        public void Show(Texture picture, string text)
        {
            if (_frame.activeSelf != (bool)picture) _frame.SetActive(picture);
            _photo.texture = picture;
            _text.text = text ?? string.Empty;
        }
    }
}
