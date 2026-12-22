using System;
using System.Collections.Generic;
using UnityEngine;
using FriendSloppy.Features.HandItems;

namespace FriendSloppy.UI
{
    [CreateAssetMenu(menuName = "Game Settings/Item Description Settings", fileName = "ItemDescriptionSettings")]
    public class ItemDescriptionSettings : ScriptableObject
    {
        [Header("Item Descriptions")]
        [Tooltip("List of items and their descriptions.")]
        [SerializeField] private List<ItemDescriptionData> itemDescriptions = new List<ItemDescriptionData>();

        [Header("Global Settings")]
        [Tooltip("Default description for items not in the list.")]
        [TextArea(2, 5)]
        [SerializeField] private string defaultDescription = string.Empty;

        private Dictionary<int, ItemDescriptionData> _descriptionCache;

        public static string GetDescriptionKey(SpawnableSO spawnableSO) =>
            spawnableSO == null
                ? ItemDescriptionLocalization.DefaultDescriptionKey()
                : ItemDescriptionLocalization.DescriptionKey(spawnableSO.spawnableID);

        public string GetDescription(SpawnableSO spawnableSO)
        {
            if (spawnableSO == null) return defaultDescription;

            BuildCacheIfNeeded();
            if (!_descriptionCache.TryGetValue(spawnableSO.spawnableID, out ItemDescriptionData data)) return defaultDescription;

            return !string.IsNullOrEmpty(data.description) ? data.description : defaultDescription;
        }

        private void BuildCacheIfNeeded()
        {
            if (_descriptionCache != null) return;

            _descriptionCache = new Dictionary<int, ItemDescriptionData>();
            foreach (ItemDescriptionData entry in itemDescriptions)
            {
                if (entry.spawnableSO != null) _descriptionCache[entry.spawnableSO.spawnableID] = entry;
            }
        }

        private void OnValidate() => _descriptionCache = null;

        [Serializable]
        public class ItemDescriptionData
        {
            [Tooltip("The SpawnableSO this description applies to.")]
            public SpawnableSO spawnableSO;

            [Tooltip("Short description explaining how this item works.")]
            [TextArea(2, 5)]
            public string description = string.Empty;
        }
    }
}
