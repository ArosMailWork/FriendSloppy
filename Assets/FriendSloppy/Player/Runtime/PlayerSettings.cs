using System;
using UnityEngine;

namespace FriendSloppy.Player
{
    [CreateAssetMenu(menuName = "Game Settings/Player Settings", fileName = "PlayerSettings")]
    public class PlayerSettings : ScriptableObject
    {
        public static event Action<PlayerSettings> SettingsChanged;

        [Header("Dimensions & Head")]
        public float playerRadius;
        public float playerHeadRadius;
        public float headHeight;
        [Tooltip("Eye height while crouched; the body, collider and outfit get shorter by headHeight minus this.")]
        public float headHeightCrouch;
        public float headMoveDuration;

        [Header("Player Movement")]
        public float maxSpeed;
        public float acceleration;
        public float sprintMaxSpeed;
        public float crouchMaxSpeed;
        public float rollMaxSpeed;
        public float rollAcceleration;
        public float jumpForce;
        public float gravity;
        public float groundCheckDistance;
        public float maxSlopeAngle;
        public float maxStepHeight;
        public float stepCheckDistance;
        public float stepUpDistance;
        public LayerMask groundMask;
        public float landThreshold;
        public float ragdollDuration;

        [Header("Item Settings (LEGACY: no longer read; the HandItems feature uses its own ItemThrowSettings asset)")]
        public float minItemThrowForce;
        public float maxItemThrowForce;
        public float minItemThrowTorque;
        public float maxItemThrowTorque;
        public float itemThrowDuration;
        public float throwThreshold;
        public float constantMass;
        [Tooltip("Server-side cap (m/s) on the holder velocity a client may add to an item throw.")]
        public float maxThrowInheritedVelocity = 50f;

        public void NotifyChanged()
        {
            SettingsChanged?.Invoke(this);
        }
    }
}
