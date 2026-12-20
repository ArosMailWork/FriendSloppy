using UnityEditor;
using UnityEngine;

namespace SpellTech.SceneSwitcherV2
{
    /// <summary>
    /// Borderless window that replaces the toolbar scene popup when it is pinned.
    /// While pinned it does not close on focus lost, so scenes can be dragged in
    /// from the Project window. When unpinned it behaves like the normal popup
    /// (closes on focus lost / after loading a scene) and can be pinned again.
    /// </summary>
    public class SceneSwitcherPinnedPanelWindow : EditorWindow
    {
        private bool _pinned = true;
        private SceneSwitcherQuickPanel _panel;

        public static void Open(Rect screenRect)
        {
            // Only one pinned panel at a time
            foreach (var existing in Resources.FindObjectsOfTypeAll<SceneSwitcherPinnedPanelWindow>())
                existing.Close();

            var window = CreateInstance<SceneSwitcherPinnedPanelWindow>();
            window.position = screenRect;
            window.ShowPopup();
        }

        public void CreateGUI()
        {
            _panel = new SceneSwitcherQuickPanel(rootVisualElement, _pinned, close: Close, togglePin: TogglePin);
        }

        private void TogglePin()
        {
            _pinned = !_pinned;
            _panel.SetPinned(_pinned);
        }

        private void OnLostFocus()
        {
            if (!_pinned) Close();
        }
    }
}
