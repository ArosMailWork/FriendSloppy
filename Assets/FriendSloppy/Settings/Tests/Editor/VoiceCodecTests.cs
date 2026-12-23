using System;
using System.Linq;
using Adrenak.UniVoice;
using Adrenak.UniVoice.Filters;
using FriendSloppy.Voice;
using NUnit.Framework;

namespace FriendSloppy.Settings.Tests
{
    public class VoiceCodecTests
    {
        // Guards the encoder settings: at 24 kHz the Opus library in use decodes voice as silence.
        [TestCase(16000)]
        [TestCase(44100)]
        [TestCase(48000)]
        public void EncodedVoiceComesBackAsLoudAsItWasSpoken(int micRate)
        {
            var encoder = new ConcentusEncodeFilter(FriendSloppy.Voice.VoiceSettings.EncodeFrequency, encoderBitrate: new FriendSloppy.Voice.VoiceSettings().bitrate);
            var decoder = new ConcentusDecodeFilter();
            float peak = 0f;
            for (int frame = 0, n = 0; frame < 25; frame++)
            {
                var samples = new float[micRate / 50];
                for (int i = 0; i < samples.Length; i++, n++) samples[i] = 0.4f * (float)Math.Sin(2 * Math.PI * 440 * n / micRate);
                AudioFrame sent = encoder.Run(new AudioFrame { frequency = micRate, channelCount = 1, samples = Utils.Bytes.FloatsToBytes(samples) });
                float[] heard = Utils.Bytes.BytesToFloats(decoder.Run(sent).samples);
                if (frame >= 5) peak = Math.Max(peak, heard.Max(Math.Abs));
            }
            Assert.That(peak, Is.InRange(0.3f, 0.5f));
        }
    }
}
