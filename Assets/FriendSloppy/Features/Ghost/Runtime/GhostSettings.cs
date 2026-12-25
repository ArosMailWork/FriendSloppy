// Ghost feature: every number and text in one asset (Generated/GhostSettings.asset, created by GhostBuilder).
using UnityEngine;

namespace FriendSloppy.Features.Ghost
{
    public class GhostSettings : ScriptableObject
    {
        [Header("Dead player")]
        [Tooltip("The hidden body waits this high above the map, out of reach of everything in it.")]
        public float parkHeight = 1000f;
        [Tooltip("With nobody to watch, the view starts this high above the spot of death.")]
        public float freeViewHeight = 1.5f;

        [Header("Camera")]
        [Tooltip("Metres behind the watched player.")]
        public float cameraDistance = 3f;
        [Tooltip("Metres above the watched player's eyes.")]
        public float cameraHeight = 0.4f;
        [Tooltip("Size of the probe that keeps camera and figure out of walls.")]
        public float probeRadius = 0.2f;
        [Tooltip("Degrees per pixel of mouse travel (times the sensitivity setting).")]
        public float lookSensitivity = 0.1f;
        [Tooltip("Highest and lowest look angle in degrees.")]
        public float pitchLimit = 80f;

        [Header("Figure")]
        [Tooltip("Place beside the watched player: side, up, back (turns with the ghost's view).")]
        public Vector3 figureOffset = new Vector3(0.8f, 0.3f, -0.5f);
        [Tooltip("How quickly the figure follows.")]
        public float figureFollow = 8f;
        [Tooltip("0 = invisible, 1 = solid.")]
        [Range(0f, 1f)] public float figureAlpha = 0.45f;
        [Tooltip("Seconds between two view reports of the ghost.")]
        public float viewSendInterval = 0.1f;

        [Header("Revival altar")]
        [Tooltip("Seconds a friend holds E.")]
        public float reviveHoldSeconds = 3f;
        [Tooltip("Seconds the server allows the hold to come in early (network timing).")]
        public float holdTolerance = 0.25f;
        [Tooltip("Metres from the altar the server accepts.")]
        public float reviveRange = 4f;
        [Tooltip("With no living player around, everybody is revived after this many seconds.")]
        public float autoReviveSeconds = 3f;
        [Tooltip("Radius of the first ring of revival spots around the altar.")]
        public float spotRadius = 1.7f;

        [Header("Texts")]
        public string deadText = "You are dead";
        [Tooltip("{0} = name of the watched player.")]
        public string watchingText = "Watching: {0}";
        [Tooltip("{0} = number of ghosts.")]
        public string altarText = "Hold [E] to revive your friends\nGhosts: {0}";

        [Header("Altar glow")]
        public Color glowOn = new Color(0.35f, 0.95f, 1f);
        public Color glowOff = new Color(0.18f, 0.22f, 0.26f);
    }
}
