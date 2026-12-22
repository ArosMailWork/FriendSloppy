using System;
using Mirror;

namespace FriendSloppy.Voice
{
    /// <summary>
    /// One encoded voice frame on the wire. Sent client -> server -> other clients on Channels.Unreliable.
    /// After deserialization <see cref="payload"/> points into Mirror's reader buffer and is only valid
    /// during the handler call - copy it if you need it later.
    /// </summary>
    public struct VoicePacketMessage : NetworkMessage
    {
        public uint speakerNetId;
        public ushort sequence;
        public ArraySegment<byte> payload;
    }

    public static class VoicePacketMessageSerializer
    {
        public static void WriteVoicePacketMessage(this NetworkWriter writer, VoicePacketMessage msg)
        {
            writer.WriteUInt(msg.speakerNetId);
            writer.WriteUShort(msg.sequence);
            writer.WriteArraySegmentAndSize(msg.payload);
        }

        public static VoicePacketMessage ReadVoicePacketMessage(this NetworkReader reader)
        {
            return new VoicePacketMessage
            {
                speakerNetId = reader.ReadUInt(),
                sequence = reader.ReadUShort(),
                payload = reader.ReadArraySegmentAndSize(),
            };
        }
    }
}
