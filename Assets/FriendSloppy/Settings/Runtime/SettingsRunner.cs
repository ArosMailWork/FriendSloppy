// Tiny persistent MonoBehaviour so static groups can poll ("is X ready yet?") and react to window focus. Created on first use.
using System;
using UnityEngine;

namespace FriendSloppy.Settings
{
    internal sealed class SettingsRunner : MonoBehaviour
    {
        private static SettingsRunner _instance;

        public static event Action Tick;
        public static event Action<bool> FocusChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _instance = null; Tick = null; FocusChanged = null; }

        /// <summary>Creates the runner if missing; call before subscribing.</summary>
        public static void Ensure()
        {
            if (_instance != null) return;

            var go = new GameObject("SettingsRunner") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<SettingsRunner>();
        }

        private void Update() => Tick?.Invoke();
        private void OnApplicationFocus(bool focus) => FocusChanged?.Invoke(focus);
    }
}
