// Put on a ball: a swing sends it off at its own speed (MeleeWeapon.ballWindow gives the timing slack).
// Disable the component and the ball is an ordinary prop again.
using FriendSloppy.PlayerFeatures;
using UnityEngine;

namespace FriendSloppy.Features.Sports
{
    [RequireComponent(typeof(Rigidbody))]
    public class BattedBall : MonoBehaviour, IBatHittable
    {
        [Tooltip("Speed of a hit ball (m/s).")]
        public float speed = 20f;
        [Tooltip("Upward part added to the look direction, so a level swing does not drive the ball into the floor.")]
        public float lift = 0.15f;

        public bool IsBattable => enabled;

        public void ServerBatHit(Vector3 look) => GetComponent<Rigidbody>().linearVelocity = HitVelocity(look, speed, lift);

        public static Vector3 HitVelocity(Vector3 look, float speed, float lift) => (look.normalized + Vector3.up * lift).normalized * speed;
    }
}
