namespace FriendSloppy.PlayerFeatures
{
    /// <summary>Called on the server just before a room reset puts this object back at its start pose.</summary>
    public interface IRoomResettable
    {
        void ServerOnRoomReset();
    }

    /// <summary>Marker: a room reset never captures or moves this object (it manages its own place).</summary>
    public interface IRoomResetExempt { }
}
