// Open mic: drops quiet frames (returns an empty frame, like UniVoice's VAD filters). Runs one frame (20 ms) behind, so
// the soft start of a word is already included when the gate opens.
using System;
using System.Runtime.InteropServices;
using Adrenak.UniVoice;

namespace FriendSloppy.Voice
{
    public sealed class LevelGateFilter : IAudioFilter
    {
        const long StaleTicks = TimeSpan.TicksPerSecond / 5; // a held frame older than this is not sent

        readonly LevelGate level = new LevelGate();
        readonly Func<float> threshold;
        AudioFrame held;
        bool wasOpen;

        public LevelGateFilter(Func<float> threshold) => this.threshold = threshold;

        public AudioFrame Run(AudioFrame input)
        {
            ReadOnlySpan<float> samples = MemoryMarshal.Cast<byte, float>(input.samples);
            bool open = level.Pass(MicLevelMeter.Loudness(samples), threshold(), samples.Length * 1000 / input.frequency);
            AudioFrame previous = held;
            held = input;
            bool send = (open || wasOpen) && previous.samples != null && input.timestamp - previous.timestamp < StaleTicks;
            wasOpen = open;
            return send ? previous : default;
        }
    }
}
