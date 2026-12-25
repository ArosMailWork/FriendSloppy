// One good on its round pedestal on the shelf: a grabbable prop whose content (a catalogue item) the server chooses. Empty = hidden.
using FriendSloppy.Features.Cosmetics;
using FriendSloppy.Features.Grab;
using FriendSloppy.PlayerFeatures;
using Mirror;
using TMPro;
using UnityEngine;

namespace FriendSloppy.Features.Shop
{
    public class ShopGood : NetworkBehaviour, IRoomResetExempt
    {
        [SerializeField] private TeamShop shop;
        [SerializeField] private Transform display; // the item model goes under this
        [SerializeField] private TMP_Text label;    // name and price
        [SerializeField] private float displaySize = 0.25f; // meters, largest side of the model
        [SerializeField] private GameObject pedestal;       // the disc under the item

        [SyncVar(hook = nameof(OnItemChanged))] private string _itemId = "";

        private Vector3 _home;
        private Quaternion _homeRotation;
        private GameObject _model;

        public string ItemId => _itemId ?? "";
        public bool IsHeld => TryGetComponent(out Grabbable grab) && grab.IsHeld;

        private void Awake()
        {
            _home = transform.position;
            _homeRotation = transform.rotation;
        }

        public override void OnStartClient() => Show();

        // After Grabbable made the body dynamic: a sold-out good has no collider and must not fall.
        public override void OnStartServer() => GetComponent<Rigidbody>().isKinematic = ItemId.Length == 0;

        /// <summary>Server: back on the shelf, holding this item ("" = sold out).</summary>
        [Server]
        public void ServerPut(string itemId)
        {
            _itemId = itemId;
            var body = GetComponent<Rigidbody>();
            body.isKinematic = false;
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(_home, _homeRotation);
            body.position = _home;
            body.rotation = _homeRotation;
            body.isKinematic = itemId.Length == 0;
            if (netId != 0) // not spawned yet at startup: it is at home anyway
                GetComponent<NetworkTransformBase>().ServerTeleport(_home, _homeRotation);
            Show();
        }

        private void OnItemChanged(string _, string __) => Show();

        private void Show()
        {
            bool full = ItemId.Length > 0;
            if (_model != null)
            {
                _model.SetActive(false);
                Destroy(_model);
                _model = null;
            }

            foreach (Collider c in GetComponents<Collider>()) c.enabled = full;
            pedestal.SetActive(full);
            label.gameObject.SetActive(full);
            CosmeticItem item = full && shop.Catalog != null ? shop.Catalog.Find(ItemId) : null;
            if (item == null) return;

            label.text = $"{item.displayName}\n${shop.PriceOf(item.id)}";
            if (item.prefab != null) _model = BuildModel(item.prefab);
        }

        private GameObject BuildModel(GameObject prefab)
        {
            var model = new GameObject("Model");
            model.transform.SetParent(display, false);
            Instantiate(prefab, model.transform, false);
            foreach (Collider c in model.GetComponentsInChildren<Collider>(true)) Destroy(c);

            var bounds = new Bounds(display.position, Vector3.zero);
            bool any = false;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                if (any) bounds.Encapsulate(r.bounds);
                else bounds = r.bounds;
                any = true;
            }

            float largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            if (largest <= 0f) return model;

            // Scale round the display point, then stand the model's bottom centre on it.
            float scale = displaySize / largest;
            model.transform.localScale = Vector3.one * scale;
            Vector3 bottom = bounds.center - display.up * bounds.extents.y;
            model.transform.position += (display.position - bottom) * scale;
            return model;
        }
    }
}
