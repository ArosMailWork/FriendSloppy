using System;
using UnityEngine;

namespace FriendSloppy.Lobby
{
    [Serializable]
    public class PlayerInfo : IPlayerIdentity
    {
        public string playerName;
        public ulong steamId;
        public Color playerColor;

        public PlayerInfo(string name, ulong steamId, Color color)
        {
            playerName = name;
            this.steamId = steamId;
            playerColor = color;
        }

        public ulong SteamId => steamId;
        public string DisplayName => playerName;
        public Color Color => playerColor;
    }
}
