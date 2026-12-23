using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FriendSloppy.Input
{
    [Flags]
    public enum InputButton
    {
        None = 0,
        Jump = 1 << 0,
        Crouch = 1 << 1,
        Sprint = 1 << 2,
        Interact = 1 << 3,
        UseItem = 1 << 5,
        ThrowItem = 1 << 6,
        EmoteWheel = 1 << 7,
        Ping = 1 << 8,
        SkipUI = 1 << 9,
        PushToTalk = 1 << 10,
        Grab = 1 << 11
    }

    /// <summary>Latest local input values (not sent over the network).</summary>
    public struct PlayerInputState
    {
        public Vector2 Move;
        public Vector2 Aim;
        public int Scroll;
        public InputButton Buttons;
    }

    /// <summary>
    /// Sits next to PlayerInput (Behavior = Invoke Unity Events) on the player prefab. Each action's
    /// Unity Event is wired to the matching OnXxx method; the receiver keeps a small state and pushes
    /// the (layer-gated) result into the static InputEvents hub that controllers listen to.
    /// </summary>
    [RequireComponent(typeof(PlayerInput))]
    public class PlayerInputReceiver : MonoBehaviour
    {
        private PlayerInput _playerInput;
        private InputActionAsset _registeredActions;
        private InputButton _previousButtons;

        public PlayerInputState State;

        public Vector2 Move => State.Move;
        public Vector2 Aim => State.Aim;
        public int Scroll => State.Scroll;
        public InputButton Buttons => State.Buttons;

        public bool IsPressed(InputButton button) => (State.Buttons & button) != 0;
        public bool WasPressed(InputButton button) => (State.Buttons & button) != 0 && (_previousButtons & button) == 0;
        public bool WasReleased(InputButton button) => (State.Buttons & button) == 0 && (_previousButtons & button) != 0;

        private void Awake() => _playerInput = GetComponent<PlayerInput>();

        private void OnEnable()
        {
            if (_playerInput == null || _playerInput.actions == null || InputReader.Instance == null) return;

            _registeredActions = _playerInput.actions;
            InputReader.Instance.RegisterActions(_registeredActions);
        }

        private void OnDisable()
        {
            if (_registeredActions != null && InputReader.Instance != null)
                InputReader.Instance.UnregisterActions(_registeredActions);

            _registeredActions = null;
            if (InputEvents.IsPushToTalkPressed) InputEvents.UpdatePushToTalk(false); // no release event once disabled
            State = default;
            _previousButtons = InputButton.None;
        }

        private void LateUpdate()
        {
            _previousButtons = State.Buttons;
            State.Scroll = 0;
        }

        private void SetButton(InputButton button, bool isPressed)
        {
            if (isPressed) State.Buttons |= button;
            else State.Buttons &= ~button;
        }

        public void OnMove(InputAction.CallbackContext context)
        {
            if (context.performed) State.Move = context.ReadValue<Vector2>();
            else if (context.canceled) State.Move = Vector2.zero;

            if (InputEvents.ActiveLayer != InputLayer.Default) return;

            if (context.performed) InputEvents.OnMoveEvent?.Invoke(context.ReadValue<Vector2>());
            else if (context.canceled) InputEvents.OnMoveEvent?.Invoke(Vector2.zero);
        }

        public void OnAim(InputAction.CallbackContext context)
        {
            if (context.performed) State.Aim = context.ReadValue<Vector2>();
            else if (context.canceled) State.Aim = Vector2.zero;

            if (InputEvents.ActiveLayer != InputLayer.Default && InputEvents.ActiveLayer != InputLayer.SpawnBox) return;

            if (context.performed) InputEvents.OnAimEvent?.Invoke(context.ReadValue<Vector2>());
            else if (context.canceled) InputEvents.OnAimEvent?.Invoke(Vector2.zero);
        }

        public void OnJump(InputAction.CallbackContext context)
        {
            if (context.performed || context.canceled) SetButton(InputButton.Jump, context.ReadValueAsButton());

            if (InputEvents.ActiveLayer == InputLayer.Default && (context.performed || context.canceled))
                InputEvents.UpdateJump(context.ReadValueAsButton());

            InputEvents.OnAnyInputEvent?.Invoke(context.ReadValueAsButton());
        }

        public void OnCrouch(InputAction.CallbackContext context)
        {
            if (context.performed || context.canceled) SetButton(InputButton.Crouch, context.ReadValueAsButton());

            if (InputEvents.ActiveLayer != InputLayer.Default) return;
            if (context.performed || context.canceled) InputEvents.UpdateCrouch(context.ReadValueAsButton());
        }

        public void OnSprint(InputAction.CallbackContext context)
        {
            if (context.performed || context.canceled) SetButton(InputButton.Sprint, context.ReadValueAsButton());

            if (InputEvents.ActiveLayer != InputLayer.Default) return;
            if (context.performed || context.canceled) InputEvents.UpdateSprint(context.ReadValueAsButton());
        }

        public void OnInteract(InputAction.CallbackContext context)
        {
            if (context.performed || context.canceled) SetButton(InputButton.Interact, context.ReadValueAsButton());

            if ((InputEvents.ActiveLayer == InputLayer.Default || InputEvents.ActiveLayer == InputLayer.SpawnBox) && (context.performed || context.canceled))
                InputEvents.UpdateInteract(context.ReadValueAsButton());

            InputEvents.OnAnyInputEvent?.Invoke(context.ReadValueAsButton());
        }

        public void OnGrab(InputAction.CallbackContext context)
        {
            if (context.performed || context.canceled) SetButton(InputButton.Grab, context.ReadValueAsButton());

            if (InputEvents.ActiveLayer == InputLayer.Default && (context.performed || context.canceled))
                InputEvents.UpdateGrab(context.ReadValueAsButton());

            InputEvents.OnAnyInputEvent?.Invoke(context.ReadValueAsButton());
        }

        public void OnItemSelect(InputAction.CallbackContext context)
        {
            if (InputEvents.ActiveLayer != InputLayer.Default || !context.performed) return;

            switch (context.control.displayName)
            {
                case "1":
                    InputEvents.OnItemSelectEvent?.Invoke(1);
                    break;
                case "2":
                    InputEvents.OnItemSelectEvent?.Invoke(2);
                    break;
                case "3":
                    InputEvents.OnItemSelectEvent?.Invoke(3);
                    break;
            }
        }

        public void OnScroll(InputAction.CallbackContext context)
        {
            if (context.performed) State.Scroll = context.ReadValue<float>() > 0f ? 1 : context.ReadValue<float>() < 0f ? -1 : 0;

            if (InputEvents.ActiveLayer != InputLayer.Default || !context.performed) return;

            float value = context.ReadValue<float>();
            int direction = value > 0f ? 1 : value < 0f ? -1 : 0;
            InputEvents.OnScrollEvent?.Invoke(direction);
        }

        public void OnUseItem(InputAction.CallbackContext context)
        {
            if (context.performed || context.canceled) SetButton(InputButton.UseItem, context.ReadValueAsButton());

            if (InputEvents.ActiveLayer == InputLayer.Default && (context.performed || context.canceled))
                InputEvents.UpdateUseItem(context.ReadValueAsButton());

            InputEvents.OnAnyInputEvent?.Invoke(context.ReadValueAsButton());
        }

        public void OnThrowItem(InputAction.CallbackContext context)
        {
            if (context.performed || context.canceled) SetButton(InputButton.ThrowItem, context.ReadValueAsButton());

            if (InputEvents.ActiveLayer != InputLayer.Default) return;
            if (context.performed || context.canceled) InputEvents.UpdateThrowItem(context.ReadValueAsButton());
        }

        public void OnConsole(InputAction.CallbackContext context)
        {
            if (context.performed) InputEvents.TryInvokeConsole();
        }

        public void OnEscapeMenu(InputAction.CallbackContext context)
        {
            if (context.performed) InputEvents.OnEscapeMenuEvent?.Invoke();
        }

        public void OnEmoteWheel(InputAction.CallbackContext context)
        {
            if (context.performed || context.canceled) SetButton(InputButton.EmoteWheel, context.ReadValueAsButton());

            if (InputEvents.ActiveLayer != InputLayer.Default) return;
            if (context.performed || context.canceled) InputEvents.UpdateEmoteWheel(context.ReadValueAsButton());
        }

        public void OnF1(InputAction.CallbackContext context)
        {
            if (context.performed) InputEvents.TryInvokeF1();
        }

        public void OnF2(InputAction.CallbackContext context)
        {
            if (context.performed) InputEvents.TryInvokeF2();
        }

        public void OnF3(InputAction.CallbackContext context)
        {
            if (context.performed) InputEvents.TryInvokeF3();
        }

        public void OnF4(InputAction.CallbackContext context)
        {
            if (context.performed) InputEvents.TryInvokeF4();
        }

        public void OnPing(InputAction.CallbackContext context)
        {
            if (context.performed || context.canceled) SetButton(InputButton.Ping, context.ReadValueAsButton());

            // The release is always forwarded, so a layer change while the button is held cannot leave it stuck.
            bool isPressed = context.ReadValueAsButton();
            if (isPressed && InputEvents.ActiveLayer != InputLayer.Default) return;
            if (context.performed || context.canceled) InputEvents.UpdatePing(isPressed);
        }

        public void OnSkipUI(InputAction.CallbackContext context)
        {
            if (context.performed || context.canceled) SetButton(InputButton.SkipUI, context.ReadValueAsButton());

            if (InputEvents.ActiveLayer == InputLayer.Cutscene && (context.performed || context.canceled))
                InputEvents.UpdateSkipUI(context.ReadValueAsButton());

            InputEvents.OnAnyInputEvent?.Invoke(context.ReadValueAsButton());
        }

        public void OnPushToTalk(InputAction.CallbackContext context)
        {
            if (context.performed || context.canceled) SetButton(InputButton.PushToTalk, context.ReadValueAsButton());

            // The release is forwarded on any layer, so opening a menu while holding cannot leave the mic stuck open.
            bool released = context.canceled || (context.performed && !context.ReadValueAsButton());
            if (released) InputEvents.UpdatePushToTalk(false);
            if (InputEvents.ActiveLayer != InputLayer.Default) return;
            if (context.performed && !released) InputEvents.UpdatePushToTalk(true);

            InputEvents.OnAnyInputEvent?.Invoke(context.ReadValueAsButton());
        }
    }
}
