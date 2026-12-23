// Pause menu: Resume / Settings / Leave / Quit. Opens on InputEvents.OnEscapeMenuEvent (Esc), switches InputEvents.ActiveLayer to UI
// (gameplay input off, PlayerController unlocks the cursor) and restores the previous layer on close. Esc closes the top-most thing:
// confirm dialog -> settings -> this menu. Extend: add a MakeButton line in BuildFrame. Needs MenuStyle, ConfirmDialog, SettingsMenu on the same object.
using FriendSloppy.Input;
using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace FriendSloppy.UI.Settings
{
    [RequireComponent(typeof(MenuStyle), typeof(ConfirmDialog), typeof(SettingsMenu))]
    public class EscapeMenu : MonoBehaviour
    {
        /// <summary>Raised when the player confirmed "Leave", before the session is stopped.</summary>
        public static event System.Action LeaveConfirmed;

        private MenuStyle _style;
        private ConfirmDialog _confirm;
        private SettingsMenu _settings;
        private FadePanel _overlay;
        private InputLayer _previousLayer;
        private bool _layerSet;

        public bool IsOpen => _overlay != null && _overlay.Shown;

        private void Awake()
        {
            _style = GetComponent<MenuStyle>();
            _confirm = GetComponent<ConfirmDialog>();
            _settings = GetComponent<SettingsMenu>();
            EnsureEventSystem();
            BuildFrame();
        }

        private void OnEnable() => InputEvents.OnEscapeMenuEvent += OnEscape;

        private void OnDisable()
        {
            InputEvents.OnEscapeMenuEvent -= OnEscape;
            if (IsOpen) Close();
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;

            var go = new GameObject("EventSystem", typeof(EventSystem));
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        /// <summary>Esc: close the top-most panel, or open the menu.</summary>
        public void OnEscape()
        {
            if (_confirm.IsOpen) _confirm.Cancel();
            else if (_settings.IsOpen) { if (!_settings.IsRebinding) _settings.Close(); }
            else if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (IsOpen || InputEvents.ActiveLayer == InputLayer.Cutscene) return;

            _previousLayer = InputEvents.ActiveLayer;
            _layerSet = true;
            InputEvents.ActiveLayer = InputLayer.UI;
            StopHeldInput();
            _overlay.Show(true);
        }

        public void Close()
        {
            if (_settings.IsOpen) _settings.Close(); // its callback re-shows this overlay, so hide ours afterwards
            _overlay.Show(false);
            if (!_layerSet) return;

            _layerSet = false;
            if (InputEvents.ActiveLayer == InputLayer.UI) InputEvents.ActiveLayer = _previousLayer;
        }

        /// <summary>Keys held while the menu opens never send their release (gated), so zero the movement ourselves.</summary>
        private static void StopHeldInput()
        {
            InputEvents.OnMoveEvent?.Invoke(Vector2.zero);
            InputEvents.OnAimEvent?.Invoke(Vector2.zero);
            InputEvents.UpdateSprint(false);
            InputEvents.UpdateCrouch(false);
        }

        private void OpenSettings()
        {
            _overlay.Show(false);
            _settings.Open(() => _overlay.Show(true));
        }

        private void AskLeave()
        {
            _confirm.Show("Leave the game and go back to the start?", "Leave", "Cancel", () =>
            {
                Close();
                LeaveConfirmed?.Invoke();
                if (NetworkServer.active && NetworkClient.isConnected) NetworkManager.singleton.StopHost();
                else if (NetworkClient.isConnected || NetworkClient.active) NetworkManager.singleton.StopClient();
                else if (NetworkServer.active) NetworkManager.singleton.StopServer();
            }, null);
        }

        private void AskQuit()
        {
            _confirm.Show("Quit the game?", "Quit", "Cancel", () =>
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }, null);
        }

        private void BuildFrame()
        {
            _overlay = UiKit.Overlay(transform, "EscapeMenu");
            var panel = UiKit.Box(_overlay.transform, "Panel", UiKit.Panel);
            UiKit.Center(panel.rectTransform, new Vector2(560f, 580f));

            TMP_Text title = UiKit.Label(panel.transform, "PAUSED", _style.boldFont, 52f, UiKit.TextColor, TextAlignmentOptions.Center);
            UiKit.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(30f, -130f), new Vector2(-30f, -30f));

            RectTransform buttons = UiKit.NewRect("Buttons", panel.transform);
            UiKit.Place(buttons, Vector2.zero, Vector2.one, new Vector2(60f, 40f), new Vector2(-60f, -150f));
            var layout = UiKit.Layout<VerticalLayoutGroup>(buttons.gameObject, 18f);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childForceExpandWidth = true;

            AddButton(buttons, "Resume", UiKit.Accent, Close);
            AddButton(buttons, "Settings", UiKit.ButtonColor, OpenSettings);
            AddButton(buttons, "Leave", UiKit.ButtonColor, AskLeave);
            AddButton(buttons, "Quit", UiKit.Danger, AskQuit);
        }

        private void AddButton(Transform parent, string text, Color color, UnityEngine.Events.UnityAction onClick) =>
            UiKit.Size(UiKit.MakeButton(parent, text, _style.boldFont, 32f, color, onClick, out _), -1f, 84f);
    }
}
