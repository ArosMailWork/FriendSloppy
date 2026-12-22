// A pluggable player feature (interact, grab, inventory...). Put a component implementing this on the player prefab
// (root or child); PlayerFeatureHost finds it and calls Init/Shutdown. Disable the component to switch the feature off.
namespace FriendSloppy.PlayerFeatures
{
    public interface IPlayerFeature
    {
        /// <summary>Once per player copy (local, remote, server), after Mirror spawned the object.</summary>
        void Init(PlayerContext context);

        /// <summary>When the player object stops or despawns.</summary>
        void Shutdown();
    }
}
