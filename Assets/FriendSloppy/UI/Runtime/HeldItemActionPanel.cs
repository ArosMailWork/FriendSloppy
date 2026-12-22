using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using FriendSloppy.Features.HandItems;

namespace FriendSloppy.UI
{
    public class HeldItemActionPanel : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Transform where action buttons will be created")]
        [SerializeField] private Transform actionParent;

        [Header("Item Action Prefab")]
        [Tooltip("Prefab that contains both a key button and text element as children")]
        [SerializeField] private GameObject itemActionPrefab;

        [Header("Key Button Images")]
        [Tooltip("Dictionary of key names to their corresponding sprites (e.g., 'Left Click' -> sprite)")]
        [SerializeField] private List<KeyButtonImageData> keyButtonImages = new List<KeyButtonImageData>();

        [SerializeField] private PlayerInventory playerInventory;
        [SerializeField] private Item _currentHeldItem;
        [SerializeField] private List<GameObject> _activeActionElements = new List<GameObject>();

        [Header("Localization")]
        [SerializeField] private string localizedPingString = "Ping";
        [SerializeField] private string localizedEmoteWheelString = "Emote Wheel";

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            if (playerInventory) playerInventory.OnLocalInventoryUpdated += OnInventoryUpdated;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (playerInventory) playerInventory.OnLocalInventoryUpdated -= OnInventoryUpdated;
        }

        private void Start()
        {
            ClearActionParent();
            StartCoroutine(Initialize());
        }

        private IEnumerator Initialize()
        {
            yield return new WaitForSeconds(1f);
            RefreshActions();
        }

        public void SetPlayerInventory(PlayerInventory inventory)
        {
            if (playerInventory) playerInventory.OnLocalInventoryUpdated -= OnInventoryUpdated;

            playerInventory = inventory;

            if (playerInventory) playerInventory.OnLocalInventoryUpdated += OnInventoryUpdated;
            RefreshActions();
        }

        private void ClearActionParent()
        {
            if (actionParent == null) return;

            for (int i = actionParent.childCount - 1; i >= 0; i--)
            {
                Destroy(actionParent.GetChild(i).gameObject);
            }

            _activeActionElements.Clear();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (playerInventory) playerInventory.OnLocalInventoryUpdated -= OnInventoryUpdated;

            playerInventory = null;
            _currentHeldItem = null;
            ClearActionParent();
        }

        private void OnInventoryUpdated() => RefreshActions();

        private void RefreshActions()
        {
            if (playerInventory == null) return;

            Item heldItem = playerInventory.holdingItem;
            if (heldItem != null && !heldItem.isInPocket)
            {
                if (heldItem != _currentHeldItem)
                {
                    _currentHeldItem = heldItem;
                    UpdateHeldItemActions();
                }

                return;
            }

            _currentHeldItem = null;
            ShowDefaultActions();
        }

        private void UpdateHeldItemActions()
        {
            ClearActionParent();
            if (playerInventory == null) return;

            Item heldItem = playerInventory.holdingItem;
            if (heldItem == null || heldItem.isInPocket) return;

            CreateActionElements(heldItem);
        }

        private void ShowDefaultActions()
        {
            ClearActionParent();
            CreateActionElement("Middle Click", localizedPingString, false);
            CreateActionElement("R", localizedEmoteWheelString, true);
        }

        private void CreateActionElements(Item item)
        {
            if (itemActionPrefab == null) return;

            List<ItemAction> itemActions = item.itemActions;
            if (itemActions == null || itemActions.Count == 0) return;

            foreach (ItemAction action in itemActions)
            {
                if (string.IsNullOrEmpty(action.actionName) || string.IsNullOrEmpty(action.key)) continue;
                CreateActionElement(action.key, action.actionName, action.isHold);
            }
        }

        private void CreateActionElement(string key, string actionText, bool isHold)
        {
            if (itemActionPrefab == null) return;

            GameObject element = Instantiate(itemActionPrefab, actionParent);
            element.name = "ItemAction_" + actionText;

            TextMeshProUGUI label = element.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null && label.transform.parent == element.transform)
            {
                label.text = " " + actionText;
            }

            Transform keyButton = element.transform.Find("KeyButton");
            if (keyButton != null) SetupKeyButton(keyButton.gameObject, key, isHold);

            _activeActionElements.Add(element);
        }

        private void SetupKeyButton(GameObject keyButton, string key, bool isHold)
        {
            bool isLetter = key.Length == 1 && char.IsLetter(key[0]);
            TextMeshProUGUI[] labels = keyButton.GetComponentsInChildren<TextMeshProUGUI>(true);
            TextMeshProUGUI keyLabel = null;
            TextMeshProUGUI holdLabel = null;

            foreach (TextMeshProUGUI text in labels)
            {
                if (text.gameObject.name.ToLower().Contains("hold")) holdLabel = text;
                else keyLabel = text;
            }

            Image icon = keyButton.GetComponent<Image>();
            if (holdLabel != null) holdLabel.gameObject.SetActive(isHold);

            if (isLetter)
            {
                if (keyLabel == null) return;

                keyLabel.text = key.ToUpper();
                keyLabel.gameObject.SetActive(true);
                return;
            }

            if (keyLabel != null) keyLabel.gameObject.SetActive(false);
            if (icon == null) return;

            icon.gameObject.SetActive(true);
            Sprite keySprite = GetKeySprite(key);
            if (keySprite != null) icon.sprite = keySprite;

            icon.type = Image.Type.Simple;
            icon.preserveAspect = true;
        }

        private Sprite GetKeySprite(string keyName)
        {
            foreach (KeyButtonImageData data in keyButtonImages)
            {
                if (data.keyName.Equals(keyName, StringComparison.OrdinalIgnoreCase)) return data.sprite;
            }

            return null;
        }

        [Serializable]
        private class KeyButtonImageData
        {
            public string keyName;
            public Sprite sprite;
        }
    }
}
