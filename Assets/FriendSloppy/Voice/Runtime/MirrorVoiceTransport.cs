using System;
using Mirror;

namespace FriendSloppy.Voice
{
    /// <summary>
    /// Voice transport over Mirror. Client sends <see cref="VoicePacketMessage"/> to the server on the unreliable
    /// channel; the server validates the speaker id and relays to every other ready connection.
    /// Works in host mode too (host talks through Mirror's local connection, no socket involved).
    /// </summary>
    public sealed class MirrorVoiceTransport : IVoiceTransport
    {
        public event VoicePacketHandler PacketReceived;

        // Mirror clears its handler tables on Shutdown(), so remember what we registered them on.
        NetworkConnection registeredClientConnection;
        bool serverRegistered;

        public bool IsReady => NetworkClient.active && NetworkClient.isConnected;

        /// <summary>Server-side relay filter. Return false to skip a recipient (e.g. distance culling). Null = relay to all.</summary>
        public Func<NetworkConnectionToClient, NetworkConnectionToClient, bool> RelayFilter;

        public void Tick()
        {
            // client side
            if (NetworkClient.active)
            {
                if (!ReferenceEquals(registeredClientConnection, NetworkClient.connection))
                {
                    NetworkClient.ReplaceHandler<VoicePacketMessage>(OnClientPacket);
                    registeredClientConnection = NetworkClient.connection;
                }
            }
            else registeredClientConnection = null;

            // server side
            if (NetworkServer.active)
            {
                if (!serverRegistered)
                {
                    NetworkServer.ReplaceHandler<VoicePacketMessage>(OnServerPacket);
                    serverRegistered = true;
                }
            }
            else serverRegistered = false;
        }

        public void SendVoice(uint speakerNetId, ushort sequence, ArraySegment<byte> payload)
        {
            if (!IsReady) return;
            NetworkClient.Send(new VoicePacketMessage
            {
                speakerNetId = speakerNetId,
                sequence = sequence,
                payload = payload,
            }, Channels.Unreliable);
        }

        public void Shutdown()
        {
            if (registeredClientConnection != null && NetworkClient.active)
                NetworkClient.UnregisterHandler<VoicePacketMessage>();
            if (serverRegistered && NetworkServer.active)
                NetworkServer.UnregisterHandler<VoicePacketMessage>();
            registeredClientConnection = null;
            serverRegistered = false;
        }

        void OnClientPacket(VoicePacketMessage msg)
        {
            PacketReceived?.Invoke(msg.speakerNetId, msg.sequence, msg.payload);
        }

        void OnServerPacket(NetworkConnectionToClient sender, VoicePacketMessage msg)
        {
            // Security: a client may only speak with its own player identity.
            if (sender.identity == null || sender.identity.netId != msg.speakerNetId) return;
            if (msg.payload.Count == 0 || msg.payload.Count > VoiceFormat.MaxPacketBytes) return;

            foreach (NetworkConnectionToClient conn in NetworkServer.connections.Values)
            {
                if (conn == sender || !conn.isReady) continue;
                if (RelayFilter != null && !RelayFilter(sender, conn)) continue;
                // Serialized right now, so the segment into the reader buffer is still valid.
                conn.Send(msg, Channels.Unreliable);
            }
        }
    }
}
