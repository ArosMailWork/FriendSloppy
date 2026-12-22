using System;
using Concentus;
using Concentus.Enums;

namespace FriendSloppy.Voice
{
    /// <summary>Opus (VOIP profile) through Concentus, a pure C# implementation (MIT/BSD licensed).</summary>
    public sealed class OpusCodec : IVoiceCodec
    {
        readonly int bitrate;
        IOpusEncoder encoder;
        IOpusDecoder decoder;

        public OpusCodec(int bitrate = 24000) { this.bitrate = bitrate; }

        public int Encode(float[] pcm, byte[] dst)
        {
            if (encoder == null)
            {
                encoder = OpusCodecFactory.CreateEncoder(VoiceFormat.SampleRate, 1, OpusApplication.OPUS_APPLICATION_VOIP);
                encoder.Bitrate = bitrate;
                encoder.Complexity = 5;
                encoder.UseVBR = true;
            }
            try
            {
                return encoder.Encode(new ReadOnlySpan<float>(pcm, 0, VoiceFormat.FrameSamples),
                    VoiceFormat.FrameSamples, new Span<byte>(dst, 0, Math.Min(dst.Length, VoiceFormat.MaxPacketBytes)),
                    Math.Min(dst.Length, VoiceFormat.MaxPacketBytes));
            }
            catch (Exception) { return 0; }
        }

        public int Decode(byte[] data, int length, float[] dst)
        {
            if (decoder == null) decoder = OpusCodecFactory.CreateDecoder(VoiceFormat.SampleRate, 1);
            try
            {
                if (data == null)
                    return decoder.Decode(ReadOnlySpan<byte>.Empty, new Span<float>(dst, 0, VoiceFormat.FrameSamples),
                        VoiceFormat.FrameSamples, false);
                return decoder.Decode(new ReadOnlySpan<byte>(data, 0, length), new Span<float>(dst, 0, dst.Length),
                    dst.Length, false);
            }
            catch (Exception) { return 0; } // corrupt packet: treat as lost
        }

        public void Dispose() { encoder = null; decoder = null; }
    }
}
