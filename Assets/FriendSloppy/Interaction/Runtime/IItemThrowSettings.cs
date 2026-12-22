namespace FriendSloppy.Interaction
{
    /// <summary>
    /// Throw tuning read by <see cref="PlayerInventory"/>. Implemented by the player settings asset
    /// that is loaded from <c>Resources/PlayerSettings</c>.
    /// </summary>
    public interface IItemThrowSettings
    {
        float MinItemThrowForce { get; }
        float MaxItemThrowForce { get; }
        float MinItemThrowTorque { get; }
        float MaxItemThrowTorque { get; }
        float ItemThrowDuration { get; }
        float ThrowThreshold { get; }
        float ConstantMass { get; }

        /// <summary>Upper bound the server accepts for the holder velocity a client adds to a throw.</summary>
        float MaxThrowInheritedVelocity { get; }
    }
}
