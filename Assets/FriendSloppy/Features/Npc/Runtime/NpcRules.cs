// Npc feature: pure rules (view cone, hunter state changes, catching), EditMode tests.
using UnityEngine;

namespace FriendSloppy.Features.Npc
{
    public enum HunterState { Patrol, Suspicious, Chase, Search, Rest }

    public static class NpcRules
    {
        /// <summary>Is the target in the view cone? Angle is horizontal only, range is 3D. Line of sight is checked separately.</summary>
        public static bool InViewCone(Vector3 eye, Vector3 forward, Vector3 target, float range, float angle)
        {
            Vector3 d = target - eye;
            if (d.sqrMagnitude > range * range) return false;
            return Vector3.Angle(Vector3.ProjectOnPlane(forward, Vector3.up), Vector3.ProjectOnPlane(d, Vector3.up)) <= angle * 0.5f;
        }

        /// <summary>
        /// The hunter's next state. sinceSeen = seconds since a player was last seen (0 = seen now); timeUp = the current state's
        /// time is over (Suspicious, Search, Rest); arrived = at the destination.
        /// </summary>
        public static HunterState Next(HunterState state, bool sees, bool heard, bool arrived, bool timeUp, float sinceSeen,
            float loseSightSeconds)
        {
            if (state == HunterState.Rest) return timeUp ? HunterState.Patrol : HunterState.Rest;
            if (sees) return HunterState.Chase;
            switch (state)
            {
                case HunterState.Chase: return sinceSeen > loseSightSeconds ? HunterState.Search : HunterState.Chase;
                case HunterState.Suspicious: return !heard && (arrived || timeUp) ? HunterState.Search : HunterState.Suspicious;
                case HunterState.Search:
                    if (heard) return HunterState.Suspicious;
                    return timeUp ? HunterState.Patrol : HunterState.Search;
                default: return heard ? HunterState.Suspicious : HunterState.Patrol;
            }
        }

        /// <summary>Within reach (same floor) and not resting after the last catch.</summary>
        public static bool CanCatch(Vector3 hunter, Vector3 target, float reach, float now, float restUntil)
        {
            Vector3 d = target - hunter;
            return now >= restUntil && Mathf.Abs(d.y) < 1.5f && d.x * d.x + d.z * d.z <= reach * reach;
        }
    }
}
