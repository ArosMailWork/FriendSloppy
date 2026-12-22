using System;
using System.Collections.Generic;
using Steamworks;
using UnityEngine;

namespace FriendSloppy.Lobby
{
    /// <summary>
    /// Steam lobby create / join / invite / leave. Every Steam call is guarded with <see cref="SteamManager.Initialized"/>.
    /// The lobby only finds the host: the host's SteamID64 is stored in lobby data (<see cref="HostKey"/>) and the
    /// game connects over the FizzySteamworks transport using that id as address.
    /// Keeps <see cref="LobbySettings"/> (roster, lobby id) in sync when one is assigned.
    /// </summary>
    public class SteamLobbyService : MonoBehaviour
    {
        public const string HostKey = "host_steam_id";

        public static SteamLobbyService Instance { get; private set; }

        [Tooltip("Optional. Falls back to Resources/LobbySettings.")]
        [SerializeField] private LobbySettings settings;
        [SerializeField, Min(2)] private int maxMembers = 4;

        /// <summary>Raised on the creator when the lobby was created (before <see cref="LobbyEntered"/>).</summary>
        public event Action<ulong> LobbyCreated;
        /// <summary>Raised after entering a lobby (also for the creator). Args: lobbyId, hostSteamId, isLocalHost.</summary>
        public event Action<ulong, ulong, bool> LobbyEntered;
        /// <summary>Raised after <see cref="LeaveLobby"/>.</summary>
        public event Action LobbyLeft;
        /// <summary>Raised when Steam refused to create / join a lobby, or Steam is unavailable.</summary>
        public event Action<string> LobbyFailed;
        /// <summary>Raised when the Steam overlay invite was accepted (the service then joins that lobby itself).</summary>
        public event Action<ulong> InviteAccepted;

        public ulong CurrentLobbyId { get; private set; }
        public ulong HostSteamId { get; private set; }
        public bool InLobby => CurrentLobbyId != 0;

        private CallResult<LobbyCreated_t> _createdResult;
        private Callback<LobbyEnter_t> _enterCallback;
        private Callback<GameLobbyJoinRequested_t> _joinRequestedCallback;
        private Callback<LobbyChatUpdate_t> _chatUpdateCallback;

        private void Awake()
        {
            Instance = this;
            if (settings == null) settings = Resources.Load<LobbySettings>("LobbySettings");
        }

        private void OnEnable() => TryRegisterCallbacks();

        // SteamManager may initialise after our OnEnable, so try again here.
        private void Start() => TryRegisterCallbacks();

        private void OnDisable()
        {
            // No Steam calls here (Steam may already be shut down while quitting); only drop the callbacks.
            _createdResult?.Dispose();
            _enterCallback?.Dispose();
            _joinRequestedCallback?.Dispose();
            _chatUpdateCallback?.Dispose();
            _createdResult = null;
            _enterCallback = null;
            _joinRequestedCallback = null;
            _chatUpdateCallback = null;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private bool TryRegisterCallbacks()
        {
            if (_enterCallback != null) return true;
            if (!SteamManager.Initialized) return false;

            _createdResult = CallResult<LobbyCreated_t>.Create(OnLobbyCreated);
            _enterCallback = Callback<LobbyEnter_t>.Create(OnLobbyEnter);
            _joinRequestedCallback = Callback<GameLobbyJoinRequested_t>.Create(OnJoinRequested);
            _chatUpdateCallback = Callback<LobbyChatUpdate_t>.Create(OnChatUpdate);
            return true;
        }

        private bool EnsureSteam()
        {
            if (TryRegisterCallbacks()) return true;
            LobbyFailed?.Invoke("Steam is not initialized.");
            return false;
        }

        /// <summary>Creates a friends-only lobby. Result arrives through <see cref="LobbyCreated"/> / <see cref="LobbyEntered"/> / <see cref="LobbyFailed"/>.</summary>
        public void CreateLobby()
        {
            if (!EnsureSteam()) return;
            if (InLobby) LeaveLobby();

            SteamAPICall_t call = SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypeFriendsOnly, maxMembers);
            _createdResult.Set(call);
        }

        /// <summary>Joins a lobby by id. Result arrives through <see cref="LobbyEntered"/> / <see cref="LobbyFailed"/>.</summary>
        public void JoinLobby(ulong lobbyId)
        {
            if (!EnsureSteam()) return;
            if (lobbyId == 0)
            {
                LobbyFailed?.Invoke("Invalid lobby id.");
                return;
            }

            if (InLobby) LeaveLobby();
            SteamMatchmaking.JoinLobby(new CSteamID(lobbyId));
        }

        public void LeaveLobby()
        {
            if (!InLobby) return;

            if (SteamManager.Initialized) SteamMatchmaking.LeaveLobby(new CSteamID(CurrentLobbyId));

            CurrentLobbyId = 0;
            HostSteamId = 0;
            if (settings != null)
            {
                settings.inALobby = false;
                settings.steamLobbyID = default;
                settings.UpdatePlayers(null);
            }

            LobbyLeft?.Invoke();
        }

        /// <summary>Opens the Steam overlay friend list to invite people to the current lobby.</summary>
        public void OpenInviteDialog()
        {
            if (!InLobby || !SteamManager.Initialized) return;
            SteamFriends.ActivateGameOverlayInviteDialog(new CSteamID(CurrentLobbyId));
        }

        private void OnLobbyCreated(LobbyCreated_t result, bool ioFailure)
        {
            if (ioFailure || result.m_eResult != EResult.k_EResultOK)
            {
                LobbyFailed?.Invoke($"Create lobby failed: {(ioFailure ? "IO failure" : result.m_eResult.ToString())}");
                return;
            }

            CSteamID lobby = new CSteamID(result.m_ulSteamIDLobby);
            SteamMatchmaking.SetLobbyData(lobby, HostKey, SteamUser.GetSteamID().m_SteamID.ToString());
            LobbyCreated?.Invoke(lobby.m_SteamID);
            // LobbyEnter_t follows for the creator and raises LobbyEntered.
        }

        private void OnLobbyEnter(LobbyEnter_t result)
        {
            if (result.m_EChatRoomEnterResponse != (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess)
            {
                LobbyFailed?.Invoke($"Join lobby failed: {(EChatRoomEnterResponse)result.m_EChatRoomEnterResponse}");
                return;
            }

            CSteamID lobby = new CSteamID(result.m_ulSteamIDLobby);
            CurrentLobbyId = lobby.m_SteamID;

            ulong host;
            if (!ulong.TryParse(SteamMatchmaking.GetLobbyData(lobby, HostKey), out host) || host == 0)
                host = SteamMatchmaking.GetLobbyOwner(lobby).m_SteamID;
            HostSteamId = host;

            RefreshRoster();
            LobbyEntered?.Invoke(CurrentLobbyId, host, host == SteamUser.GetSteamID().m_SteamID);
        }

        private void OnJoinRequested(GameLobbyJoinRequested_t request)
        {
            ulong lobbyId = request.m_steamIDLobby.m_SteamID;
            InviteAccepted?.Invoke(lobbyId);
            JoinLobby(lobbyId);
        }

        private void OnChatUpdate(LobbyChatUpdate_t update)
        {
            if (update.m_ulSteamIDLobby == CurrentLobbyId) RefreshRoster();
        }

        private void RefreshRoster()
        {
            if (settings == null || !InLobby) return;

            CSteamID lobby = new CSteamID(CurrentLobbyId);
            int count = SteamMatchmaking.GetNumLobbyMembers(lobby);
            List<PlayerInfo> players = new List<PlayerInfo>(count);
            for (int i = 0; i < count; i++)
            {
                CSteamID member = SteamMatchmaking.GetLobbyMemberByIndex(lobby, i);
                players.Add(new PlayerInfo(SteamFriends.GetFriendPersonaName(member), member.m_SteamID, Color.white));
            }

            settings.steamLobbyID = lobby;
            settings.inALobby = true;
            settings.maxPlayers = SteamMatchmaking.GetLobbyMemberLimit(lobby);
            settings.UpdatePlayers(players); // keeps colours already assigned to known players
        }
    }
}
