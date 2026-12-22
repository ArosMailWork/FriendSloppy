using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace FriendSloppy.UI
{
    public class KeyButtonManager : MonoBehaviour
    {
        [Header("Key Button Settings")]
        [SerializeField] private GameObject keyButtonPrefab;
        [SerializeField] private GameObject textElementPrefab;
        [SerializeField] private Transform tooltipParent;

        private readonly List<GameObject> _activeKeyButtons = new List<GameObject>();
        private readonly List<GameObject> _activeTextElements = new List<GameObject>();

        private void Awake()
        {
            if (tooltipParent == null) tooltipParent = transform;
        }

        private void OnDestroy() => ClearKeyButtons();

        public GameObject CreateKeyButton(string keyText)
        {
            if (keyButtonPrefab == null)
            {
                Debug.LogError("KeyButtonManager: Key button prefab is not assigned!");
                return null;
            }

            GameObject button = Instantiate(keyButtonPrefab, tooltipParent);
            button.name = "KeyButton_" + keyText;

            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.text = keyText;
            else Debug.LogError($"KeyButtonManager: No TextMeshProUGUI component found in key button prefab for key '{keyText}'");

            button.transform.SetAsLastSibling();
            _activeKeyButtons.Add(button);
            return button;
        }

        public GameObject CreateTextElement(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            if (textElementPrefab == null)
            {
                Debug.LogError("KeyButtonManager: Text element prefab is not assigned!");
                return null;
            }

            GameObject element = Instantiate(textElementPrefab, tooltipParent);
            element.name = "TextElement_" + text;

            TextMeshProUGUI label = element.GetComponent<TextMeshProUGUI>();
            if (label != null) label.text = text;
            else Debug.LogError($"KeyButtonManager: No TextMeshProUGUI component found in text element prefab for text '{text}'");

            element.transform.SetAsLastSibling();
            _activeTextElements.Add(element);
            return element;
        }

        public void ClearKeyButtons()
        {
            foreach (GameObject button in _activeKeyButtons)
            {
                if (button != null) Destroy(button);
            }

            _activeKeyButtons.Clear();

            foreach (GameObject element in _activeTextElements)
            {
                if (element != null) Destroy(element);
            }

            _activeTextElements.Clear();
        }

        public void SetupLayout() { }

        public float GetTotalWidth()
        {
            float totalWidth = 0f;

            foreach (GameObject button in _activeKeyButtons)
            {
                if (button == null) continue;
                RectTransform rect = button.GetComponent<RectTransform>();
                if (rect != null) totalWidth += rect.sizeDelta.x;
            }

            foreach (GameObject element in _activeTextElements)
            {
                if (element == null) continue;
                TextMeshProUGUI label = element.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null) totalWidth += label.preferredWidth;
            }

            return totalWidth;
        }
    }
}
