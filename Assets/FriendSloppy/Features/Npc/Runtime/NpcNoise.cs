// Npc feature: things NPCs hear. Game sounds (GameSfx) are heard automatically; anything silent (e.g. a magic stone) calls
// NpcNoise.ServerEmit on the server.
using System;
using UnityEngine;

namespace FriendSloppy.Features.Npc
{
    public enum NoiseKind { Impact, Stagger, Stone, Chase }

    public static class NpcNoise
    {
        public static event Action<Vector3, NoiseKind> Emitted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Emitted = null; // domain reload is off in Play mode

        /// <summary>Server only.</summary>
        public static void ServerEmit(Vector3 position, NoiseKind kind) => Emitted?.Invoke(position, kind);
    }
}
