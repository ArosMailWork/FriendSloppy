using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FriendSloppy.Input
{
    [CreateAssetMenu(fileName = "New InputReader", menuName = "InputReader")]
    public class InputReader : ScriptableObject
    {
        private const string BindingOverridesPlayerPrefsKey = "input.bindingOverrides";

        //private InputActions _inputActions;
        private InputActionRebindingExtensions.RebindingOperation _rebindOperation;

        public static InputReader Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod]
        private static void InitializeInputReader() => Resources.Load<InputReader>("InputReader");

        private void OnEnable()
        {
            Instance = this;
            //if (_inputActions != null) return;

            //_inputActions = new InputActions();
            LoadBindingOverrides();
            //_inputActions.Player.SetCallbacks(this);
            //_inputActions.Player.Enable();
        }

        private void OnDisable()
        {
            CancelCurrentRebind();
            //_inputActions?.Player.Disable();
            if (Instance == this) Instance = null;
        }

        ~InputReader()
        {
            CancelCurrentRebind();
            //_inputActions?.Dispose();
        }

        public string GetBindingDisplayName(string actionName, int bindingIndex)
        {
            if (!TryGetAction(actionName, out InputAction action) || bindingIndex < 0 || bindingIndex >= action.bindings.Count)
                return "Unassigned";

            return action.GetBindingDisplayString(bindingIndex, InputBinding.DisplayStringOptions.DontUseShortDisplayNames);
        }

        public string GetBindingEffectivePath(string actionName, int bindingIndex)
        {
            if (!TryGetAction(actionName, out InputAction action) || bindingIndex < 0 || bindingIndex >= action.bindings.Count)
                return string.Empty;

            return action.bindings[bindingIndex].effectivePath;
        }

        public bool ApplyBindingOverride(string actionName, int bindingIndex, string overridePath)
        {
            if (!TryGetAction(actionName, out InputAction action) || bindingIndex < 0 || bindingIndex >= action.bindings.Count)
                return false;

            action.ApplyBindingOverride(bindingIndex, overridePath);
            SaveBindingOverrides();
            return true;
        }

        public bool ResetBindingOverride(string actionName, int bindingIndex)
        {
            if (!TryGetAction(actionName, out InputAction action) || bindingIndex < 0 || bindingIndex >= action.bindings.Count)
                return false;

            action.RemoveBindingOverride(bindingIndex);
            SaveBindingOverrides();
            return true;
        }

        public bool StartInteractiveRebind(string actionName, int bindingIndex, Action<string> onComplete, Action onCancelled = null)
        {
            if (!TryGetAction(actionName, out InputAction action) || bindingIndex < 0 || bindingIndex >= action.bindings.Count)
                return false;

            if (action.bindings[bindingIndex].isComposite) return false;

            CancelCurrentRebind();
            //_inputActions.Player.Disable();

            _rebindOperation = action.PerformInteractiveRebinding(bindingIndex)
                .WithCancelingThrough("<Keyboard>/escape")
                .OnComplete(_ =>
                {
                    SaveBindingOverrides();
                    string displayName = GetBindingDisplayName(actionName, bindingIndex);
                    FinishRebindOperation();
                    onComplete?.Invoke(displayName);
                })
                .OnCancel(_ =>
                {
                    FinishRebindOperation();
                    onCancelled?.Invoke();
                });

            _rebindOperation.Start();
            return true;
        }

        private void FinishRebindOperation()
        {
            _rebindOperation?.Dispose();
            _rebindOperation = null;
            //_inputActions?.Player.Enable();
        }

        private void CancelCurrentRebind()
        {
            if (_rebindOperation == null) return;

            _rebindOperation.Cancel();
            _rebindOperation.Dispose();
            _rebindOperation = null;
        }

        private bool TryGetAction(string actionName, out InputAction action)
        {
            action = null;
            //if (_inputActions == null || string.IsNullOrWhiteSpace(actionName)) return false;
            if (string.IsNullOrWhiteSpace(actionName)) return false;

            //action = _inputActions.asset.FindAction(actionName, false);
            return action != null;
        }

        private void LoadBindingOverrides()
        {
            string overrides = PlayerPrefs.GetString(BindingOverridesPlayerPrefsKey, string.Empty);
            if (string.IsNullOrWhiteSpace(overrides)) return;

            //_inputActions.asset.LoadBindingOverridesFromJson(overrides, true);
        }

        private void SaveBindingOverrides()
        {
            //PlayerPrefs.SetString(BindingOverridesPlayerPrefsKey, _inputActions.asset.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
        }

        public void OnMove(InputAction.CallbackContext context)
        {
            if (InputEvents.ActiveLayer != InputLayer.Default) return;

            if (context.performed) InputEvents.OnMoveEvent?.Invoke(context.ReadValue<Vector2>());
            else if (context.canceled) InputEvents.OnMoveEvent?.Invoke(Vector2.zero);
        }

        public void OnAim(InputAction.CallbackContext context)
        {
            if (InputEvents.ActiveLayer != InputLayer.Default && InputEvents.ActiveLayer != InputLayer.SpawnBox) return;

            if (context.performed) InputEvents.OnAimEvent?.Invoke(context.ReadValue<Vector2>());
            else if (context.canceled) InputEvents.OnAimEvent?.Invoke(Vector2.zero);
        }

        public void OnJump(InputAction.CallbackContext context)
        {
            if (InputEvents.ActiveLayer == InputLayer.Default && (context.performed || context.canceled))
                InputEvents.UpdateJump(context.ReadValueAsButton());

            InputEvents.OnAnyInputEvent?.Invoke(context.ReadValueAsButton());
        }

        public void OnCrouch(InputAction.CallbackContext context)
        {
            if (InputEvents.ActiveLayer != InputLayer.Default) return;
            if (context.performed || context.canceled) InputEvents.UpdateCrouch(context.ReadValueAsButton());
        }

        public void OnSprint(InputAction.CallbackContext context)
        {
            if (InputEvents.ActiveLayer != InputLayer.Default) return;
            if (context.performed || context.canceled) InputEvents.UpdateSprint(context.ReadValueAsButton());
        }

        public void OnInteract(InputAction.CallbackContext context)
        {
            if ((InputEvents.ActiveLayer == InputLayer.Default || InputEvents.ActiveLayer == InputLayer.SpawnBox) && (context.performed || context.canceled))
                InputEvents.UpdateInteract(context.ReadValueAsButton());

            InputEvents.OnAnyInputEvent?.Invoke(context.ReadValueAsButton());
        }

        public void OnZoom(InputAction.CallbackContext context)
        {
            if (InputEvents.ActiveLayer == InputLayer.Default && (context.performed || context.canceled))
                InputEvents.UpdateZoom(context.ReadValueAsButton());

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
            if (InputEvents.ActiveLayer != InputLayer.Default || !context.performed) return;

            float value = context.ReadValue<float>();
            int direction = value > 0f ? 1 : value < 0f ? -1 : 0;
            InputEvents.OnScrollEvent?.Invoke(direction);
        }

        public void OnUseItem(InputAction.CallbackContext context)
        {
            if (InputEvents.ActiveLayer == InputLayer.Default && (context.performed || context.canceled))
                InputEvents.UpdateUseItem(context.ReadValueAsButton());

            InputEvents.OnAnyInputEvent?.Invoke(context.ReadValueAsButton());
        }

        public void OnThrowItem(InputAction.CallbackContext context)
        {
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
            if (InputEvents.ActiveLayer != InputLayer.Default) return;
            if (context.performed) InputEvents.UpdatePing(context.ReadValueAsButton());
        }

        public void OnSkipUI(InputAction.CallbackContext context)
        {
            if (InputEvents.ActiveLayer == InputLayer.Cutscene && (context.performed || context.canceled))
                InputEvents.UpdateSkipUI(context.ReadValueAsButton());

            InputEvents.OnAnyInputEvent?.Invoke(context.ReadValueAsButton());
        }

        public void OnPushToTalk(InputAction.CallbackContext context)
        {
            if (InputEvents.ActiveLayer != InputLayer.Default) return;
            if (context.performed || context.canceled) InputEvents.UpdatePushToTalk(context.ReadValueAsButton());

            InputEvents.OnAnyInputEvent?.Invoke(context.ReadValueAsButton());
        }
    }
}