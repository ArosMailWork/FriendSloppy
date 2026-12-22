using System;
using UnityEngine;
using FriendSloppy.Interaction;

namespace FriendSloppy.Player
{
    [CreateAssetMenu(menuName = "Game Settings/Player Settings", fileName = "PlayerSettings")]
    public class PlayerSettings : ScriptableObject, IItemThrowSettings
    {
        public static event Action<PlayerSettings> SettingsChanged;

        [Header("Dimensions & Head")]
        public float playerRadius;
        public float playerHeadRadius;
        public float headHeight;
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

        [Header("Item Settings")]
        public float minItemThrowForce;
        public float maxItemThrowForce;
        public float minItemThrowTorque;
        public float maxItemThrowTorque;
        public float itemThrowDuration;
        public float throwThreshold;
        public float constantMass;
        [Tooltip("Server-side cap (m/s) on the holder velocity a client may add to an item throw.")]
        public float maxThrowInheritedVelocity = 50f;

        float IItemThrowSettings.MinItemThrowForce => minItemThrowForce;
        float IItemThrowSettings.MaxItemThrowForce => maxItemThrowForce;
        float IItemThrowSettings.MinItemThrowTorque => minItemThrowTorque;
        float IItemThrowSettings.MaxItemThrowTorque => maxItemThrowTorque;
        float IItemThrowSettings.ItemThrowDuration => itemThrowDuration;
        float IItemThrowSettings.ThrowThreshold => throwThreshold;
        float IItemThrowSettings.ConstantMass => constantMass;
        float IItemThrowSettings.MaxThrowInheritedVelocity => maxThrowInheritedVelocity;

        public void NotifyChanged()
        {
            SettingsChanged?.Invoke(this);
        }
    }
}
