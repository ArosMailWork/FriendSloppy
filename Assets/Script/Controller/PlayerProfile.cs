using System;
using Extensions;
using Mirror;
using SkyBrave_Toolkit.Scripts.Scriptable_Game_Events;
using Steamworks;
using TMPro;
using UnityEngine;

public class PlayerProfile : NetworkBehaviour
{
    [SyncVar] public string playerName;
    [SyncVar] public ulong steamId;
    [SyncVar] public Texture2D steamProfilePicture;

    [SyncVar(hook = nameof(OnSync))]
    public bool hasSynced;

    [Space(10f)]
    public GameEvent clientOnPlayerProfileUpdated;
    public Action OnPlayerProfileUpdated;

    [SerializeField] private TextMeshProUGUI playerNameLabel;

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
        MonoSingleton<LocalManager>.Instance.RegisterPlayer(netIdentity);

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
        MonoSingleton<LocalManager>.Instance.UnregisterPlayer(netIdentity);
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
        GetComponent<SteamIdComponent>().SetSteamID(steamId);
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