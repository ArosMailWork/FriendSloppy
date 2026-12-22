using System;
using System.Collections.Generic;
using UnityEngine;

namespace FriendSloppy.Voice
{
    /// <summary>
    /// Scene singleton for the voice module: settings, transport, preset list, per-player volume/mute and events.
    /// Add one to your first scene (it is created automatically with defaults if none exists).
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class VoiceChatManager : MonoBehaviour
    {
        static VoiceChatManager instance;
        static bool quitting;

        public static VoiceChatManager Instance
        {
            get
            {
                if (instance == null && !quitting)
                {
                    instance = FindFirstObjectByType<VoiceChatManager>();
                    if (instance == null) new GameObject("VoiceChatManager").AddComponent<VoiceChatManager>();
                }
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; quitting = false; }

        [SerializeField] bool dontDestroyOnLoad = true;
        [Tooltip("Test mode: no network, your own voice is played back (with the selected effect).")]
        [SerializeField] bool offlineLoopback;
        [SerializeField] VoiceSettings settings = new VoiceSettings();
        [Tooltip("Effect presets. Index 0 should be 'no effect'. Empty = built-in Default/Chipmunk/Deep/Radio/Wobble/Robot. " +
                 "The order must be identical on every client.")]
        [SerializeField] List<VoiceFxPreset> presets = new List<VoiceFxPreset>();
        [Tooltip("Duration (s) of an effect that a client requested for itself; 0 = until changed.")]
        [SerializeField] float clientRequestedFxDuration = 5f;

        readonly Dictionary<uint, VoicePlayer> players = new Dictionary<uint, VoicePlayer>();
        readonly Dictionary<uint, float> playerVolumes = new Dictionary<uint, float>();
        readonly HashSet<uint> mutedPlayers = new HashSet<uint>();
        VoiceFxPreset[] builtIns;
        IVoiceTransport transport;
        MirrorVoiceTransport mirrorTransport;

        public VoiceSettings Settings => settings;
        public bool OfflineLoopback => offlineLoopback;
        public float ClientRequestedFxDuration => clientRequestedFxDuration;
        public IVoiceTransport Transport => transport;
        /// <summary>The Mirror transport (null in offline mode). Use it to set a server-side relay filter.</summary>
        public MirrorVoiceTransport MirrorTransport => mirrorTransport;

        /// <summary>Set from your input code while the push-to-talk key is held.</summary>
        public bool PushToTalkHeld { get; set; }

        /// <summary>(speaker netId, isSpeaking). Raised for local and remote speakers.</summary>
        public event Action<uint, bool> SpeakingChanged;

        public int PresetCount => ActivePresets.Count;
        IReadOnlyList<VoiceFxPreset> ActivePresets => presets.Count > 0 ? (IReadOnlyList<VoiceFxPreset>)presets : BuiltIns;
        VoiceFxPreset[] BuiltIns => builtIns ?? (builtIns = VoiceFxPreset.CreateBuiltIns());

        // ---- lifecycle -----------------------------------------------------------------------------------------

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            if (dontDestroyOnLoad) DontDestroyOnLoad(gameObject);

            if (offlineLoopback) transport = new LoopbackVoiceTransport();
            else transport = mirrorTransport = new MirrorVoiceTransport();
            transport.PacketReceived += OnPacket;
        }

        void Update()
        {
            transport.Tick();
            FmodVoicePlayback.SetGroupVolume(settings.masterVoiceVolume);
        }

        void OnApplicationQuit() => quitting = true;

        void OnDestroy()
        {
            if (instance != this) return;
            transport?.Shutdown();
            FmodVoicePlayback.ReleaseGroup();
            instance = null;
        }

        // ---- player registry -----------------------------------------------------------------------------------

        internal void Register(uint netId, VoicePlayer player) => players[netId] = player;

        internal void Unregister(uint netId, VoicePlayer player)
        {
            if (players.TryGetValue(netId, out VoicePlayer p) && p == player) players.Remove(netId);
        }

        void OnPacket(uint speakerNetId, ushort sequence, ArraySegment<byte> payload)
        {
            if (players.TryGetValue(speakerNetId, out VoicePlayer p)) p.ReceivePacket(sequence, payload);
        }

        internal void RaiseSpeakingChanged(uint netId, bool speaking) => SpeakingChanged?.Invoke(netId, speaking);

        // ---- presets -----------------------------------------------------------------------------------------

        public bool IsValidPresetIndex(int index) => index >= 0 && index < PresetCount;

        public VoiceFxPreset GetPreset(int index) => IsValidPresetIndex(index) ? ActivePresets[index] : null;

        public string GetPresetName(int index)
        {
            VoiceFxPreset p = GetPreset(index);
            return p == null ? "" : (string.IsNullOrEmpty(p.displayName) ? p.name : p.displayName);
        }

        // ---- per-player volume / mute --------------------------------------------------------------------------

        /// <summary>Volume multiplier (0..2) for one remote speaker, 1 = unchanged.</summary>
        public void SetPlayerVolume(uint netId, float volume) => playerVolumes[netId] = Mathf.Clamp(volume, 0f, 2f);

        public float GetPlayerVolume(uint netId) => playerVolumes.TryGetValue(netId, out float v) ? v : 1f;

        public void SetPlayerMuted(uint netId, bool muted)
        {
            if (muted) mutedPlayers.Add(netId); else mutedPlayers.Remove(netId);
        }

        public bool IsPlayerMuted(uint netId) => mutedPlayers.Contains(netId);

        internal float GetEffectivePlayerVolume(uint netId) => IsPlayerMuted(netId) ? 0f : GetPlayerVolume(netId);

        // ---- microphone helpers ------------------------------------------------------------------------------

        public static string[] GetMicrophoneDevices() => Microphone.devices;

        public void SetMicrophoneDevice(string device) => settings.microphoneDevice = device ?? "";
    }
}
