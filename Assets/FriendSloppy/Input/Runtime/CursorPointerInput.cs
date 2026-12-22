using UnityEngine;
using UnityEngine.InputSystem;

namespace FriendSloppy.Input
{
    public static class CursorPointerInput
    {
        public static Vector2 ScreenPosition
        {
            get
            {
                if (Mouse.current != null) return Mouse.current.position.ReadValue();
                if (Pointer.current != null) return Pointer.current.position.ReadValue();
                return Vector2.zero;
            }
        }

        public static Vector3 ScreenPosition3D => new Vector3(ScreenPosition.x, ScreenPosition.y, 0f);

        public static bool LeftClickPressedThisFrame => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

        public static Vector2 MouseDelta => Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;

        public static Vector2 GamepadStick => Gamepad.current != null ? Gamepad.current.leftStick.ReadValue() : Vector2.zero;

        public static bool GamepadStickMoved => GamepadStick.sqrMagnitude > 0.0001f;
    }
}