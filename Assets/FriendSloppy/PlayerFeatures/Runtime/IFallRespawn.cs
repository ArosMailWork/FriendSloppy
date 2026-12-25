namespace FriendSloppy.PlayerFeatures
{
    /// <summary>A component on the player that brings it back after falling off the map; other fall rules stand down while it is active.</summary>
    public interface IFallRespawn
    {
        bool IsActive { get; }
    }
}
