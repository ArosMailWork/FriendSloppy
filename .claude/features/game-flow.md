# Game flow: network bootstrap, spawning, GameManager

Task W2b. Code: `Assets/FriendSloppy/Networking` (NetworkManager, spawning), `Assets/FriendSloppy/Lobby/Runtime/SteamLobbyService.cs`,
`Assets/FriendSloppy/Game/Runtime` (asmdef `FriendSloppy.Game`: GameManager, NetworkBootstrap, NetworkLoadingBridge, MainMenuController).

## Flow

The menu scene is `Game/Scenes/MainMenu.unity` (first in Build Settings, see [main-menu.md](main-menu.md)); the online map is `FPSTest`.

```mermaid
sequenceDiagram
  participant H as Host (menu)
  participant L as Steam lobby
  participant C as Member (menu)
  H->>L: CreateLobby(friendsOnly): data game, host_steam_id, name, code
  C->>L: Join(code or lobby id) / Steam invite
  Note over H,C: Lobby screen. Nobody is connected through Mirror yet.
  H->>H: Start -> StartHost (FizzySteamworks)
  H->>L: MarkStarted: started = 1
  L-->>C: LobbyDataUpdate
  C->>H: StartClient(host SteamID64)
  H->>H: scene FPSTest -> PlayerSpawnManager spawns -> GameManager Lobby -> Playing
```

Somebody entering a lobby that already started connects at once. The host leaving before the start sends members back to the main screen ("The host left the lobby.").
LAN: `HostLan` / `JoinLan(ip)` over KCP, no lobby.
Leave (lobby screen, Esc menu, host shutdown, lost connection): `FriendSloppyNetworkManager.ClientStopped` -> `NetworkBootstrap` leaves the Steam lobby, sets the reason text; Mirror loads the menu scene.
Invite accepted during a game: leave first, then join once the menu is loaded. Launch through an invite: `+connect_lobby <id>`.

## Public API

| Type | Members |
|---|---|
| `FriendSloppyNetworkManager : NetworkManager` (Networking) | `SelectTransport(NetworkTransportKind.Kcp/Steam)` (refused while running), `CurrentTransportKind`, `HoldSceneActivation`, events `SceneChangeStarted(string)`, `ClientConnected`, `ClientStopped`, `ClientDisconnected`, `ClientErrored(string)`. Forces `autoCreatePlayer = false`; `OnServerAddPlayer` ignores client AddPlayer. |
| `PlayerSpawnManager` (Networking, scene object w/ NetworkIdentity) | `OnAllPlayersSpawned`, `OnPlayerLateJoined`, `RegisteredCount`, `ServerOnSceneChanged`, `RegisterConnection`, `OnClientSceneReady`, `ServerOnDisconnected`, inspector `spawnTimeout` (20 s). |
| `PlayerSpawnPoint` (Networking) | Marker; registers in `NetworkManager.startPositions`. |
| `SteamLobbyService` (Lobby) | `CreateLobby(friendsOnly)`, `JoinByCode(code)`, `JoinLobby(id)`, `MarkStarted()`, `LeaveLobby()`, `OpenInviteDialog()`; `Available`, `IsBusy` (one request at a time, 10 s timeout), `InLobby`, `IsHost`, `Code`, `LobbyName`, `Started`, `Members`, `HostPresent`; events `LobbyEntered`, `LobbyChanged`, `LobbyLeft`, `LobbyFailed(msg)`, `InviteAccepted(id)` (does not join by itself). |
| `LobbyCode` (Lobby, pure) | 6 characters without 0/O/1/I/L; `TryParse` (code or numeric id); `FromLaunchArguments`. Tests in `Lobby/Tests`. |
| `NetworkBootstrap` (Game) | `HostLan()`, `JoinLan(ip)`, `CreateLobby(friendsOnly)`, `Join(codeOrId)`, `StartGame()`, `InviteFriends()`, `Leave()`, `IsRunning`, `IsBusy`, static `Status` / `StatusIsError` (survive the menu reload). |
| `GameManager : NetworkSingleton` (Game) | `State`, event `OnStateChanged(old, new)`, `[Server] ServerSetState`; `GameState { Lobby, Playing, Minigame, Ending }`. |
| `GameManager.StartMoney` | Test money of the team shop, 0 = off ([shop.md](shop.md)). |
| `NetworkLoadingBridge` (Game) | Loading screen around Mirror scene changes: `LoadingOverlay` (code-built canvas: map name, real load progress, "Loading...") as a child of the NetworkManager object. Fields `fadeInSeconds` 0.3, `fadeOutSeconds` 0.4, `revealTimeout` 30, `waitingRoomName`. |

Removed: the old `MainMenuController` button forwarders (`HostSteam`, `JoinSteamFromText`, ...); `MainMenuController` now is the menu itself.

## Design notes

- Transport: both `KcpTransport` and `FizzySteamworks` sit on the NetworkManager object; `SelectTransport` sets `NetworkManager.transport` and `Transport.active` before start. Game never references the transport assemblies (only Mirror's `Transport`), so FizzySteamworks' platform restriction (Editor/Standalone) does not leak. Steam address = host SteamID64 string.
- Loading screen: Mirror loads scenes in Single mode (one step), so the cover is an overlay, not an extra scene (an extra scene would drop the players twice). Travel goes through `FriendSloppyNetworkManager.ChangeSceneCovered(scene)`: clients get `SceneCoverMessage`, the server waits 0.35 s, then `ServerChangeScene`. Host start, client join and other changes are covered by `SceneChangeStarted`. The load is held until the cover is opaque; the screen fades out when the local player and camera exist, on disconnect or after 30 s. While it shows the input layer is `Cutscene` (voice goes on).
- Scene objects on a client are woken once before `Ready` (`Networking/Runtime/SceneObjectWaker`, called from `OnClientSceneChanged`). Do not remove: Mirror 96 lists a scene object as spawned while it is still disabled until the whole spawn batch has arrived, and an unreliable Rpc (e.g. NetworkTransformUnreliable) landing in that window threw in `HandleRemoteCall` and dropped the client to the menu. Their `Awake`/`OnEnable`/`OnDisable` therefore run once before the object is spawned.
- Mirror 96 detail: when the NetworkManager returns to the offline scene it is moved out of DontDestroyOnLoad and destroyed there, so the **Menu scene must contain the Network object** (not the Bootstrap scene). A fresh one is created on every visit to the Menu.
- Spawning is server-driven (no client AddPlayer). The player prefab is `NetworkManager.playerPrefab` (leave `PlayerSpawnManager.playerPrefab` empty).

## Scene wiring

Built by `Tools/FriendSloppy/Build Main Menu` (`Game/Editor/MainMenuSceneBuilder.cs`): `Network` (FriendSloppyNetworkManager offline = MainMenu, online = FPSTest, player = FPSPlayer, max 4; KcpTransport; FizzySteamworks; SteamLobbyService; NetworkBootstrap; NetworkLoadingBridge), `SteamManager` (own root), `VoiceChatManager`, `MainMenu` canvas, camera, EventSystem. No Bootstrap scene is needed.
Online scene needs `PlayerSpawnPoint`s and `Managers` (NetworkIdentity + PlayerSpawnManager + GameManager), no NetworkManager needed. FPSTest keeps its plain NetworkManager for direct Play: under the menu Mirror destroys that duplicate.

## How to test

LAN (ParrelSync): both Play from MainMenu; one `Host LAN`, the other `Join LAN` with the IP empty.
Steam: two accounts on two machines, same app id (`steam_appid.txt` = 480). One creates a lobby, the other joins with the code (or an invite), then Start.

## Known limits

- Single active transport per session (a Steam host cannot also accept LAN clients). Multiplex would allow both; not needed now.
- Verified on one machine (host side, KCP host). Member side with a real second account, late join and invites are untested.
- Scene changes: a client that is ready before the server finished loading is counted by `PlayerSpawnManager.ServerOnSceneChanged`. `FriendSloppyNetworkManager.ServerSession` goes up on every server start. Travel between maps: [expedition.md](expedition.md).
