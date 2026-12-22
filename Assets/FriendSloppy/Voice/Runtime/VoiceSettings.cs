using System;
using UnityEngine;

namespace FriendSloppy.Voice
{
    /// <summary>Fixed audio format used by the whole module (mono, 48 kHz, 20 ms frames).</summary>
    public static class VoiceFormat
    {
        public const int SampleRate = 48000;
        public const int FrameSamples = 960;   // 20 ms @ 48 kHz
        public const float FrameSeconds = 0.02f;
        /// <summary>Upper bound for one encoded packet. Stays far below the ~1000 byte KCP unreliable MTU.</summary>
        public const int MaxPacketBytes = 400;
    }

    public enum VoiceInputMode
    {
        /// <summary>Transmit while the input level is above <see cref="VoiceSettings.activationThreshold"/>.</summary>
        VoiceActivation,
        /// <summary>Transmit only while <see cref="VoiceChatManager.PushToTalkHeld"/> is true.</summary>
        PushToTalk,
    }

    /// <summary>User-tweakable settings. Lives on <see cref="VoiceChatManager"/>.</summary>
    [Serializable]
    public class VoiceSettings
    {
        public VoiceInputMode inputMode = VoiceInputMode.VoiceActivation;

        [Tooltip("Microphone device name. Empty = system default.")]
        public string microphoneDevice = "";

        [Tooltip("Linear RMS level (after gain) above which voice activation opens.")]
        [Range(0f, 0.2f)] public float activationThreshold = 0.015f;

        [Tooltip("Frames (20 ms each) kept open after the level drops below the threshold.")]
        [Range(0, 50)] public int hangoverFrames = 12;

        [Range(0f, 8f)] public float inputGain = 1f;

        [Tooltip("Volume of all remote voices (applied on the FMOD 'Voice' channel group).")]
        [Range(0f, 2f)] public float masterVoiceVolume = 1f;

        [Tooltip("Local microphone is muted (nothing is sent).")]
        public bool muteSelf;

        [Tooltip("Opus bitrate in bit/s. 24000 is good speech quality.")]
        [Range(8000, 64000)] public int bitrate = 24000;

        [Tooltip("Jitter buffer start-up delay in milliseconds.")]
        [Range(20, 200)] public int jitterTargetMs = 60;
    }
}
