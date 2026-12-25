// Builds the inventory bar (bottom right) and the in-hand name tag on the HUD canvas (InventoryHud module).
using FriendSloppy.Features.InventoryHud;
using FriendSloppy.UI.Settings;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace FriendSloppy.Samples.FPSTest.Editor
{
    public static class InventoryHudBuilder
    {
        private const int SlotCount = 3;         // PlayerInventory.inventorySlotCount of the test player
        private const string FontDir = "Assets/FriendSloppy/Art/Fonts/";
        private const float Box = 120f, Gap = 10f, Margin = 32f, TagHeight = 56f;
        private static readonly Color Back = new Color(0.07f, 0.08f, 0.11f, 0.65f);

        public static void Build(GameObject canvas)
        {
            float width = SlotCount * Box + (SlotCount - 1) * Gap;
            var root = UiKit.NewRect("InventoryBar", canvas.transform);
            Corner(root, new Vector2(1f, 0f), new Vector2(width, Box + Gap + TagHeight), new Vector2(-Margin, Margin));

            var hud = canvas.AddComponent<InventoryHud>(); // on the canvas: the bar is toggled, the listener stays active
            var serialized = new SerializedObject(hud);
            serialized.FindProperty("root").objectReferenceValue = root.gameObject;
            SerializedProperty slots = serialized.FindProperty("slots");
            slots.arraySize = SlotCount;
            for (int i = 0; i < SlotCount; i++)
                slots.GetArrayElementAtIndex(i).objectReferenceValue = BuildBox(root, i);
            serialized.FindProperty("handTag").objectReferenceValue = BuildTag(root, width);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
        }

        private static InventoryHudSlot BuildBox(RectTransform root, int index)
        {
            var box = Rounded(root, "Slot" + (index + 1), Back);
            var rect = box.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f); // pop scales around the middle
            rect.sizeDelta = new Vector2(Box, Box);
            rect.anchoredPosition = new Vector2(index * (Box + Gap) + Box / 2f, Box / 2f);

            var highlight = Rounded(rect, "Highlight", new Color(UiKit.Accent.r, UiKit.Accent.g, UiKit.Accent.b, 0.55f));
            UiKit.Stretch(highlight.rectTransform);

            var picture = Picture(rect, new Vector2(0f, 10f), 80f);
            var initials = Text(picture.transform, "Initials", 34f, "Rolade-Bold");
            UiKit.Stretch(initials.rectTransform);

            var key = Text(rect, "Key", 22f, "Rolade-Bold");
            key.text = (index + 1).ToString();
            Corner(key.rectTransform, new Vector2(0f, 1f), new Vector2(28f, 28f), new Vector2(6f, -4f));

            var name = Text(rect, "Name", 20f, "Rolade-Medium");
            Corner(name.rectTransform, new Vector2(0.5f, 0f), new Vector2(Box - 12f, 26f), new Vector2(0f, 4f));

            return Wire(box.gameObject, picture, initials, name, highlight);
        }

        private static InventoryHudSlot BuildTag(RectTransform root, float width)
        {
            var tag = Rounded(root, "HandTag", Back);
            var rect = tag.rectTransform;
            Corner(rect, new Vector2(1f, 1f), new Vector2(width, TagHeight), Vector2.zero);

            var picture = Picture(rect, Vector2.zero, 48f);
            Corner(picture.rectTransform, new Vector2(0f, 0.5f), new Vector2(48f, 48f), new Vector2(8f, 0f));
            var initials = Text(picture.transform, "Initials", 22f, "Rolade-Bold");
            UiKit.Stretch(initials.rectTransform);

            var name = Text(rect, "Name", 28f, "Rolade-Bold");
            UiKit.Place(name.rectTransform, Vector2.zero, Vector2.one, new Vector2(64f, 6f), new Vector2(-12f, -6f));

            return Wire(tag.gameObject, picture, initials, name, null);
        }

        private static InventoryHudSlot Wire(GameObject go, RawImage picture, TMP_Text initials, TMP_Text name, Graphic highlight)
        {
            var slot = go.AddComponent<InventoryHudSlot>();
            var serialized = new SerializedObject(slot);
            serialized.FindProperty("group").objectReferenceValue = go.AddComponent<CanvasGroup>();
            serialized.FindProperty("picture").objectReferenceValue = picture;
            serialized.FindProperty("initials").objectReferenceValue = initials;
            serialized.FindProperty("nameText").objectReferenceValue = name;
            serialized.FindProperty("highlight").objectReferenceValue = highlight;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return slot;
        }

        private static void Corner(RectTransform rect, Vector2 corner, Vector2 size, Vector2 offset)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.sizeDelta = size;
            rect.anchoredPosition = offset;
        }

        private static Image Rounded(Transform parent, string name, Color color)
        {
            var image = UiKit.Box(parent, name, color);
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 0.5f; // bigger corners
            image.raycastTarget = false;
            return image;
        }

        private static RawImage Picture(Transform parent, Vector2 position, float size)
        {
            var rect = UiKit.NewRect("Picture", parent);
            UiKit.Center(rect, new Vector2(size, size));
            rect.anchoredPosition = position;
            var image = rect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            return image;
        }

        // Single line that shrinks to fit, then ends in "...".
        private static TextMeshProUGUI Text(Transform parent, string name, float size, string fontName)
        {
            var text = UiKit.NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontDir + fontName + " SDF.asset");
            if (font != null) text.font = font;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.enableAutoSizing = true;
            text.fontSizeMin = size * 0.6f;
            text.fontSizeMax = size;
            text.raycastTarget = false;
            return text;
        }
    }
}
