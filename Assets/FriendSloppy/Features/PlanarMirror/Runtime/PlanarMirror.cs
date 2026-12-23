// Flat mirror for any URP scene: renders a real reflection into a texture and shows it on `surface`, only while the
// viewer is near, in front of it and the glass is on screen. Root: origin = centre of the glass, +z = into the room.
// Extend: tune the fields; set `viewer` if it is not Camera.main. Docs: .claude/features/planar-mirror.md
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FriendSloppy.Features.PlanarMirror
{
    [DefaultExecutionOrder(1000)] // after cameras and characters have moved
    public class PlanarMirror : MonoBehaviour
    {
        [SerializeField] private Renderer surface;           // Unity quad filling `size`, unlit material with _BaseMap
        [SerializeField] private Vector2 size = new Vector2(3f, 2f); // glass width and height, meters
        [SerializeField] private Camera viewer;              // empty = Camera.main
        [SerializeField] private int textureHeight = 1024;   // pixels; width follows the glass shape
        [SerializeField] private float maxDistance = 8f;     // viewer farther than this = not rendered
        [SerializeField] private float maxFrameRate = 0f;    // reflection updates per second, 0 = every frame
        [SerializeField] private float farClip = 60f;        // how far the reflection reaches, meters

        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseMapStId = Shader.PropertyToID("_BaseMap_ST");

        private readonly Plane[] _planes = new Plane[6];
        private Camera _camera;
        private RenderTexture _texture;
        private float _nextRender;

        /// <summary>True when the reflection was up to date in the last frame.</summary>
        public bool IsActive { get; private set; }

        private void OnDisable() => Release();

        private void LateUpdate()
        {
            Camera eye = viewer != null ? viewer : Camera.main;
            IsActive = surface != null && eye != null && Visible(eye);
            if (!IsActive)
            {
                _nextRender = 0f; // render at once when it comes back into view
                return;
            }

            if (maxFrameRate > 0f)
            {
                if (Time.unscaledTime < _nextRender) return;
                _nextRender = Mathf.Max(_nextRender + 1f / maxFrameRate, Time.unscaledTime);
            }

            Render(eye);
        }

        private bool Visible(Camera eye)
        {
            if (!MirrorMath.CanSee(transform.InverseTransformPoint(eye.transform.position), maxDistance)) return false;

            GeometryUtility.CalculateFrustumPlanes(eye, _planes);
            return GeometryUtility.TestPlanesAABB(_planes, surface.bounds);
        }

        private void Render(Camera eye)
        {
            if (_camera == null) Create();

            Vector3 reflected = MirrorMath.ReflectedEye(transform.InverseTransformPoint(eye.transform.position), size,
                out float left, out float right, out float bottom, out float top, out float near);

            _camera.CopyFrom(eye);
            _camera.enabled = false;
            _camera.targetTexture = null;
            _camera.rect = new Rect(0f, 0f, 1f, 1f);
            _camera.transform.SetPositionAndRotation(transform.TransformPoint(reflected), transform.rotation);
            _camera.nearClipPlane = near;
            _camera.farClipPlane = near + farClip;
            _camera.projectionMatrix = Matrix4x4.Frustum(left, right, bottom, top, near, near + farClip);

            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = _texture };
            if (!RenderPipeline.SupportsRenderRequest(_camera, request)) return;

            surface.forceRenderingOff = true; // never sample the texture while drawing into it
            RenderPipeline.SubmitRenderRequest(_camera, request);
            surface.forceRenderingOff = false;
        }

        private void Create()
        {
            var go = new GameObject("MirrorCamera") { hideFlags = HideFlags.HideAndDontSave };
            _camera = go.AddComponent<Camera>();
            _camera.enabled = false;

            int height = Mathf.Clamp(textureHeight, 64, 4096);
            int width = Mathf.Clamp(Mathf.RoundToInt(height * size.x / Mathf.Max(size.y, 0.01f)), 64, 4096);
            _texture = new RenderTexture(width, height, 24) { name = "MirrorReflection", antiAliasing = 4 };
            _texture.Create();

            var block = new MaterialPropertyBlock();
            block.SetTexture(BaseMapId, _texture);
            // The quad faces the room, so its u axis runs opposite to the reflected camera's right: flip it.
            block.SetVector(BaseMapStId, new Vector4(-1f, 1f, 1f, 0f));
            surface.SetPropertyBlock(block);
        }

        private void Release()
        {
            IsActive = false;
            if (surface != null) surface.SetPropertyBlock(null);
            if (_camera != null) DestroyImmediate(_camera.gameObject);
            if (_texture != null)
            {
                _texture.Release();
                DestroyImmediate(_texture);
            }

            _camera = null;
            _texture = null;
        }
    }
}
