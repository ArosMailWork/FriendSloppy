// Optional condition on a Grabbable: put a component implementing this next to it (e.g. the player's stagger) and the grab feature
// asks it. Lets "grabbable only while X" work without Grab and Player referencing each other.
namespace FriendSloppy.PlayerFeatures
{
    public interface IGrabGate
    {
        /// <summary>True while the object may be grabbed. Must be correct on every copy (the server enforces it, clients use it to aim).</summary>
        bool CanBeGrabbed { get; }

        /// <summary>Server only: the first holder grabbed (true) or the last holder let go (false).</summary>
        void ServerHeldChanged(bool held);
    }
}
