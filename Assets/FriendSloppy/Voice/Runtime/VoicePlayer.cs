using System;
using System.Collections;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Voice
{
    /// <summary>
    /// Put this on the player prefab (next to NetworkIdentity).
    /// Local player: captures, encodes and sends microphone audio.
    /// Remote players: receive packets and play them through FMOD from this object's position.
    /// Also owns the synchronised voice effect (FX preset index) and the proximity/global flag.
    /// </summary>
    [RequireComponent(typeof(NetworkIdentity))]
    public class VoicePlayer : NetworkBehaviour
    {
        [Header("3D voice")]
        [Tooltip("Where the voice comes from (mouth/head). Defaults to this transform.")]
        [SerializeField] Transform voiceAnchor;
        [SerializeField] float minDistance = 2f;
        [SerializeField] float maxDistance = 40f;

        [Header("Client requests")]
        [Tooltip("Allow clients to change their own effect through CmdRequestFx.")]
        [SerializeField] bool allowClientFxRequests = true;
        [SerializeField] float clientFxCooldown = 0.5f;

        [SyncVar(hook = nameof(OnFxIndexChanged))] int fxPresetIndex;
        [SyncVar] bool globalVoice;

        VoiceChatManager manager;
        VoiceCapture capture;
        FmodVoicePlayback playback;
        bool initialised, offline, wasSpeaking;
        uint registeredId;
        bool registered;
        float lastFxRequest = -999f;
        Coroutine revertRoutine;

        public int FxPresetIndex => fxPresetIndex;
        public bool IsGlobalVoice => globalVoice;
        public bool IsCapturing => capture != null;
        public bool IsSpeaking => capture != null ? capture.IsTransmitting : playback != null && playback.IsSpeaking;
        /// <summary>Local input level 0..1 (0 for remote players).</summary>
        public float InputLevel => capture != null ? capture.Level : 0f;
        public uint SpeakerId => netId;

        // ---- lifecycle -----------------------------------------------------------------------------------------

        void Start()
        {
            // Offline test mode: no Mirror at all, the object is just in the scene.
            if (!initialised && !isClient && !isServer && VoiceChatManager.Instance.OfflineLoopback)
            {
                offline = true;
                Init(true, true);
            }
        }

        public override void OnStartClient()
        {
            Init(isLocalPlayer, false);
        }

        public override void OnStartLocalPlayer()
        {
            Init(true, false);
        }

        public override void OnStopClient() => Shutdown();

        void OnDestroy() => Shutdown();

        void Init(bool local, bool hearSelf)
        {
            manager = VoiceChatManager.Instance;
            if (!registered)
            {
                registeredId = netId;
                manager.Register(registeredId, this);
                registered = true;
            }
            initialised = true;

            if (local && capture == null)
                capture = new VoiceCapture(manager, netId, new UnityMicrophoneSource(), new OpusCodec(manager.Settings.bitrate));

            if (local && !hearSelf) { playback?.Dispose(); playback = null; } // never play yourself online
            else CreatePlayback();
        }

        void CreatePlayback()
        {
            if (playback != null) return;
            playback = new FmodVoicePlayback(new OpusCodec(), manager.Settings.jitterTargetMs / 1000f);
            playback.SetDistances(minDistance, maxDistance);
            playback.SetFx(manager.GetPreset(fxPresetIndex));
        }

        void Shutdown()
        {
            if (registered) { manager.Unregister(registeredId, this); registered = false; }
            capture?.Dispose(); capture = null;
            playback?.Dispose(); playback = null;
            initialised = false;
            if (revertRoutine != null) { StopCoroutine(revertRoutine); revertRoutine = null; }
        }

        void Update()
        {
            if (!initialised) return;

            capture?.Tick();

            if (playback != null)
            {
                float volume = manager.GetEffectivePlayerVolume(registeredId);
                playback.Tick(voiceAnchor != null ? voiceAnchor : transform, volume, globalVoice);
            }

            bool speaking = IsSpeaking;
            // local speaking is reported by VoiceCapture; remote speaking is derived here
            if (capture == null && speaking != wasSpeaking)
            {
                wasSpeaking = speaking;
                manager.RaiseSpeakingChanged(registeredId, speaking);
            }
        }

        // ---- network in ----------------------------------------------------------------------------------------

        /// <summary>Called by the manager for packets addressed to this speaker. Payload is copied.</summary>
        internal void ReceivePacket(ushort sequence, ArraySegment<byte> payload)
        {
            if (playback == null)
            {
                if (capture != null) return; // local player never plays itself unless offline loopback
                CreatePlayback();
            }
            if (manager.IsPlayerMuted(registeredId)) return;
            playback.PushPacket(sequence, payload);
        }

        // ---- voice effects ---------------------------------------------------------------------------------------

        void OnFxIndexChanged(int oldIndex, int newIndex) => ApplyFxLocal(newIndex);

        /// <summary>Applies a preset on this machine only (used by the SyncVar hook and by offline mode).</summary>
        public void ApplyFxLocal(int index)
        {
            playback?.SetFx(manager != null ? manager.GetPreset(index) : null);
        }

        /// <summary>Server: set this player's voice effect for everyone. duration &gt; 0 reverts to Default afterwards.</summary>
        [Server]
        public void SetFx(int presetIndex, float duration = 0f)
        {
            if (!VoiceChatManager.Instance.IsValidPresetIndex(presetIndex)) return;
            if (revertRoutine != null) { StopCoroutine(revertRoutine); revertRoutine = null; }
            fxPresetIndex = presetIndex;
            if (duration > 0f && presetIndex != 0) revertRoutine = StartCoroutine(RevertAfter(duration));
        }

        IEnumerator RevertAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            revertRoutine = null;
            fxPresetIndex = 0;
        }

        /// <summary>Server: switch between proximity (3D) and global (2D) voice for this speaker.</summary>
        [Server]
        public void SetGlobalVoice(bool value) => globalVoice = value;

        /// <summary>Offline test helper: change the effect without a server.</summary>
        public void SetFxOffline(int index)
        {
            if (offline) ApplyFxLocal(index);
        }

        [Command]
        public void CmdRequestFx(int presetIndex)
        {
            if (!allowClientFxRequests) return;
            if (Time.unscaledTime - lastFxRequest < clientFxCooldown) return;
            if (!VoiceChatManager.Instance.IsValidPresetIndex(presetIndex)) return;
            lastFxRequest = Time.unscaledTime;
            SetFx(presetIndex, VoiceChatManager.Instance.ClientRequestedFxDuration);
        }

        /// <summary>Local player: ask the server to apply an effect to my own voice (validated and rate limited there).</summary>
        public void RequestFx(int presetIndex)
        {
            if (offline) ApplyFxLocal(presetIndex);
            else if (isLocalPlayer) CmdRequestFx(presetIndex);
        }
    }
}
