// A living being the ritual can take (a player, an NPC). Implemented on the NetworkIdentity object; used by Ritual.
namespace FriendSloppy.PlayerFeatures
{
    public interface ISacrificable
    {
        /// <summary>Server: knocked out or tied, held by nobody, not taken yet.</summary>
        bool CanBeSacrificed { get; }

        /// <summary>Mana the ritual gets for it.</summary>
        int SacrificeMana { get; }

        /// <summary>Server only.</summary>
        void ServerSacrifice();
    }
}
