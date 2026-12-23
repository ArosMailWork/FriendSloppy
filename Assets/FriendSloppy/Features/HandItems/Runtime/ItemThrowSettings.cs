// HandItems settings asset: throw tuning read by PlayerInventory. Create via Assets > Create > Game Settings > Item Throw Settings,
// then assign it on PlayerInventory or save it as Resources/ItemThrowSettings. Tune the numbers on the asset, not in code.
using UnityEngine;

namespace FriendSloppy.Features.HandItems
{
    [CreateAssetMenu(menuName = "Game Settings/Item Throw Settings", fileName = "ItemThrowSettings")]
    public class ItemThrowSettings : ScriptableObject
    {
        [Tooltip("Throw force with no charge (force / (item mass + constantMass) = extra speed in m/s).")]
        public float minForce = 5f;
        [Tooltip("Throw force with full charge.")]
        public float maxForce = 20f;
        [Tooltip("Random spin with no charge.")]
        public float minTorque = 1f;
        [Tooltip("Random spin with full charge.")]
        public float maxTorque = 5f;
        [Tooltip("Seconds of holding the Throw key to reach full charge.")]
        public float chargeDuration = 1f;
        [Tooltip("Seconds of holding before the charge starts to grow.")]
        public float chargeThreshold = 0.2f;
        [Tooltip("Mass added to every item when computing throw speed.")]
        public float constantMass = 1f;
        [Tooltip("Server-side cap (m/s) on the holder velocity a client may add to an item throw.")]
        public float maxInheritedVelocity = 50f;
        [Tooltip("Force on an item knocked out of the hand (stagger), aimed upwards with some randomness.")]
        public float knockOutForce = 6f;
        [Tooltip("Cap (m/s) on the body velocity (movement + hit) a knocked-out item inherits.")]
        public float knockOutMaxVelocity = 4.5f;
    }
}
