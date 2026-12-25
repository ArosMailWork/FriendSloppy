// Ritual feature: how much mana a prop gives when burnt; hard hits lower it (server, synced). Put on the prop's root next to its
// NetworkIdentity; without it the value comes from the mass (RitualRules.ManaForMass). Numbers: RitualSettings.
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.Ritual
{
    public class ManaValue : NetworkBehaviour
    {
        [Tooltip("Mana this object gives while undamaged. 0 = burns but gives nothing.")]
        [Min(0)] public int mana = 5;

        [SyncVar(hook = nameof(OnCurrentChanged))] private int _current;
        private float _next; // server: hits before this time are ignored

        /// <summary>Mana the prop is worth now (start value: `mana`).</summary>
        public int Current => _current;
        /// <summary>Size of the last loss seen on this machine, and when (Time.unscaledTime).</summary>
        public int LastLoss { get; private set; }
        public float LastLossTime { get; private set; }

        private static RitualSettings Settings =>
            RitualManager.Instance ? RitualManager.Instance.Settings : RitualSettings.Or(null);

        public override void OnStartServer()
        {
            _current = mana;
            _next = Time.time + Settings.impactQuietSeconds;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!isServer || Time.time < _next || collision.contactCount == 0) return;

            // Speed along the contact normal only: sliding and rolling cost nothing.
            float speed = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, collision.GetContact(0).normal));
            RitualSettings settings = Settings;
            int left = RitualRules.ManaAfterImpact(_current, mana, speed, settings.impactMinSpeed, settings.impactLossPerSpeed,
                settings.manaFloorPercent);
            if (left == _current) return;

            _next = Time.time + settings.impactCooldown;
            _current = left;
        }

        private void OnCurrentChanged(int before, int now)
        {
            if (now >= before) return; // first sync

            LastLoss = before - now;
            LastLossTime = Time.unscaledTime;
        }
    }
}
