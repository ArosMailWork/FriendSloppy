// Seams of tying up (Features/Rope implements them; bodies, grab and magic stones only ask).
using UnityEngine;

namespace FriendSloppy.PlayerFeatures
{
    public interface ITieable
    {
        /// <summary>Same answer on every copy. A tied body stays down.</summary>
        bool IsTied { get; }

        /// <summary>Server only.</summary>
        void ServerUntie();
    }

    /// <summary>A body that says why it can never be tied.</summary>
    public interface ITieRefuser
    {
        string TieRefusal { get; }
    }

    /// <summary>On the local player: keeps E from picking a body up when E means something else for it.</summary>
    public interface ICarryVeto
    {
        bool BlocksCarry(GameObject target);
    }
}
