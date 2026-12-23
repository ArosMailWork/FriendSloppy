// RNNoise (native neural noise suppressor) for 48 kHz mono, with its "is this a voice" score used to damp clicks and
// noise between words. Returns null from TryCreate when the library cannot load: keep a managed fallback.
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace FriendSloppy.Voice
{
    public sealed class RnNoise : IDisposable
    {
        const int Hop = 480;                  // the library's fixed frame: 10 ms
        const float Scale = 32768f;           // the library works in 16 bit range
        const float VoiceScore = 0.5f;        // at or above this a frame counts as voice
        const int HoldFrames = 30;            // stays open this long (x10 ms) after the last voice, so word ends survive
        const float PauseGain = 0.2f;         // -14 dB on whatever is left between words

        sealed class Handle : SafeHandle
        {
            public Handle() : base(IntPtr.Zero, true) { }
            public override bool IsInvalid => handle == IntPtr.Zero;
            protected override bool ReleaseHandle() { rnnoise_destroy(handle); return true; }
        }

        [DllImport("rnnoise", CallingConvention = CallingConvention.Cdecl)] static extern Handle rnnoise_create(IntPtr model);
        [DllImport("rnnoise", CallingConvention = CallingConvention.Cdecl)] static extern void rnnoise_destroy(IntPtr state);
        [DllImport("rnnoise", CallingConvention = CallingConvention.Cdecl)] static extern float rnnoise_process_frame(Handle state, float[] output, float[] input);

        readonly Handle state;
        readonly float[] input = new float[Hop], output = new float[Hop];
        int hold;
        float gain = 1f;

        /// <summary>Highest voice score (0..1) of the last processed block.</summary>
        public float VoiceProbability { get; private set; }

        RnNoise(Handle state) => this.state = state;

        public static RnNoise TryCreate()
        {
            try { return new RnNoise(rnnoise_create(IntPtr.Zero)); }
            catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException || e is BadImageFormatException)
            {
                Debug.LogWarning("Voice: rnnoise could not be loaded, using the built-in noise suppressor. " + e.Message);
                return null;
            }
        }

        /// <summary>Block length must be a multiple of 480. With <paramref name="enabled"/> off the audio is left alone and only
        /// the voice score is updated.</summary>
        public void Process(float[] samples, int count, bool enabled)
        {
            float best = 0f;
            for (int at = 0; at + Hop <= count; at += Hop)
            {
                for (int i = 0; i < Hop; i++) input[i] = samples[at + i] * Scale;
                float score = rnnoise_process_frame(state, output, input);
                best = Math.Max(best, score);
                if (score >= VoiceScore) hold = HoldFrames;
                else if (hold > 0) hold--;
                if (!enabled) continue;
                // The output lags the input by 10 ms, so the gate opens just before the word it scored.
                float target = hold > 0 ? 1f : PauseGain;
                for (int i = 0; i < Hop; i++) samples[at + i] = output[i] / Scale * (gain + (target - gain) * (i + 1) / Hop);
                gain = target;
            }
            VoiceProbability = best;
        }

        public void Dispose() => state.Dispose();
    }
}
