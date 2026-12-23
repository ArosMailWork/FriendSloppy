// Editor: builds a framed wall mirror from primitives. glassMat must be an unlit material with _BaseMap (the reflection).
using UnityEditor;
using UnityEngine;

namespace FriendSloppy.Features.PlanarMirror.Editor
{
    public static class PlanarMirrorBuilder
    {
        private const float FrameWidth = 0.12f;
        private const float FrameDepth = 0.08f;

        /// <summary>Mirror root at the centre of the glass, facing `forward`. Keep the glass a few cm off the wall.</summary>
        public static GameObject Build(Vector3 position, Vector3 forward, Vector2 size, Material frameMat, Material glassMat)
        {
            var root = new GameObject("Mirror");
            root.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward));

            GameObject glass = GameObject.CreatePrimitive(PrimitiveType.Quad);
            glass.name = "Glass";
            Object.DestroyImmediate(glass.GetComponent<Collider>());
            glass.transform.SetParent(root.transform, false);
            glass.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // a quad is visible from its -z side
            glass.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = glass.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = glassMat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            float x = (size.x + FrameWidth) * 0.5f, y = (size.y + FrameWidth) * 0.5f;
            Bar(root.transform, "Frame Top", new Vector3(0f, y, 0f), new Vector3(size.x + 2f * FrameWidth, FrameWidth, FrameDepth), frameMat);
            Bar(root.transform, "Frame Bottom", new Vector3(0f, -y, 0f), new Vector3(size.x + 2f * FrameWidth, FrameWidth, FrameDepth), frameMat);
            Bar(root.transform, "Frame Left", new Vector3(-x, 0f, 0f), new Vector3(FrameWidth, size.y, FrameDepth), frameMat);
            Bar(root.transform, "Frame Right", new Vector3(x, 0f, 0f), new Vector3(FrameWidth, size.y, FrameDepth), frameMat);

            var mirror = new SerializedObject(root.AddComponent<PlanarMirror>());
            mirror.FindProperty("surface").objectReferenceValue = renderer;
            mirror.FindProperty("size").vector2Value = size;
            mirror.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        private static void Bar(Transform parent, string name, Vector3 localPosition, Vector3 size, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }
    }
}
