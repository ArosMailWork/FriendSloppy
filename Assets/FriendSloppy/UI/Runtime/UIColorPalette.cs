using System;
using System.Collections.Generic;
using FriendSloppy.Lobby;
using Mirror;
using Steamworks;
using UnityEngine;

namespace FriendSloppy.UI
{
    [CreateAssetMenu(menuName = "Game Settings/Color Settings", fileName = "ColorSettings")]
    public class UIColorPalette : ScriptableObject
    {
        public static event Action<UIColorPalette> PaletteChanged;

        public Color profitGreen = Color.green;
        public Color lossRed = Color.red;
        public Color ticketYellow = Color.yellow;
        public Color white = Color.white;
        public Color black = Color.black;
        public Color playerColor = Color.blue;
        public Color gwyfMainColor = Color.gray;
        public Color gwyfSecondaryColor = Color.gray;

        [Header("Player Colors")]
        [Tooltip("List of colors that will be assigned to players")]
        public Color[] playerColors =
        {
            new Color(0.282f, 0.784f, 0.424f),
            new Color(0.694f, 0.282f, 0.784f),
            new Color(0.282f, 0.541f, 0.784f),
            new Color(0.784f, 0.282f, 0.282f)
        };

        private readonly Dictionary<NetworkIdentity, Color> playerColorMap = new Dictionary<NetworkIdentity, Color>();

        public Color NPCColor => playerColors[UnityEngine.Random.Range(0, playerColors.Length)];

        public void NotifyChanged() => PaletteChanged?.Invoke(this);

        public Color GetPlayerColor(NetworkIdentity playerId) =>
            playerColorMap.TryGetValue(playerId, out Color result) ? result : playerColor;

        public void SetPlayerColor(NetworkIdentity playerId, Color color)
        {
            playerColorMap[playerId] = color;
            NotifyChanged();
        }

        public void RemovePlayerColor(NetworkIdentity playerId)
        {
            if (playerColorMap.Remove(playerId))
            {
                NotifyChanged();
            }
        }

        private void OnEnable()
        {
            LobbySettings.SettingsChanged += UpdateLocalPlayerColor;
            LobbySettings.PlayerRemoved += OnPlayerRemoved;
        }

        private void OnDisable()
        {
            LobbySettings.SettingsChanged -= UpdateLocalPlayerColor;
            LobbySettings.PlayerRemoved -= OnPlayerRemoved;
        }

        public void UpdateLocalPlayerColor(LobbySettings lobbySettings)
        {
            if (lobbySettings == null) return;
            if (!TryGetLocalSteamId(out ulong steamID)) return;

            if (lobbySettings.GetPlayerBySteamId(steamID) != null)
            {
                NotifyChanged();
            }
        }

        private void OnPlayerRemoved(ulong steamId)
        {
            if (!TryGetLocalSteamId(out ulong localSteamId) || steamId != localSteamId) return;

            playerColor = Color.blue;
            NotifyChanged();
        }

        private static bool TryGetLocalSteamId(out ulong steamId)
        {
            steamId = 0;
            if (!SteamManager.Initialized) return false;

            steamId = SteamUser.GetSteamID().m_SteamID;
            return true;
        }
    }
}
