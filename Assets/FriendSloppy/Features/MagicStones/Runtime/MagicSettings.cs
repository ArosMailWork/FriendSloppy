// MagicStones feature: every number of the stones and the scanner gate in one asset (Generated/MagicSettings.asset).
using UnityEngine;

namespace FriendSloppy.Features.MagicStones
{
    public class MagicSettings : ScriptableObject
    {
        [Header("All stones")]
        public int manaCost = 5;               // team mana per successful use
        public float useInterval = 0.4f;       // server: shortest time between two presses on one stone (s)
        public float rangeSlack = 1.5f;        // server: extra distance allowed for network lag (m)

        [Header("Swap stone")]
        public int swapDurability = 3;         // swaps before it breaks
        public float swapRange = 15f;          // farthest player that can be chosen (m)

        [Header("Hypnosis stone")]
        public float hypnosisRange = 10f;      // farthest target (m)
        public float hypnosisSeconds = 10f;    // how long the target is staggered (s)
        public float hypnosisCooldown = 40f;   // per stone (s)
        public float hypnosisImpulse = 0.5f;   // tiny push that tips the target over (m/s)

        [Header("Scanner gate")]
        public float gateKickSpeed = 6f;       // speed out of the gate (m/s)
        public float gateUpSpeed = 2.5f;       // upward part of the kick (m/s)
        public float gateStaggerSeconds = 2f;  // how long the carrier is down (s)
        public float gateCooldown = 1.5f;      // per player (s)
        public float gateHalfDepth = 0.5f;     // detection reach on each side of the frame (m)
        public float gateMaxStep = 3f;         // a longer move in one physics step is a teleport, not a walk (m)
        public float gateStoneClearance = 0.6f;// a knocked-out stone starts at least this far outside (m)
        public float gateAlarmSeconds = 1f;    // how long the line stays red (s)

        private static MagicSettings _fallback;

        public static MagicSettings Or(MagicSettings settings)
        {
            if (settings) return settings;
            if (!_fallback) _fallback = CreateInstance<MagicSettings>();
            return _fallback;
        }
    }
}
