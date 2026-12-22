// Lets the player ask a prop "was it me who carried you?" without Player referencing Grab. Implemented by Grabbable.
namespace FriendSloppy.PlayerFeatures
{
    public interface IHandledProp
    {
        /// <summary>Server only: this player holds the prop now, or let go of / threw it less than graceSeconds ago.</summary>
        bool IsHandledBy(uint playerNetId, float graceSeconds);
    }
}
