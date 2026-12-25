// Rope feature: pure rules (EditMode tests).
using System;

namespace FriendSloppy.Features.Rope
{
    public enum RopeAction { None, Tie, Untie }

    public static class RopeRules
    {
        /// <summary>What holding E on a body does. Untying needs no rope; only a knocked-out body can be tied.</summary>
        public static RopeAction Decide(bool hasRope, bool down, bool tied)
        {
            if (tied) return RopeAction.Untie;
            return hasRope && down ? RopeAction.Tie : RopeAction.None;
        }

        /// <summary>until = NetworkTime.time at which the tie ends, 0 = not tied.</summary>
        public static bool Expired(double until, double now) => until > 0d && now >= until;

        public static int SecondsLeft(double until, double now) => (int)Math.Ceiling(Math.Max(0d, until - now));

        public static bool HoldDone(double startedAt, double now, float seconds, float tolerance) =>
            now - startedAt >= seconds - tolerance;
    }
}
