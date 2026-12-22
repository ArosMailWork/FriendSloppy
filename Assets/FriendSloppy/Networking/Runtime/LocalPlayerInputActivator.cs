using FriendSloppy.Input;
using Mirror;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FriendSloppy.Networking
{
    /// <summary>
    /// On the player prefab. PlayerInput and PlayerInputReceiver start disabled (untick them on the prefab)
    /// and are only enabled for the local player, so remote copies never read local devices.
    /// </summary>
    public class LocalPlayerInputActivator : NetworkBehaviour
    {
        [SerializeField] private PlayerInput playerInput;
        [SerializeField] private PlayerInputReceiver receiver;

        private void Awake()
        {
            if (playerInput == null) playerInput = GetComponent<PlayerInput>();
            if (receiver == null) receiver = GetComponent<PlayerInputReceiver>();
        }

        public override void OnStartLocalPlayer() => SetInputEnabled(true);

        public override void OnStopLocalPlayer() => SetInputEnabled(false);

        private void SetInputEnabled(bool isEnabled)
        {
            if (playerInput == null || receiver == null) return;

            // PlayerInput first on enable so its actions exist when the receiver registers them; reverse on disable.
            if (isEnabled)
            {
                playerInput.enabled = true;
                receiver.enabled = true;
            }
            else
            {
                receiver.enabled = false;
                playerInput.enabled = false;
            }
        }
    }
}
