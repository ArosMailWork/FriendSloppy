// Something that can be handcuffed (implemented by the Handcuffs feature on the player). Lets catchers (NPCs) use it without
// referencing that feature.
namespace FriendSloppy.PlayerFeatures
{
    public interface ICuffable
    {
        /// <summary>Same answer on every copy.</summary>
        bool IsCuffed { get; }

        /// <summary>Server only.</summary>
        void ServerCuff();
    }
}
