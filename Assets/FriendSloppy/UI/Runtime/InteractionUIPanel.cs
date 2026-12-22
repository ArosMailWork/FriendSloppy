using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using FriendSloppy.Input;
using FriendSloppy.Features.HandItems;

namespace FriendSloppy.UI
{
    public class InteractionUIPanel : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI itemNameText;
        [SerializeField] private Image progressBar;
        [SerializeField] private KeyButtonManager keyButtonManager;
        [SerializeField] private Image throwForceIndicator;
        [SerializeField] private GameObject throwForceIndicatorPanel;
        [SerializeField] private PlayerInventory playerInventory;

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            InputEvents.OnThrowItemEvent += OnThrowItemEvent;

            if (playerInventory)
                playerInventory.OnThrowChargeChanged += OnThrowChargeChanged;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            InputEvents.OnThrowItemEvent -= OnThrowItemEvent;

            if (playerInventory)
            {
                playerInventory.OnThrowChargeChanged -= OnThrowChargeChanged;
            }
        }

        private void Start() => ResetUI();

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ResetUI();

        public void SetPlayerInventory(PlayerInventory inventory)
        {
            if (playerInventory)
            {
                playerInventory.OnThrowChargeChanged -= OnThrowChargeChanged;
            }

            playerInventory = inventory;

            if (playerInventory)
            {
                playerInventory.OnThrowChargeChanged += OnThrowChargeChanged;
            }
        }

        public void SetItemNameText(string itemName) => itemNameText.SetText(itemName);

        public void SetTooltip(string tooltip)
        {
            if (keyButtonManager == null) return;

            keyButtonManager.ClearKeyButtons();

            foreach (TooltipElement element in TooltipKeyParser.ParseTooltip(tooltip))
            {
                if (element.Type == TooltipElementType.Text)
                {
                    keyButtonManager.CreateTextElement(element.Content);
                }
                else if (element.Type == TooltipElementType.Key)
                {
                    keyButtonManager.CreateKeyButton(element.Content);
                }
            }

            keyButtonManager.SetupLayout();
        }

        public void UpdateProgressBar(float fillAmount) => progressBar.fillAmount = fillAmount;

        public void ResetUI()
        {
            progressBar.fillAmount = 0f;
            itemNameText.SetText(string.Empty);

            if (keyButtonManager != null)
            {
                keyButtonManager.ClearKeyButtons();
            }

            SetThrowForceIndicator(0f, false);
        }

        private void OnThrowItemEvent(bool isPressed)
        {
            if (isPressed) return;
            SetThrowForceIndicator(0f, false);
        }

        private void OnThrowChargeChanged(float chargePercentage)
        {
            if (chargePercentage <= 0f)
            {
                SetThrowForceIndicator(0f, false);
                return;
            }

            SetThrowForceIndicator(Mathf.Lerp(0.33f, 0.67f, chargePercentage), true);
        }

        private void SetThrowForceIndicator(float fillAmount, bool active)
        {
            if (throwForceIndicatorPanel != null)
            {
                throwForceIndicatorPanel.SetActive(active);
            }

            if (throwForceIndicator != null)
            {
                throwForceIndicator.fillAmount = fillAmount;
            }
        }
    }
}
