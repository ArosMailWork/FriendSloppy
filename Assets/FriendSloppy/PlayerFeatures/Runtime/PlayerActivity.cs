// Who can still act. A module that takes a player out of the game (cuffs, sacrifice, later ghosts) implements IOutOfAction on a
// component of the player; nothing else has to change.
using UnityEngine;

namespace FriendSloppy.PlayerFeatures
{
    public interface IOutOfAction
    {
        /// <summary>Server: true while this player cannot act and will not recover without help.</summary>
        bool IsOutOfAction { get; }
    }

    public static class PlayerActivity
    {
        public static bool CanAct(GameObject player)
        {
            foreach (IOutOfAction state in player.GetComponents<IOutOfAction>())
                if (state.IsOutOfAction) return false;
            return true;
        }
    }
}
