// Optional "a throw is charging" seam (implemented by HandItems and Grab, read by the ThrowChargeHud). A new throwing feature only implements this.
namespace FriendSloppy.PlayerFeatures
{
    public interface IThrowCharge
    {
        /// <summary>True on the local player while the throw key is charging a throw.</summary>
        bool IsCharging { get; }
        /// <summary>0..1; stays 0 while the press could still be a tap.</summary>
        float Charge01 { get; }
    }
}
