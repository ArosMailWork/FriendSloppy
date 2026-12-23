// Screen-space HUD label under the crosshair: shows the name of the interactable the local player aims at, plus a prompt line.
// Plug-in: put it on a UI object, assign the texts. Delete the component (or the folder) to lose only the label. To change the text
// format edit the serialized fields; to show more data, extend Refresh().
using FriendSloppy.Features.Interact;
using FriendSloppy.PlayerFeatures;
using TMPro;
using UnityEngine;

namespace FriendSloppy.Features.InteractLabel
{
    public class InteractTargetLabel : MonoBehaviour
    {
        [Tooltip("Child object toggled on/off with the target. Must NOT be the object holding this component (it would stop listening). Empty = toggle the two texts.")]
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text promptText;
        [Tooltip("Prompt format, {0} = tooltip text (or the fallback below).")]
        [SerializeField] private string promptFormat = "[E] {0}";
        [Tooltip("Used when the target has no tooltip.")]
        [SerializeField] private string fallbackPrompt = "Interact";
        [Tooltip("Pixels below the screen centre (canvas units).")]
        [SerializeField] private float verticalOffset = -60f;

        private PlayerInteract _interact;

        private void Awake()
        {
            if (root != null && root.transform is RectTransform rect) rect.anchoredPosition = new Vector2(0f, verticalOffset);
            SetVisible(false);
        }

        private void OnEnable()
        {
            PlayerFeatureHost.LocalPlayerReady += OnLocalPlayerReady;
        }

        private void OnDisable()
        {
            PlayerFeatureHost.LocalPlayerReady -= OnLocalPlayerReady;
            Unbind();
        }

        private void OnLocalPlayerReady(PlayerFeatureHost host)
        {
            Unbind();
            _interact = host.Context.Get<PlayerInteract>();
            if (_interact == null) return;

            _interact.OnTargetInteractableChanged += Refresh;
            Refresh(_interact.TargetInteractable);
        }

        private void Unbind()
        {
            if (_interact != null) _interact.OnTargetInteractableChanged -= Refresh;
            _interact = null;
            SetVisible(false);
        }

        private void Refresh(IInteractable target)
        {
            // Not interactable right now (cooldown, locked...) = no label, same as no target.
            if (target == null || !target.IsInteractable)
            {
                SetVisible(false);
                return;
            }

            if (nameText != null) nameText.text = target.InteractableName;
            if (promptText != null)
            {
                string tip = string.IsNullOrEmpty(target.TooltipMessage) ? fallbackPrompt : target.TooltipMessage;
                // Tooltips are usually full prompts already ("[E] Pick Up", also localised ones): never add a second key hint.
                promptText.text = tip.Contains("[E]") ? tip : string.Format(promptFormat, tip);
            }

            SetVisible(true);
        }

        private void SetVisible(bool visible)
        {
            if (root != null)
            {
                root.SetActive(visible);
                return;
            }

            if (nameText != null) nameText.gameObject.SetActive(visible);
            if (promptText != null) promptText.gameObject.SetActive(visible);
        }
    }
}
