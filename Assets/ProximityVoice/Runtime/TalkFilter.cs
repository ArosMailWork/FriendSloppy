// First send filter: while the mic is closed (talk key up, muted) frames are emptied. An empty frame still reaches the
// encoder, which ends the burst with silence frames; then nothing is sent.
using System;
using Adrenak.UniVoice;

namespace ProximityVoice
{
    public sealed class TalkFilter : IAudioFilter
    {
        readonly Func<bool> open;

        public TalkFilter(Func<bool> open) => this.open = open;

        public AudioFrame Run(AudioFrame input)
        {
            if (!open()) input.samples = Array.Empty<byte>();
            return input;
        }
    }
}
