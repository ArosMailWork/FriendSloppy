// Opus settings and the encode side. CELT only ("restricted low delay"): in Concentus-Unity 1.0.1 the SILK / hybrid
// modes (VOIP application, in-band FEC) distort speech or decode it as silence. Guarded by VoiceCodecTests.
using System;
using System.Runtime.InteropServices;
using Adrenak.UniVoice;
using Concentus;
using Concentus.Enums;

namespace FriendSloppy.Voice
{
    public static class VoiceCodec
    {
        public const int SampleRate = VoiceCaptureChain.SampleRate, Bitrate = 64000;
        const int Complexity = 10, MaxPacket = 1000; // a packet must fit one unreliable network message

        public static IOpusEncoder CreateEncoder()
        {
            IOpusEncoder e = OpusCodecFactory.CreateEncoder(SampleRate, 1, OpusApplication.OPUS_APPLICATION_RESTRICTED_LOWDELAY);
            e.Bitrate = Bitrate;
            e.Complexity = Complexity;
            return e;
        }

        public static IOpusDecoder CreateDecoder() => OpusCodecFactory.CreateDecoder(SampleRate, 1);

        /// <summary>UniVoice input filter: 48 kHz mono float frame in, one Opus packet out. The frame timestamp becomes a
        /// media clock (start of the talk burst + samples sent), so the receiver can tell lost audio from silence.</summary>
        public sealed class EncodeFilter : IAudioFilter
        {
            readonly IOpusEncoder encoder = CreateEncoder();
            readonly byte[] packet = new byte[MaxPacket];
            long clock;

            public AudioFrame Run(AudioFrame input)
            {
                if (input.samples == null || input.samples.Length == 0) return input;
                ReadOnlySpan<float> samples = MemoryMarshal.Cast<byte, float>(input.samples);
                int bytes = encoder.Encode(samples, samples.Length, packet, packet.Length);

                long duration = samples.Length * TimeSpan.TicksPerSecond / SampleRate;
                if (input.timestamp - clock > TimeSpan.TicksPerSecond / 4) clock = input.timestamp; // new burst
                long stamp = clock;
                clock += duration;

                var data = new byte[bytes];
                Array.Copy(packet, data, bytes);
                return new AudioFrame { timestamp = stamp, frequency = SampleRate, channelCount = 1, samples = data };
            }
        }
    }
}
