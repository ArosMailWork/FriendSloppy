// Everything that happens to the microphone before encoding, in this order:
// mono -> 48 kHz -> high-pass -> WebRTC echo cancel -> one noise suppressor (RNNoise) -> gentle automatic gain -> trim
// -> look-ahead limiter for the rare peaks. Nothing here saturates or compresses.
// Output is exactly FrameSize samples (20 ms) per block. New stage = a field and one line in ProcessFrame.
using System;
using Concentus;

namespace ProximityVoice
{
    public sealed class VoiceCaptureChain
    {
        public const int SampleRate = 48000, FrameSize = 960;
        /// <summary>How loud processed speech is, in LUFS (with automatic volume on). The one number to tune.</summary>
        public const float TargetLoudness = -16f;
        const int ResamplerQuality = 8; // 0..10, the library default of 2 loses treble

        readonly HighPassFilter highPass = new HighPassFilter(SampleRate);
        readonly EchoCanceller echo = EchoCanceller.TryCreate();
        readonly RnNoise rnNoise = RnNoise.TryCreate();
        NoiseSuppressor fallback; // only when the RNNoise library is missing
        readonly AutoGain autoGain = new AutoGain(TargetLoudness);
        readonly PeakLimiter limiter = new PeakLimiter();
        readonly float[] frame = new float[FrameSize];
        float[] mono = new float[FrameSize], resampled = new float[FrameSize * 2];
        readonly float[] fifo = new float[FrameSize * 16];
        IResampler resampler;
        int resamplerRate, fifoCount;

        public bool NoiseSuppression = true, AutoVolume = true, EchoCancellation = true;
        /// <summary>Fills 10 ms of what the speakers play: the echo to remove.</summary>
        public Action<float[]> Playback = VoiceReference.Read;
        /// <summary>Manual gain on top of the automatic one.</summary>
        public float Trim = 1f;
        /// <summary>How sure the detector is that the last frame held a voice; 1 when there is no detector.</summary>
        public float VoiceProbability => rnNoise?.VoiceProbability ?? 1f;
        public float GainDb => autoGain.GainDb;

        /// <summary>Takes raw interleaved microphone audio and calls <paramref name="output"/> once per finished 20 ms frame.
        /// The array passed to it is reused: copy it to keep it.</summary>
        public void Process(float[] samples, int frequency, int channels, Action<float[]> output)
        {
            if (samples == null || frequency <= 0 || channels <= 0) return;
            int frames = samples.Length / channels;
            if (mono.Length < frames) mono = new float[frames];
            for (int i = 0; i < frames; i++)
            {
                float sum = 0f;
                for (int c = 0; c < channels; c++) sum += samples[i * channels + c];
                mono[i] = sum / channels;
            }

            float[] source = mono;
            int count = frames;
            if (frequency != SampleRate)
            {
                if (resamplerRate != frequency)
                {
                    resampler = ResamplerFactory.CreateResampler(1, frequency, SampleRate, ResamplerQuality);
                    resamplerRate = frequency;
                }
                int room = (int)((long)frames * SampleRate / frequency) + 64;
                if (resampled.Length < room) resampled = new float[room];
                int used = frames, made = resampled.Length;
                resampler.Process(0, mono.AsSpan(0, frames), ref used, resampled.AsSpan(), ref made);
                source = resampled;
                count = made;
            }

            for (int i = 0; i < count; i++)
            {
                fifo[fifoCount++] = source[i];
                if (fifoCount < FrameSize) continue;
                Array.Copy(fifo, frame, FrameSize);
                fifoCount = 0;
                ProcessFrame();
                output(frame);
            }
        }

        void ProcessFrame()
        {
            highPass.Process(frame, FrameSize);
            if (EchoCancellation) echo?.Process(frame, FrameSize, Playback);
            if (rnNoise != null) rnNoise.Process(frame, FrameSize, NoiseSuppression);
            else (fallback ??= new NoiseSuppressor()).Process(frame, FrameSize, NoiseSuppression);
            autoGain.Process(frame, FrameSize, VoiceProbability >= RnNoise.VoiceScore, AutoVolume);
            for (int i = 0; i < FrameSize; i++) frame[i] *= Trim;
            limiter.Process(frame, FrameSize);
        }
    }
}
