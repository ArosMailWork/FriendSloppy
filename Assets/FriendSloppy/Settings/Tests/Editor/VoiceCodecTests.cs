using System;
using Adrenak.UniVoice;
using FriendSloppy.Voice;
using NUnit.Framework;

namespace FriendSloppy.Settings.Tests
{
    public class VoiceCodecTests
    {
        // Guards the encoder settings, for every pair of native and managed (fallback) ends.
        [TestCase(0.1f, false, false)]
        [TestCase(0.1f, false, true)]
        [TestCase(0.008f, false, false)]
        [TestCase(0.1f, true, false)]
        [TestCase(0.1f, true, true)]
        [TestCase(0.008f, true, true)]
        public void EncodedSpeechComesBackUndistorted(float level, bool managedSender, bool managedReceiver)
        {
            IVoiceEncoder encoder = managedSender ? VoiceCodec.CreateManagedEncoder() : VoiceCodec.CreateEncoder();
            IVoiceDecoder decoder = managedReceiver ? VoiceCodec.CreateManagedDecoder() : VoiceCodec.CreateDecoder();
            float[] spoken = VoiceSignals.Speech(2f, level, false);
            var heard = new float[spoken.Length];
            var frame = new float[960];
            var input = new float[960];
            var packet = new byte[1100];
            for (int f = 0; f < spoken.Length / 960; f++)
            {
                Array.Copy(spoken, f * 960, input, 0, 960);
                var sent = new byte[encoder.Encode(input, 960, packet)];
                Array.Copy(packet, sent, sent.Length);
                Assert.That(sent.Length, Is.InRange(1, 1100), "packet size");
                decoder.Decode(sent, frame, 960, false);
                Array.Copy(frame, 0, heard, f * 960, 960);
            }
            Assert.That(VoiceSignals.BestSnrDb(spoken, heard, 700), Is.GreaterThan(15f));
            Assert.That(VoiceSignals.Db(heard) - VoiceSignals.Db(spoken), Is.InRange(-1f, 1f));
        }

        // Every tenth packet is lost: the next one must bring it back, not just hide it.
        [TestCase(false)]
        [TestCase(true)]
        public void LostFrameIsRebuiltFromTheNextPacket(bool managedReceiver)
        {
            IVoiceEncoder encoder = VoiceCodec.CreateEncoder();
            IVoiceDecoder decoder = managedReceiver ? VoiceCodec.CreateManagedDecoder() : VoiceCodec.CreateDecoder();
            float[] spoken = VoiceSignals.Speech(4f, 0.1f, false);
            var packets = new byte[spoken.Length / 960][];
            var input = new float[960];
            var packet = new byte[1100];
            for (int f = 0; f < packets.Length; f++)
            {
                Array.Copy(spoken, f * 960, input, 0, 960);
                packets[f] = new byte[encoder.Encode(input, 960, packet)];
                Array.Copy(packet, packets[f], packets[f].Length);
            }
            var heard = new float[spoken.Length];
            var frame = new float[960];
            for (int f = 0; f < packets.Length - 1; f++)
            {
                bool lost = f % 10 == 5;
                decoder.Decode(packets[lost ? f + 1 : f], frame, 960, lost);
                Array.Copy(frame, 0, heard, f * 960, 960);
            }
            // Only the rebuilt frames are compared (the codec delays the audio by up to 700 samples).
            double best = -99;
            for (int lag = 0; lag < 700; lag++)
            {
                double signal = 0, error = 1e-20;
                for (int f = 15; f < packets.Length - 2; f += 10)
                    for (int i = f * 960; i < (f + 1) * 960; i++)
                    {
                        double d = heard[i + lag] - spoken[i];
                        signal += spoken[i] * spoken[i];
                        error += d * d;
                    }
                best = Math.Max(best, 10 * Math.Log10(signal / error));
            }
            Assert.That(best, Is.GreaterThan(8.0)); // concealment alone gives about 0 dB
        }
    }
}
