// Handcuffs feature: every number and text in one asset (created by HandcuffsBuilder).
using UnityEngine;

namespace FriendSloppy.Features.Handcuffs
{
    public class HandcuffsSettings : ScriptableObject
    {
        [Tooltip("Seconds a friend holds E to free a player.")]
        public float freeSeconds = 3f;
        [Tooltip("Max distance (m) between the two players while freeing; farther breaks it off.")]
        public float freeRange = 3.5f;
        [Tooltip("Network jitter (s) accepted on the hold time.")]
        public float holdTolerance = 0.3f;
        [Tooltip("Text for the handcuffed player.")]
        public string victimText = "Handcuffed! A friend must hold [E] to free you";
        [Tooltip("Text for the rescuer while holding; {0} = progress in percent.")]
        public string freeingText = "Freeing your friend... {0}%";
    }
}
