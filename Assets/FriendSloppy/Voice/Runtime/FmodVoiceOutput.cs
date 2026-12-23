using System;
using Adrenak.UniVoice;
using UnityEngine;

namespace FriendSloppy.Voice
{
    /// <summary>
    /// UniVoice <see cref="IAudioOutput"/> that plays one remote peer through FMOD (<see cref="FmodVoicePlayback"/>).
    /// UniVoice creates one per peer (through <see cref="Factory"/>); <see cref="VoiceChatManager"/> binds it to a
    /// peer id and drives <see cref="FmodVoicePlayback.Tick"/> each frame.
    /// </summary>
    public sealed class FmodVoiceOutput : IAudioOutput
    {
        public FmodVoicePlayback Playback { get; }
        public int PeerId { get; internal set; } = -1;
        public bool IsSpeaking => Playback.IsSpeaking;

        // bookkeeping owned by VoiceChatManager
        internal VoicePlayer BoundPlayer;
        internal int AppliedFxIndex = -1;
        internal bool WasSpeaking;
        internal bool LoggedReceive, LoggedPlayback;
        internal float NextWarning;

        public FmodVoiceOutput() => Playback = new FmodVoicePlayback();

        /// <summary>Called by UniVoice on the main thread with the received Opus packet (no decode filter is installed:
        /// the jitter buffer decodes, so it can reorder and conceal).</summary>
        public void Feed(AudioFrame frame) => Playback.Feed(frame.timestamp, frame.samples);

        public void Dispose() => Playback.Dispose();

        /// <summary>Gives UniVoice's <c>ClientSession</c> a way to create outputs.</summary>
        public sealed class Factory : IAudioOutputFactory
        {
            public IAudioOutput Create() => new FmodVoiceOutput();
        }
    }
}
