using System;
using System.Threading;

namespace FriendSloppy.Voice
{
    /// <summary>Lock-free single-producer / single-consumer float ring buffer (main thread writes, FMOD thread reads).</summary>
    public sealed class PcmRingBuffer
    {
        readonly float[] buffer;
        readonly int mask;
        int writeCounter; // only changed by the producer
        int readCounter;  // only changed by the consumer

        public PcmRingBuffer(int capacityPowerOfTwo)
        {
            buffer = new float[capacityPowerOfTwo];
            mask = capacityPowerOfTwo - 1;
        }

        /// <summary>Samples currently stored (safe to call from either side; slightly stale).</summary>
        public int Count => unchecked(Volatile.Read(ref writeCounter) - Volatile.Read(ref readCounter));

        /// <summary>Producer. Returns how many samples were stored (less than count when full).</summary>
        public int Write(float[] src, int offset, int count)
        {
            int w = writeCounter;
            int free = buffer.Length - unchecked(w - Volatile.Read(ref readCounter));
            if (count > free) count = free;
            for (int i = 0; i < count; i++) buffer[(w + i) & mask] = src[offset + i];
            Volatile.Write(ref writeCounter, unchecked(w + count));
            return count;
        }

        /// <summary>Consumer. Returns how many samples were read.</summary>
        public int Read(float[] dst, int count)
        {
            int r = readCounter;
            int avail = unchecked(Volatile.Read(ref writeCounter) - r);
            if (count > avail) count = avail;
            for (int i = 0; i < count; i++) dst[i] = buffer[(r + i) & mask];
            Volatile.Write(ref readCounter, unchecked(r + count));
            return count;
        }
    }
}
