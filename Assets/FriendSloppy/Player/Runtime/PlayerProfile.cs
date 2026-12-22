using System;
using Mirror;
using Steamworks;
using TMPro;
using UnityEngine;
using FriendSloppy.Core;
using FriendSloppy.PlayerFeatures;
using FriendSloppy.Lobby;

namespace FriendSloppy.Player
{
    public class PlayerProfile : NetworkBehaviour, IHandTint, IPlayerName
    {
        [SyncVar] public string playerName;
        string IPlayerName.PlayerName => playerName;
        [SyncVar] public ulong steamId;
        [SyncVar] public Texture2D steamProfilePicture;

        [SyncVar(hook = nameof(OnSync))]
        public bool hasSynced;

        [Space(10f)]
        public GameEvent clientOnPlayerProfileUpdated;
        public Action OnPlayerProfileUpdated;

        [SerializeField] private TextMeshProUGUI playerNameLabel;

        /// <summary>Raised on every client when a player object starts. The composition root (App) registers it.</summary>
        public static event Action<NetworkIdentity> ClientStarted;

        /// <summary>Raised on every client when a player object stops.</summary>
        public static event Action<NetworkIdentity> ClientStopped;

        private LobbySettings _lobbySettings;

        public bool TryGetHandColor(out Color color)
        {
            color = default;
            if (_lobbySettings == null) _lobbySettings = Resources.Load<LobbySettings>("LobbySettings");

            PlayerInfo info = _lobbySettings != null ? _lobbySettings.GetPlayerBySteamId(steamId) : null;
            if (info == null) return false;

            color = info.playerColor;
            return true;
        }

        private void Start()
        {
            if (hasSynced)
            {
                SetPlayerNameTag();
            }
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            ClientStarted?.Invoke(netIdentity);

            if (!isLocalPlayer)
            {
                enabled = false;
                return;
            }

            if (SteamManager.Initialized)
            {
                string personaName = SteamFriends.GetPersonaName();
                ulong steamID = SteamUser.GetSteamID().m_SteamID;
                Texture2D avatar = GetSteamImageAsTexture(SteamFriends.GetLargeFriendAvatar(new CSteamID(steamID)));
                SetVariables(personaName, steamID, avatar);
                return;
            }

            SetVariables("Guest", 0UL, null);
        }

        public override void OnStopClient()
        {
            base.OnStopClient();
            ClientStopped?.Invoke(netIdentity);
        }

        private void SetVariables(string profileName, ulong id, Texture2D profilePicture)
        {
            playerName = profileName;
            steamId = id;
            steamProfilePicture = profilePicture;

            bool oldValue = hasSynced;
            hasSynced = true;

            if (!isServer)
            {
                OnSync(oldValue, hasSynced);
            }
        }

        private void OnSync(bool oldValue, bool newValue)
        {
            if (oldValue == newValue || !newValue) return;

            clientOnPlayerProfileUpdated?.Raise();
            OnPlayerProfileUpdated?.Invoke();
            SetPlayerNameTag();
            if (TryGetComponent(out SteamIdComponent steamIdComponent)) steamIdComponent.SetSteamID(steamId);
        }

        private void SetPlayerNameTag()
        {
            if (playerNameLabel != null)
            {
                playerNameLabel.text = playerName;
            }
        }

        private Texture2D GetSteamImageAsTexture(int imageHandle)
        {
            if (imageHandle == 0) return null;

            if (!SteamUtils.GetImageSize(imageHandle, out uint width, out uint height)) return null;

            byte[] imageData = new byte[width * height * 4U];
            if (!SteamUtils.GetImageRGBA(imageHandle, imageData, (int)(width * height * 4U))) return null;

            Texture2D texture = new Texture2D((int)width, (int)height, TextureFormat.RGBA32, false, true);
            texture.LoadRawTextureData(imageData);
            texture.Apply();
            return texture;
        }
    }
}
