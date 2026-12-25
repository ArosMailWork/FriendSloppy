// MagicStones feature: pure rules (no scene objects), covered by the EditMode tests.
using System;
using UnityEngine;

namespace FriendSloppy.Features.MagicStones
{
    /// <summary>Where the swap stone is: in its slot, in the air, or stuck to something.</summary>
    public enum SwapState : byte { Held, Flying, Stuck }

    public enum SwapAction { Nothing, Throw, Swap }

    public static class MagicRules
    {
        /// <summary>What a left click does with the swap stone.</summary>
        public static SwapAction DecideSwap(SwapState state) =>
            state == SwapState.Held ? SwapAction.Throw : state == SwapState.Stuck ? SwapAction.Swap : SwapAction.Nothing;

        /// <summary>The thrown stone's position t seconds after the throw.</summary>
        public static Vector3 ArcPoint(Vector3 origin, Vector3 velocity, float gravity, float t) =>
            origin + velocity * t + Vector3.down * (0.5f * gravity * t * t);

        /// <summary>Mana is only asked for once every other condition holds, so a failed use costs nothing.
        /// practice = no round is running: free.</summary>
        public static bool TrySpend(bool allowed, int cost, bool practice, Func<int, bool> spend) =>
            allowed && (practice || spend(cost));

        /// <summary>Durability left after one successful use; practice uses cost none.</summary>
        public static int AfterUse(int uses, bool practice = false) => practice ? uses : Math.Max(0, uses - 1);

        public static bool IsBroken(int uses) => uses <= 0;

        public static float CooldownLeft(double readyAt, double now) => (float)Math.Max(0d, readyAt - now);

        /// <summary>The gate's one kick direction: its forward, flattened.</summary>
        public static Vector3 Outward(Quaternion gate) => Vector3.ProjectOnPlane(gate * Vector3.forward, Vector3.up).normalized;

        /// <summary>The point moved (if needed) so it is at least `clearance` in front of the gate.</summary>
        public static Vector3 PushOut(Vector3 point, Vector3 gate, Vector3 outward, float clearance)
        {
            float ahead = Vector3.Dot(point - gate, outward);
            return ahead >= clearance ? point : point + outward * (clearance - ahead);
        }

        /// <summary>Did the move from..to (gate local space) touch the box? Catches fast movers; very long moves count as teleports.</summary>
        public static bool Crosses(Vector3 from, Vector3 to, Bounds box, float maxStep)
        {
            if (box.Contains(to)) return true;
            Vector3 move = to - from;
            float length = move.magnitude;
            if (length <= 1e-4f || length > maxStep) return false;
            return box.IntersectRay(new Ray(from, move / length), out float distance) && distance <= length;
        }
    }
}
