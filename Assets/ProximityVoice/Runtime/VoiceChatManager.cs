using System;
using System.Linq;
using System.Collections.Generic;
using Adrenak.BRW;
using Adrenak.UniVoice;
using Adrenak.UniVoice.Inputs;
using Adrenak.UniVoice.Networks;
using Mirror;
using UnityEngine;

namespace ProximityVoice
{
    /// <summary>
    /// Scene singleton that sets up UniVoice for Mirror (same wiring as UniVoice's UniVoiceMirrorSetupSample) and plays
    /// every remote peer through FMOD with our FX presets.
    /// Needs a Mirror <see cref="NetworkManager"/> in the scene; the UniVoice session is created on the first frame
    /// after <c>NetworkManager.singleton</c> exists. Add one to your first scene (auto-created if missing).
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class VoiceChatManager : MonoBehaviour
    {
        const string TAG = "[VoiceChatManager]";
        const float LogInterval = 10f;      // seconds between two repeats of the same [Voice] line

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

        /// <summary>The existing manager or null; unlike <see cref="Instance"/> it never creates one.</summary>
        public static VoiceChatManager Current => instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; quitting = false; }

        [SerializeField] bool dontDestroyOnLoad = true;
        [SerializeField] VoiceSettings settings = new VoiceSettings();
        [Tooltip("Effect presets. Index 0 should be 'no effect'. Empty = built-in Default/Chipmunk/Deep/Radio/Wobble/Robot. " +
                 "The order must be identical on every client.")]
        [SerializeField] List<VoiceFxPreset> presets = new List<VoiceFxPreset>();
        [Tooltip("Duration (s) of an effect that a client requested for itself; 0 = until changed.")]
        [SerializeField] float clientRequestedFxDuration = 5f;

        // peer id = Mirror connection id (UniVoice's MirrorClient/MirrorServer use IAudioClient<int>)
        readonly Dictionary<int, VoicePlayer> players = new Dictionary<int, VoicePlayer>();
        readonly Dictionary<int, FmodVoiceOutput> outputs = new Dictionary<int, FmodVoiceOutput>();
        readonly Dictionary<int, float> peerVolumes = new Dictionary<int, float>();
        readonly SpeakingProbeFilter probe = new SpeakingProbeFilter();
        LevelGateFilter gate;
        readonly VoiceCaptureChain chain = new VoiceCaptureChain();
        VoiceCodec.EncodeFilter encoder, selfEncoder;
        VoiceFxPreset[] builtIns;
        VoiceMicInput micInput;
        bool wasLocalSpeaking;
        readonly TalkGate talk = new TalkGate();
        float micTarget, lastMicFrame = -999f, nextMicCheck;

        public VoiceSettings Settings => settings;
        public float ClientRequestedFxDuration => clientRequestedFxDuration;

        /// <summary>UniVoice objects, null until <see cref="IsReady"/>. Use them for anything this class does not wrap.</summary>
        public IAudioServer<int> AudioServer { get; private set; }
        public IAudioClient<int> Client { get; private set; }
        public ClientSession<int> Session { get; private set; }
        public bool IsReady => Session != null;

        /// <summary>This client's UniVoice peer id (Mirror connection id), -1 when not joined.</summary>
        public int LocalPeerId => Client != null ? Client.ID : -1;

        /// <summary>Set from your input code: is the voice key held. What a press does depends on the talk mode.</summary>
        public bool PushToTalkHeld
        {
            get => talk.KeyHeld;
            set { talk.Mode = settings.inputMode; talk.KeyHeld = value; }
        }

        /// <summary>True when your voice may be sent: a microphone is recording, not muted, and the talk mode says open.</summary>
        public bool IsMicOpen => micInput != null && !settings.muteSelf && talk.IsOpen;

        FmodVoicePlayback self;

        /// <summary>Play your own voice back to yourself as others hear it (processed and through the codec; 2D, in every
        /// talk mode, no lobby needed). Local only: nothing is sent because of it.</summary>
        public bool HearSelf
        {
            get => self != null;
            set
            {
                if (value == HearSelf) return;
                if (value)
                {
                    self = new FmodVoicePlayback(ownVoice: true);
                    selfEncoder = new VoiceCodec.EncodeFilter();
                }
                else { self.Dispose(); self = null; selfEncoder = null; }
            }
        }

        /// <summary>Smoothed loudness (0..1) of the local microphone after processing. Updates even while the mic is closed.</summary>
        public float MicLevel { get; private set; }

        /// <summary>(peerId, isSpeaking). Raised for remote peers and for the local peer (id = <see cref="LocalPeerId"/>).</summary>
        public event Action<int, bool> SpeakingChanged;

        public bool IsLocalSpeaking => probe.IsTransmitting;
        public bool IsPeerSpeaking(int peerId) => outputs.TryGetValue(peerId, out FmodVoiceOutput o) && o.IsSpeaking;
        /// <summary>Loudness 0..1 of a remote peer's voice (see <see cref="FmodVoicePlayback.Level"/>).</summary>
        public float GetPeerLevel(int peerId) => outputs.TryGetValue(peerId, out FmodVoiceOutput o) ? o.Playback.Level : 0f;

        public int PresetCount => ActivePresets.Count;
        IReadOnlyList<VoiceFxPreset> ActivePresets => presets.Count > 0 ? (IReadOnlyList<VoiceFxPreset>)presets : BuiltIns;
        VoiceFxPreset[] BuiltIns => builtIns ?? (builtIns = VoiceFxPreset.CreateBuiltIns());

        // ---- lifecycle -----------------------------------------------------------------------------------------

        const float HostGreetDelay = 0.5f; // seconds before the host client is greeted again
        float hostGreetAt;

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            if (dontDestroyOnLoad) DontDestroyOnLoad(gameObject);
        }

        void Update()
        {
            if (Session == null)
            {
                // MirrorModeObserver (inside UniVoice) dereferences NetworkManager.singleton every frame.
                if (NetworkManager.singleton != null) Setup();
                return;
            }

            if (Time.unscaledTime >= nextMicCheck) RefreshMicrophone(); // selected device unplugged / plugged back
            GreetHostClient();
            ApplyChainSettings();
            micInput?.Poll();
            talk.Mode = settings.inputMode;
            // No frames for a while (device gone): let the meter fall to zero.
            float target = Time.unscaledTime - lastMicFrame < 0.2f ? micTarget : 0f;
            MicLevel = MicLevelMeter.Smooth(MicLevel, target, Time.unscaledDeltaTime);
            FmodVoicePlayback.SetGroupVolume(settings.masterVoiceVolume);

            foreach (KeyValuePair<int, FmodVoiceOutput> kv in outputs) TickOutput(kv.Key, kv.Value);
            self?.Tick(null, 1f, true);

            bool localSpeaking = probe.IsTransmitting;
            if (localSpeaking != wasLocalSpeaking)
            {
                wasLocalSpeaking = localSpeaking;
                SpeakingChanged?.Invoke(LocalPeerId, localSpeaking);
            }
        }

        // UniVoice greets the host's own client once, 100 ms after hosting starts. Hosting from the menu loads the online
        // scene first, so that client does not exist yet, the greeting is dropped and the host has no voice id: it never sends.
        void GreetHostClient()
        {
            NetworkConnectionToClient host = NetworkServer.localConnection;
            if (host == null || !NetworkClient.isConnected || Client.ID != -1 || !AudioServer.ClientIDs.Contains(host.connectionId))
            {
                hostGreetAt = 0f;
                return;
            }

            // Give UniVoice's own greeting time to arrive first: two greetings would add every peer twice.
            if (hostGreetAt > 0f && Time.unscaledTime >= hostGreetAt)
            {
                int[] others = AudioServer.ClientIDs.Where(id => id != host.connectionId).ToArray();
                var greeting = new BytesWriter().WriteString(MirrorMessageTags.PEER_INIT).WriteInt(host.connectionId).WriteIntArray(others);
                host.Send(new MirrorMessage { data = greeting.Bytes });
                hostGreetAt = 0f;
            }

            if (hostGreetAt <= 0f) hostGreetAt = Time.unscaledTime + HostGreetDelay;
        }

        void TickOutput(int peerId, FmodVoiceOutput output)
        {
            players.TryGetValue(peerId, out VoicePlayer player);
            if (player != output.BoundPlayer)
            {
                output.BoundPlayer = player;
                output.AppliedFxIndex = -1;
                if (player != null) output.Playback.SetDistances(player.MinDistance, player.MaxDistance, player.Falloff);
            }

            if (player != null && output.AppliedFxIndex != player.FxPresetIndex)
            {
                output.AppliedFxIndex = player.FxPresetIndex;
                output.Playback.SetFx(GetPreset(player.FxPresetIndex), player.FxFadeSeconds);
            }

            bool global = player != null && player.IsGlobalVoice;
            float boost = player != null ? Mathf.Pow(10f, player.VoiceGainDb / 20f) : 1f;
            output.Playback.Tick(player != null ? player.Anchor : null, GetPeerVolume(peerId) * boost, global);

            bool speaking = output.IsSpeaking;
            if (speaking) LogPlayback(peerId, output, player, global);
            if (speaking != output.WasSpeaking)
            {
                output.WasSpeaking = speaking;
                SpeakingChanged?.Invoke(peerId, speaking);
            }
        }

        // Diagnostics for tester logs: what was received and whether it can be heard. No voice content.
        void LogPlayback(int peerId, FmodVoiceOutput output, VoicePlayer player, bool global)
        {
            if (!output.LoggedReceive)
            {
                output.LoggedReceive = true;
                Debug.Log($"[Voice] receiving audio from peer {peerId}");
            }

            int listeners = 0;
            if (FmodVoicePlayback.IsFmodReady) FMODUnity.RuntimeManager.CoreSystem.get3DNumListeners(out listeners);
            string problem = !FmodVoicePlayback.IsFmodReady ? "FMOD is not initialised"
                : !global && player == null ? "no player object for this peer"
                : !global && FMODUnity.StudioListener.ListenerCount == 0 ? "no FMOD listener in the scene"
                : listeners == 0 ? "FMOD has no listener" : null;
            if (problem != null)
            {
                if (Time.unscaledTime < output.NextWarning) return;
                output.NextWarning = Time.unscaledTime + LogInterval;
                Debug.LogWarning($"[Voice] audio from peer {peerId} cannot be heard: {problem}.");
                return;
            }

            if (output.LoggedPlayback || !output.Playback.IsPlaying) return;
            output.LoggedPlayback = true;
            string where = global ? "2D" : DistanceToListener(player.Anchor.position);
            Debug.Log($"[Voice] playing peer {peerId}: {where}, volume {settings.masterVoiceVolume * GetPeerVolume(peerId):0.00}");
        }

        static string DistanceToListener(Vector3 position)
        {
            FMODUnity.RuntimeManager.CoreSystem.get3DListenerAttributes(0, out FMOD.VECTOR p, out _, out _, out _);
            return $"{Vector3.Distance(position, new Vector3(p.x, p.y, p.z)):0.0} m away";
        }

        void OnApplicationQuit() => quitting = true;

        void OnDestroy()
        {
            if (instance != this) return;
            instance = null;
            HearSelf = false;
            foreach (FmodVoiceOutput o in outputs.Values) o.Dispose();
            outputs.Clear();
            micInput?.Dispose(); // the recording would otherwise survive leaving Play mode
            try { Session?.Dispose(); } catch (Exception e) { Debug.LogException(e); }
            // When Play stops NetworkManager can be destroyed first. UniVoice's MirrorServer.Dispose removes its mode listener and
            // message handler, then throws on NetworkManager.singleton.transport: the transport is gone too, so nothing is left to release.
            try { AudioServer?.Dispose(); }
            catch (NullReferenceException) when (NetworkManager.singleton == null) { }
            catch (Exception e) { Debug.LogException(e); }
            Session = null; Client = null; AudioServer = null;
            FmodVoicePlayback.ReleaseGroup();
        }

        // ---- UniVoice setup (mirrors UniVoiceMirrorSetupSample.cs) ---------------------------------------------

        void Setup()
        {
            // Created on every build (also dedicated server): the server part only reacts in server mode,
            // the client part only in client mode.
            AudioServer = new MirrorServer();
            var client = new MirrorClient();
            Client = client;
            probe.Client = client;

            Session = new ClientSession<int>(client, CreateInput(), new FmodVoiceOutput.Factory());
            ApplyInputSettings();

            // Subscribed after ClientSession's own handlers, so Session.PeerOutputs already holds the new output.
            client.OnPeerJoined += OnPeerJoined;
            client.OnPeerLeft += OnPeerLeft;
            client.OnLeft += OnLeft;
            Debug.Log($"{TAG} UniVoice ready (Mirror).");
        }

        IAudioInput CreateInput()
        {
            micInput = null;
            string wanted = EffectiveDeviceName();
            if (wanted.Length == 0)
            {
                Debug.LogWarning($"{TAG} No microphone found: you can hear others but not talk.");
                return new EmptyAudioInput();
            }
            micInput = new VoiceMicInput(wanted, chain);
            micInput.Processed += OnMicFrame; // also while the session input is closed
            ApplyChainSettings();
            Debug.Log($"[Voice] mic \"{wanted}\": {micInput.Frequency} Hz, {micInput.Channels} channel(s); send {VoiceCodec.SampleRate} Hz " +
                      $"{VoiceCodec.Bitrate / 1000} kbit/s, noise suppression {OnOff(settings.noiseSuppression)}, echo cancellation {OnOff(settings.echoCancellation)}, auto volume {OnOff(settings.autoVolume)}");
            probe.LogNextSend();
            return micInput;
        }

        static string OnOff(bool value) => value ? "on" : "off";

        void ApplyChainSettings()
        {
            chain.NoiseSuppression = settings.noiseSuppression;
            chain.AutoVolume = settings.autoVolume;
            chain.EchoCancellation = settings.echoCancellation;
            chain.Trim = settings.inputGain;
        }

        /// <summary>The selected device if it is plugged in, else the first one; "" without any microphone.</summary>
        string EffectiveDeviceName()
        {
            string[] names = Microphone.devices;
            if (names.Length == 0) return "";
            return Array.IndexOf(names, settings.microphoneDevice) >= 0 ? settings.microphoneDevice : names[0];
        }

        /// <summary>Restarts capture only when the device that should be recording is not the current one.</summary>
        void RefreshMicrophone()
        {
            nextMicCheck = Time.unscaledTime + 1f;
            if (Session == null || EffectiveDeviceName() == (micInput != null ? micInput.Device : "")) return;
            micInput?.Dispose();
            Session.Input = CreateInput();
        }

        void OnMicFrame(float[] frame)
        {
            micTarget = MicLevelMeter.Loudness(frame);
            lastMicFrame = Time.unscaledTime;
            if (self == null) return;
            var bytes = new byte[frame.Length * sizeof(float)];
            Buffer.BlockCopy(frame, 0, bytes, 0, bytes.Length);
            AudioFrame sent = selfEncoder.Run(new AudioFrame
            {
                timestamp = DateTime.UtcNow.Ticks, frequency = VoiceCodec.SampleRate, channelCount = 1, samples = bytes,
            });
            self.Feed(sent.timestamp, sent.samples);
        }

        /// <summary>Rebuilds the send filter chain: [level gate] -> speaking probe -> Opus encode. Call after changing settings.</summary>
        public void ApplyInputSettings()
        {
            talk.Mode = settings.inputMode;
            ApplyChainSettings();
            if (Session == null) return;

            List<IAudioFilter> filters = Session.InputFilters;
            filters.Clear();
            filters.Add(new TalkFilter(() => IsMicOpen));
            if (settings.inputMode == VoiceInputMode.VoiceActivation)
                filters.Add(gate ??= new LevelGateFilter(() => settings.openMicThreshold, () => chain.VoiceProbability));
            filters.Add(probe);
            filters.Add(encoder ??= new VoiceCodec.EncodeFilter());
        }

        void OnPeerJoined(int peerId)
        {
            if (Session.PeerOutputs.TryGetValue(peerId, out IAudioOutput o) && o is FmodVoiceOutput fo)
            {
                fo.PeerId = peerId;
                outputs[peerId] = fo;
            }
        }

        void OnPeerLeft(int peerId)
        {
            outputs.Remove(peerId); // ClientSession already disposed the output
            // Peer id = connection id and gets reused: a newcomer must not inherit this peer's volume or mute.
            peerVolumes.Remove(peerId);
            if (IsPeerMuted(peerId)) SetPeerMuted(peerId, false);
        }

        void OnLeft()
        {
            outputs.Clear();
            peerVolumes.Clear();
            Client?.YourVoiceSettings.mutedPeers.Clear();
        }

        // ---- player registry (VoicePlayer) -------------------------------------------------------------------

        internal void RegisterPlayer(int peerId, VoicePlayer player) => players[peerId] = player;

        internal void UnregisterPlayer(int peerId, VoicePlayer player)
        {
            if (players.TryGetValue(peerId, out VoicePlayer p) && p == player) players.Remove(peerId);
        }

        /// <summary>Peer ids that have a player object, your own included.</summary>
        public Dictionary<int, VoicePlayer>.KeyCollection PeerIds => players.Keys;

        public bool TryGetPlayer(int peerId, out VoicePlayer player) => players.TryGetValue(peerId, out player);

        // ---- presets -----------------------------------------------------------------------------------------

        public bool IsValidPresetIndex(int index) => index >= 0 && index < PresetCount;

        public VoiceFxPreset GetPreset(int index) => IsValidPresetIndex(index) ? ActivePresets[index] : null;

        public string GetPresetName(int index)
        {
            VoiceFxPreset p = GetPreset(index);
            return p == null ? "" : (string.IsNullOrEmpty(p.displayName) ? p.name : p.displayName);
        }

        // ---- per-peer volume / mute --------------------------------------------------------------------------

        /// <summary>Volume multiplier (0..2) for one remote peer, 1 = unchanged. Local only.</summary>
        public void SetPeerVolume(int peerId, float volume) => peerVolumes[peerId] = Mathf.Clamp(volume, 0f, 2f);

        public float GetPeerVolume(int peerId) => peerVolumes.TryGetValue(peerId, out float v) ? v : 1f;

        /// <summary>Mute one peer. Uses UniVoice voice settings, so the server stops sending that peer's audio to us (saves bandwidth).</summary>
        public void SetPeerMuted(int peerId, bool muted)
        {
            Client?.UpdateVoiceSettings(s => s.SetMute(peerId, muted));
        }

        public bool IsPeerMuted(int peerId) => Client != null && Client.YourVoiceSettings.mutedPeers.Contains(peerId);

        // ---- microphone helpers ------------------------------------------------------------------------------

        public static string[] GetMicrophoneDevices() => Microphone.devices;

        /// <summary>Switch microphone. Empty name = first device.</summary>
        public void SetMicrophoneDevice(string device)
        {
            settings.microphoneDevice = device ?? "";
            RefreshMicrophone();
        }

        // ---- capture probe -----------------------------------------------------------------------------------

        /// <summary>Pass-through filter placed after the VAD: frames that reach it are being transmitted.</summary>
        sealed class SpeakingProbeFilter : IAudioFilter
        {
            float lastTx = -999f;
            public bool IsTransmitting => Time.unscaledTime - lastTx < 0.25f;

            // Set by the manager: the client that sends, to log when audio really leaves.
            public IAudioClient<int> Client;
            bool logPending = true;
            float nextLog;

            /// <summary>Log the next sent frame (the mic was reopened).</summary>
            public void LogNextSend() => logPending = true;

            public AudioFrame Run(AudioFrame input)
            {
                if (input.samples != null && input.samples.Length > 0)
                {
                    if (!IsTransmitting) logPending = true; // a new burst: key pressed or gate opened
                    lastTx = Time.unscaledTime;
                    if (logPending && Time.unscaledTime >= nextLog && Client != null && Client.ID != -1)
                    {
                        logPending = false;
                        nextLog = Time.unscaledTime + LogInterval;
                        Debug.Log($"[Voice] sending mic audio to {Client.PeerIDs.Count} peer(s)");
                    }
                }
                return input;
            }
        }
    }
}
