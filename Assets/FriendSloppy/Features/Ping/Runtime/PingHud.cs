// Draws the pings (on a screen-space canvas): a constant-size marker with icon, title, distance and owner, clamped to the screen
// edge with an arrow when off-screen, plus a small beam in the world. Markers are pooled and follow their target.
// Delete the component to lose only the visuals; listen to PlayerPing.PingShown to add others (sound, minimap).
using System.Collections.Generic;
using FriendSloppy.Features.Interact;
using FriendSloppy.PlayerFeatures;
using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace FriendSloppy.Features.Ping
{
    [DefaultExecutionOrder(1000)] // after the controller moved the camera in LateUpdate
    public class PingHud : MonoBehaviour
    {
        private const int MaxPerPlayer = 3;            // active pings per player, the oldest goes away
        private const float PopTime = 0.15f;           // pop-in duration (s)
        private const float PopScale = 1.8f;           // pop-in start size
        private const float FadeTime = 0.5f;           // fade-out at the end of the lifetime (s)
        private const float BeamHeight = 1.5f;         // world beam height (m)
        private const float BeamWidth = 0.05f;         // world beam thickness (m)
        private const float BaseSize = 0.5f;           // world disc diameter at the point (m)
        private static readonly Vector2 EdgeMargin = new Vector2(110f, 90f); // canvas units kept free at the screen edges

        [Tooltip("Stretched full-screen RectTransform the markers are created under.")]
        [SerializeField] private RectTransform container;
        [Tooltip("Font of the marker title. Empty = TMP default.")]
        [SerializeField] private TMP_FontAsset titleFont;
        [Tooltip("Font of the distance / owner line. Empty = TMP default.")]
        [SerializeField] private TMP_FontAsset infoFont;
        [Tooltip("Material of the world beam (tinted per ping). Empty = default primitive material.")]
        [SerializeField] private Material worldMaterial;

        private sealed class Marker
        {
            public RectTransform Root;
            public CanvasGroup Group;
            public Image Disc;
            public Image Icon;
            public RectTransform Arrow;
            public Image ArrowImage;
            public TextMeshProUGUI Title;
            public TextMeshProUGUI Info;
            public Transform World;
            public Renderer[] WorldRenderers;

            public PingData Data;
            public InteractableBase Pickup; // set when the target is a pick-up item
            public Vector3 LocalOffset;     // point relative to the target
            public Vector3 Position;
            public float Age;
            public int Meters;
        }

        private readonly List<Marker> _active = new List<Marker>(); // oldest first
        private readonly Stack<Marker> _pool = new Stack<Marker>();
        private readonly Dictionary<PingShapes.Shape, Sprite> _sprites = new Dictionary<PingShapes.Shape, Sprite>();
        private MaterialPropertyBlock _block;
        private PlayerContext _local;

        private void OnEnable()
        {
            PlayerPing.PingShown += Show;
            PlayerFeatureHost.LocalPlayerReady += OnLocalPlayerReady;
        }

        private void OnDisable()
        {
            PlayerPing.PingShown -= Show;
            PlayerFeatureHost.LocalPlayerReady -= OnLocalPlayerReady;
            Clear();
        }

        private void OnLocalPlayerReady(PlayerFeatureHost host)
        {
            Clear(); // a new session: nothing from the old one stays
            _local = host.Context;
        }

        private void Clear()
        {
            for (int i = _active.Count - 1; i >= 0; i--) Remove(i);
        }

        private void Show(PingData data)
        {
            if (container == null) return;

            // Same point from the same player = an upgrade (double tap turns the first ping into Danger).
            int owned = 0;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                PingData other = _active[i].Data;
                if (other.OwnerId != data.OwnerId) continue;

                if (other.Point == data.Point) Remove(i);
                else owned++;
            }

            for (int i = 0; owned >= MaxPerPlayer && i < _active.Count; i++)
            {
                if (_active[i].Data.OwnerId != data.OwnerId) continue;

                Remove(i--);
                owned--;
            }

            Marker marker = _pool.Count > 0 ? _pool.Pop() : CreateMarker();
            marker.Data = data;
            marker.Age = 0f;
            marker.Meters = -1;
            marker.Position = data.Point;
            marker.Pickup = null;

            string title = data.Type.Label;
            if (data.Target != null)
            {
                marker.LocalOffset = data.Target.transform.InverseTransformPoint(data.Point);
                var interactable = data.Target.GetComponentInChildren<InteractableBase>(true);
                bool isPlayer = data.Target.GetComponent<PlayerFeatureHost>() != null;
                if (!isPlayer && interactable != null && !interactable.PlaysPressAnimation) marker.Pickup = interactable;

                if (data.Type.ShowsTargetName)
                {
                    string targetName = isPlayer ? PlayerPing.NameOf(data.Target) : interactable != null ? interactable.InteractableName : null;
                    if (!string.IsNullOrEmpty(targetName)) title = targetName;
                }
            }

            marker.Title.text = title;
            marker.Title.color = data.Type.Color;
            marker.Disc.color = data.Type.Color;
            marker.ArrowImage.color = data.Type.Color;
            marker.Icon.sprite = PingShapes.GetSprite(_sprites, data.Type.Icon);
            _block ??= new MaterialPropertyBlock();
            _block.SetColor("_BaseColor", data.Type.Color);
            _block.SetColor("_Color", data.Type.Color);
            foreach (Renderer r in marker.WorldRenderers) r.SetPropertyBlock(_block);

            marker.Root.gameObject.SetActive(true);
            marker.World.gameObject.SetActive(true);
            _active.Add(marker);
        }

        private void Remove(int index)
        {
            Marker marker = _active[index];
            _active.RemoveAt(index);
            marker.Data = default;
            marker.Pickup = null;
            if (marker.Root == null || marker.World == null) return; // scene is unloading

            marker.Root.gameObject.SetActive(false);
            marker.World.gameObject.SetActive(false);
            _pool.Push(marker);
        }

        private void LateUpdate()
        {
            if (_active.Count == 0) return;

            Camera cam = _local != null && _local.ViewCamera != null ? _local.ViewCamera : Camera.main;

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Marker marker = _active[i];
                marker.Age += Time.deltaTime;
                if (marker.Age >= marker.Data.Type.Lifetime || TargetGone(marker))
                {
                    Remove(i);
                    continue;
                }

                NetworkIdentity target = marker.Data.Target;
                if (target != null) marker.Position = target.transform.TransformPoint(marker.LocalOffset);
                marker.World.position = marker.Position;
                if (cam != null) Place(marker, cam);
            }
        }

        // Destroyed, despawned, put in a pocket (inactive) or picked up into a hand (no longer interactable).
        private static bool TargetGone(Marker marker)
        {
            if (ReferenceEquals(marker.Data.Target, null)) return false;
            if (marker.Data.Target == null || !marker.Data.Target.gameObject.activeInHierarchy) return true;

            return marker.Pickup != null && !marker.Pickup.IsInteractable;
        }

        private void Place(Marker marker, Camera cam)
        {
            Vector3 local = cam.transform.InverseTransformPoint(marker.Position);
            bool behind = local.z <= cam.nearClipPlane;
            Vector2 half = container.rect.size * 0.5f - EdgeMargin;

            Vector2 position = Vector2.zero;
            if (!behind)
                RectTransformUtility.ScreenPointToLocalPointInRectangle(container, cam.WorldToScreenPoint(marker.Position), null, out position);

            bool off = behind || Mathf.Abs(position.x) > half.x || Mathf.Abs(position.y) > half.y;
            if (off)
            {
                Vector2 direction = behind ? new Vector2(local.x, local.y) : position;
                if (direction.sqrMagnitude < 0.0001f) direction = Vector2.down; // straight behind
                direction.Normalize();
                float scale = Mathf.Min(half.x / Mathf.Max(Mathf.Abs(direction.x), 0.0001f),
                    half.y / Mathf.Max(Mathf.Abs(direction.y), 0.0001f));
                position = direction * scale;
                marker.Arrow.anchoredPosition = direction * 42f;
                marker.Arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
            }

            marker.Arrow.gameObject.SetActive(off);
            marker.Root.anchoredPosition = position;
            marker.Root.localScale = Vector3.one * Mathf.Lerp(PopScale, 1f, marker.Age / PopTime);
            marker.Group.alpha = Mathf.Clamp01((marker.Data.Type.Lifetime - marker.Age) / FadeTime);

            int meters = Mathf.RoundToInt(Vector3.Distance(cam.transform.position, marker.Position));
            if (meters == marker.Meters) return;

            marker.Meters = meters;
            marker.Info.text = meters + " m - " + marker.Data.OwnerName;
        }

        // ------------------------------------------------------------------ construction

        private Marker CreateMarker()
        {
            var marker = new Marker();
            marker.Root = NewRect("Ping", container, Vector2.zero, Vector2.zero);
            marker.Group = marker.Root.gameObject.AddComponent<CanvasGroup>();
            marker.Group.blocksRaycasts = false;
            marker.Disc = NewImage("Disc", marker.Root, new Vector2(44f, 44f), PingShapes.Disc);
            marker.Icon = NewImage("Icon", marker.Root, new Vector2(32f, 32f), PingShapes.Disc);
            marker.ArrowImage = NewImage("Arrow", marker.Root, new Vector2(24f, 24f), PingShapes.Arrow);
            marker.Arrow = marker.ArrowImage.rectTransform;
            marker.Title = NewText("Title", marker.Root, titleFont, 22f, new Vector2(0f, 40f));
            marker.Info = NewText("Info", marker.Root, infoFont, 18f, new Vector2(0f, -40f));

            marker.World = new GameObject("PingWorld").transform;
            NewPrimitive(marker.World, new Vector3(0f, BeamHeight * 0.5f, 0f), new Vector3(BeamWidth, BeamHeight * 0.5f, BeamWidth));
            NewPrimitive(marker.World, Vector3.zero, new Vector3(BaseSize, 0.01f, BaseSize));
            marker.WorldRenderers = marker.World.GetComponentsInChildren<Renderer>();
            return marker;
        }

        private void NewPrimitive(Transform parent, Vector3 position, Vector3 scale)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            var collider = go.GetComponent<Collider>();
            collider.enabled = false; // visual only
            Destroy(collider);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<MeshRenderer>();
            if (worldMaterial != null) renderer.sharedMaterial = worldMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static RectTransform NewRect(string name, Transform parent, Vector2 size, Vector2 position)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        private Image NewImage(string name, Transform parent, Vector2 size, PingShapes.Shape shape)
        {
            var image = NewRect(name, parent, size, Vector2.zero).gameObject.AddComponent<Image>();
            image.sprite = PingShapes.GetSprite(_sprites, shape);
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI NewText(string name, Transform parent, TMP_FontAsset font, float size, Vector2 position)
        {
            var text = NewRect(name, parent, new Vector2(300f, 30f), position).gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }
    }
}
