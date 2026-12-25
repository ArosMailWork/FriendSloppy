// One small picture per item kind, rendered once from a copy of the item's Model far below the level (URP render request, no
// permanent camera). Get returns null when nothing could be rendered; the HUD then shows initials instead.
using System.Collections.Generic;
using FriendSloppy.Features.HandItems;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FriendSloppy.Features.InventoryHud
{
    public sealed class ItemPictures
    {
        private const int Size = 128; // picture resolution in pixels
        private static readonly Vector3 StagePosition = new Vector3(0f, -5000f, 0f); // where nothing else is
        private static readonly Vector3 ViewAngle = new Vector3(20f, -35f, 0f); // camera pitch / yaw around the item

        private readonly Dictionary<object, Texture2D> _cache = new Dictionary<object, Texture2D>();

        public Texture2D Get(Item item)
        {
            object kind = item.spawnableSo != null ? (object)item.spawnableSo : item.InteractableName;
            if (!_cache.TryGetValue(kind, out Texture2D picture)) _cache[kind] = picture = Render(item);
            return picture;
        }

        public void Clear()
        {
            foreach (Texture2D picture in _cache.Values)
                if (picture) Object.Destroy(picture);
            _cache.Clear();
        }

        private static Texture2D Render(Item item)
        {
            if (!item.modelTransform) return null;

            var stage = new GameObject("ItemPictureStage");
            stage.transform.position = StagePosition;
            RenderTexture target = null;
            RenderTexture previous = RenderTexture.active;
            try
            {
                Transform model = CopyMeshes(item.modelTransform, stage.transform, item.handRig);
                model.localPosition = Vector3.zero;
                model.localRotation = Quaternion.identity;
                model.localScale = item.AuthoredModelScale; // the live scale may be mid pop-in tween

                Renderer[] renderers = stage.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) return null;
                Bounds bounds = renderers[0].bounds;
                foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);

                var camera = new GameObject("Camera").AddComponent<Camera>();
                camera.enabled = false;
                camera.transform.SetParent(stage.transform, false);
                float radius = Mathf.Max(0.01f, bounds.extents.magnitude);
                camera.transform.rotation = Quaternion.Euler(ViewAngle);
                camera.transform.position = bounds.center - camera.transform.forward * radius * 2f;
                camera.orthographic = true;
                camera.orthographicSize = radius;
                camera.nearClipPlane = radius * 0.5f;
                camera.farClipPlane = radius * 4f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.clear;
                camera.allowHDR = false; // the HDR buffer has no alpha
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;

                target = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32);
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request)) return null;
                RenderPipeline.SubmitRenderRequest(camera, request);

                var picture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                RenderTexture.active = target;
                picture.ReadPixels(new Rect(0f, 0f, Size, Size), 0, 0);
                picture.Apply();
                foreach (Color32 pixel in picture.GetPixels32())
                    if (pixel.a > 0) return picture;

                Object.Destroy(picture); // empty render
                return null;
            }
            finally
            {
                RenderTexture.active = previous;
                if (target) RenderTexture.ReleaseTemporary(target);
                stage.SetActive(false); // Destroy waits for the end of the frame; another picture may be rendered before that
                Object.Destroy(stage);
            }
        }

        // Only transforms and meshes are copied: no scripts, colliders or network components wake up.
        private static Transform CopyMeshes(Transform source, Transform parent, GameObject skip)
        {
            var copy = new GameObject(source.name).transform;
            copy.SetParent(parent, false);
            copy.localPosition = source.localPosition;
            copy.localRotation = source.localRotation;
            copy.localScale = source.localScale;

            if (source.TryGetComponent(out MeshFilter filter) && source.TryGetComponent(out MeshRenderer renderer) && renderer.enabled)
            {
                copy.gameObject.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var copyRenderer = copy.gameObject.AddComponent<MeshRenderer>();
                copyRenderer.sharedMaterials = renderer.sharedMaterials;
                var block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);
                copyRenderer.SetPropertyBlock(block);
            }

            foreach (Transform child in source)
                if (child.gameObject.activeSelf && child.gameObject != skip)
                    CopyMeshes(child, copy, skip);
            return copy;
        }
    }
}
