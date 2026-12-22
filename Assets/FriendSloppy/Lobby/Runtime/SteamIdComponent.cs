using System;
using UnityEngine;

namespace FriendSloppy.Lobby
{
    public class SteamIdComponent : MonoBehaviour
    {
        /// <summary>Raised after <see cref="SetSteamID"/> changed the id. UI listens to refresh player colours.</summary>
        public static event Action<SteamIdComponent> SteamIdChanged;

        [SerializeField] private ulong steamId;

        public ulong SteamId => steamId;

        public SteamIdComponent SetSteamID(ulong id)
        {
            steamId = id;
            SteamIdChanged?.Invoke(this);
            return this;
        }
    }
}
