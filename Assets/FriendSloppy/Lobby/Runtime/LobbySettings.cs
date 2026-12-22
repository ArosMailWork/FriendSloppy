using System;
using System.Collections.Generic;
using Steamworks;
using UnityEngine;

namespace FriendSloppy.Lobby
{
    [CreateAssetMenu(menuName = "Game Settings/Lobby Settings", fileName = "LobbySettings")]
    public class LobbySettings : ScriptableObject
    {
        /// <summary>Raised whenever the lobby data (roster, colours, counts) changed.</summary>
        public static event Action<LobbySettings> SettingsChanged;

        /// <summary>Raised when a player was removed from the roster (before <see cref="SettingsChanged"/>).</summary>
        public static event Action<ulong> PlayerRemoved;

        public CSteamID steamLobbyID;

        [Header("Lobby Settings")]
        public bool createLobbyOnStart = true;
        public bool inALobby;
        public int maxPlayers;
        public int currentPlayerCount;

        [Header("Player Database")]
        public List<PlayerInfo> players = new List<PlayerInfo>();

        [Header("Code Settings")]
        public int codeLength;
        public string lobbyCode;

        public void NotifyChanged() => SettingsChanged?.Invoke(this);

        public void UpdatePlayers(List<PlayerInfo> newPlayers)
        {
            if (newPlayers != null)
            {
                foreach (PlayerInfo playerInfo in newPlayers)
                {
                    PlayerInfo existing = GetPlayerBySteamId(playerInfo.steamId);
                    if (existing != null && playerInfo.playerColor == Color.white)
                    {
                        playerInfo.playerColor = existing.playerColor;
                    }
                }

                players.Clear();
                players.AddRange(newPlayers);
            }
            else
            {
                players.Clear();
            }

            currentPlayerCount = players.Count;
            NotifyChanged();
        }

        public void UpdatePlayerColor(ulong steamId, Color newColor)
        {
            PlayerInfo player = GetPlayerBySteamId(steamId);
            if (player == null) return;

            player.playerColor = newColor;
            NotifyChanged();
        }

        public PlayerInfo GetPlayerBySteamId(ulong steamId) => players.Find(p => p.steamId == steamId);

        public void RemovePlayerBySteamId(ulong steamId)
        {
            PlayerInfo player = GetPlayerBySteamId(steamId);
            if (player == null) return;

            players.Remove(player);
            PlayerRemoved?.Invoke(steamId);
            NotifyChanged();
        }
    }
}
