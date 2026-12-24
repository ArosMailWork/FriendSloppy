// Open mic: empties quiet frames (zero samples: nothing is sent, the encoder ends the burst). Runs one frame (20 ms) behind, so
// the soft start of a word is already included when the gate opens.
using System;
using System.Runtime.InteropServices;
using Adrenak.UniVoice;

namespace ProximityVoice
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
            bool open = level.Pass(voice() >= 0.5f ? MicLevelMeter.Loudness(samples) : 0f, threshold(), VoiceCaptureChain.FrameSize * 1000 / VoiceCaptureChain.SampleRate);
            AudioFrame previous = held;
            held = input;
            bool send = (open || wasOpen) && previous.samples != null && input.timestamp - previous.timestamp < StaleTicks;
            wasOpen = open;
            // Every frame comes out exactly once, emptied when it is not sent: the encoder counts them as time.
            if (previous.samples == null) previous = input;
            if (!send) previous.samples = Array.Empty<byte>();
            return previous;
        }
    }
}
