// The one way to get a player's display name: IPlayerName, else "Player <n>" from IPlayerNumber.
namespace FriendSloppy.PlayerFeatures
{
    /// <summary>Optional component on a player that supplies the number used while it has no name.</summary>
    public interface IPlayerNumber
    {
        int PlayerNumber { get; }
    }

    public static class PlayerNames
    {
        /// <summary>Display name of a player object; null if nothing on it can name it.</summary>
        public static string Of(Mirror.NetworkIdentity player)
        {
            if (player == null) return null;

            var named = player.GetComponentInChildren<IPlayerName>(true);
            if (named != null && !string.IsNullOrEmpty(named.PlayerName)) return named.PlayerName;

            var numbered = player.GetComponentInChildren<IPlayerNumber>(true);
            return numbered != null ? "Player " + numbered.PlayerNumber : null;
        }
    }
}
