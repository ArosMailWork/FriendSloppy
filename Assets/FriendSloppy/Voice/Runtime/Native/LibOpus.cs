// libopus (native Opus) for 48 kHz mono. The constructors throw when the library cannot load: VoiceCodec then uses
// the managed Concentus codec instead.
using System;
using System.Runtime.InteropServices;

namespace FriendSloppy.Voice
{
    static class LibOpus
    {
        const string Dll = "opus";
        // The "audio" application: the "voip" one adds a high-pass that raises the peaks the receive limiter must take down.
        const int Audio = 2049, SignalVoice = 3001;
        const int SetBitrate = 4002, SetComplexity = 4010, SetInbandFec = 4012, SetPacketLossPercent = 4014, SetSignal = 4024;

        sealed class EncoderHandle : SafeHandle
        {
            public EncoderHandle() : base(IntPtr.Zero, true) { }
            public override bool IsInvalid => handle == IntPtr.Zero;
            protected override bool ReleaseHandle() { opus_encoder_destroy(handle); return true; }
        }

        sealed class DecoderHandle : SafeHandle
        {
            public DecoderHandle() : base(IntPtr.Zero, true) { }
            public override bool IsInvalid => handle == IntPtr.Zero;
            protected override bool ReleaseHandle() { opus_decoder_destroy(handle); return true; }
        }

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern EncoderHandle opus_encoder_create(int rate, int channels, int application, out int error);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern void opus_encoder_destroy(IntPtr state);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int opus_encode_float(EncoderHandle state, float[] pcm, int frameSize, byte[] data, int maxBytes);
        // Variadic in C; on Windows x64 an int argument is passed the same way either way.
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int opus_encoder_ctl(EncoderHandle state, int request, int value);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern DecoderHandle opus_decoder_create(int rate, int channels, out int error);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern void opus_decoder_destroy(IntPtr state);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int opus_decode_float(DecoderHandle state, byte[] data, int length, float[] pcm, int frameSize, int fec);

        public sealed class Encoder : IVoiceEncoder
        {
            readonly EncoderHandle state;

            public Encoder(int bitrate, int expectedLossPercent)
            {
                state = opus_encoder_create(VoiceCodec.SampleRate, 1, Audio, out int error);
                if (error != 0) throw new InvalidOperationException("opus_encoder_create: " + error);
                opus_encoder_ctl(state, SetBitrate, bitrate);
                opus_encoder_ctl(state, SetComplexity, 10);
                opus_encoder_ctl(state, SetSignal, SignalVoice);
                opus_encoder_ctl(state, SetInbandFec, 1);
                opus_encoder_ctl(state, SetPacketLossPercent, expectedLossPercent);
            }

            public int Encode(float[] pcm, int count, byte[] packet) => Math.Max(0, opus_encode_float(state, pcm, count, packet, packet.Length));
        }

        public sealed class Decoder : IVoiceDecoder
        {
            readonly DecoderHandle state;

            public Decoder()
            {
                state = opus_decoder_create(VoiceCodec.SampleRate, 1, out int error);
                if (error != 0) throw new InvalidOperationException("opus_decoder_create: " + error);
            }

            public int Decode(byte[] packet, float[] pcm, int frameSize, bool fec) =>
                Math.Max(0, opus_decode_float(state, packet, packet?.Length ?? 0, pcm, frameSize, fec ? 1 : 0));
        }
    }
}
