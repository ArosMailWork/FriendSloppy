using System;

namespace FriendSloppy.Voice
{
    /// <summary>Encodes/decodes one 20 ms mono 48 kHz frame. One instance per direction/speaker (codecs are stateful).</summary>
    public interface IVoiceCodec : IDisposable
    {
        /// <summary>Encode FrameSamples floats (-1..1) into dst. Returns bytes written (0 on failure).</summary>
        int Encode(float[] pcm, byte[] dst);

        /// <summary>
        /// Decode a packet into dst (needs room for at least 5760 floats). data == null means "packet lost":
        /// produce concealment audio of one frame. Returns samples written (0 on failure).
        /// </summary>
        int Decode(byte[] data, int length, float[] dst);
    }
}
