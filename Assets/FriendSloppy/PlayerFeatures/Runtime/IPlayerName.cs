// Optional component on a player that supplies its display name (implemented by PlayerProfile).
// Lives in the glue module so features can show names without referencing Player, Lobby or Steam.
namespace FriendSloppy.PlayerFeatures
{
    public interface IPlayerName
    {
        /// <summary>May be null or empty while not known yet.</summary>
        string PlayerName { get; }
    }
}
