namespace FriendSloppy.PlayerFeatures
{
    /// <summary>Called on the server just before a room reset puts this object back at its start pose.</summary>
    public interface IRoomResettable
    {
        void ServerOnRoomReset();
    }
}
