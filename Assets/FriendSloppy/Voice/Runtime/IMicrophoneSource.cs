using System;

namespace FriendSloppy.Voice
{
    /// <summary>Produces mono 48 kHz PCM in fixed 20 ms frames.</summary>
    public interface IMicrophoneSource : IDisposable
    {
        string Device { get; }
        bool IsRecording { get; }

        /// <summary>Start (or restart) recording. Null or empty device = system default.</summary>
        void Start(string device);
        void Stop();

        /// <summary>Copies the next full frame (<see cref="VoiceFormat.FrameSamples"/> floats) into dst. False if none is ready yet.</summary>
        bool TryReadFrame(float[] dst);
    }
}
