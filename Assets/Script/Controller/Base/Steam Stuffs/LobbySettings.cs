using System;
using System.Collections.Generic;
using Steamworks;
using UnityEngine;

[CreateAssetMenu(menuName = "Game Settings/Lobby Settings", fileName = "LobbySettings")]
public class LobbySettings : ScriptableObject
{
    public static event Action<LobbySettings> SettingsChanged;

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

            UIColorPalette colorPalette = Resources.Load<UIColorPalette>("ColorSettings");
            SyncColorsToPalette(colorPalette);
        }
        else
        {
            players.Clear();
        }

        currentPlayerCount = players.Count;
        NotifyChanged();
    }

    private void SyncColorsToPalette(UIColorPalette colorPalette)
    {
        if (colorPalette == null) return;
        colorPalette.UpdateLocalPlayerColor(this);
    }

    public void UpdatePlayerColor(ulong steamId, Color newColor)
    {
        PlayerInfo player = GetPlayerBySteamId(steamId);
        if (player == null) return;

        player.playerColor = newColor;

        ulong localSteamId = SteamUser.GetSteamID().m_SteamID;
        if (steamId == localSteamId)
        {
            UIColorPalette colorPalette = Resources.Load<UIColorPalette>("ColorSettings");
            colorPalette?.UpdateLocalPlayerColor(this);
        }

        NotifyChanged();
    }

    public PlayerInfo GetPlayerBySteamId(ulong steamId) => players.Find(p => p.steamId == steamId);

    public void RemovePlayerBySteamId(ulong steamId)
    {
        PlayerInfo player = GetPlayerBySteamId(steamId);
        if (player == null) return;

        ulong localSteamId = SteamUser.GetSteamID().m_SteamID;
        if (steamId == localSteamId)
        {
            UIColorPalette colorPalette = Resources.Load<UIColorPalette>("ColorSettings");
            if (colorPalette != null)
            {
                colorPalette.playerColor = Color.blue;
                colorPalette.NotifyChanged();
            }
        }

        players.Remove(player);
        NotifyChanged();
    }
}