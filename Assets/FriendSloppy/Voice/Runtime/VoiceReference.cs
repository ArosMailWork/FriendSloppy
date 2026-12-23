// What the speakers play of the other players, for the echo canceller: a pass-through FMOD DSP at the output end of the
// "Voice" group copies it (mono, 48 kHz) into a short queue. Attach() on the group, Read() 10 ms per microphone block.
using System;
using System.Runtime.InteropServices;
using FMOD;
using FMODUnity;
using UnityEngine;

namespace FriendSloppy.Voice
{
    public static class VoiceReference
    {
        const int Capacity = VoiceCodec.SampleRate; // 1 s ring
        const int MaxQueued = 4800, Keep = 1920;    // more than 100 ms waiting: the reader fell behind, skip to 40 ms

        static readonly object gate = new object();
        static readonly float[] ring = new float[Capacity];
        static int write, queued;
        static float[] scratch = new float[4096];
        static double step = 1, phase; // input samples per 48 kHz sample, for mixers that do not run at 48 kHz
        static float previous;
        static DSP tap;

        static readonly DSP_READ_CALLBACK ReadDelegate = OnMix;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            lock (gate) { write = queued = 0; phase = 0; previous = 0f; }
            tap = default;
        }

        public static void Attach(ChannelGroup group)
        {
            FMOD.System core = RuntimeManager.CoreSystem;
            core.getSoftwareFormat(out int rate, out _, out _);
            step = (double)rate / VoiceCodec.SampleRate;
            var description = new DSP_DESCRIPTION
            {
                pluginsdkversion = 110, // FMOD_PLUGIN_SDK_VERSION of FMOD 2.02
                name = new byte[32],
                numinputbuffers = 1,
                numoutputbuffers = 1,
                read = ReadDelegate,
            };
            if (core.createDSP(ref description, out tap) == RESULT.OK) group.addDSP(CHANNELCONTROL_DSP_INDEX.HEAD, tap);
        }

        public static void Detach(ChannelGroup group)
        {
            if (!tap.hasHandle()) return;
            group.removeDSP(tap);
            tap.release();
            tap = default;
        }

        [AOT.MonoPInvokeCallback(typeof(DSP_READ_CALLBACK))]
        static RESULT OnMix(ref DSP_STATE state, IntPtr input, IntPtr output, uint length, int inChannels, ref int outChannels)
        {
            try
            {
                int total = (int)length * inChannels;
                if (scratch.Length < total) scratch = new float[total]; // rare, grows once
                Marshal.Copy(input, scratch, 0, total);
                Marshal.Copy(scratch, 0, output, total);
                outChannels = inChannels;
                Write(scratch, (int)length, inChannels);
            }
            catch (Exception) { /* never let managed exceptions cross into native FMOD */ }
            return RESULT.OK;
        }

        static void Write(float[] interleaved, int frames, int channels)
        {
            lock (gate)
            {
                for (int i = 0; i < frames; i++)
                {
                    // Front left / right only: the voices are panned there.
                    float sample = channels > 1 ? (interleaved[i * channels] + interleaved[i * channels + 1]) * 0.5f : interleaved[i];
                    for (; phase < 1; phase += step)
                    {
                        ring[write] = previous + (sample - previous) * (float)phase;
                        write = (write + 1) % Capacity;
                        if (queued < Capacity) queued++;
                    }
                    phase -= 1;
                    previous = sample;
                }
            }
        }

        /// <summary>The next block of playback; silence when nothing is waiting.</summary>
        public static void Read(float[] into)
        {
            lock (gate)
            {
                if (queued > MaxQueued) queued = Keep;
                if (queued < into.Length) { Array.Clear(into, 0, into.Length); return; }
                int from = (write - queued + Capacity) % Capacity;
                for (int i = 0; i < into.Length; i++) into[i] = ring[(from + i) % Capacity];
                queued -= into.Length;
            }
        }
    }
}
