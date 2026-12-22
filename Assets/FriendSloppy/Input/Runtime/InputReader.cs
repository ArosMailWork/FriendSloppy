using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FriendSloppy.Input
{
    /// <summary>One binding of an action, as listed by <see cref="InputReader.EnumerateBindings"/>.</summary>
    public readonly struct BindingInfo
    {
        public readonly string ActionName, PartName, Groups;
        public readonly int Index;
        public readonly bool IsComposite, IsPartOfComposite;

        public BindingInfo(string actionName, int index, string partName, string groups, bool isComposite, bool isPartOfComposite)
        {
            ActionName = actionName; Index = index; PartName = partName; Groups = groups ?? string.Empty;
            IsComposite = isComposite; IsPartOfComposite = isPartOfComposite;
        }
    }

    [CreateAssetMenu(fileName = "New InputReader", menuName = "InputReader")]
    public class InputReader : ScriptableObject
    {
        private const string BindingOverridesPlayerPrefsKey = "input.bindingOverrides";

        [SerializeField] private InputActionAsset defaultActions;

        private InputActionAsset _registeredActions;
        private InputActionAsset _fallbackActions;
        private InputActionRebindingExtensions.RebindingOperation _rebindOperation;

        public static InputReader Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod]
        private static void InitializeInputReader() => Resources.Load<InputReader>("InputReader");

        private void OnEnable()
        {
            Instance = this;
        }

        private void OnDisable()
        {
            CancelCurrentRebind();
            _registeredActions = null;
            if (_fallbackActions != null) Destroy(_fallbackActions);
            _fallbackActions = null;
            if (Instance == this) Instance = null;
        }

        /// <summary>Called by PlayerInputReceiver: rebinding then works on the asset instance PlayerInput really uses.</summary>
        public void RegisterActions(InputActionAsset actions)
        {
            if (actions == null) return;

            CancelCurrentRebind();
            _registeredActions = actions;
            LoadBindingOverrides(actions);
        }

        public void UnregisterActions(InputActionAsset actions)
        {
            if (_registeredActions != actions) return;

            CancelCurrentRebind();
            _registeredActions = null;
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

        /// <summary>Removes every binding override (all actions) and saves.</summary>
        public void ResetAllBindingOverrides()
        {
            InputActionAsset asset = ActiveActions;
            if (asset == null) return;

            asset.RemoveAllBindingOverrides();
            SaveBindingOverrides();
        }

        /// <summary>Bindings of one action map in file order (composite parents included), for building rebind menus.</summary>
        public System.Collections.Generic.IEnumerable<BindingInfo> EnumerateBindings(string mapName)
        {
            InputActionAsset asset = ActiveActions;
            InputActionMap map = asset != null ? asset.FindActionMap(mapName, false) : null;
            if (map == null) yield break;

            foreach (InputAction action in map.actions)
            {
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    InputBinding b = action.bindings[i];
                    yield return new BindingInfo(action.name, i, b.name, b.groups, b.isComposite, b.isPartOfComposite);
                }
            }
        }

        public bool StartInteractiveRebind(string actionName, int bindingIndex, Action<string> onComplete, Action onCancelled = null)
        {
            if (!TryGetAction(actionName, out InputAction action) || bindingIndex < 0 || bindingIndex >= action.bindings.Count)
                return false;

            if (action.bindings[bindingIndex].isComposite) return false;

            CancelCurrentRebind();

            // An action must be disabled while it is rebound; remember the map to re-enable it afterwards.
            InputActionMap map = action.actionMap;
            bool mapWasEnabled = map != null && map.enabled;
            if (mapWasEnabled) map.Disable();

            _rebindOperation = action.PerformInteractiveRebinding(bindingIndex)
                .WithCancelingThrough("<Keyboard>/escape")
                .OnComplete(_ =>
                {
                    SaveBindingOverrides();
                    string displayName = GetBindingDisplayName(actionName, bindingIndex);
                    FinishRebindOperation(map, mapWasEnabled);
                    onComplete?.Invoke(displayName);
                })
                .OnCancel(_ =>
                {
                    FinishRebindOperation(map, mapWasEnabled);
                    onCancelled?.Invoke();
                });

            _rebindOperation.Start();
            return true;
        }

        private void FinishRebindOperation(InputActionMap map, bool reEnable)
        {
            _rebindOperation?.Dispose();
            _rebindOperation = null;
            if (reEnable) map.Enable();
        }

        private void CancelCurrentRebind()
        {
            if (_rebindOperation == null) return;

            // Cancel() fires OnCancel, which re-enables the map and disposes the operation.
            _rebindOperation?.Cancel();
            _rebindOperation = null;
        }

        private InputActionAsset ActiveActions
        {
            get
            {
                if (_registeredActions != null) return _registeredActions;
                if (_fallbackActions == null && defaultActions != null)
                {
                    _fallbackActions = Instantiate(defaultActions);
                    LoadBindingOverrides(_fallbackActions);
                }

                return _fallbackActions;
            }
        }

        private bool TryGetAction(string actionName, out InputAction action)
        {
            action = null;
            InputActionAsset asset = ActiveActions;
            if (asset == null || string.IsNullOrWhiteSpace(actionName)) return false;

            action = asset.FindAction(actionName, false);
            return action != null;
        }

        private static void LoadBindingOverrides(InputActionAsset asset)
        {
            string overrides = PlayerPrefs.GetString(BindingOverridesPlayerPrefsKey, string.Empty);
            if (string.IsNullOrWhiteSpace(overrides)) return;

            asset.LoadBindingOverridesFromJson(overrides, true);
        }

        private void SaveBindingOverrides()
        {
            InputActionAsset asset = ActiveActions;
            if (asset == null) return;

            PlayerPrefs.SetString(BindingOverridesPlayerPrefsKey, asset.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
        }
    }
}
