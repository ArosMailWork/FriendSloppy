// One display cell of the wardrobe: shows a catalogue item's model (scaled to fit, no colliders) and a "worn" mark.
// Filled by Wardrobe; E on it asks the wardrobe to wear / take off the item.
using FriendSloppy.Features.Cosmetics;
using FriendSloppy.Features.Interact;
using TMPro;
using UnityEngine;

namespace FriendSloppy.Features.Wardrobe
{
    [RequireComponent(typeof(BoxCollider))]
    public class WardrobeCell : WardrobeInteractable
    {
        [SerializeField] private Wardrobe wardrobe;
        [SerializeField] private Transform content;     // the model goes under this
        [SerializeField] private GameObject wornMark;   // "WORN" / "LOCKED" plate
        [SerializeField] private Renderer markPlate;
        [SerializeField] private Material wornMaterial;
        [SerializeField] private Material lockedMaterial;
        [SerializeField] private Material handMaterial; // stand-in hand under hand items
        [SerializeField] private Vector3 fitSize = new Vector3(0.28f, 0.2f, 0.22f); // the model is scaled into this box (meters)

        private const float HandSize = 0.245f; // just inside gloves / bands (a real hand is 0.25)

        private static readonly Quaternion HandTurn = Quaternion.Euler(20f, 145f, 0f);

        private GameObject _model;
        private bool _reachable = true;

        public CosmeticItem Item { get; private set; }

        /// <summary>False while the doors are not open: the cell cannot be aimed at.</summary>
        public bool Reachable
        {
            set
            {
                if (_reachable == value) return;

                _reachable = value;
                ApplyReachable();
            }
        }

        public void Show(CosmeticItem item)
        {
            Item = item;
            if (_model != null)
            {
                _model.SetActive(false); // Destroy is deferred: never draw old and new together
                Destroy(_model);
                _model = null;
            }

            ApplyReachable();
            SetState(false, false);
            SetOutlineTarget(null);
            if (item == null || item.prefab == null) return;

            _model = BuildModel(item);
            InteractableName = item.displayName;
            SetOutlineTarget(_model);
        }

        public void SetState(bool worn, bool locked)
        {
            if (wornMark != null)
            {
                wornMark.SetActive(worn || locked);
                if (markPlate != null) markPlate.sharedMaterial = locked ? lockedMaterial : wornMaterial;
                TMP_Text label = wornMark.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = locked ? "LOCKED" : "WORN";
            }

            TooltipMessage = locked ? "Buy it at the shop" : worn ? "Press [E] to take off" : "Press [E] to wear";
        }

        public override void OnInteract(PlayerInteract playerInteract) => wardrobe.Toggle(Item);

        private void ApplyReachable()
        {
            IsInteractable = _reachable && Item != null;
            GetComponent<BoxCollider>().enabled = IsInteractable;
        }

        private GameObject BuildModel(CosmeticItem item)
        {
            var model = new GameObject("Model");
            model.transform.SetParent(content, false);
            Instantiate(item.prefab, model.transform, false);
            if (item.anchor == CosmeticAnchor.Hands)
            {
                AddHand(model.transform);
                foreach (Transform part in model.transform) // turn the wrist (-Z) toward the viewer, where the bands sit
                    part.SetLocalPositionAndRotation(HandTurn * part.localPosition, HandTurn * part.localRotation);
            }

            foreach (Collider c in model.GetComponentsInChildren<Collider>(true)) Destroy(c);

            Bounds bounds = LocalBounds(model.transform);
            Vector3 size = Vector3.Max(bounds.size, Vector3.one * 0.001f);
            float scale = Mathf.Min(fitSize.x / size.x, fitSize.y / size.y, fitSize.z / size.z);
            model.transform.localScale = Vector3.one * scale;
            model.transform.localPosition = -bounds.center * scale;
            return model;
        }

        private void AddHand(Transform parent)
        {
            GameObject hand = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            hand.name = "Hand";
            hand.transform.SetParent(parent, false);
            hand.transform.localScale = Vector3.one * HandSize;
            if (handMaterial != null) hand.GetComponent<Renderer>().sharedMaterial = handMaterial;
        }

        // Bounds of every mesh in the model's own space (independent of how the wardrobe is turned).
        private static Bounds LocalBounds(Transform model)
        {
            var bounds = new Bounds();
            bool any = false;
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;

                Matrix4x4 toModel = model.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                Bounds mesh = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
                    Vector3 point = toModel.MultiplyPoint3x4(mesh.center + Vector3.Scale(mesh.extents, corner));
                    if (any) bounds.Encapsulate(point);
                    else bounds = new Bounds(point, Vector3.zero);
                    any = true;
                }
            }

            return bounds;
        }
    }
}
