# Game flow: network bootstrap, spawning, GameManager

Task W2b. Code: `Assets/FriendSloppy/Networking` (NetworkManager, spawning), `Assets/FriendSloppy/Lobby/Runtime/SteamLobbyService.cs`,
`Assets/FriendSloppy/Game/Runtime` (asmdef `FriendSloppy.Game`: GameManager, NetworkBootstrap, NetworkLoadingBridge, MainMenuController).
No scenes/prefabs are committed; a later wave writes an editor builder. Wire them by hand as described below.

## Flow

```mermaid
sequenceDiagram
  participant B as Bootstrap scene
  participant M as Menu scene (Network object)
  participant S as Server/Host
  participant C as Client
  B->>M: BootstrapLoader stages (SceneDirector.Load, SteamManager) then loads MenuScene
  M->>M: MainMenuController.HostLan / HostSteam / JoinLan / JoinSteamFromText
  Note over M: Steam: SteamLobbyService create/join lobby -> LobbyEntered -> NetworkBootstrap picks Steam transport
  M->>S: NetworkBootstrap -> FriendSloppyNetworkManager.SelectTransport + StartHost/StartClient
  S->>S: Mirror ServerChangeScene(onlineScene) -> OnServerChangeScene -> SceneChangeStarted
  S->>S: NetworkLoadingBridge: cover screen (scene held at 90%), release, load
  S->>C: SceneMessage -> OnClientChangeScene -> SceneChangeStarted (same cover)
  C->>S: scene loaded -> Ready
  S->>S: PlayerSpawnManager: all ready (or timeout) -> spawn at PlayerSpawnPoint -> OnAllPlayersSpawned
  S->>S: GameManager: Lobby -> Playing
  C->>C: local player exists -> NetworkLoadingBridge fades the loading screen out
```

Late join: a client connecting later gets the same scene message, becomes ready and is spawned by the manager -> `OnPlayerLateJoined`.
Leave: `NetworkBootstrap.Leave()` stops host/client, leaves the Steam lobby; Mirror loads `offlineScene` (Menu).

## Public API

| Type | Members |
|---|---|
| `FriendSloppyNetworkManager : NetworkManager` (Networking) | `SelectTransport(NetworkTransportKind.Kcp/Steam)` (refused while running), `CurrentTransportKind`, `HoldSceneActivation`, events `SceneChangeStarted(string)`, `ClientDisconnected`, `ClientErrored(string)`. Forces `autoCreatePlayer = false`; `OnServerAddPlayer` ignores client AddPlayer. |
| `PlayerSpawnManager` (Networking, scene object w/ NetworkIdentity) | unchanged public API (`OnAllPlayersSpawned`, `OnPlayerLateJoined`, `RegisteredCount`, `ServerOnSceneChanged`, `RegisterConnection`, `OnClientSceneReady`, `ServerOnDisconnected`), new inspector `spawnTimeout` (20 s). |
| `PlayerSpawnPoint` (Networking) | Marker; registers in `NetworkManager.startPositions`. |
| `SteamLobbyService` (Lobby) | `Instance`, `CreateLobby()` (friends-only), `JoinLobby(ulong)`, `LeaveLobby()`, `OpenInviteDialog()`, `CurrentLobbyId`, `HostSteamId`, `InLobby`; events `LobbyCreated(id)`, `LobbyEntered(id, hostSteamId, isLocalHost)`, `LobbyLeft`, `LobbyFailed(msg)`, `InviteAccepted(id)`. Overlay invite (`GameLobbyJoinRequested`) auto-joins. Host SteamID64 stored in lobby data key `host_steam_id`. Updates `LobbySettings` (roster, lobby id, `inALobby`) when it exists (Resources/LobbySettings). All calls guarded by `SteamManager.Initialized`. |
| `GameManager : NetworkSingleton` (Game) | `State`, event `OnStateChanged(old, new)` (server + clients), `[Server] ServerSetState(GameState)`; enum `GameState { Lobby, Playing, Minigame, Ending }`; `startPlayingWhenAllSpawned` (default true: Lobby -> Playing on `OnAllPlayersSpawned`). |
| `NetworkBootstrap` (Game) | `HostLan()`, `JoinLan(string ip)`, `HostSteam()`, `JoinSteam(ulong)`, `InviteFriends()`, `Leave()`, `IsRunning`, event `StatusChanged(string)`, `Instance`. |
| `MainMenuController` (Game) | uGUI-facing forwarder: `HostLan()`, `JoinLan(string)`, `HostSteam()`, `JoinSteamFromText(string)`, `InviteFriends()`, `Leave()`, `QuitApplication()`. |
| `NetworkLoadingBridge` (Game) | No API; shows the SceneFlow `LoadingUIController` around Mirror scene loads. |

## Design notes

- Transport: both `KcpTransport` and `FizzySteamworks` sit on the NetworkManager object; `SelectTransport` sets `NetworkManager.transport` and `Transport.active` before start. Game never references the transport assemblies (only Mirror's `Transport`), so FizzySteamworks' platform restriction (Editor/Standalone) does not leak. Steam address = host SteamID64 string.
- Mirror loads the online scene in Single mode, which would kill an additively loaded loading *scene*. So the bridge uses a `LoadingUIController` that lives **under the NetworkManager root** (DontDestroyOnLoad) and drives it directly (`ShowAsync`, `SceneDirector.CurrentProgress`, `HideAsync`). `SceneTransitionPlan` is not used for network scene changes.
- Mirror 96 detail: when the NetworkManager returns to the offline scene it is moved out of DontDestroyOnLoad and destroyed there, so the **Menu scene must contain the Network object** (not the Bootstrap scene). A fresh one is created on every visit to the Menu.
- Spawning is server-driven (no client AddPlayer). The player prefab is `NetworkManager.playerPrefab` (leave `PlayerSpawnManager.playerPrefab` empty).

## Scene wiring (manual, in Unity)

Scene names and Build Settings order: `0 BootstrapScene`, `1 MenuScene`, `2 OnlineScene` (any name), `3 LoadingScene` (only if you also use SceneTransitionPlan elsewhere; the network loading UI does not need it).

**BootstrapScene**
- GameObject `Bootstrap` with `BootstrapLoader`: stage 1 modules = `SceneDirector` asset (Create > Bootstrap > Scene Director; `DefaultLoadingSceneName` unused by the network flow). `_nextSceneName` = `MenuScene`.
- GameObject `SteamManager` with `SteamManager` (Lobby module; it makes itself DontDestroyOnLoad). Needs `steam_appid.txt` for testing (480 = Spacewar).

**MenuScene**
- GameObject `Network` (root!) with: `FriendSloppyNetworkManager` (Offline Scene = `MenuScene`, Online Scene = the online scene, Player Prefab = player prefab with NetworkIdentity, `Network Address` anything, Auto Create Player is forced off), `KcpTransport` (assign to `Kcp Transport`), `FizzySteamworks` (assign to `Steam Transport`; set `UseNextGenSteamNetworking` true), `NetworkBootstrap`, `NetworkLoadingBridge`, `SteamLobbyService` (+ optional `LobbySettings` asset), set the NetworkManager `Transport` field to the KCP component.
- Child `LoadingUI` of `Network`: a copy of the LoadingScene UI root (Canvas + CanvasGroup + `LoadingUIController` with its Slider/fallback camera if used). Assign it to `NetworkLoadingBridge.loadingUI`. Assign the NetworkManager to the bridge (or leave empty, it uses `GetComponent`).
- GameObject `MainMenu` with `MainMenuController` and a Canvas: buttons OnClick -> `HostLan`, `HostSteam`, `InviteFriends`, `Leave`; InputField (IP) onEndEdit -> `JoinLan(string)` (dynamic) or a Join button; InputField (lobby id) onEndEdit -> `JoinSteamFromText(string)`.
- A camera + EventSystem as usual.

**OnlineScene**
- `PlayerSpawnPoint` on N empty GameObjects (same parent, one per player + spare).
- `Managers`: GameObject with `NetworkIdentity` + `PlayerSpawnManager` + `GameManager` (scene objects, not spawned from prefab). Other scene NetworkIdentity objects (NetworkAudio, NetworkVfx) as before.
- Do not put a NetworkManager here.

## How to test

KCP + ParrelSync: open the clone, press Play in both. Original: `HostLan`. Clone: type `127.0.0.1` -> `JoinLan`. Expected: both show the loading screen, both players appear at spawn points, `GameManager.State` = Playing on both, loading screen fades out. Check the console for `PlayerSpawnManager` warnings (timeout, no spawn points). Close the clone and rejoin to test late join (`OnPlayerLateJoined`).

Steam, two accounts on two machines (Steam does not allow two accounts on one PC, and ParrelSync clones share the Steam client): both start through Steam with the same AppID. Host: `HostSteam` -> lobby created -> `InviteFriends` (overlay) -> friend accepts the invite (or types the lobby id from `SteamLobbyService.CurrentLobbyId` into the lobby id field). The friend's game joins the lobby and connects to the host through FizzySteamworks automatically.

## Known limits

- Single active transport per session (a Steam host cannot also accept LAN clients). Multiplex would allow both; not needed now.
- Unity not run: see `docs/reports/W2b.md` for unverified points.
