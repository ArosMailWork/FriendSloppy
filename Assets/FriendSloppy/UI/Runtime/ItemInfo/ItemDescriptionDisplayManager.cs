using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using FriendSloppy.Features.HandItems;

namespace FriendSloppy.UI
{
    public class ItemDescriptionDisplayManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject descriptionCanvasPrefab;
        [SerializeField] private ItemDescriptionSettings descriptionSettings;

        [Header("Display Settings")]
        [SerializeField] private float horizontalOffset = 0.2f;
        [SerializeField] private float verticalOffset;
        [SerializeField] private float forwardOffset;
        [SerializeField] private Vector3 canvasScale = new Vector3(0.01f, 0.01f, 0.01f);

        private readonly Dictionary<Item, GameObject> _activeDescriptionDisplays = new Dictionary<Item, GameObject>();
        private readonly Dictionary<GameObject, Item> _canvasToItem = new Dictionary<GameObject, Item>();
        private Camera _camera;
        private int _refreshGeneration;

        private void Awake()
        {
            if (descriptionSettings == null) descriptionSettings = Resources.Load<ItemDescriptionSettings>("ItemDescriptionSettings");
        }

        /// <summary>Camera used to place the description canvas beside the item. Set by the composition root (App).</summary>
        public void SetCamera(Camera cam) => _camera = cam;

        private void OnEnable() => ItemInteractLocalization.AddLocaleListener(OnLocaleChanged);

        private void OnDisable() => ItemInteractLocalization.RemoveLocaleListener(OnLocaleChanged);

        private void OnDestroy()
        {
            foreach (GameObject canvas in _activeDescriptionDisplays.Values)
            {
                if (canvas != null) Destroy(canvas);
            }

            _activeDescriptionDisplays.Clear();
            _canvasToItem.Clear();
        }

        private void OnLocaleChanged(Locale _) => RefreshAllActiveDescriptions();

        private void LateUpdate()
        {
            List<Item> toRemove = new List<Item>();

            foreach (KeyValuePair<Item, GameObject> pair in _activeDescriptionDisplays)
            {
                Item item = pair.Key;
                GameObject canvas = pair.Value;

                if (item == null || item.gameObject == null || canvas == null) toRemove.Add(item);
                else canvas.transform.position = CalculateCanvasPosition(item);
            }

            foreach (Item item in toRemove) HideDescriptionForItem(item);
        }

        public void ShowDescriptionForItem(Item item)
        {
            if (item == null || item.spawnableSo == null) return;
            if (descriptionCanvasPrefab == null) return;
            if (_activeDescriptionDisplays.ContainsKey(item)) return;

            GameObject canvas = Instantiate(descriptionCanvasPrefab, CalculateCanvasPosition(item), Quaternion.identity);
            canvas.transform.localScale = canvasScale;
            _activeDescriptionDisplays[item] = canvas;
            _canvasToItem[canvas] = item;
            StartCoroutine(UpdateDescriptionTextRoutine(canvas, item));
        }

        public void HideDescriptionForItem(Item item)
        {
            if (item == null) return;
            if (!_activeDescriptionDisplays.TryGetValue(item, out GameObject canvas)) return;

            if (canvas != null)
            {
                _canvasToItem.Remove(canvas);
                Destroy(canvas);
            }

            _activeDescriptionDisplays.Remove(item);
        }

        private void RefreshAllActiveDescriptions()
        {
            _refreshGeneration++;

            foreach (KeyValuePair<Item, GameObject> pair in _activeDescriptionDisplays)
            {
                if (pair.Key == null || pair.Value == null) continue;
                StartCoroutine(UpdateDescriptionTextRoutine(pair.Value, pair.Key));
            }
        }

        private IEnumerator UpdateDescriptionTextRoutine(GameObject canvas, Item item)
        {
            if (canvas == null || item == null || item.spawnableSo == null || descriptionSettings == null) yield break;

            int gen = _refreshGeneration;
            string localized = null;

            // Without settings nothing below yields: the English description is shown in the same frame.
            if (ItemInteractLocalization.IsAvailable)
            {
                yield return ItemDescriptionLocalization.FetchDescription(item.spawnableSo.spawnableID, s => localized = s);

                if (string.IsNullOrEmpty(localized))
                {
                    yield return ItemDescriptionLocalization.FetchDefaultDescription(s => localized = s);
                }
            }

            if (gen != _refreshGeneration || canvas == null || item == null) yield break;

            TextMeshProUGUI label = canvas.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label == null) yield break;

            if (string.IsNullOrEmpty(localized)) localized = descriptionSettings.GetDescription(item.spawnableSo);
            label.text = localized;
        }

        private Vector3 CalculateCanvasPosition(Item item)
        {
            if (item == null) return Vector3.zero;

            Camera cam = _camera != null ? _camera : Camera.main;

            Vector3 right = Vector3.right;
            Vector3 back = Vector3.forward;

            if (cam != null)
            {
                Vector3 toItem = (item.transform.position - cam.transform.position).normalized;
                right = Vector3.Cross(Vector3.up, toItem).normalized;
                if (right.sqrMagnitude < 0.1f) right = cam.transform.right;
                back = -toItem;
            }

            return item.transform.position + right * horizontalOffset + Vector3.up * verticalOffset + back * forwardOffset;
        }
    }
}
