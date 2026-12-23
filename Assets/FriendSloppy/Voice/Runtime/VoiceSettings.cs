using System;
using UnityEngine;

namespace FriendSloppy.Voice
{
    public enum VoiceInputMode
    {
        /// <summary>Open mic: frames louder than <see cref="VoiceSettings.openMicThreshold"/> are sent (<see cref="LevelGate"/>).</summary>
        VoiceActivation,
        /// <summary>"Hold to talk": transmit only while <see cref="VoiceChatManager.PushToTalkHeld"/> is true.</summary>
        PushToTalk,
        /// <summary>Every voice key press opens / closes the mic.</summary>
        Toggle,
    }

    /// <summary>User-tweakable settings. Lives on <see cref="VoiceChatManager"/>.</summary>
    [Serializable]
    public class VoiceSettings
    {
        public VoiceInputMode inputMode = VoiceInputMode.VoiceActivation;

        [Tooltip("Microphone device name. Empty = first available device.")]
        public string microphoneDevice = "";

        [Tooltip("Manual trim on top of the automatic volume.")]
        [Range(0f, 4f)] public float inputGain = 1f;

        [Tooltip("Remove steady background noise (fans, hiss, hum).")]
        public bool noiseSuppression = true;

        [Tooltip("Keep the other players' voices from your speakers out of your microphone.")]
        public bool echoCancellation = true;

        [Tooltip("Bring every microphone to the same loudness.")]
        public bool autoVolume = true;

        [Tooltip("Open mic only: loudness (same 0..1 scale as the mic meter) needed to send.")]
        [Range(0f, 1f)] public float openMicThreshold = 0.3f;

        [Tooltip("Volume of all remote voices (applied on the FMOD 'Voice' channel group).")]
        [Range(0f, 2f)] public float masterVoiceVolume = 1f;

        [Tooltip("Local microphone is muted (nothing is sent).")]
        public bool muteSelf;
    }
}
