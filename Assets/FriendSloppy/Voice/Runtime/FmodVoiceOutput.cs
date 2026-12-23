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

        public FmodVoiceOutput(float prebufferSeconds, float maxBufferedSeconds)
        {
            Playback = new FmodVoicePlayback(prebufferSeconds, maxBufferedSeconds);
        }

        /// <summary>Called by UniVoice on the main thread with decoded (post output-filter) PCM.</summary>
        public void Feed(AudioFrame frame)
        {
            Playback.Feed(Utils.Bytes.BytesToFloats(frame.samples), frame.frequency, frame.channelCount);
        }

        public void Dispose() => Playback.Dispose();

        /// <summary>Gives UniVoice's <c>ClientSession</c> a way to create outputs.</summary>
        public sealed class Factory : IAudioOutputFactory
        {
            readonly Func<VoiceSettings> settings;
            public Factory(Func<VoiceSettings> settings) { this.settings = settings; }

            public IAudioOutput Create()
            {
                VoiceSettings s = settings();
                return new FmodVoiceOutput(s.prebufferMs / 1000f, s.maxBufferedMs / 1000f);
            }
        }
    }
}
