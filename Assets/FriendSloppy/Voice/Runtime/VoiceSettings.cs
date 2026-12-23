using System;
using Adrenak.UniVoice.Filters;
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

        [Range(0f, 8f)] public float inputGain = 1f;

        [Tooltip("Open mic only: loudness (same 0..1 scale as the mic meter) needed to send.")]
        [Range(0f, 1f)] public float openMicThreshold = 0.3f;

        [Tooltip("Volume of all remote voices (applied on the FMOD 'Voice' channel group).")]
        [Range(0f, 2f)] public float masterVoiceVolume = 1f;

        [Tooltip("Local microphone is muted (nothing is sent).")]
        public bool muteSelf;

        /// <summary>Sample rate the Opus encoder runs at (mic audio is resampled to it). Not 24 kHz: Concentus-Unity 1.0.1
        /// decodes 24 kHz VOIP at 32 kbit/s (its hybrid mode) as silence. 16 kHz never uses that mode.</summary>
        public const ConcentusFrequencies EncodeFrequency = ConcentusFrequencies.Frequency_16000;

        [Tooltip("Opus bitrate in bit/s (16000..256000).")]
        [Range(16000, 64000)] public int bitrate = 32000;

        [Tooltip("Playback waits for this much audio before starting (and after a gap). Higher = fewer dropouts, more delay.")]
        [Range(20, 300)] public int prebufferMs = 80;

        [Tooltip("Incoming audio beyond this much queued is dropped, so latency cannot keep growing.")]
        [Range(100, 1000)] public int maxBufferedMs = 400;
    }
}
