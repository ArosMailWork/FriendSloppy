// MagicStones feature: pure rules (no scene objects), covered by the EditMode tests.
using System;
using UnityEngine;

namespace FriendSloppy.Features.MagicStones
{
    public enum SwapAction { Nothing, Choose, Swap }

    public static class MagicRules
    {
        /// <summary>What a press does. aimedPlayer = netId of another player under the crosshair, 0 = none.</summary>
        public static SwapAction DecideSwap(uint chosen, uint aimedPlayer)
        {
            if (aimedPlayer != 0 && aimedPlayer != chosen) return SwapAction.Choose;
            return chosen != 0 ? SwapAction.Swap : SwapAction.Nothing;
        }

        /// <summary>Mana is only asked for once every other condition holds, so a failed use costs nothing.</summary>
        public static bool TrySpend(bool allowed, int cost, Func<int, bool> spend) => allowed && spend(cost);

        public static int AfterUse(int uses) => Math.Max(0, uses - 1);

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
