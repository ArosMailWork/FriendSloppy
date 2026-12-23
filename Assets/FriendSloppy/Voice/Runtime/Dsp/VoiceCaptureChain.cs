// Everything that happens to the microphone before encoding, in this order:
// mono -> 48 kHz -> high-pass -> phase rotator -> noise suppression -> automatic gain + compressor -> presence -> trim -> limiter.
// Output is exactly FrameSize samples (20 ms) per block. New stage = a field and one line in ProcessFrame.
using System;
using Concentus;

namespace FriendSloppy.Voice
{
    public sealed class VoiceCaptureChain
    {
        public const int SampleRate = 48000, FrameSize = 960;
        const int ResamplerQuality = 8; // 0..10, the library default of 2 loses treble

        readonly HighPassFilter highPass = new HighPassFilter(SampleRate);
        readonly PhaseRotator rotator = new PhaseRotator(SampleRate);
        readonly NoiseSuppressor noise = new NoiseSuppressor();
        readonly AutoGain autoGain = new AutoGain();
        readonly Compressor compressor = new Compressor(SampleRate);
        readonly PresenceBoost presence = new PresenceBoost(SampleRate);
        readonly PeakLimiter limiter = new PeakLimiter();
        readonly float[] frame = new float[FrameSize];
        float[] mono = new float[FrameSize], resampled = new float[FrameSize * 2];
        readonly float[] fifo = new float[FrameSize * 16];
        IResampler resampler;
        int resamplerRate, fifoCount;

        public bool NoiseSuppression = true, AutoVolume = true;
        /// <summary>Manual gain on top of the automatic one.</summary>
        public float Trim = 1f;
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
            rotator.Process(frame, FrameSize);
            noise.Process(frame, FrameSize, NoiseSuppression);
            autoGain.Process(frame, FrameSize, SampleRate, AutoVolume);
            if (AutoVolume) compressor.Process(frame, FrameSize);
            presence.Process(frame, FrameSize);
            for (int i = 0; i < FrameSize; i++) frame[i] *= Trim;
            limiter.Process(frame, FrameSize);
        }
    }
}
