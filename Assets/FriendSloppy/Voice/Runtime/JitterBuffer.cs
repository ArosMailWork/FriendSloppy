using System;

namespace FriendSloppy.Voice
{
    public enum JitterPop
    {
        /// <summary>Nothing to play right now (still buffering, or the speaker is silent).</summary>
        Wait,
        /// <summary>The next packet is returned.</summary>
        Ready,
        /// <summary>The next packet is missing but newer ones exist: play concealment (PLC) for one frame.</summary>
        Lost,
    }

    /// <summary>
    /// Per-speaker reordering buffer for encoded frames. Main-thread only.
    /// Packets are ordered by 16-bit sequence number, late/duplicate ones are dropped, and playout starts
    /// after a short delay so small network jitter is absorbed.
    /// </summary>
    public sealed class JitterBuffer
    {
        const int Slots = 32;
        const float IdleTimeout = 0.3f;

        readonly byte[][] data = new byte[Slots][];
        readonly int[] lengths = new int[Slots];
        readonly ushort[] seqs = new ushort[Slots];
        readonly bool[] used = new bool[Slots];

        readonly float startDelay;
        readonly int startDepth;
        readonly int maxDepth;

        int count;
        ushort next, highest;
        bool started;
        float firstPushTime, lastPushTime;

        /// <summary>True while a talk spurt is being played or buffered.</summary>
        public bool Active => started || count > 0;
        public float LastPushTime => lastPushTime;

        public JitterBuffer(float targetDelaySeconds)
        {
            startDelay = targetDelaySeconds;
            startDepth = Math.Max(1, (int)Math.Round(targetDelaySeconds / VoiceFormat.FrameSeconds));
            maxDepth = startDepth + 6;
            for (int i = 0; i < Slots; i++) data[i] = new byte[VoiceFormat.MaxPacketBytes];
        }

        public void Reset()
        {
            Array.Clear(used, 0, Slots);
            count = 0;
            started = false;
        }

        /// <summary>Stores a copy of the payload. The segment may be invalid after this call returns.</summary>
        public void Push(ushort seq, ArraySegment<byte> payload, float now)
        {
            if (payload.Count == 0 || payload.Count > VoiceFormat.MaxPacketBytes) return;

            if (count == 0 && !started)
            {
                next = seq; highest = seq; firstPushTime = now;
            }
            int diff = (short)(seq - next);
            if (diff < 0 && started) return;          // late: its slot was already played or skipped
            if (count == 0 && started && diff > 0) next = seq;  // silence gap: nothing to wait for
            diff = (short)(seq - next);
            if (diff < 0) { next = seq; diff = 0; }   // not started yet: earlier packet arrived first
            if (diff >= Slots)                         // huge jump: resync
            {
                Reset();
                next = seq; highest = seq; firstPushTime = now; diff = 0;
            }

            int slot = seq % Slots;
            if (used[slot] && seqs[slot] == seq) return; // duplicate
            if (used[slot]) count--;                     // stale entry in the way
            Buffer.BlockCopy(payload.Array, payload.Offset, data[slot], 0, payload.Count);
            lengths[slot] = payload.Count;
            seqs[slot] = seq;
            used[slot] = true;
            count++;
            if (count == 1 || (short)(seq - highest) > 0) highest = seq;
            lastPushTime = now;
        }

        public JitterPop Pop(float now, out byte[] payload, out int length)
        {
            payload = null; length = 0;

            if (count == 0)
            {
                if (started && now - lastPushTime > IdleTimeout) Reset();
                return JitterPop.Wait;
            }

            if (!started)
            {
                int depth = (short)(highest - next) + 1;
                if (now - firstPushTime < startDelay && depth < startDepth) return JitterPop.Wait;
                started = true;
            }

            // Burst arrived (e.g. after a stall): skip ahead to keep latency bounded.
            int d = (short)(highest - next) + 1;
            if (d > maxDepth)
            {
                int drop = d - startDepth;
                for (int i = 0; i < drop; i++)
                {
                    int s = next % Slots;
                    if (used[s] && seqs[s] == next) { used[s] = false; count--; }
                    next++;
                }
                if (count == 0) return JitterPop.Wait;
            }

            int slot = next % Slots;
            next++;
            if (used[slot] && seqs[slot] == (ushort)(next - 1))
            {
                used[slot] = false;
                count--;
                payload = data[slot];
                length = lengths[slot];
                return JitterPop.Ready;
            }
            return JitterPop.Lost;
        }
    }
}
