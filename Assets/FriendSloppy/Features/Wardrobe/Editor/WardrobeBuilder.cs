// Editor: builds the wardrobe from primitives (cabinet, title, category tab template, 3 x 3 item cells, two doors as page buttons). Call Build
// from a scene builder; the returned root faces local +Z (toward the player). Materials and font come from the caller.
using FriendSloppy.Features.Cosmetics;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace FriendSloppy.Features.Wardrobe.Editor
{
    public static class WardrobeBuilder
    {
        private const int Columns = 3;
        private const float CellWidth = 0.36f;
        private const float CellHeight = 0.32f;
        private static readonly float[] RowY = { 0.96f, 0.64f, 0.32f }; // cell centres; eye height is about 0.85
        private const float BottomY = 0.16f;  // top of the base
        private const float TabY = 1.22f;     // centre of the tab row
        private const float TabHeight = 0.16f;
        private const float TabsWidth = 0.98f; // narrower than the cells, so the doors do not steal the outer tabs' aim
        private const float TopY = 1.32f;     // underside of the title board
        private const float TopHeight = 0.24f;
        private const float FrontZ = 0.12f;   // front face of every cell and tab
        private const float Depth = 0.34f;
        private const float DoorWidth = 0.22f;
        private const float DoorOpen = 20f;   // degrees the doors stand forward

        public static GameObject Build(Vector3 position, Quaternion rotation, CosmeticCatalog catalog, Material woodMat,
            Material backMat, Material wornMat, Material handMat, Material selectedMat, TMP_FontAsset font)
        {
            var root = new GameObject("Wardrobe");
            root.transform.SetPositionAndRotation(position, rotation);
            var wardrobe = root.AddComponent<Wardrobe>();
            Transform t = root.transform;

            float inner = Columns * CellWidth;
            float side = inner * 0.5f + 0.02f;
            float midY = (BottomY + TopY) * 0.5f, height = TopY - BottomY;
            Box(t, "Base", new Vector3(0f, BottomY * 0.5f, 0f), new Vector3(inner + 0.08f, BottomY, Depth), woodMat);
            Box(t, "Back", new Vector3(0f, midY, -Depth * 0.5f + 0.02f), new Vector3(inner, height, 0.04f), backMat);
            Box(t, "Side L", new Vector3(side, midY, 0f), new Vector3(0.04f, height, Depth), woodMat);
            Box(t, "Side R", new Vector3(-side, midY, 0f), new Vector3(0.04f, height, Depth), woodMat);
            for (int row = 0; row < RowY.Length; row++) // a shelf above every row
                Box(t, "Shelf " + row, new Vector3(0f, RowY[row] + CellHeight * 0.5f, -0.02f), new Vector3(inner, 0.015f, Depth - 0.04f), woodMat);
            float titleY = TopY + TopHeight * 0.5f;
            Box(t, "Top", new Vector3(0f, titleY, 0f), new Vector3(inner + 0.08f, TopHeight, Depth), woodMat);
            TMP_Text title = Text(t, "Title", new Vector3(0f, titleY, Depth * 0.5f + 0.005f), new Vector2(inner, TopHeight), 1.25f, font);
            WardrobeTab tab = BuildTabTemplate(t, wardrobe, woodMat, selectedMat, font);

            var cellsRoot = new GameObject("Cells").transform;
            cellsRoot.SetParent(t, false);
            var cells = new WardrobeCell[Columns * RowY.Length];
            for (int i = 0; i < cells.Length; i++)
            {
                // The viewer looks against +Z, so their left is local +X.
                float x = ((Columns - 1) * 0.5f - i % Columns) * CellWidth;
                cells[i] = BuildCell(cellsRoot, "Cell " + i, new Vector3(x, RowY[i / Columns], 0f), wardrobe, wornMat, handMat, font);
            }

            BuildDoor(t, "Door previous", 1f, -1, wardrobe, woodMat, font);
            BuildDoor(t, "Door next", -1f, 1, wardrobe, woodMat, font);

            var so = new SerializedObject(wardrobe);
            so.FindProperty("catalog").objectReferenceValue = catalog;
            so.FindProperty("cellsRoot").objectReferenceValue = cellsRoot;
            so.FindProperty("title").objectReferenceValue = title;
            so.FindProperty("tabTemplate").objectReferenceValue = tab;
            so.FindProperty("tabsWidth").floatValue = TabsWidth;
            SerializedProperty list = so.FindProperty("cells");
            list.arraySize = cells.Length;
            for (int i = 0; i < cells.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = cells[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        private static WardrobeCell BuildCell(Transform parent, string name, Vector3 position, Wardrobe wardrobe,
            Material wornMat, Material handMat, TMP_FontAsset font)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.AddComponent<BoxCollider>().size = new Vector3(CellWidth - 0.03f, CellHeight - 0.03f, FrontZ * 2f);
            var cell = go.AddComponent<WardrobeCell>();

            var content = new GameObject("Content").transform;
            content.SetParent(go.transform, false);

            var mark = new GameObject("WornMark").transform;
            mark.SetParent(go.transform, false);
            mark.localPosition = new Vector3(0f, CellHeight * 0.5f - 0.035f, FrontZ + 0.03f);
            GameObject plate = Box(mark, "Plate", Vector3.zero, new Vector3(0.18f, 0.05f, 0.02f), wornMat);
            Object.DestroyImmediate(plate.GetComponent<Collider>());
            Text(mark, "Label", new Vector3(0f, 0f, 0.012f), new Vector2(0.18f, 0.05f), 0.36f, font).text = "WORN";
            mark.gameObject.SetActive(false);

            var so = new SerializedObject(cell);
            so.FindProperty("wardrobe").objectReferenceValue = wardrobe;
            so.FindProperty("content").objectReferenceValue = content;
            so.FindProperty("wornMark").objectReferenceValue = mark.gameObject;
            so.FindProperty("handMaterial").objectReferenceValue = handMat;
            so.ApplyModifiedPropertiesWithoutUndo();
            return cell;
        }

        // One inactive tab in the middle of the row; Wardrobe clones and sizes it per slot.
        private static WardrobeTab BuildTabTemplate(Transform parent, Wardrobe wardrobe, Material plateMat,
            Material selectedMat, TMP_FontAsset font)
        {
            var go = new GameObject("Tab template");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, TabY, FrontZ - 0.03f);
            go.AddComponent<BoxCollider>().size = new Vector3(0.1f, TabHeight, 0.06f);
            var tab = go.AddComponent<WardrobeTab>();

            GameObject plate = Box(go.transform, "Plate", new Vector3(0f, 0f, 0.015f), new Vector3(0.1f, TabHeight, 0.025f), plateMat);
            Object.DestroyImmediate(plate.GetComponent<Collider>());
            var icon = new GameObject("Icon").AddComponent<SpriteRenderer>();
            icon.transform.SetParent(go.transform, false);
            icon.transform.localPosition = new Vector3(0f, 0f, 0.032f);
            icon.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            TMP_Text letter = Text(go.transform, "Letter", new Vector3(0f, 0f, 0.032f), new Vector2(0.1f, TabHeight), 1f, font);

            var so = new SerializedObject(tab);
            so.FindProperty("wardrobe").objectReferenceValue = wardrobe;
            so.FindProperty("plate").objectReferenceValue = plate.GetComponent<Renderer>();
            so.FindProperty("icon").objectReferenceValue = icon;
            so.FindProperty("letter").objectReferenceValue = letter;
            so.FindProperty("selectedMaterial").objectReferenceValue = selectedMat;
            so.ApplyModifiedPropertiesWithoutUndo();
            go.SetActive(false);
            return tab;
        }

        // side: +1 = the viewer's left.
        private static void BuildDoor(Transform parent, string name, float side, int step, Wardrobe wardrobe,
            Material woodMat, TMP_FontAsset font)
        {
            var hinge = new GameObject(name).transform;
            hinge.SetParent(parent, false);
            hinge.localPosition = new Vector3(side * (Columns * CellWidth * 0.5f + 0.05f), (BottomY + TopY) * 0.5f, Depth * 0.5f);
            hinge.localRotation = Quaternion.Euler(0f, -side * DoorOpen, 0f);

            var centre = new Vector3(side * DoorWidth * 0.5f, 0f, 0f);
            GameObject panel = Box(hinge, "Panel", centre, new Vector3(DoorWidth, TopY - BottomY, 0.035f), woodMat);
            var door = panel.AddComponent<WardrobeDoor>();
            Text(hinge, "Arrow", centre + new Vector3(0f, 0f, 0.022f), new Vector2(DoorWidth, 0.4f), 2.2f, font).text =
                side > 0f ? "<" : ">";

            var so = new SerializedObject(door);
            so.FindProperty("wardrobe").objectReferenceValue = wardrobe;
            so.FindProperty("hinge").objectReferenceValue = hinge;
            so.FindProperty("step").intValue = step;
            so.FindProperty("swingAngle").floatValue = -side * 18f;
            so.ApplyModifiedPropertiesWithoutUndo();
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
            text.rectTransform.anchoredPosition3D = position; // the saved value; localPosition alone can be lost
            text.rectTransform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            return text;
        }

        private static GameObject Box(Transform parent, string name, Vector3 localPosition, Vector3 size, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }
    }
}
