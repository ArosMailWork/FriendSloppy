// WebRTC echo canceller (native) for 48 kHz mono: removes the voices we play from the microphone. Returns null from
// TryCreate when the library cannot load: the voice then goes through as is. Its noise suppressor is left off: after it
// RNNoise measured worse (speech 11 dB instead of 18 dB from clean, clicks suppressed less).
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace FriendSloppy.Voice
{
    public sealed class EchoCanceller : IDisposable
    {
        const int Hop = 480;        // the library's fixed frame: 10 ms
        const int DelayHintMs = 60; // the library measures the real delay itself

        const string Dll = "webrtc-apm";
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr webrtc_apm_create();
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern void webrtc_apm_destroy(IntPtr apm);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr webrtc_apm_config_create();
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern void webrtc_apm_config_destroy(IntPtr config);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern void webrtc_apm_config_set_echo_canceller(IntPtr config, int enabled, int mobile);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int webrtc_apm_apply_config(IntPtr apm, IntPtr config);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int webrtc_apm_initialize(IntPtr apm);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr webrtc_apm_stream_config_create(int rate, UIntPtr channels);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern void webrtc_apm_stream_config_destroy(IntPtr stream);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int webrtc_apm_process_stream(IntPtr apm, IntPtr source, IntPtr inputStream, IntPtr outputStream, IntPtr target);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int webrtc_apm_process_reverse_stream(IntPtr apm, IntPtr source, IntPtr inputStream, IntPtr outputStream, IntPtr target);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern void webrtc_apm_set_stream_delay_ms(IntPtr apm, int ms);

        // Native memory: one 10 ms buffer and the one-entry channel list ("float**") that points at it.
        IntPtr apm, config, stream, buffer, channels;
        readonly float[] far = new float[Hop];

        public static EchoCanceller TryCreate()
        {
            try { return new EchoCanceller(); }
            catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException || e is BadImageFormatException)
            {
                Debug.LogWarning("Voice: webrtc-apm could not be loaded, echo cancellation is off. " + e.Message);
                return null;
            }
        }

        EchoCanceller()
        {
            apm = webrtc_apm_create();
            config = webrtc_apm_config_create();
            stream = webrtc_apm_stream_config_create(VoiceCodec.SampleRate, (UIntPtr)1);
            buffer = Marshal.AllocHGlobal(Hop * sizeof(float));
            channels = Marshal.AllocHGlobal(IntPtr.Size);
            Marshal.WriteIntPtr(channels, buffer);
            webrtc_apm_config_set_echo_canceller(config, 1, 0);
            webrtc_apm_apply_config(apm, config);
            webrtc_apm_initialize(apm);
        }

        ~EchoCanceller() => Release();

        /// <summary>Cleans a block in place; its length must be a multiple of 480. <paramref name="playback"/> fills the
        /// next 10 ms of what the speakers play.</summary>
        public void Process(float[] samples, int count, Action<float[]> playback)
        {
            if (apm == IntPtr.Zero) return;
            for (int at = 0; at + Hop <= count; at += Hop)
            {
                playback(far);
                Marshal.Copy(far, 0, buffer, Hop);
                webrtc_apm_process_reverse_stream(apm, channels, stream, stream, channels);
                webrtc_apm_set_stream_delay_ms(apm, DelayHintMs);
                Marshal.Copy(samples, at, buffer, Hop);
                if (webrtc_apm_process_stream(apm, channels, stream, stream, channels) == 0) Marshal.Copy(buffer, samples, at, Hop);
            }
        }

        public void Dispose()
        {
            Release();
            GC.SuppressFinalize(this);
        }

        void Release()
        {
            if (apm == IntPtr.Zero) return;
            webrtc_apm_destroy(apm);
            webrtc_apm_config_destroy(config);
            webrtc_apm_stream_config_destroy(stream);
            Marshal.FreeHGlobal(buffer);
            Marshal.FreeHGlobal(channels);
            apm = IntPtr.Zero;
        }
    }
}
