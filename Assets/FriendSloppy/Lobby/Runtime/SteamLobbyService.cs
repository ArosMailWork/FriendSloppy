using System;
using System.Collections.Generic;
using Steamworks;
using UnityEngine;

namespace FriendSloppy.Lobby
{
    /// <summary>
    /// Steam lobby create / search / join / invite / leave. Every Steam call is guarded with <see cref="SteamManager.Initialized"/>.
    /// The lobby holds the group before the game: the host's SteamID64 is in lobby data (<see cref="HostKey"/>), and
    /// <see cref="MarkStarted"/> tells the members to connect to it over FizzySteamworks.
    /// One request at a time (<see cref="IsBusy"/>), each with its own call result and a timeout.
    /// Keeps <see cref="LobbySettings"/> (roster, lobby id) in sync when one is assigned.
    /// </summary>
    public class SteamLobbyService : MonoBehaviour
    {
        public const string HostKey = "host_steam_id";
        private const string GameKey = "game";
        private const string GameId = "friendsloppy"; // app id 480 is shared by everybody, so lobbies are tagged
        private const string CodeKey = "code";
        private const string NameKey = "name";
        private const string StartedKey = "started";

        public static SteamLobbyService Instance { get; private set; }

        [Tooltip("Optional. Falls back to Resources/LobbySettings.")]
        [SerializeField] private LobbySettings settings;
        [SerializeField, Min(2)] private int maxMembers = 4;
        [Tooltip("Seconds before a create / search / join request is given up.")]
        [SerializeField] private float requestTimeout = 10f;

        /// <summary>Raised on the creator when the lobby was created (before <see cref="LobbyEntered"/>).</summary>
        public event Action<ulong> LobbyCreated;
        /// <summary>Raised after entering a lobby (also for the creator). Args: lobbyId, hostSteamId, isLocalHost.</summary>
        public event Action<ulong, ulong, bool> LobbyEntered;
        /// <summary>Raised when the members or the lobby data changed.</summary>
        public event Action LobbyChanged;
        /// <summary>Raised after <see cref="LeaveLobby"/>.</summary>
        public event Action LobbyLeft;
        /// <summary>Raised with a readable reason when a request failed.</summary>
        public event Action<string> LobbyFailed;
        /// <summary>Raised when a Steam invite / "Join game" was accepted. The listener decides when to call <see cref="JoinLobby"/>.</summary>
        public event Action<ulong> InviteAccepted;

        public ulong CurrentLobbyId { get; private set; }
        public ulong HostSteamId { get; private set; }
        public ulong LocalSteamId { get; private set; }
        public bool InLobby => CurrentLobbyId != 0;
        public bool IsHost => InLobby && HostSteamId == LocalSteamId;
        public bool IsBusy => _request != null;
        public bool Available => SteamManager.Initialized;
        public string LocalName => Available ? SteamFriends.GetPersonaName() : "";
        public int MaxMembers => maxMembers;

        /// <summary>Join code; empty for a friends-only lobby (Steam's search never returns those).</summary>
        public string Code => Data(CodeKey);
        public string LobbyName => Data(NameKey);
        public bool Started => Data(StartedKey) == "1";
        public IReadOnlyList<PlayerInfo> Members => _members;
        public bool HostPresent => _members.Exists(p => p.steamId == HostSteamId);

        private readonly List<PlayerInfo> _members = new List<PlayerInfo>();
        private readonly System.Random _random = new System.Random();
        private IDisposable _request; // the pending CallResult
        private float _deadline;
        private ulong _joiningId;

        private Callback<GameLobbyJoinRequested_t> _joinRequestedCallback;
        private Callback<LobbyChatUpdate_t> _chatUpdateCallback;
        private Callback<LobbyDataUpdate_t> _dataUpdateCallback;
        private Callback<PersonaStateChange_t> _personaCallback;

        private void Awake()
        {
            Instance = this;
            if (settings == null) settings = Resources.Load<LobbySettings>("LobbySettings");
        }

        // SteamManager may initialise after our OnEnable, so try again in Start.
        private void OnEnable() => TryRegisterCallbacks();
        private void Start() => TryRegisterCallbacks();

        private void Update()
        {
            if (_request == null || Time.unscaledTime < _deadline) return;

            // A join that succeeds late must not leave us sitting in an invisible lobby.
            if (_joiningId != 0 && SteamManager.Initialized) SteamMatchmaking.LeaveLobby(new CSteamID(_joiningId));
            Fail("Steam did not answer in time. Try again.");
        }

        // Steam is still alive here; in OnDisable it may already be shut down.
        private void OnApplicationQuit() => LeaveLobby();

        private void OnDisable()
        {
            EndRequest();
            _joinRequestedCallback?.Dispose();
            _chatUpdateCallback?.Dispose();
            _dataUpdateCallback?.Dispose();
            _personaCallback?.Dispose();
            _joinRequestedCallback = null;
            _chatUpdateCallback = null;
            _dataUpdateCallback = null;
            _personaCallback = null;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private bool TryRegisterCallbacks()
        {
            if (_joinRequestedCallback != null) return true;
            if (!SteamManager.Initialized) return false;

            LocalSteamId = SteamUser.GetSteamID().m_SteamID;
            _joinRequestedCallback = Callback<GameLobbyJoinRequested_t>.Create(r => InviteAccepted?.Invoke(r.m_steamIDLobby.m_SteamID));
            _chatUpdateCallback = Callback<LobbyChatUpdate_t>.Create(u => OnLobbyUpdate(u.m_ulSteamIDLobby));
            _dataUpdateCallback = Callback<LobbyDataUpdate_t>.Create(u => OnLobbyUpdate(u.m_ulSteamIDLobby));
            _personaCallback = Callback<PersonaStateChange_t>.Create(_ => OnLobbyUpdate(CurrentLobbyId)); // names arrive late
            return true;
        }

        // ---- requests ----

        /// <summary>Creates a lobby: searchable by code, or friends-only (invites only). Ends in <see cref="LobbyEntered"/> or <see cref="LobbyFailed"/>.</summary>
        public void CreateLobby(bool friendsOnly = false)
        {
            if (!CanRequest()) return;
            LeaveLobby();

            if (friendsOnly)
            {
                CreateSteamLobby(ELobbyType.k_ELobbyTypeFriendsOnly, "");
                return;
            }

            // One collision check, one re-roll: 31^6 codes make a second clash practically impossible.
            string code = LobbyCode.Generate(_random);
            Search(code, matches => CreateSteamLobby(ELobbyType.k_ELobbyTypePublic, matches == 0 ? code : LobbyCode.Generate(_random)));
        }

        /// <summary>Searches the public lobbies for a join code and joins the first match.</summary>
        public void JoinByCode(string code)
        {
            if (!CanRequest()) return;
            LeaveLobby();
            Search(code, matches =>
            {
                if (matches == 0) Fail("No open lobby with that code. Check the code; the lobby may be full or friends-only.");
                else JoinLobby(SteamMatchmaking.GetLobbyByIndex(0).m_SteamID);
            });
        }

        /// <summary>Joins a lobby by id. Ends in <see cref="LobbyEntered"/> or <see cref="LobbyFailed"/>.</summary>
        public void JoinLobby(ulong lobbyId)
        {
            if (!CanRequest()) return;
            var lobby = new CSteamID(lobbyId);
            if (!lobby.IsValid() || !lobby.IsLobby())
            {
                Fail("That is not a valid lobby id.");
                return;
            }

            LeaveLobby();
            Send<LobbyEnter_t>(SteamMatchmaking.JoinLobby(lobby), OnLobbyEnter);
            _joiningId = lobbyId;
        }

        /// <summary>Host only: members see this and connect.</summary>
        public void MarkStarted()
        {
            if (IsHost && SteamManager.Initialized) SteamMatchmaking.SetLobbyData(new CSteamID(CurrentLobbyId), StartedKey, "1");
        }

        public void LeaveLobby()
        {
            if (!InLobby) return;

            if (SteamManager.Initialized) SteamMatchmaking.LeaveLobby(new CSteamID(CurrentLobbyId));

            CurrentLobbyId = 0;
            HostSteamId = 0;
            _members.Clear();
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

        private bool CanRequest()
        {
            if (!Available || !TryRegisterCallbacks())
            {
                Fail("Steam is not running. Start Steam and restart the game.");
                return false;
            }

            return _request == null;
        }

        private void Search(string code, Action<int> onResult)
        {
            SteamMatchmaking.AddRequestLobbyListStringFilter(GameKey, GameId, ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.AddRequestLobbyListStringFilter(CodeKey, code, ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.AddRequestLobbyListFilterSlotsAvailable(1);
            SteamMatchmaking.AddRequestLobbyListDistanceFilter(ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide);
            Send<LobbyMatchList_t>(SteamMatchmaking.RequestLobbyList(), (result, ioFailure) =>
            {
                if (ioFailure) Fail("Steam could not search for lobbies. Check your connection.");
                else onResult((int)result.m_nLobbiesMatching);
            });
        }

        private void CreateSteamLobby(ELobbyType type, string code) =>
            Send<LobbyCreated_t>(SteamMatchmaking.CreateLobby(type, maxMembers), (result, ioFailure) =>
            {
                if (ioFailure || result.m_eResult != EResult.k_EResultOK)
                {
                    Fail($"Could not create a lobby ({(ioFailure ? "no connection" : result.m_eResult.ToString())}).");
                    return;
                }

                var lobby = new CSteamID(result.m_ulSteamIDLobby);
                SteamMatchmaking.SetLobbyData(lobby, GameKey, GameId);
                SteamMatchmaking.SetLobbyData(lobby, HostKey, LocalSteamId.ToString());
                SteamMatchmaking.SetLobbyData(lobby, NameKey, SteamFriends.GetPersonaName() + "'s lobby");
                if (code.Length > 0) SteamMatchmaking.SetLobbyData(lobby, CodeKey, code);
                LobbyCreated?.Invoke(lobby.m_SteamID);
                Enter(lobby);
            });

        private void Send<T>(SteamAPICall_t call, CallResult<T>.APIDispatchDelegate handler)
        {
            EndRequest();
            CallResult<T> result = CallResult<T>.Create((value, ioFailure) =>
            {
                EndRequest();
                handler(value, ioFailure);
            });
            result.Set(call);
            _request = result;
            _deadline = Time.unscaledTime + requestTimeout;
        }

        private void EndRequest()
        {
            _request?.Dispose();
            _request = null;
            _joiningId = 0;
        }

        private void Fail(string message)
        {
            EndRequest();
            LobbyFailed?.Invoke(message);
        }

        // ---- results ----

        private void OnLobbyEnter(LobbyEnter_t result, bool ioFailure)
        {
            var response = (EChatRoomEnterResponse)result.m_EChatRoomEnterResponse;
            if (ioFailure || response != EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess)
            {
                switch (response)
                {
                    case EChatRoomEnterResponse.k_EChatRoomEnterResponseDoesntExist: Fail("Lobby not found. It may be closed."); break;
                    case EChatRoomEnterResponse.k_EChatRoomEnterResponseFull: Fail("The lobby is full."); break;
                    case EChatRoomEnterResponse.k_EChatRoomEnterResponseNotAllowed: Fail("You are not allowed to join this lobby."); break;
                    default: Fail(ioFailure ? "Could not join: no connection to Steam." : "Could not join the lobby. It may be closed."); break;
                }

                return;
            }

            var lobby = new CSteamID(result.m_ulSteamIDLobby);
            if (SteamMatchmaking.GetLobbyData(lobby, GameKey) != GameId)
            {
                SteamMatchmaking.LeaveLobby(lobby);
                Fail("Lobby not found. It may be closed.");
                return;
            }

            Enter(lobby);
        }

        private void Enter(CSteamID lobby)
        {
            CurrentLobbyId = lobby.m_SteamID;
            HostSteamId = ulong.TryParse(SteamMatchmaking.GetLobbyData(lobby, HostKey), out ulong host) && host != 0
                ? host
                : SteamMatchmaking.GetLobbyOwner(lobby).m_SteamID;

            RefreshRoster();
            LobbyEntered?.Invoke(CurrentLobbyId, HostSteamId, IsHost);
            LobbyChanged?.Invoke();
        }

        private void OnLobbyUpdate(ulong lobbyId)
        {
            if (!InLobby || lobbyId != CurrentLobbyId) return;

            RefreshRoster();
            LobbyChanged?.Invoke();
        }

        private string Data(string key) =>
            InLobby && SteamManager.Initialized ? SteamMatchmaking.GetLobbyData(new CSteamID(CurrentLobbyId), key) : "";

        private void RefreshRoster()
        {
            var lobby = new CSteamID(CurrentLobbyId);
            _members.Clear();
            int count = SteamMatchmaking.GetNumLobbyMembers(lobby);
            for (int i = 0; i < count; i++)
            {
                CSteamID member = SteamMatchmaking.GetLobbyMemberByIndex(lobby, i);
                _members.Add(new PlayerInfo(SteamFriends.GetFriendPersonaName(member), member.m_SteamID, Color.white));
            }

            if (settings == null) return;

            settings.steamLobbyID = lobby;
            settings.inALobby = true;
            settings.maxPlayers = SteamMatchmaking.GetLobbyMemberLimit(lobby);
            settings.UpdatePlayers(new List<PlayerInfo>(_members)); // keeps colours already assigned to known players
        }
    }
}
