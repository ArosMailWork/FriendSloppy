using System;
using UnityEngine;

namespace FriendSloppy.Voice
{
    /// <summary>
    /// Records with UnityEngine.Microphone into a looping 2 s clip, resamples to 48 kHz mono when the
    /// device cannot run at 48 kHz, and hands out 20 ms frames.
    /// </summary>
    public sealed class UnityMicrophoneSource : IMicrophoneSource
    {
        const int ClipSeconds = 2;

        AudioClip clip;
        string device = "";
        string startedDevice;
        int clipFreq, clipSamples, readPos, blockSize;
        float[] block;

        // resampler state (linear interpolation)
        double phase, step;
        float lastSample;

        // FIFO of 48 kHz samples
        readonly float[] fifo = new float[VoiceFormat.FrameSamples * 16];
        int fifoHead, fifoCount;

        public string Device => device;
        public bool IsRecording => clip != null && Microphone.IsRecording(startedDevice);

        public void Start(string deviceName)
        {
            Stop();
            device = deviceName ?? "";
            startedDevice = ResolveDevice(device);

            int min = 0, max = 0;
            Microphone.GetDeviceCaps(startedDevice, out min, out max);
            int freq = VoiceFormat.SampleRate;
            if (min != 0 || max != 0) freq = Mathf.Clamp(freq, min, max);

            clip = Microphone.Start(startedDevice, true, ClipSeconds, freq);
            if (clip == null) return;

            clipFreq = clip.frequency;
            clipSamples = clip.samples;
            blockSize = Mathf.Max(1, clipFreq / 100); // 10 ms
            block = new float[blockSize * clip.channels];
            readPos = 0;
            phase = 0; lastSample = 0;
            step = clipFreq / (double)VoiceFormat.SampleRate;
            fifoHead = fifoCount = 0;
        }

        public void Stop()
        {
            if (clip != null)
            {
                if (Microphone.IsRecording(startedDevice)) Microphone.End(startedDevice);
                UnityEngine.Object.Destroy(clip);
                clip = null;
            }
        }

        public bool TryReadFrame(float[] dst)
        {
            Pump();
            if (fifoCount < VoiceFormat.FrameSamples) return false;
            for (int i = 0; i < VoiceFormat.FrameSamples; i++)
            {
                dst[i] = fifo[fifoHead];
                fifoHead = (fifoHead + 1) % fifo.Length;
            }
            fifoCount -= VoiceFormat.FrameSamples;
            return true;
        }

        public void Dispose() => Stop();

        static string ResolveDevice(string wanted)
        {
            if (string.IsNullOrEmpty(wanted)) return null;
            foreach (string d in Microphone.devices)
                if (d == wanted) return d;
            return null; // unknown name -> default device
        }

        void Pump()
        {
            if (clip == null) return;
            int pos = Microphone.GetPosition(startedDevice);
            if (pos < 0) return;

            int available = pos - readPos;
            if (available < 0) available += clipSamples;
            // we fell far behind (hitch): skip ahead instead of sending stale audio
            if (available > clipSamples - 2 * blockSize)
            {
                readPos = (pos - blockSize + clipSamples) % clipSamples;
                available = blockSize;
            }

            int channels = clip.channels;
            while (available >= blockSize)
            {
                if (readPos + blockSize > clipSamples) readPos = 0; // clip length not a multiple of the block (odd rates)
                clip.GetData(block, readPos);
                readPos = (readPos + blockSize) % clipSamples;
                available -= blockSize;

                if (channels > 1) DownmixInPlace(channels);
                Feed(block, blockSize);
            }
        }

        void DownmixInPlace(int channels)
        {
            for (int i = 0; i < blockSize; i++)
            {
                float sum = 0;
                for (int c = 0; c < channels; c++) sum += block[i * channels + c];
                block[i] = sum / channels;
            }
        }

        void Feed(float[] src, int n)
        {
            if (clipFreq == VoiceFormat.SampleRate)
            {
                for (int i = 0; i < n; i++) Push(src[i]);
                return;
            }

            // Linear resampler. Position 0 = src[0], position -1 = last sample of the previous block.
            while (true)
            {
                int i = (int)Math.Floor(phase);
                if (i + 1 > n - 1) break;
                float a = i < 0 ? lastSample : src[i];
                float b = src[i + 1];
                Push(a + (b - a) * (float)(phase - i));
                phase += step;
            }
            phase -= n;
            lastSample = src[n - 1];
        }

        void Push(float s)
        {
            if (fifoCount >= fifo.Length) return; // consumer too slow: drop
            fifo[(fifoHead + fifoCount) % fifo.Length] = s;
            fifoCount++;
        }
    }
}
