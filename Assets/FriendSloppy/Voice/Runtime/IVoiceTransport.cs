using System;

namespace FriendSloppy.Voice
{
    /// <summary>Called for every received voice packet. The payload segment is valid ONLY during the call.</summary>
    public delegate void VoicePacketHandler(uint speakerNetId, ushort sequence, ArraySegment<byte> payload);

    /// <summary>Moves encoded voice frames between peers. Implementations: Mirror (network) and loopback (offline).</summary>
    public interface IVoiceTransport
    {
        /// <summary>True when packets can currently be sent.</summary>
        bool IsReady { get; }

        /// <summary>Raised on the main thread for every packet from another speaker.</summary>
        event VoicePacketHandler PacketReceived;

        /// <summary>Send one packet. The payload is serialized immediately; the caller may reuse its buffer afterwards.</summary>
        void SendVoice(uint speakerNetId, ushort sequence, ArraySegment<byte> payload);

        /// <summary>Called every frame by the manager (used to (re)register network handlers).</summary>
        void Tick();

        void Shutdown();
    }

    /// <summary>Offline test transport: every sent packet is delivered straight back to the local listener.</summary>
    public sealed class LoopbackVoiceTransport : IVoiceTransport
    {
        public bool IsReady => true;
        public event VoicePacketHandler PacketReceived;

        public void SendVoice(uint speakerNetId, ushort sequence, ArraySegment<byte> payload)
            => PacketReceived?.Invoke(speakerNetId, sequence, payload);

        public void Tick() { }
        public void Shutdown() { }
    }
}
