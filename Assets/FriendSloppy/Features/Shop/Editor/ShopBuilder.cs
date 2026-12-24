// Editor: builds the shop counter from primitives (shelf of goods, basket, sign, buy and refresh buttons). Call Build from a
// scene builder; the root faces local +Z (toward the player). Scene ids are assigned by the caller.
using FriendSloppy.Features.Cosmetics;
using FriendSloppy.Features.Grab;
using Mirror;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace FriendSloppy.Features.Shop.Editor
{
    public static class ShopBuilder
    {
        private const int Goods = 6;            // goods on the shelf
        private const float Spacing = 0.55f;
        private const float ButtonX = 1.35f;    // far enough out that the button posts hide no good
        private const float DiscSize = 0.36f;   // diameter of a good's round pedestal
        private const float DiscHeight = 0.05f;
        private const float ItemHeight = 0.25f; // room for the item on top (ShopGood.displaySize)
        private const float ShelfTop = 0.5f;

        public static GameObject Build(Vector3 position, Quaternion rotation, CosmeticCatalog catalog, Material woodMat,
            Material boxMat, Material buyMat, Material refreshMat, TMP_FontAsset font)
        {
            var root = new GameObject("Shop");
            root.transform.SetPositionAndRotation(position, rotation);
            root.AddComponent<NetworkIdentity>();
            var shop = root.AddComponent<TeamShop>();
            Transform t = root.transform;

            float width = Goods * Spacing;
            Cube(t, "Shelf", new Vector3(0f, ShelfTop * 0.5f, -0.8f), new Vector3(width, ShelfTop, 0.45f), woodMat);

            // Basket: a floor tray with a low rim.
            var basket = new GameObject("Basket").transform;
            basket.SetParent(t, false);
            basket.localPosition = new Vector3(0f, 0.5f, 0.6f);
            Cube(t, "Tray", new Vector3(0f, 0.02f, 0.6f), new Vector3(1.2f, 0.04f, 1f), woodMat);
            foreach (float x in new[] { -0.62f, 0.62f }) Cube(t, "Rim side", new Vector3(x, 0.1f, 0.6f), new Vector3(0.04f, 0.2f, 1f), woodMat);
            foreach (float z in new[] { 0.08f, 1.12f }) Cube(t, "Rim end", new Vector3(0f, 0.1f, z), new Vector3(1.28f, 0.2f, 0.04f), woodMat);

            TMP_Text sign = Text(t, "Sign", new Vector3(0f, 1.45f, -0.8f), new Vector2(2f, 0.6f), 1.6f, font);
            Button(t, shop, "Buy", new Vector3(ButtonX, 0f, 0.6f), false, buyMat, woodMat, font);
            TMP_Text refreshLabel = Button(t, shop, "Refresh", new Vector3(-ButtonX, 0f, 0.6f), true, refreshMat, woodMat, font);

            var goods = new ShopGood[Goods];
            for (int i = 0; i < Goods; i++)
                goods[i] = Good(shop, root.transform, i, new Vector3((i - (Goods - 1) * 0.5f) * Spacing,
                    ShelfTop + DiscHeight * 0.5f + 0.005f, -0.8f), boxMat, font);

            var so = new SerializedObject(shop);
            so.FindProperty("catalog").objectReferenceValue = catalog;
            so.FindProperty("basket").objectReferenceValue = basket;
            so.FindProperty("sign").objectReferenceValue = sign;
            so.FindProperty("refreshLabel").objectReferenceValue = refreshLabel;
            SerializedProperty list = so.FindProperty("goods");
            list.arraySize = Goods;
            for (int i = 0; i < Goods; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = goods[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        // Goods are separate scene objects: a NetworkIdentity must not sit inside another one.
        private static ShopGood Good(TeamShop shop, Transform frame, int index, Vector3 local, Material mat, TMP_FontAsset font)
        {
            var go = new GameObject("Shop good " + index);
            go.transform.SetPositionAndRotation(frame.TransformPoint(local), frame.rotation);
            go.AddComponent<NetworkIdentity>();
            var body = go.AddComponent<Rigidbody>();
            body.mass = 2f;
            body.constraints = RigidbodyConstraints.FreezeRotation; // never rolls or tips, the label keeps facing the front
            go.AddComponent<BoxCollider>();
            var sync = go.AddComponent<NetworkTransformUnreliable>();
            sync.target = go.transform;
            sync.syncDirection = SyncDirection.ServerToClient;
            go.AddComponent<Grabbable>();
            var good = go.AddComponent<ShopGood>();

            var so = new SerializedObject(good);
            so.FindProperty("shop").objectReferenceValue = shop;
            so.ApplyModifiedPropertiesWithoutUndo();
            Pedestal(good, mat, font);
            return good;
        }

        /// <summary>The look and hit box of a good (its origin is the centre of the disc): disc, place for the item, label.</summary>
        public static void Pedestal(ShopGood good, Material mat, TMP_FontAsset font)
        {
            Transform t = good.transform;
            var box = good.GetComponent<BoxCollider>(); // disc and item together, so the item can be aimed at
            box.center = new Vector3(0f, ItemHeight * 0.5f, 0f);
            box.size = new Vector3(DiscSize, ItemHeight + DiscHeight, DiscSize);

            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            disc.name = "Pedestal";
            disc.transform.SetParent(t, false);
            disc.transform.localScale = new Vector3(DiscSize, DiscHeight * 0.5f, DiscSize); // a cylinder is 2 units high
            disc.GetComponent<MeshRenderer>().sharedMaterial = mat;

            var display = new GameObject("Display").transform;
            display.SetParent(t, false);
            display.localPosition = new Vector3(0f, DiscHeight * 0.5f, 0f);
            TMP_Text label = Text(t, "Label", new Vector3(0f, ItemHeight + 0.13f, 0f), new Vector2(0.52f, 0.22f), 0.75f, font);

            var so = new SerializedObject(good);
            so.FindProperty("display").objectReferenceValue = display;
            so.FindProperty("label").objectReferenceValue = label;
            so.FindProperty("pedestal").objectReferenceValue = disc;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TMP_Text Button(Transform parent, TeamShop shop, string name, Vector3 local, bool refresh, Material mat,
            Material postMat, TMP_FontAsset font)
        {
            Cube(parent, name + " post", local + new Vector3(0f, 0.35f, 0f), new Vector3(0.12f, 0.7f, 0.12f), postMat);
            GameObject top = Cube(parent, name + " button", local + new Vector3(0f, 0.76f, 0f), new Vector3(0.22f, 0.12f, 0.22f), mat);
            TMP_Text label = Text(parent, name + " text", local + new Vector3(0f, 0.95f, 0f), new Vector2(0.8f, 0.2f), 1f, font);
            label.text = name.ToUpperInvariant(); // TeamShop adds the price to the refresh one

            // The button has its own identity, outside the shop's hierarchy.
            top.transform.SetParent(null, true);
            top.AddComponent<NetworkIdentity>();
            var so = new SerializedObject(top.AddComponent<ShopButton>());
            so.FindProperty("shop").objectReferenceValue = shop;
            so.FindProperty("refresh").boolValue = refresh;
            so.FindProperty("interactableName").stringValue = name;
            so.FindProperty("tooltipMessage").stringValue = refresh ? "Press [E] to refresh the goods" : "Press [E] to buy the basket";
            so.ApplyModifiedPropertiesWithoutUndo();
            return label;
        }

        // 3D text readable from local +Z.
        private static TMP_Text Text(Transform parent, string name, Vector3 position, Vector2 size, float fontSize, TMP_FontAsset font)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshPro>();
            if (font != null) text.font = font;
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.rectTransform.sizeDelta = size;
            text.rectTransform.anchoredPosition3D = position;
            text.rectTransform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            return text;
        }

        private static GameObject Cube(Transform parent, string name, Vector3 position, Vector3 size, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }
    }
}
