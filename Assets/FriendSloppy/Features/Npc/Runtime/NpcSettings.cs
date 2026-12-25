// Npc feature: every number in one asset (created by NpcBuilder). Distances in metres, times in seconds, speeds in m/s.
using UnityEngine;

namespace FriendSloppy.Features.Npc
{
    public class NpcSettings : ScriptableObject
    {
        [Header("NavMesh")]
        [Tooltip("Distance NPC paths keep from walls (doors are 1.8 wide).")]
        public float navRadius = 0.35f;
        [Tooltip("Headroom an NPC needs (doors are 2.5 high).")]
        public float navHeight = 2.1f;
        [Tooltip("Steepest walkable slope in degrees (the stair ramps are about 31).")]
        public float navSlope = 45f;
        [Tooltip("Highest step an NPC walks up.")]
        public float navClimb = 0.35f;

        [Header("Body")]
        [Tooltip("How often NPCs look, listen and decide.")]
        public float thinkInterval = 0.2f;
        [Tooltip("How fast NPCs reach their speed (m/s per second).")]
        public float acceleration = 20f;
        [Tooltip("Turning speed (degrees per second).")]
        public float turnSpeed = 360f;
        [Tooltip("Seconds a bat hit knocks a wanderer out.")]
        public float wandererKnockSeconds = 10f;
        [Tooltip("Seconds a bat hit knocks the hunter out.")]
        public float hunterKnockSeconds = 3f;
        [Tooltip("Mana a sacrificed wanderer gives.")]
        public int wandererSacrificeMana = 15;
        [Tooltip("Seconds staggered when the hit gives no duration.")]
        public float staggerSeconds = 3.5f;
        [Tooltip("Wait after the last grabber lets go before getting up.")]
        public float releaseDelay = 1.2f;
        [Tooltip("Degrees per second when turning upright.")]
        public float rightingSpeed = 360f;
        [Tooltip("Extra random spin (rad/s) of a tumbling body.")]
        public float tumbleSpin = 5f;
        [Tooltip("A body below this height is put back on the map.")]
        public float fallLimitY = -30f;
        [Tooltip("Props slower than this pass through a standing NPC (so NPCs shove nothing); faster ones hit it.")]
        public float solidPropSpeed = 2f;

        [Header("Hearing")]
        [Tooltip("Impact sounds at least this loud (0..1) count as hard.")]
        public float hardImpactVolume = 0.2f;

        [Header("Wanderer")]
        public float wanderSpeed = 3.2f;
        [Tooltip("Speed of a sprint or a panic run.")]
        public float wanderSprintSpeed = 6f;
        [Tooltip("Chance (0..1) that a walk is a sprint for no reason.")]
        public float sprintChance = 0.15f;
        public float pauseMin = 0.5f;
        public float pauseMax = 3f;
        [Tooltip("A new destination is at least this far away.")]
        public float roamDistance = 10f;
        [Tooltip("Hard impacts, staggers and chases closer than this cause panic.")]
        public float panicRadius = 8f;
        public float panicSeconds = 4f;
        [Tooltip("Body colours; each wanderer takes one.")]
        public Color[] wandererColors =
        {
            new Color(0.3f, 0.6f, 0.9f), new Color(0.45f, 0.75f, 0.35f), new Color(0.95f, 0.75f, 0.25f), new Color(0.8f, 0.45f, 0.75f),
            new Color(0.95f, 0.55f, 0.3f), new Color(0.35f, 0.75f, 0.7f), new Color(0.75f, 0.7f, 0.6f), new Color(0.6f, 0.5f, 0.9f)
        };

        [Header("Hunter senses")]
        public float viewRange = 14f;
        [Tooltip("View range for a crouching player.")]
        public float crouchViewRange = 6f;
        [Tooltip("Full width of the view cone in degrees (ignored while already chasing).")]
        public float viewAngle = 110f;
        public float eyeHeight = 1.4f;
        [Tooltip("A player moving faster than this is running (walking is 5, sprinting 8).")]
        public float runningSpeed = 6f;
        public float hearRunRadius = 8f;
        [Tooltip("Hard impacts and stone use closer than this are heard.")]
        public float hearNoiseRadius = 14f;

        [Header("Hunter moves")]
        public float patrolSpeed = 2.5f;
        public float suspiciousSpeed = 3.5f;
        [Tooltip("A bit above the player's walk (5), below the sprint (8).")]
        public float chaseSpeed = 6f;
        [Tooltip("Keeps chasing this long after losing sight.")]
        public float loseSightSeconds = 1.5f;
        [Tooltip("Gives up walking to a noise after this long.")]
        public float suspiciousSeconds = 15f;
        public float searchSeconds = 8f;
        [Tooltip("Degrees per second while looking around.")]
        public float lookAroundSpeed = 90f;

        [Header("Hunter catch")]
        public float catchReach = 1.4f;
        [Tooltip("Pause after a catch, so friends get a chance.")]
        public float restSeconds = 6f;
        [Tooltip("Knock-back speed of the hit.")]
        public float catchKnock = 5f;
        [Tooltip("Upward part of the knock-back.")]
        public float catchKnockUp = 0.35f;
        [Tooltip("Seconds the caught player stays down.")]
        public float catchStaggerSeconds = 2f;
        [Tooltip("Seconds the hunter waits after the map starts, so players can spread out.")]
        public float startDelaySeconds = 15f;

        [Header("Hunter cues")]
        [Tooltip("GameSfx name played when he spots somebody.")]
        public string spotSound = "shop_deny";
        [Tooltip("Visor glow per state: Patrol, Suspicious, Chase, Search, Rest.")]
        [ColorUsage(false, true)]
        public Color[] visorColors =
        {
            new Color(0.4f, 0.8f, 1f), new Color(1f, 0.8f, 0.1f), new Color(2f, 0.1f, 0.05f), new Color(1f, 0.45f, 0.05f), new Color(0.35f, 0.35f, 0.4f)
        };
    }
}
