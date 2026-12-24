// Opus on both ends: native libopus (hybrid mode, in-band FEC) with the managed Concentus codec (CELT only, its SILK encoder
// distorts speech) as fallback. Both write and read standard Opus packets, so the two can talk to each other.
using System;
using Adrenak.UniVoice;
using Concentus;
using Concentus.Enums;
using UnityEngine;

namespace ProximityVoice
{
    public interface IVoiceEncoder
    {
        /// <summary>Encodes <paramref name="count"/> samples into <paramref name="packet"/>, returns the packet length.</summary>
        int Encode(float[] pcm, int count, byte[] packet);
    }

    public interface IVoiceDecoder
    {
        /// <summary>Returns the number of samples written. packet null = conceal a lost frame; fec = rebuild the frame
        /// BEFORE this packet from the redundancy it carries (falls back to concealment when it carries none).</summary>
        int Decode(byte[] packet, float[] pcm, int frameSize, bool fec);
    }

    public static class VoiceCodec
    {
        public const int SampleRate = VoiceCaptureChain.SampleRate, Bitrate = 64000;
        const int ExpectedLossPercent = 10; // how much redundancy the encoder spends on lost packets
        const int MaxPacket = 1100;         // a packet must fit one unreliable network message (< 1200 bytes)

        static bool nativeFailed;

        public static IVoiceEncoder CreateEncoder() => Native(() => new LibOpus.Encoder(Bitrate, ExpectedLossPercent)) ?? CreateManagedEncoder();

        public static IVoiceDecoder CreateDecoder() => Native<IVoiceDecoder>(() => new LibOpus.Decoder()) ?? CreateManagedDecoder();

        public static IVoiceEncoder CreateManagedEncoder() => new ManagedEncoder();

        public static IVoiceDecoder CreateManagedDecoder() => new ManagedDecoder();

        static T Native<T>(Func<T> create) where T : class
        {
            if (nativeFailed) return null;
            try { return create(); }
            catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException || e is BadImageFormatException)
            {
                nativeFailed = true;
                Debug.LogWarning("Voice: opus could not be loaded, using the managed codec. " + e.Message);
                return null;
            }
        }

        sealed class ManagedEncoder : IVoiceEncoder
        {
            readonly IOpusEncoder encoder = OpusCodecFactory.CreateEncoder(SampleRate, 1, OpusApplication.OPUS_APPLICATION_RESTRICTED_LOWDELAY);

            public ManagedEncoder()
            {
                encoder.Bitrate = Bitrate;
                encoder.Complexity = 10;
            }

            public int Encode(float[] pcm, int count, byte[] packet) => encoder.Encode(pcm.AsSpan(0, count), count, packet, packet.Length);
        }

        sealed class ManagedDecoder : IVoiceDecoder
        {
            readonly IOpusDecoder decoder = OpusCodecFactory.CreateDecoder(SampleRate, 1);

            public int Decode(byte[] packet, float[] pcm, int frameSize, bool fec) =>
                decoder.Decode(packet ?? ReadOnlySpan<byte>.Empty, pcm.AsSpan(0, frameSize), frameSize, fec);
        }

        /// <summary>UniVoice input filter: 48 kHz mono float frame in, one Opus packet out. The frame timestamp becomes a
        /// media clock (counts every microphone frame, sent or not), so the receiver can tell lost audio from silence. A frame
        /// without samples (mic closed) ends the burst with <see cref="SilenceFrames"/> frames of silence, then nothing.</summary>
        public sealed class EncodeFilter : IAudioFilter
        {
            readonly IVoiceEncoder encoder = CreateEncoder();
            readonly byte[] packet = new byte[MaxPacket];
            float[] samples = new float[VoiceCaptureChain.FrameSize];
            long clock;
            int tail; // silence frames still to send

            static readonly byte[] Silence = { 0xF8, 0xFF, 0xFE }; // Opus: 20 ms of nothing

            /// <summary>Sent after speech, as Discord does, so the receiver's decoder fades out instead of guessing.</summary>
            public const int SilenceFrames = 5;

            public AudioFrame Run(AudioFrame input)
            {
                if (input.samples == null) return input;
                int count = input.samples.Length / sizeof(float);
                if (count > 0)
                {
                    if (samples.Length < count) samples = new float[count];
                    Buffer.BlockCopy(input.samples, 0, samples, 0, input.samples.Length);
                    tail = SilenceFrames;
                }
                else
                {
                    if (tail == 0)
                    {
                        clock += VoiceCaptureChain.FrameSize * TimeSpan.TicksPerSecond / SampleRate; // unsent time passes too
                        return input;
                    }
                    // The first one is encoded: it carries the last milliseconds still inside the encoder.
                    if (tail-- < SilenceFrames) return Packet(input.timestamp, (byte[])Silence.Clone(), VoiceCaptureChain.FrameSize);
                    count = VoiceCaptureChain.FrameSize;
                    Array.Clear(samples, 0, count);
                }
                int bytes = encoder.Encode(samples, count, packet);
                var data = new byte[bytes];
                Array.Copy(packet, data, bytes);
                return Packet(input.timestamp, data, count);
            }

            AudioFrame Packet(long timestamp, byte[] data, int count)
            {
                long duration = count * TimeSpan.TicksPerSecond / SampleRate;
                // Timestamps arrive in bursts (once per rendered frame): only a real break in the microphone moves the clock.
                if (timestamp - clock > TimeSpan.TicksPerSecond) clock = timestamp;
                long stamp = clock;
                clock += duration;

                return new AudioFrame { timestamp = stamp, frequency = SampleRate, channelCount = 1, samples = data };
            }
        }
    }
}
