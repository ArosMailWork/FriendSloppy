using System.Collections.Generic;
using TMPro;
using UnityEngine;
using FriendSloppy.Features.HandItems;

namespace FriendSloppy.UI
{
    public class ItemPriceDisplayManager : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("The canvas prefab to instantiate above items. Should be a world space canvas.")]
        [SerializeField] private GameObject priceCanvasPrefab;

        //[Tooltip("Item price settings. If null, will load from Resources.")]
        //[SerializeField] private ItemPriceSettings priceSettings;

        //[SerializeField] private GameSettings gameSettings;

        [Header("Display Settings")]
        [Tooltip("Height offset above the item's bounding box where the canvas should be positioned.")]
        [SerializeField] private float heightOffset = 0.15f;

        [Tooltip("Scale for the canvas (typically 0.01 for world space).")]
        [SerializeField] private Vector3 canvasScale = new Vector3(0.01f, 0.01f, 0.01f);

        private readonly Dictionary<Item, GameObject> _activePriceDisplays = new Dictionary<Item, GameObject>();

        private void Awake()
        {
            //if (priceSettings == null) priceSettings = Resources.Load<ItemPriceSettings>("ItemPriceSettings");
            //if (!gameSettings) gameSettings = Resources.Load<GameSettings>("GameSettings");
        }

        private void Update()
        {
            List<Item> toRemove = new List<Item>();

            foreach (KeyValuePair<Item, GameObject> pair in _activePriceDisplays)
            {
                Item item = pair.Key;
                GameObject canvas = pair.Value;

                if (item == null || item.gameObject == null || canvas == null) toRemove.Add(item);
                else canvas.transform.position = CalculateCanvasPosition(item);
            }

            foreach (Item item in toRemove) HidePriceForItem(item);
        }

        private void OnDestroy()
        {
            foreach (GameObject canvas in _activePriceDisplays.Values)
            {
                if (canvas != null) Destroy(canvas);
            }

            _activePriceDisplays.Clear();
        }

        public void ShowPriceForItem(Item item)
        {
            if (item == null) return;
            //if (item.GetComponent<GachaSphere>() == null && item.spawnableSo == null) return;
            if (priceCanvasPrefab == null) return;
            if (_activePriceDisplays.ContainsKey(item)) return;
            //if (CalculatePrice(item) == 0) return;

            GameObject canvas = Instantiate(priceCanvasPrefab, CalculateCanvasPosition(item), Quaternion.identity);
            canvas.transform.localScale = canvasScale;
            UpdatePriceText(canvas, item);
            _activePriceDisplays[item] = canvas;
        }

        public void HidePriceForItem(Item item)
        {
            if (item == null) return;
            if (!_activePriceDisplays.TryGetValue(item, out GameObject canvas)) return;

            if (canvas != null) Destroy(canvas);
            _activePriceDisplays.Remove(item);
        }

        private Vector3 CalculateCanvasPosition(Item item)
        {
            if (item == null) return Vector3.zero;

            Bounds bounds = default;
            bool hasBounds = false;

            EncapsulateRenderers(item.GetComponents<Renderer>(), ref bounds, ref hasBounds);
            EncapsulateRenderers(item.GetComponentsInChildren<Renderer>(), ref bounds, ref hasBounds);
            EncapsulateColliders(item.GetComponents<Collider>(), ref bounds, ref hasBounds);
            EncapsulateColliders(item.GetComponentsInChildren<Collider>(), ref bounds, ref hasBounds);

            if (!hasBounds) return item.transform.position + Vector3.up * heightOffset;
            return new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) + Vector3.up * heightOffset;
        }

        private static void EncapsulateRenderers(Renderer[] renderers, ref Bounds bounds, ref bool hasBounds)
        {
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null || !renderer.enabled || renderer is ParticleSystemRenderer || renderer is LineRenderer) continue;

                if (!hasBounds)
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }
        }

        private static void EncapsulateColliders(Collider[] colliders, ref Bounds bounds, ref bool hasBounds)
        {
            foreach (Collider col in colliders)
            {
                if (col == null || !col.enabled) continue;

                if (!hasBounds)
                {
                    bounds = col.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(col.bounds);
                }
            }
        }

        private void UpdatePriceText(GameObject canvas, Item item)
        {
            //if (canvas == null || item == null || priceSettings == null) return;
            if (canvas == null || item == null) return;

            TextMeshProUGUI label = canvas.GetComponentInChildren<TextMeshProUGUI>(true);
            //if (label != null) label.text = CalculatePrice(item).ToString();
        }

        /*
        private int CalculatePrice(Item item)
        {
            if (priceSettings == null || item == null) return 0;

            int floorIndex = 0;
            if (NetworkSingleton<GameManager>.Instance != null)
            {
                floorIndex = gameSettings.DayToFloor(NetworkSingleton<GameManager>.Instance.daysPassed - 1);
            }

            GachaSphere gachaSphere = item.GetComponent<GachaSphere>();
            if (gachaSphere != null)
            {
                CosmeticRarity rarity = CosmeticRarity.Common;
                CosmeticData cosmetic = CosmeticDataManager.GetCosmeticById(gachaSphere.CosmeticId);
                if (cosmetic != null) rarity = cosmetic.rarity;

                return priceSettings.CalculateCosmeticPrice(rarity, floorIndex);
            }

            return item.spawnableSo == null ? 0 : priceSettings.CalculatePrice(item.spawnableSo, floorIndex);
        }
        */

    }
}
