// Handcuffs feature: pure rules (EditMode tests).
using System.Collections.Generic;

namespace FriendSloppy.Features.Handcuffs
{
    public static class CuffRules
    {
        /// <summary>One entry per connected player (false while still loading). Nobody connected = not all cuffed.</summary>
        public static bool AllCuffed(IEnumerable<bool> players)
        {
            bool any = false;
            foreach (bool cuffed in players)
            {
                if (!cuffed) return false;
                any = true;
            }

            return any;
        }

        /// <summary>Has the rescuer held long enough? tolerance absorbs network jitter between "hold" and "done".</summary>
        public static bool HoldDone(double startedAt, double now, float seconds, float tolerance) => now - startedAt >= seconds - tolerance;
    }
}
