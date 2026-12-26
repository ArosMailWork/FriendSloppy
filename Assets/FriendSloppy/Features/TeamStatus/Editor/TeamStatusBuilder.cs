// TeamStatus feature: builds the scene object with its HUD canvas: money box + money icon (top left), the reserved upgrade
// row below it, DAY (top right). One builder line adds it to a scene; delete the line and the folder to remove it.
using FriendSloppy.UI.Settings;
using Mirror;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace FriendSloppy.Features.TeamStatus.Editor
{
    public static class TeamStatusBuilder
    {
        private const string FontPath = "Assets/FriendSloppy/Art/Fonts/Rolade-Bold SDF.asset";
        private const float Margin = 32f;
        private static readonly Vector2 MoneySize = new Vector2(110f, 54f);
        private static readonly Color Outline = new Color(1f, 0.85f, 0.2f, 1f);   // money box border
        private static readonly Color Back = new Color(0.07f, 0.08f, 0.11f, 0.65f);
        private static readonly Color Note = new Color(0.45f, 0.9f, 0.5f, 1f);    // banknote icon

        public static void Build()
        {
            var root = new GameObject("TeamStatus", typeof(NetworkIdentity));
            var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvas.transform.SetParent(root.transform, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            UiKit.ScaleCanvas(canvas);

            var topLeft = new Vector2(0f, 1f);
            RectTransform money = Corner("Money", canvas.transform, topLeft, MoneySize, new Vector2(Margin, -Margin));
            money.gameObject.AddComponent<RoundedBox>().Set(Outline, Back, 14f, 2f);

            TMP_Text amount = Text(money, "Amount", 30f);
            UiKit.Place(amount.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 0f), new Vector2(-44f, 0f));
            amount.enableAutoSizing = true; // big wallets shrink instead of spilling out
            amount.fontSizeMin = 16f;
            amount.fontSizeMax = 30f;
            amount.textWrappingMode = TextWrappingModes.NoWrap;
            Banknote(money);

            // Upgrade icons go here (the game has no upgrades yet): an empty, hidden row under the money box.
            RectTransform upgrades = Corner("Upgrades", canvas.transform, topLeft, new Vector2(320f, 40f),
                new Vector2(Margin, -Margin - MoneySize.y - 8f));
            var layout = upgrades.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            upgrades.gameObject.SetActive(false);

            TMP_Text day = Text(canvas.transform, "Day", 28f);
            var topRight = Vector2.one;
            day.rectTransform.anchorMin = day.rectTransform.anchorMax = day.rectTransform.pivot = topRight;
            day.rectTransform.sizeDelta = new Vector2(300f, 34f);
            day.rectTransform.anchoredPosition = new Vector2(-Margin, -Margin);
            day.alignment = TextAlignmentOptions.Right;
            HudText.AddShadow(day);

            var status = root.AddComponent<TeamStatus>();
            var serialized = new SerializedObject(status);
            serialized.FindProperty("moneyText").objectReferenceValue = amount;
            serialized.FindProperty("dayText").objectReferenceValue = day;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // A note (outlined card) with a coin circle in the middle, on the right of the box.
        private static void Banknote(RectTransform box)
        {
            var right = new Vector2(1f, 0.5f);
            RectTransform note = Corner("Icon", box, right, new Vector2(30f, 20f), new Vector2(-10f, 0f));
            note.gameObject.AddComponent<RoundedBox>().Set(Note, Color.clear, 4f, 2f);
            RectTransform coin = UiKit.NewRect("Coin", note);
            UiKit.Center(coin, new Vector2(10f, 10f));
            coin.gameObject.AddComponent<RoundedBox>().Set(Note, Note, 5f, 0f);
        }

        private static RectTransform Corner(string name, Transform parent, Vector2 corner, Vector2 size, Vector2 offset)
        {
            RectTransform rect = UiKit.NewRect(name, parent);
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.sizeDelta = size;
            rect.anchoredPosition = offset;
            return rect;
        }

        private static TMP_Text Text(Transform parent, string name, float size)
        {
            var text = UiKit.NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font) text.font = font;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }
    }
}
