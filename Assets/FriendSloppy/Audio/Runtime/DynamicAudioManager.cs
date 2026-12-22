using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FMOD.Studio;
using UnityEngine;

namespace FriendSloppy.Audio
{
    /// <summary>
    /// Discovers every FMOD bus in the loaded banks and exposes volume/mute by friendly name
    /// (last path segment, "Master" for the root bus). Self-installing singleton; place one in the first scene.
    /// </summary>
    public class DynamicAudioManager : MonoBehaviour
    {
        public static DynamicAudioManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        // Nobody places this in a scene, so create it once the first scene is loaded.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureExists()
        {
            if (Instance == null) new GameObject("DynamicAudioManager").AddComponent<DynamicAudioManager>();
        }

        private readonly Dictionary<string, Bus> _buses = new Dictionary<string, Bus>();

        [Header("Runtime Bus Information")]
        [Tooltip("Populated automatically at runtime, for viewing/debugging only.")]
        public List<BusConfig> busConfigurations = new List<BusConfig>();

        [Serializable]
        public class BusConfig
        {
            public string FriendlyName;
            public string FMODPath;
            [Range(0f, 1f)] public float Volume = 1f;
            public bool Muted;
        }

        /// <summary>True once bus discovery finished (every bus was reset to volume 1).</summary>
        public bool BusesReady { get; private set; }

        /// <summary>Raised after discovery; apply saved volumes here (discovery resets them to 1).</summary>
        public event Action BusesDiscovered;

        /// <summary>Friendly names of all discovered buses ("Master" = root).</summary>
        public IEnumerable<string> BusNames => _useCoreMaster ? _buses.Keys.Append("Master") : _buses.Keys;

        private FMOD.ChannelGroup _coreMaster;
        private bool _useCoreMaster;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            StartCoroutine(DiscoverBuses());
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private IEnumerator DiscoverBuses()
        {
            // Touching CoreSystem creates + initialises the FMOD RuntimeManager; IsInitialized alone stays false until something does.
            FMOD.System core = FMODUnity.RuntimeManager.CoreSystem;
            while (!FMODUnity.RuntimeManager.IsInitialized) yield return null;

            _buses.Clear();
            busConfigurations.Clear();

            FMODUnity.RuntimeManager.StudioSystem.getBankList(out Bank[] banks);
            foreach (Bank bank in banks)
            {
                bank.getBusList(out Bus[] busesInBank);
                foreach (Bus bus in busesInBank)
                {
                    if (!bus.isValid()) continue;

                    bus.getPath(out string path);
                    string friendlyName = path == "bus:/" ? "Master" : path.Substring(path.LastIndexOf('/') + 1);

                    // A bus can appear in several banks.
                    if (!_buses.TryAdd(friendlyName, bus)) continue;

                    busConfigurations.Add(new BusConfig { FriendlyName = friendlyName, FMODPath = path });
                    bus.setVolume(1f);
                }
            }

            // No banks loaded (no FMOD project yet): Master falls back to the core master channel group so volume still works.
            if (!_buses.ContainsKey("Master") && core.getMasterChannelGroup(out _coreMaster) == FMOD.RESULT.OK)
            {
                _useCoreMaster = true;
                busConfigurations.Add(new BusConfig { FriendlyName = "Master", FMODPath = "core:/master" });
            }

            BusesReady = true;
            BusesDiscovered?.Invoke();
        }

        public bool SetBusVolume(string busName, float volume)
        {
            if (_useCoreMaster && busName == "Master")
            {
                _coreMaster.setVolume(volume);
                SetConfig(busName, volume, null);
                return true;
            }

            if (!TryGetBus(busName, out Bus bus)) return false;

            bus.setVolume(volume);
            BusConfig config = FindConfig(busName);
            if (config != null) config.Volume = volume;
            return true;
        }

        /// <summary>Returns the bus volume, or -1 when the bus is unknown.</summary>
        public float GetBusVolume(string busName)
        {
            if (_useCoreMaster && busName == "Master")
            {
                _coreMaster.getVolume(out float master);
                return master;
            }

            if (!TryGetBus(busName, out Bus bus)) return -1f;

            bus.getVolume(out float volume);
            return volume;
        }

        public bool SetBusMute(string busName, bool muted)
        {
            if (_useCoreMaster && busName == "Master")
            {
                _coreMaster.setMute(muted);
                SetConfig(busName, null, muted);
                return true;
            }

            if (!TryGetBus(busName, out Bus bus)) return false;

            bus.setMute(muted);
            BusConfig config = FindConfig(busName);
            if (config != null) config.Muted = muted;
            return true;
        }

        private bool TryGetBus(string busName, out Bus bus)
        {
            if (_buses.TryGetValue(busName, out bus) && bus.isValid()) return true;

            Debug.LogError($"DynamicAudioManager: bus '{busName}' not found or invalid.");
            return false;
        }

        private void SetConfig(string busName, float? volume, bool? muted)
        {
            BusConfig config = FindConfig(busName);
            if (config == null) return;

            if (volume.HasValue) config.Volume = volume.Value;
            if (muted.HasValue) config.Muted = muted.Value;
        }

        private BusConfig FindConfig(string busName)
        {
            foreach (BusConfig config in busConfigurations)
            {
                if (config.FriendlyName == busName) return config;
            }

            return null;
        }
    }
}
