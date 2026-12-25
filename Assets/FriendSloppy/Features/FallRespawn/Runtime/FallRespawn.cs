// FallRespawn feature: on the player root. The server watches the height; after `delay` seconds below `killHeight` the player is moved
// to a spawn point (held items come along). Remove or disable the component to switch it off.
using FriendSloppy.Core;
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.FallRespawn
{
    public class FallRespawn : NetworkBehaviour, IFallRespawn
    {
        [Tooltip("World height under which a player counts as fallen off the map.")]
        [SerializeField] private float killHeight = -5f;
        [Tooltip("Seconds below the height, without a break, before the respawn.")]
        [SerializeField] private float delay = 10f;

        private Rigidbody _rb;
        private FallTimer _timer; // server

        public bool IsActive => isActiveAndEnabled;

        private void Awake() => _rb = GetComponent<Rigidbody>();

        private void FixedUpdate()
        {
            if (!isServer) return;
            if (_timer.Step(transform.position.y < killHeight, Time.fixedDeltaTime, delay)) ServerRespawn();
        }

        [Server]
        private void ServerRespawn()
        {
            Transform start = NetworkManager.singleton != null ? NetworkManager.singleton.GetStartPosition() : null;
            Vector3 position = start != null ? start.position : Vector3.up * 2f;

            MoveBody(position);
            // Server copy + every client, the owner too; drops the snapshots buffered on the way down.
            if (TryGetComponent(out NetworkTransformBase sync)) sync.ServerTeleport(position, _rb.rotation);
            // The owner simulates its own body: its fall speed has to be cleared there.
            if (connectionToClient != null) TargetRespawn(position);
        }

        [TargetRpc]
        private void TargetRespawn(Vector3 position) => MoveBody(position);

        private void MoveBody(Vector3 position)
        {
            _rb.Teleport(position, true); // interpolation off for the move, so the camera does not smear
            transform.position = position;
        }
    }
}
