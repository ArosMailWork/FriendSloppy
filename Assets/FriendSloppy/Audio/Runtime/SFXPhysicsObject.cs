using FMOD.Studio;
using FMODUnity;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Audio
{
    /// <summary>
    /// Impact SFX for physics props.
    ///
    /// NETWORK MODEL: server-authoritative. World props are simulated by the server (Smooth Sync
    /// <c>transformSource = Server</c>); remote clients only receive interpolated transforms, so their
    /// local collisions are not trustworthy. Therefore ONLY the server detects collisions
    /// (<see cref="NetworkBehaviour.isServer"/>) and broadcasts the sound with a ClientRpc.
    /// The old "CmdPlayHit" methods were [Server] (not [Command]) and silently dropped client-detected
    /// hits; they are now honestly named Server* and there is no client-to-server channel to abuse.
    /// Note: with no running server (offline/unspawned object) no impact sound is played.
    /// </summary>
    public class SFXPhysicsObject : NetworkBehaviour
    {
        [SerializeField] private EventReference eventRef;
        [SerializeField] private float SensitivityThreshold = 3f;

        [Header("Stay Collision")]
        [SerializeField] private bool stayCollision = true;
        [SerializeField] private float staySensitivityMultiplier = 0.2f;

        [Header("Other")]
        [SerializeField] private float hitCooldownTime = 0.3f;
        [SerializeField] private float pitchMod = 1f;
        [SerializeField] private EventReference playerHitReference;
        [SerializeField] private bool canHitPlayer = true;

        private float hitCooldownTimer;
        private Rigidbody rb;
        private int playerLayer = 6;
        private bool wasSleeping;
        private float playerHitCooldownTime = 0.8f;
        private float playerHitCooldownTimer;
        private float playerHitThresholdMultiplier = 3f;
        private float playerThrowCooldown = 0.3f;
        private float startSleepTime = 0.3f;

        private void Awake() => rb = GetComponent<Rigidbody>();

        private void Start()
        {
            hitCooldownTimer = Time.time + startSleepTime;
            playerHitCooldownTimer = Time.time + startSleepTime;
        }

        private void OnCollisionEnter(Collision other)
        {
            if (!isServer || !enabled || eventRef.IsNull || hitCooldownTimer >= Time.time) return;

            if (other.gameObject.layer == playerLayer)
            {
                if (canHitPlayer)
                {
                    OnPlayerCollision(other);
                }

                return;
            }

            float speed = other.relativeVelocity.magnitude;
            if (speed < SensitivityThreshold) return;

            float magnitude = Mathf.Clamp01((speed - SensitivityThreshold) * 0.07f);
            HandleHit(magnitude);
        }

        private void OnPlayerCollision(Collision other)
        {
            if (playerHitReference.IsNull || wasSleeping || playerHitCooldownTimer >= Time.time) return;

            float speed = other.relativeVelocity.magnitude;
            if (speed < 6.5f || speed < SensitivityThreshold * playerHitThresholdMultiplier) return;

            float magnitude = Mathf.Clamp01((speed - SensitivityThreshold) * 0.07f);
            HandlePlayerHit(magnitude);
        }

        private void OnCollisionStay(Collision other)
        {
            if (!isServer || !enabled || !stayCollision || eventRef.IsNull || wasSleeping || hitCooldownTimer >= Time.time) return;
            if (other.gameObject.layer == playerLayer) return;

            float impulseMagnitude = other.impulse.magnitude;
            if (impulseMagnitude < SensitivityThreshold * staySensitivityMultiplier) return;

            float magnitude = Mathf.Max(0f, impulseMagnitude - SensitivityThreshold);
            HandleHit(magnitude);
        }

        private void LateUpdate()
        {
            if (!enabled) return;

            wasSleeping = rb.IsSleeping();
        }

        private void HandleHit(float magnitude)
        {
            ServerPlayHit(magnitude);
            hitCooldownTimer = Time.time + hitCooldownTime * Random.Range(0.9f, 1f);
        }

        [Server]
        private void ServerPlayHit(float magnitude) => RpcPlayHit(magnitude);

        [ClientRpc(channel = Channels.Unreliable)]
        private void RpcPlayHit(float magnitude)
        {
            SFXParams[] sfxParams =
            {
                new SFXParams("PhysicsObjectType", 0f),
                new SFXParams("Magnitude", magnitude)
            };
            SFXManager.SFXOneShotWithParameters(eventRef, sfxParams, gameObject.transform.position, pitchMod);
        }

        private void HandlePlayerHit(float magnitude)
        {
            ServerPlayPlayerHit(magnitude);
            playerHitCooldownTimer = Time.time + playerHitCooldownTime;
        }

        [Server]
        private void ServerPlayPlayerHit(float magnitude) => RpcPlayPlayerHit(magnitude);

        [ClientRpc(channel = Channels.Unreliable)]
        private void RpcPlayPlayerHit(float magnitude)
        {
            SFXParams[] sfxParams =
            {
                new SFXParams("Magnitude", magnitude)
            };
            SFXManager.SFXOneShotWithParameters(playerHitReference, sfxParams, gameObject.transform.position, 1f);
        }

        public void SetPlayerThrowCooldown() => playerHitCooldownTimer = Time.time + playerThrowCooldown;
    }
}
