// Glue between Handcuffs and Ritual (own asmdef, so neither depends on the other): everybody handcuffed = the round is lost.
// Put one on any object of a map that has a RitualManager.
using FriendSloppy.Features.Ritual;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.Handcuffs
{
    public class CuffsFailRitual : MonoBehaviour
    {
        private void OnEnable() => PlayerHandcuffs.ServerAllCuffed += OnAllCuffed;
        private void OnDisable() => PlayerHandcuffs.ServerAllCuffed -= OnAllCuffed;

        private static void OnAllCuffed()
        {
            if (NetworkServer.active && RitualManager.Instance) RitualManager.Instance.ServerFail();
        }
    }
}
