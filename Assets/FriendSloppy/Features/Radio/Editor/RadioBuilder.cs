// Builds the radio object from primitives into the open scene (no prefab, a scene object like HandBall and Bat).
using FriendSloppy.Features.ItemPush;
using FriendSloppy.Features.ItemSounds;
using Mirror;
using UnityEditor;
using UnityEngine;

namespace FriendSloppy.Features.Radio.Editor
{
    public static class RadioBuilder
    {
        private static readonly Vector3 Size = new Vector3(0.45f, 0.28f, 0.16f); // the box before Scale, metres
        private const float Scale = 0.6f; // whole radio; keeps it unobtrusive in the hand

        /// <summary>Creates a radio standing at <paramref name="position"/> (its centre is half a box higher).
        /// The front faces -z. Null materials keep the primitive's default.</summary>
        public static Radio Create(Vector3 position, Material body = null, Material trim = null)
        {
            var go = new GameObject("Radio");
            go.transform.position = position + Vector3.up * (Size.y * Scale * 0.5f + 0.01f);
            go.AddComponent<NetworkIdentity>();
            go.AddComponent<Rigidbody>().mass = 1.5f;
            go.AddComponent<BoxCollider>().size = Size * Scale;

            var model = new GameObject("Model").transform; // Item needs a child with this name
            model.SetParent(go.transform, false);
            model.localScale = Vector3.one * Scale;
            Part(model, "Box", PrimitiveType.Cube, Vector3.zero, Vector3.zero, Size, body);
            for (int side = -1; side <= 1; side += 2)
            {
                Part(model, "Speaker", PrimitiveType.Cylinder, new Vector3(side * 0.12f, -0.02f, -0.085f),
                    new Vector3(90f, 0f, 0f), new Vector3(0.15f, 0.008f, 0.15f), trim);
            }

            Part(model, "Handle", PrimitiveType.Cube, new Vector3(0f, 0.165f, 0f), Vector3.zero, new Vector3(0.3f, 0.03f, 0.04f), trim);
            Part(model, "Antenna", PrimitiveType.Cylinder, new Vector3(0.2f, 0.27f, 0.04f), new Vector3(0f, 0f, -20f),
                new Vector3(0.015f, 0.15f, 0.015f), trim);

            var nrb = go.AddComponent<NetworkRigidbodyUnreliable>();
            nrb.target = go.transform;
            nrb.syncDirection = SyncDirection.ServerToClient; // the server simulates items

            var radio = go.AddComponent<Radio>();
            radio.gripPoint = new Vector3(0f, -0.144f, 0f); // it sits on top of the hand, speakers above it
            SetString(radio, "interactableName", "Radio");
            SetString(radio, "tooltipMessage", "[E] Pick Up");
            go.AddComponent<FriendSloppy.Features.ItemSounds.ItemSounds>(); // silent until a SoundLibrary exists
            go.AddComponent<PropImpactSound>();
            go.AddComponent<HeldItemPush>();
            return radio;
        }

        private static void Part(Transform model, string name, PrimitiveType type, Vector3 position, Vector3 euler,
            Vector3 scale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(model, false);
            part.transform.localPosition = position;
            part.transform.localEulerAngles = euler;
            part.transform.localScale = scale;
            if (material != null) part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void SetString(Object target, string field, string value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
