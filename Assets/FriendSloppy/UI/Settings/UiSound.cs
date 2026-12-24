// Hover and click sounds of a menu widget, added by the UiKit builders (so every menu has them; nothing to wire).
// Sounds: GameSfx.UiHover / UiClick, 2D. Silent when a menu opens under a resting mouse and while a button is held (drags).
using FriendSloppy.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FriendSloppy.UI.Settings
{
    public class UiSound : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler
    {
        private const float QuietAfterShow = 0.15f; // s: the cursor may jump when a menu unlocks it

        private Selectable _widget;
        private float _shownAt;

        private void Awake() => _widget = GetComponent<Selectable>();

        private void OnEnable() => _shownAt = Time.unscaledTime;

        public void OnPointerEnter(PointerEventData e)
        {
            // No movement = the widget appeared under the mouse; a held button = dragging something across it.
            if (e.delta == Vector2.zero || e.pointerPress != null || Time.unscaledTime - _shownAt < QuietAfterShow) return;
            Play(GameSfx.UiHover);
        }

        // On press, not on value change: dragging a slider clicks once.
        public void OnPointerDown(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) Play(GameSfx.UiClick);
        }

        private void Play(string sound)
        {
            if (_widget == null || _widget.IsInteractable()) GameSfx.PlayUi(sound);
        }
    }
}
