// Modal Yes/No dialog on the menu canvas, optional countdown ("Keep these settings?" -> No when time runs out).
// Use: GetComponent<ConfirmDialog>().Show("Quit?", "Quit", "Cancel", () => ..., null). Esc = No (EscapeMenu calls Cancel()).
using System;
using TMPro;
using UnityEngine;

namespace FriendSloppy.UI.Settings
{
    [RequireComponent(typeof(MenuStyle))]
    public class ConfirmDialog : MonoBehaviour
    {
        private FadePanel _overlay;
        private TMP_Text _message, _yesLabel, _noLabel;
        private Action _onYes, _onNo;
        private string _baseMessage;
        private float _remaining;

        public bool IsOpen => _overlay != null && _overlay.Shown;

        /// <param name="timeout">Seconds until it counts as No; 0 = wait for the player.</param>
        public void Show(string message, string yes, string no, Action onYes, Action onNo, float timeout = 0f)
        {
            Build();
            _baseMessage = message; _onYes = onYes; _onNo = onNo; _remaining = timeout;
            _yesLabel.text = yes; _noLabel.text = no;
            RefreshMessage();
            _overlay.transform.SetAsLastSibling(); // above the other menus
            _overlay.Show(true);
        }

        /// <summary>Same as pressing No.</summary>
        public void Cancel() => Finish(false);

        private void Update()
        {
            if (!IsOpen || _remaining <= 0f) return;

            _remaining -= Time.unscaledDeltaTime;
            if (_remaining <= 0f) Finish(false);
            else RefreshMessage();
        }

        private void RefreshMessage() =>
            _message.text = _remaining > 0f ? _baseMessage + "\n<size=70%>" + Mathf.CeilToInt(_remaining) + " s</size>" : _baseMessage;

        private void Finish(bool yes)
        {
            if (!IsOpen) return;

            _overlay.Show(false);
            Action callback = yes ? _onYes : _onNo;
            _onYes = _onNo = null;
            callback?.Invoke();
        }

        private void Build()
        {
            if (_overlay != null) return;

            var style = GetComponent<MenuStyle>();
            _overlay = UiKit.Overlay(transform, "ConfirmDialog");
            var panel = UiKit.Box(_overlay.transform, "Panel", UiKit.DialogPanel);
            UiKit.Center(panel.rectTransform, new Vector2(700f, 320f));

            _message = UiKit.Label(panel.transform, "", style.mediumFont, 32f, UiKit.TextColor, TextAlignmentOptions.Center);
            UiKit.Place(_message.rectTransform, Vector2.zero, Vector2.one, new Vector2(40f, 120f), new Vector2(-40f, -30f));

            RectTransform buttons = UiKit.NewRect("Buttons", panel.transform);
            UiKit.Place(buttons, Vector2.zero, new Vector2(1f, 0f), new Vector2(40f, 30f), new Vector2(-40f, 100f));
            var layout = UiKit.Layout<UnityEngine.UI.HorizontalLayoutGroup>(buttons.gameObject, 24f);
            layout.childAlignment = TextAnchor.MiddleCenter;
            UiKit.Size(UiKit.MakeButton(buttons, "Yes", style.boldFont, 28f, UiKit.Accent, () => Finish(true), out _yesLabel), 260f, 70f);
            UiKit.Size(UiKit.MakeButton(buttons, "No", style.boldFont, 28f, UiKit.ButtonColor, () => Finish(false), out _noLabel), 260f, 70f);
        }
    }
}
