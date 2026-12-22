using System;
using UnityEngine;

namespace FriendSloppy.Voice
{
    /// <summary>
    /// Local microphone pipeline: mic -> gain -> gate (voice activation / push-to-talk) -> encode -> send.
    /// Plain class, driven by <see cref="VoicePlayer"/> from Update.
    /// </summary>
    public sealed class VoiceCapture : IDisposable
    {
        readonly VoiceChatManager manager;
        readonly IMicrophoneSource mic;
        readonly IVoiceCodec codec;
        readonly uint speakerId;

        readonly float[] frame = new float[VoiceFormat.FrameSamples];
        readonly byte[] packet = new byte[VoiceFormat.MaxPacketBytes];
        ushort sequence;
        int hangover;

        public bool IsTransmitting { get; private set; }
        /// <summary>RMS of the last frame after gain (0..1), for level meters.</summary>
        public float Level { get; private set; }

        public VoiceCapture(VoiceChatManager manager, uint speakerId, IMicrophoneSource mic, IVoiceCodec codec)
        {
            this.manager = manager;
            this.speakerId = speakerId;
            this.mic = mic;
            this.codec = codec;
            mic.Start(manager.Settings.microphoneDevice);
        }

        public void Tick()
        {
            VoiceSettings s = manager.Settings;
            if (mic.Device != (s.microphoneDevice ?? "")) mic.Start(s.microphoneDevice);

            bool anySent = false;
            int guard = 10; // never spend more than ~200 ms of audio per frame
            while (guard-- > 0 && mic.TryReadFrame(frame))
            {
                ApplyGain(s.inputGain);
                Level = Rms();
                if (!ShouldTransmit(s)) continue;

                int n = codec.Encode(frame, packet);
                if (n <= 0) continue;
                manager.Transport.SendVoice(speakerId, sequence++, new ArraySegment<byte>(packet, 0, n));
                anySent = true;
            }

            bool now = anySent || (IsTransmitting && hangover > 0);
            if (now != IsTransmitting)
            {
                IsTransmitting = now;
                manager.RaiseSpeakingChanged(speakerId, now);
            }
        }

        bool ShouldTransmit(VoiceSettings s)
        {
            if (s.muteSelf || !manager.Transport.IsReady) { hangover = 0; return false; }

            if (s.inputMode == VoiceInputMode.PushToTalk)
            {
                hangover = manager.PushToTalkHeld ? 1 : 0;
                return manager.PushToTalkHeld;
            }

            if (Level >= s.activationThreshold) hangover = s.hangoverFrames + 1;
            if (hangover <= 0) return false;
            hangover--;
            return true;
        }

        void ApplyGain(float gain)
        {
            if (Mathf.Approximately(gain, 1f)) return;
            for (int i = 0; i < frame.Length; i++) frame[i] = Mathf.Clamp(frame[i] * gain, -1f, 1f);
        }

        float Rms()
        {
            double sum = 0;
            for (int i = 0; i < frame.Length; i++) sum += frame[i] * frame[i];
            return (float)Math.Sqrt(sum / frame.Length);
        }

        public void Dispose()
        {
            if (IsTransmitting) manager.RaiseSpeakingChanged(speakerId, false);
            IsTransmitting = false;
            mic.Dispose();
            codec.Dispose();
        }
    }
}
