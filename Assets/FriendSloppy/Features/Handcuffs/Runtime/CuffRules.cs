// Handcuffs feature: pure rules (EditMode tests).
namespace FriendSloppy.Features.Handcuffs
{
    public static class CuffRules
    {
        /// <summary>Has the rescuer held long enough? tolerance absorbs network jitter between "hold" and "done".</summary>
        public static bool HoldDone(double startedAt, double now, float seconds, float tolerance) => now - startedAt >= seconds - tolerance;
    }
}
