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

        private static Texture2D Render(Item item) => item.modelTransform
            ? Snapshot(item.modelTransform, item.AuthoredModelScale, child => child.gameObject == item.handRig) // live scale may be mid pop-in
            : null;

        /// <summary>A picture of any object's meshes (scripts and colliders are not copied). The caller owns the texture.
        /// Null when nothing could be rendered.</summary>
        public static Texture2D Snapshot(Transform source, Vector3 scale, System.Predicate<Transform> skip)
        {
            var stage = new GameObject("ItemPictureStage");
            stage.transform.position = StagePosition;
            RenderTexture target = null;
            RenderTexture previous = RenderTexture.active;
            try
            {
                Transform model = CopyMeshes(source, stage.transform, skip);
                model.localPosition = Vector3.zero;
                model.localRotation = Quaternion.identity;
                model.localScale = scale;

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

        /// <summary>A face photo: the meshes of a character (cosmetics included, held items not) seen from in front of its eyes.
        /// The caller owns the texture. Null when nothing could be rendered.</summary>
        public static Texture2D Portrait(Transform character, Transform eye, float halfHeight)
        {
            const float distance = 2f, reach = 0.6f; // camera in front of the eyes; nothing farther forward than reach is drawn

            var stage = new GameObject("PortraitStage");
            stage.transform.position = StagePosition;
            RenderTexture target = null;
            RenderTexture previous = RenderTexture.active;
            try
            {
                Transform copy = CopyMeshes(character, stage.transform, child => child.GetComponent<Item>() != null);
                copy.SetPositionAndRotation(StagePosition, character.rotation);
                copy.localScale = character.lossyScale;

                var camera = new GameObject("Camera").AddComponent<Camera>();
                camera.enabled = false;
                camera.transform.SetParent(stage.transform, false);
                camera.transform.position = StagePosition + (eye.position - character.position) + eye.forward * distance;
                camera.transform.rotation = Quaternion.LookRotation(-eye.forward);
                camera.orthographic = true;
                camera.orthographicSize = halfHeight;
                camera.nearClipPlane = distance - reach;
                camera.farClipPlane = distance + 1f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.55f, 0.7f, 0.85f);
                camera.allowHDR = false;
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;

                target = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32);
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request)) return null;
                RenderPipeline.SubmitRenderRequest(camera, request);

                var picture = new Texture2D(Size, Size, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp };
                RenderTexture.active = target;
                picture.ReadPixels(new Rect(0f, 0f, Size, Size), 0, 0);
                picture.Apply();
                return picture;
            }
            finally
            {
                RenderTexture.active = previous;
                if (target) RenderTexture.ReleaseTemporary(target);
                stage.SetActive(false);
                Object.Destroy(stage);
            }
        }

        // Only transforms and meshes are copied: no scripts, colliders or network components wake up.
        private static Transform CopyMeshes(Transform source, Transform parent, System.Predicate<Transform> skip)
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
            else if (source.TryGetComponent(out SkinnedMeshRenderer skinned) && skinned.enabled)
            {
                copy.gameObject.AddComponent<MeshFilter>().sharedMesh = skinned.sharedMesh; // bind pose is enough for a small picture
                copy.gameObject.AddComponent<MeshRenderer>().sharedMaterials = skinned.sharedMaterials;
            }

            foreach (Transform child in source)
                if (child.gameObject.activeSelf && !skip(child))
                    CopyMeshes(child, copy, skip);
            return copy;
        }
    }
}
