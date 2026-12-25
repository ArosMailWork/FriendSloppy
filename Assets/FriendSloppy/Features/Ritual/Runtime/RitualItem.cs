// Ritual feature: base of the ritual's tools (chalk, candle). A normal hand item that is never burnt and comes back to its start
// when it falls out of the world. Extend: derive a new tool from it.
using FriendSloppy.Features.HandItems;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.Ritual
{
    public abstract class RitualItem : Item
    {
        [SerializeField] private RitualSettings settings;

        private Vector3 _startPosition; // server
        private Quaternion _startRotation;

        public override void OnStartServer()
        {
            base.OnStartServer();
            _startPosition = transform.position;
            _startRotation = transform.rotation;
        }

        [ServerCallback]
        private void FixedUpdate()
        {
            if (GetIsBeingHeld() || transform.position.y > _startPosition.y - RitualSettings.Or(settings).lostDepth) return;

            Rb.linearVelocity = Rb.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(_startPosition, _startRotation);
            Rb.position = _startPosition;
            Rb.rotation = _startRotation;
            if (TryGetComponent(out NetworkTransformBase sync)) sync.ServerTeleport(_startPosition, _startRotation);
        }
    }
}
