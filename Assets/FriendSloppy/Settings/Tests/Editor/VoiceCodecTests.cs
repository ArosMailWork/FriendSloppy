using System;
using Adrenak.UniVoice;
using FriendSloppy.Voice;
using NUnit.Framework;

namespace FriendSloppy.Settings.Tests
{
    public class VoiceCodecTests
    {
        // Guards the encoder settings: the VOIP / FEC modes of the Opus library in use distort speech or decode it as silence.
        [TestCase(0.1f)]
        [TestCase(0.008f)]
        public void EncodedSpeechComesBackUndistorted(float level)
        {
            var encoder = new VoiceCodec.EncodeFilter();
            var decoder = VoiceCodec.CreateDecoder();
            float[] spoken = VoiceSignals.Speech(2f, level, false);
            var heard = new float[spoken.Length];
            var frame = new float[960];
            for (int f = 0; f < spoken.Length / 960; f++)
            {
                var bytes = new byte[960 * 4];
                Buffer.BlockCopy(spoken, f * 960 * 4, bytes, 0, bytes.Length);
                AudioFrame sent = encoder.Run(new AudioFrame { frequency = 48000, channelCount = 1, samples = bytes });
                Assert.That(sent.samples.Length, Is.LessThan(1000), "packet size");
                decoder.Decode(sent.samples, frame, 960, false);
                Array.Copy(frame, 0, heard, f * 960, 960);
            }
            Assert.That(VoiceSignals.BestSnrDb(spoken, heard, 700), Is.GreaterThan(15f));
            Assert.That(VoiceSignals.Db(heard) - VoiceSignals.Db(spoken), Is.InRange(-1f, 1f));
        }
    }
}
