// When may a staggered body (player, dummy) get up? Only after the stagger time AND while resting on the ground.
// The body owns a GroundContact, feeds it from OnCollisionStay + FixedUpdate and asks StaggerRecovery.CanGetUp.
using UnityEngine;

namespace FriendSloppy.PlayerFeatures
{
    public static class StaggerRecovery
    {
        /// <summary>Seconds of unbroken ground contact needed before getting up (a bounce or a brush does not count).</summary>
        public const float GroundContactSeconds = 0.3f;

        /// <summary>groundedFor = unbroken ground contact so far. A held body ignores the release delay: it breaks the grip.</summary>
        public static bool CanGetUp(float now, float endTime, bool held, float releasedAt, float releaseDelay, float groundedFor)
            => now >= endTime && groundedFor >= GroundContactSeconds && (held || now >= releasedAt + releaseDelay);
    }

    /// <summary>How long the body has been touching the ground. Players and dummies never count as ground.</summary>
    public class GroundContact
    {
        private const float MinNormalY = 0.5f; // surfaces up to 60 degrees: floor, slopes, stair edges, the top of props
        private bool _touching;

        public float Seconds { get; private set; }

        public void Reset()
        {
            _touching = false;
            Seconds = 0f;
        }

        /// <summary>Call from OnCollisionStay.</summary>
        public void Report(Collision collision)
        {
            if (_touching || collision.collider.GetComponentInParent<IStaggerable>() != null) return;
            for (int i = 0; i < collision.contactCount; i++)
                if (collision.GetContact(i).normal.y >= MinNormalY) { _touching = true; return; }
        }

        /// <summary>Call from FixedUpdate: takes in the contacts of the last physics step.</summary>
        public void Step(float deltaTime)
        {
            Seconds = _touching ? Seconds + deltaTime : 0f;
            _touching = false;
        }
    }
}
