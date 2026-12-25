// Glue of Ritual and Ghost: a sacrificed player dies (becomes a ghost), a revived one may be sacrificed again. Nothing to place
// in a scene; delete this folder to separate the two features. A new round restores the sacrifice flag only, never a ghost.
using FriendSloppy.Features.Ritual;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.Ghost
{
    internal static class SacrificeMakesGhost
    {
        // After the features cleared their static events (SubsystemRegistration).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            SacrificablePlayer.ServerPlayerSacrificed += OnSacrificed;
            PlayerGhost.ServerGhostChanged += OnGhostChanged;
        }

        private static void OnSacrificed(NetworkIdentity player)
        {
            if (player.TryGetComponent(out PlayerGhost ghost)) ghost.ServerBecomeGhost();
        }

        private static void OnGhostChanged(PlayerGhost ghost)
        {
            if (!ghost.IsGhost && ghost.TryGetComponent(out SacrificablePlayer player)) player.ServerRestore();
        }
    }
}
