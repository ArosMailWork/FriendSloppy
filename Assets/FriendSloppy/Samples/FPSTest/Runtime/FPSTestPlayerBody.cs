// Sample helper (FPS test scene only): PlayerController only moves a player whose `hasBody` flag is true and nothing in the
// project writes it yet. This sets it on every copy (the field is only a flag here, it is not synced from this assembly).
using FriendSloppy.Player;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Samples.FPSTest
{
    [RequireComponent(typeof(PlayerController))]
    public class FPSTestPlayerBody : MonoBehaviour
    {
        [Tooltip("Things on the head the owner must not see (their camera is inside), e.g. the sunglasses.")]
        [SerializeField] private GameObject hideForOwner;

        // Start runs after Mirror applied the spawn payload, so our value wins over the server's default (false).
        private void Start()
        {
            GetComponent<PlayerController>().SetHasBody(true);
            if (hideForOwner != null && GetComponent<NetworkIdentity>().isLocalPlayer) hideForOwner.SetActive(false);
        }
    }
}
