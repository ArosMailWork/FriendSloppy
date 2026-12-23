// The microphone as a UniVoice input: records with Unity, runs the capture chain and hands out processed 20 ms frames
// (48 kHz mono). Reads the clip itself because UniMic 3.4 drops half of a stereo microphone and clicks once a second.
using System;
using System.Runtime.InteropServices;
using Adrenak.UniVoice;
using UnityEngine;

namespace FriendSloppy.Voice
{
    public sealed class VoiceMicInput : IAudioInput
    {
        const int ClipSeconds = 1;

        public event Action<AudioFrame> OnFrameReady;
        /// <summary>Every processed frame, also while nothing is being sent. The array is reused.</summary>
        public event Action<float[]> Processed;

        public string Device { get; }
        public int Frequency { get; }
        public int Channels { get; }

        readonly VoiceCaptureChain chain;
        readonly Action<float[]> onFrame;
        readonly AudioClip clip;
        float[] buffer = new float[0];
        int position;

        public VoiceMicInput(string device, VoiceCaptureChain chain)
        {
            Device = device;
            this.chain = chain;
            onFrame = Emit;
            Microphone.GetDeviceCaps(device, out int min, out int max);
            Frequency = max <= 0 ? VoiceCaptureChain.SampleRate : Mathf.Clamp(VoiceCaptureChain.SampleRate, min, max);
            clip = Microphone.Start(device, true, ClipSeconds, Frequency);
            Channels = clip != null ? clip.channels : 0;
        }

        /// <summary>Call every frame: processes whatever was recorded since the last call.</summary>
        public void Poll()
        {
            if (clip == null) return;
            int now = Microphone.GetPosition(Device);
            if (now == position || now < 0) return;
            if (now < position) // the clip wrapped around
            {
                Read(position, clip.samples - position);
                position = 0;
            }
            Read(position, now - position);
            position = now;
        }

        void Read(int from, int frames)
        {
            if (frames <= 0) return;
            int length = frames * Channels;
            // GetData fills the whole array, so it must be exactly this long.
            if (buffer.Length != length) buffer = new float[length];
            clip.GetData(buffer, from);
            chain.Process(buffer, Frequency, Channels, onFrame);
        }

        void Emit(float[] frame)
        {
            Processed?.Invoke(frame);
            if (OnFrameReady == null) return;
            var bytes = new byte[frame.Length * sizeof(float)];
            MemoryMarshal.AsBytes(frame.AsSpan()).CopyTo(bytes);
            OnFrameReady(new AudioFrame
            {
                timestamp = DateTime.UtcNow.Ticks, frequency = VoiceCaptureChain.SampleRate, channelCount = 1, samples = bytes,
            });
        }

        public void Dispose()
        {
            if (clip == null) return;
            Microphone.End(Device);
            UnityEngine.Object.Destroy(clip);
        }
    }
}
