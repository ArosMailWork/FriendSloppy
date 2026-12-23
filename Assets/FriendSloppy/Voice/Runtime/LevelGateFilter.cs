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
        readonly Func<float> threshold, voice;
        AudioFrame held;
        bool wasOpen;

        /// <param name="voice">Voice score 0..1 of the current frame: loud noise that is not a voice stays closed.</param>
        public LevelGateFilter(Func<float> threshold, Func<float> voice)
        {
            this.threshold = threshold;
            this.voice = voice;
        }

        public AudioFrame Run(AudioFrame input)
        {
            ReadOnlySpan<float> samples = MemoryMarshal.Cast<byte, float>(input.samples);
            bool open = level.Pass(voice() >= 0.5f ? MicLevelMeter.Loudness(samples) : 0f, threshold(), samples.Length * 1000 / input.frequency);
            AudioFrame previous = held;
            held = input;
            bool send = (open || wasOpen) && previous.samples != null && input.timestamp - previous.timestamp < StaleTicks;
            wasOpen = open;
            return send ? previous : default;
        }
    }
}
