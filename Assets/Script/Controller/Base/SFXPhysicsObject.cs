using FMOD.Studio;
using FMODUnity;
using Mirror;
using UnityEngine;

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
    private EventInstance movementInstance;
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
        if (!enabled || eventRef.IsNull || hitCooldownTimer >= Time.time) return;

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
        if (!enabled || !stayCollision || eventRef.IsNull || wasSleeping || hitCooldownTimer >= Time.time) return;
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
        CmdPlayHit(magnitude);
        hitCooldownTimer = Time.time + hitCooldownTime * Random.Range(0.9f, 1f);
    }

    [Server]
    private void CmdPlayHit(float magnitude)
    {
        if (!NetworkServer.active)
        {
            Debug.LogWarning("[Server] function 'System.Void SFXPhysicsObject::CmdPlayHit(System.Single)' called when server was not active");
            return;
        }

        RpcPlayHit(magnitude);
    }

    [ClientRpc]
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
        CmdPlayPlayerHit(magnitude);
        playerHitCooldownTimer = Time.time + playerHitCooldownTime;
    }

    [Server]
    private void CmdPlayPlayerHit(float magnitude)
    {
        if (!NetworkServer.active)
        {
            Debug.LogWarning("[Server] function 'System.Void SFXPhysicsObject::CmdPlayPlayerHit(System.Single)' called when server was not active");
            return;
        }

        RpcPlayPlayerHit(magnitude);
    }

    [ClientRpc]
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