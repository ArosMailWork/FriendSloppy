// FPSTest scene: builds the giant floor piano and the big harp from primitives (Features/Instruments). Position is the floor
// point under the middle of the instrument; its local +z is the piano's far (black key) end. Call BuildPiano / BuildHarp.
using FriendSloppy.Features.Instruments;
using Mirror;
using UnityEditor;
using UnityEngine;

namespace FriendSloppy.Samples.FPSTest.Editor
{
    public static class InstrumentsBuilder
    {
        private const string MaterialDir = "Assets/FriendSloppy/Samples/FPSTest/Generated/Materials";

        // Piano: footprint 7.5 x 2 m
        private const int PianoLowNote = 60;          // middle C
        private const int PianoWhiteKeys = 15;        // two octaves, C to C
        private const float WhiteWidth = 0.5f;
        private const float WhiteLength = 2f;
        private const float BlackWidth = 0.3f;
        private const float BlackLength = 1.2f;
        private const float KeyTop = 0.05f;           // white keys above the floor
        private const float BlackRaise = 0.04f;       // no collider: walked "through", never blocks
        private const float KeyDip = 0.025f;
        private const float KeyGap = 0.02f;

        // Harp: footprint 2.7 x 0.4 m, 2.6 m tall
        private const int HarpLowNote = 48;           // C below middle C
        private const int HarpStrings = 15;
        private const float StringSpacing = 0.14f;
        private const float StringBottom = 0.25f;
        private const float LowStringTop = 2.35f;
        private const float HighStringTop = 1.55f;
        private const float StringThickness = 0.025f;
        private const float StringSwing = 0.02f;

        public static GameObject BuildPiano(Vector3 position, Quaternion rotation)
        {
            GameObject root = Root("GiantPiano", position, rotation);
            float width = PianoWhiteKeys * WhiteWidth;

            var deck = root.AddComponent<BoxCollider>(); // what you walk on and aim at
            deck.center = new Vector3(0f, KeyTop * 0.5f, 0f);
            deck.size = new Vector3(width, KeyTop, WhiteLength);

            Material white = Toon("InstrumentWhiteKey", new Color(0.93f, 0.92f, 0.88f));
            Material black = Toon("InstrumentBlackKey", new Color(0.09f, 0.09f, 0.11f));
            Shape(root.transform, "Base", PrimitiveType.Cube, black, new Vector3(0f, 0.005f, 0f),
                new Vector3(width + 0.1f, 0.01f, WhiteLength + 0.1f));

            NoteArea[] notes = InstrumentMaths.PianoLayout(PianoLowNote, PianoWhiteKeys, WhiteWidth, WhiteLength, BlackWidth, BlackLength);
            var visuals = new Renderer[notes.Length];
            for (int i = 0; i < notes.Length; i++)
            {
                Rect area = notes[i].area;
                bool raised = notes[i].raised;
                float thickness = raised ? BlackRaise : 0.04f;
                float top = raised ? KeyTop + BlackRaise : KeyTop;
                visuals[i] = Shape(root.transform, "Key" + notes[i].midi, PrimitiveType.Cube, raised ? black : white,
                    new Vector3(area.center.x, top - thickness * 0.5f, area.center.y),
                    new Vector3(area.width - KeyGap, thickness, area.height - KeyGap));
            }

            root.AddComponent<Instrument>().Configure(InstrumentSound.Piano, notes, visuals, false, KeyTop, BlackRaise, true,
                KeyDip, 0f, "Piano");
            return root;
        }

        public static GameObject BuildHarp(Vector3 position, Quaternion rotation)
        {
            GameObject root = Root("BigHarp", position, rotation);
            float half = HarpStrings * StringSpacing * 0.5f;

            var surface = root.AddComponent<BoxCollider>(); // the plane of the strings
            surface.center = new Vector3(0f, (StringBottom + LowStringTop) * 0.5f, 0f);
            surface.size = new Vector3(half * 2f, LowStringTop - StringBottom, 0.06f);

            Material wood = Toon("InstrumentHarpWood", new Color(0.55f, 0.32f, 0.12f));
            Material gold = Toon("InstrumentHarpString", new Color(0.8f, 0.75f, 0.6f));
            Material red = Toon("InstrumentHarpRedString", new Color(0.75f, 0.15f, 0.12f)); // every C, as on real harps

            // Frame (colliders kept: it is solid)
            Shape(root.transform, "Base", PrimitiveType.Cube, wood, new Vector3(0f, 0.12f, 0f),
                new Vector3(half * 2f + 0.5f, 0.24f, 0.4f), true);
            Shape(root.transform, "Column", PrimitiveType.Cube, wood, new Vector3(-half - 0.15f, 1.3f, 0f),
                new Vector3(0.18f, 2.6f, 0.18f), true);
            Shape(root.transform, "Back", PrimitiveType.Cube, wood, new Vector3(half + 0.15f, 0.85f, 0f),
                new Vector3(0.18f, 1.5f, 0.3f), true);
            var from = new Vector3(-half - 0.15f, LowStringTop + 0.1f, 0f);
            var to = new Vector3(half + 0.15f, HighStringTop + 0.05f, 0f);
            Transform neck = Shape(root.transform, "Neck", PrimitiveType.Cube, wood, (from + to) * 0.5f,
                new Vector3((to - from).magnitude + 0.1f, 0.16f, 0.16f), true).transform;
            neck.localRotation = Quaternion.FromToRotation(Vector3.right, to - from);

            NoteArea[] notes = InstrumentMaths.HarpLayout(HarpLowNote, HarpStrings, StringSpacing, LowStringTop + 0.1f);
            var visuals = new Renderer[notes.Length];
            for (int i = 0; i < notes.Length; i++)
            {
                float top = Mathf.Lerp(LowStringTop, HighStringTop, i / (float)(HarpStrings - 1));
                visuals[i] = Shape(root.transform, "String" + notes[i].midi, PrimitiveType.Cube,
                    notes[i].midi % 12 == 0 ? red : gold,
                    new Vector3(notes[i].area.center.x, (StringBottom + top) * 0.5f, 0f),
                    new Vector3(StringThickness, top - StringBottom, StringThickness));
            }

            root.AddComponent<Instrument>().Configure(InstrumentSound.Harp, notes, visuals, true, 0f, 0f, false,
                0f, StringSwing, "Harp");
            return root;
        }

        private static GameObject Root(string name, Vector3 position, Quaternion rotation)
        {
            var root = new GameObject(name);
            root.transform.SetPositionAndRotation(position, rotation);
            root.AddComponent<NetworkIdentity>();
            return root;
        }

        private static Renderer Shape(Transform parent, string name, PrimitiveType type, Material material, Vector3 position,
            Vector3 scale, bool solid = false)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());

            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        // Same toon material setup as FPSTestSceneBuilder.
        private static Material Toon(string name, Color color)
        {
            Shader shader = Shader.Find("Roystan/ToonURP") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            string path = MaterialDir + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                System.IO.Directory.CreateDirectory(MaterialDir);
                AssetDatabase.Refresh();
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.color = color;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_AmbientColor")) material.SetColor("_AmbientColor", new Color(0.4f, 0.4f, 0.4f, 1f));
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
