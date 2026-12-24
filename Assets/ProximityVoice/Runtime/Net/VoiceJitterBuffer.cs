// Receive side of one speaker: puts packets back in order, waits just long enough to ride out network jitter (grows fast,
// shrinks slowly), rebuilds a lost packet from the next one (in-band FEC) and hides other lost or late ones with Opus
// concealment that fades out. Plays up to 0.5 % faster or slower to follow the sender's clock. Push() on the main
// thread, Read() on the audio thread.
using System;
using System.Collections.Generic;

namespace ProximityVoice
{
    public sealed class VoiceJitterBuffer
    {
        const int Rate = VoiceCodec.SampleRate, Frame = VoiceCaptureChain.FrameSize;
        const long FrameTicks = TimeSpan.TicksPerSecond * Frame / Rate;
        const int MinDelayMs = 40, MaxDelayMs = 240, MarginMs = 20;
        const int HistorySize = 150;      // packets the delay estimate looks back over (3 s)
        const int MaxConcealed = 3;       // concealed frames in a row before going silent
        const int MaxExcessMs = 60;       // this much above the target delay: skip a frame to catch up
        const int MaxQueueMs = 1000;      // hard limit; below it a pile-up is played off by blending frames together
        const int BurstGap = 10;          // a hole of more frames than this is a new talk burst
        const int Fade = 240;             // 5 ms fade after silence
        const float MaxStretch = 0.005f;  // largest speed change (0.5 % is not heard as a pitch change)
        const float StretchPerMs = 0.0005f; // speed change per ms of queue above or below the target
        const float DeadZoneMs = 10f;     // the queue moves in 20 ms steps: leave this much alone
        const float Smoothing = 0.02f;    // share of the newest queue length in the average (about 1 s)

        readonly object gate = new object();
        readonly IVoiceDecoder decoder = VoiceCodec.CreateDecoder();
        readonly PeakLimiter limiter = PeakLimiter.ForReceive();
        readonly SortedList<long, byte[]> queue = new SortedList<long, byte[]>();
        readonly long[] offsets = new long[HistorySize];
        readonly float[] pcm = new float[Frame * 6], next = new float[Frame * 6];
        int offsetCount, offsetPos, pcmCount, pcmPos, concealed;
        int readMs; // audio taken by one Read: the queue must cover that much at once
        long expected = long.MinValue, waitingSince;
        bool playing;
        float queuedMs, speed = 1f, phase = 1f;
        float s0, s1, s2, s3; // the last four samples, for reading between them
        float level; // gain at the end of the last output; below 1 the next real audio ramps up from it
        float applied = 1f; // <see cref="Gain"/> at the end of the last decoded block

        /// <summary>Boost above 100 % (1 = none). Applied here, in front of the limiter, so a boosted voice is turned down
        /// cleanly at its peaks instead of distorting later.</summary>
        public volatile float Gain = 1f;

        /// <summary>Delay currently aimed for.</summary>
        public int TargetDelayMs { get; private set; } = MinDelayMs;
        /// <summary>Playback speed in use: above 1 when the sender's clock runs fast and audio piles up.</summary>
        public float Speed { get { lock (gate) return speed; } }
        /// <summary>Audio waiting to be played.</summary>
        public int BufferedMs { get { lock (gate) return queue.Count * 20; } }

        /// <summary>A packet arrived. timestamp = the sender's media clock, now = local clock, both in ticks.</summary>
        public void Push(long timestamp, byte[] packet, long now)
        {
            if (packet == null || packet.Length == 0) return;
            lock (gate)
            {
                // How late this packet is against the best recent one = the jitter we have to wait out.
                offsets[offsetPos] = now - timestamp;
                offsetPos = (offsetPos + 1) % HistorySize;
                offsetCount = Math.Min(offsetCount + 1, HistorySize);
                long min = long.MaxValue, max = long.MinValue;
                for (int i = 0; i < offsetCount; i++) { min = Math.Min(min, offsets[i]); max = Math.Max(max, offsets[i]); }
                long wait = Math.Max((max - min) / TimeSpan.TicksPerMillisecond, readMs) + MarginMs;
                TargetDelayMs = (int)Math.Min(MaxDelayMs, Math.Max(MinDelayMs, wait));

                if (playing && timestamp < expected) return; // its turn has passed
                if (queue.Count == 0 && !playing) waitingSince = now;
                queue[timestamp] = packet;
                while (queue.Count * 20 > MaxQueueMs)
                {
                    queue.RemoveAt(0);
                    if (playing) expected = queue.Keys[0]; // dropped on purpose: not to be rebuilt as a lost one
                }
            }
        }

        /// <summary>Fills the whole array with the next audio (silence while there is nothing to play).</summary>
        public void Read(float[] output, int count, long now)
        {
            lock (gate)
            {
                readMs = count * 1000 / Rate;
                int done = 0;
                while (done < count)
                {
                    for (; phase >= 1f; phase -= 1f)
                    {
                        if (pcmPos >= pcmCount)
                        {
                            if (!DecodeNext(now))
                            {
                                Array.Clear(output, done, count - done);
                                level = s0 = s1 = s2 = s3 = 0f;
                                return;
                            }
                            Boost();
                            limiter.Process(pcm, pcmCount);
                        }
                        s0 = s1; s1 = s2; s2 = s3; s3 = pcm[pcmPos++];
                    }
                    // Cubic (Catmull-Rom) between s1 and s2; at speed 1 and phase 0 this is s1 itself.
                    output[done++] = s1 + 0.5f * phase * (s2 - s0 + phase * (2f * s0 - 5f * s1 + 4f * s2 - s3
                                     + phase * (3f * (s1 - s2) + s3 - s0)));
                    phase += speed;
                }
            }
        }

        void Boost()
        {
            float to = Gain;
            if (to == 1f && applied == 1f) return;
            for (int i = 0; i < pcmCount; i++) pcm[i] *= applied + (to - applied) * (i + 1) / pcmCount; // ramp: no steps
            applied = to;
        }

        // Too much or too little waiting on average means the two clocks differ: play slightly faster or slower.
        void FollowClock()
        {
            queuedMs += (queue.Count * 20 - queuedMs) * Smoothing;
            float off = queuedMs - TargetDelayMs;
            off = off > DeadZoneMs ? off - DeadZoneMs : off < -DeadZoneMs ? off + DeadZoneMs : 0f;
            speed = 1f + Math.Max(-MaxStretch, Math.Min(MaxStretch, off * StretchPerMs));
        }

        bool DecodeNext(long now)
        {
            if (!playing)
            {
                if (queue.Count == 0) return false;
                long waited = (now - waitingSince) / TimeSpan.TicksPerMillisecond;
                if (queue.Count * 20 < TargetDelayMs && waited < TargetDelayMs) return false;
                playing = true;
                expected = queue.Keys[0];
                concealed = 0;
                level = 0f;
                queuedMs = TargetDelayMs;
                speed = 1f;
            }

            while (queue.Count > 0 && queue.Keys[0] < expected) queue.RemoveAt(0);

            FollowClock();
            if (queue.Count == 0)
            {
                // Late or end of speech: conceal without moving on, so a late packet still plays.
                if (concealed >= MaxConcealed) { playing = false; return false; }
                Conceal();
                return true;
            }

            long missing = (queue.Keys[0] - expected) / FrameTicks;
            if (missing > 0 && missing <= BurstGap)
            {
                Conceal(missing == 1 ? queue.Values[0] : null); // lost: a later packet is already here
                expected += FrameTicks;
                return true;
            }

            expected = queue.Keys[0];
            pcmCount = Take(pcm);
            if (queue.Count * 20 > TargetDelayMs + MaxExcessMs && queue.Keys[0] - expected < FrameTicks)
            {
                // Too much queued: blend this frame into the next one, which drops 20 ms without a click.
                int n = Take(next);
                int overlap = Math.Min(n, pcmCount);
                for (int i = 0; i < overlap; i++)
                {
                    float t = (i + 0.5f) / overlap;
                    next[i] = pcm[i] * (1f - t) + next[i] * t;
                }
                Array.Copy(next, pcm, n);
                pcmCount = n;
            }

            RampIn();
            pcmPos = 0;
            return true;
        }

        // Real audio after silence or a fade starts gently.
        void RampIn()
        {
            if (level < 1f)
            {
                for (int i = 0; i < Fade && i < pcmCount; i++) pcm[i] *= level + (1f - level) * i / Fade;
                level = 1f;
            }
            concealed = 0;
        }

        int Take(float[] into)
        {
            byte[] packet = queue.Values[0];
            queue.RemoveAt(0);
            int n = decoder.Decode(packet, into, into.Length, false);
            expected += n * TimeSpan.TicksPerSecond / Rate;
            return n;
        }

        /// <summary>One missing frame. <paramref name="following"/> = the packet right after it, when it is already here.</summary>
        void Conceal(byte[] following = null)
        {
            pcmCount = decoder.Decode(following, pcm, Frame, following != null);
            pcmPos = 0;
            if (following != null) { RampIn(); return; } // rebuilt, not guessed: no fade
            // One lost frame stays at full level; a longer hole fades to silence by the last concealed frame.
            float to = concealed == 0 ? 1f : Math.Max(0f, 1f - (float)concealed / (MaxConcealed - 1));
            float from = level;
            for (int i = 0; i < pcmCount; i++) pcm[i] *= from + (to - from) * i / pcmCount;
            level = to;
            concealed++;
        }
    }
}
