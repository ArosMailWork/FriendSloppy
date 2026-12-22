using UnityEngine;

namespace FriendSloppy.Lobby
{
    /// <summary>
    /// Who a player is: Steam id, display name and lobby colour.
    /// Implemented by <see cref="PlayerInfo"/>; later modules (Player, UI) should depend on this
    /// interface instead of reading Steam or lobby data directly.
    /// </summary>
    public interface IPlayerIdentity
    {
        ulong SteamId { get; }
        string DisplayName { get; }
        Color Color { get; }
    }
}
