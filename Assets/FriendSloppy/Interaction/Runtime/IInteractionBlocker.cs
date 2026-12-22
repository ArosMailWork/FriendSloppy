namespace FriendSloppy.Interaction
{
    /// <summary>
    /// Implemented by whatever owns the interactor (for example the player controller) to stop
    /// <see cref="PlayerInteract"/> from raycasting, e.g. while the player is a ragdoll.
    /// </summary>
    public interface IInteractionBlocker
    {
        bool IsInteractionBlocked { get; }
    }
}
