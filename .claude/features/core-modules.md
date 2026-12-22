# Core / Input / Networking / Lobby / SceneFlow modules

Extracted from `Assets/Script` in task W1a. Root: `Assets/FriendSloppy/<Module>/`, asmdef `FriendSloppy.<Module>`,
namespace `FriendSloppy.<Module>`. Files were moved with `git mv` (+ `.meta`), so GUIDs and all scene/prefab/asset
references are unchanged.

## Assembly dependency diagram

```mermaid
graph LR
  Core["FriendSloppy.Core"]
  CoreEd["FriendSloppy.Core.Editor (Editor only)"]
  Input["FriendSloppy.Input"]
  Net["FriendSloppy.Networking"]
  Lobby["FriendSloppy.Lobby"]
  Scene["FriendSloppy.SceneFlow"]
  SceneEd["FriendSloppy.SceneFlow.Samples.Editor (Editor only)"]
  Mirror[(Mirror)]
  Steam[(com.rlabrecque.steamworks.net)]
  InSys[(Unity.InputSystem)]
  Uni[(UniTask)]
  Odin[(Odin Attributes dll)]
  URP[(URP Runtime / UnityEngine.UI)]
  CSharp["Assembly-CSharp (Assets/Script)"]

  CoreEd --> Core
  Input --> InSys
  Net --> Core
  Net --> Input
  Net --> Mirror
  Game["FriendSloppy.Game"]
  Game --> Net
  Game --> Lobby
  Game --> Scene
  Game --> Mirror
  Game --> Uni
  Lobby --> Steam
  Scene --> Uni
  Scene --> Odin
  Scene --> URP
  SceneEd --> Scene
  CSharp --> Core
  CSharp --> Input
  CSharp --> Net
  CSharp --> Lobby
```

Rule: an asmdef can never reference `Assembly-CSharp`. `Assets/Script` (Items, Player, UI, ...) references the modules above, not the other way round.

## Core (`FriendSloppy.Core`) - no dependencies (UnityEngine only)

| File | Public API |
|---|---|
| `MonoSingleton.cs` | `MonoSingleton<T>` (was `Extensions.MonoSingleton`): `Instance`, `OnAwake()` |
| `Events/*` | ScriptableObject event channels `GameEvent`, `StringGameEvent`, `AudioClipGameEvent`, `IGameEvent`, plus `*Listener` MonoBehaviours |
| `Variables/*` | `FloatVariable`, `IntVariable` (shared SO values) |
| `UniqueIDAttribute.cs` | `[UniqueID("group")]` on an `int` field of a ScriptableObject |
| `SpringPositionFollower.cs` | Spring-follow MonoBehaviour |
| `GameUlts.cs` | `FathF` static helpers (math, Rigidbody `Teleport`/`Rotate`, list/enum helpers). `FathF.RandomSource` (`IRandomSource`) is used by `GetRandomElement` / `GetUniqueRandomNumbers`; falls back to `UnityEngine.Random` if none is registered |
| `IRandomSource.cs` | `int Range(int,int)`, `float Range(float,float)` |
| `Editor/UniqueIDManager.cs` | (`FriendSloppy.Core.Editor` asmdef, Editor platform only) `AssignMissingUniqueIDs()`, `ValidateUniqueIDs()` |

Extension methods (`Rigidbody.Teleport`, `Transform.DestroyChildren`, ...) need `using FriendSloppy.Core;`.

## Input (`FriendSloppy.Input`) - Unity.InputSystem

- `InputEvents` (static hub: `OnMoveEvent`, `OnJumpEvent`, `IsInteractPressed`, `ActiveLayer`, ...), `InputLayer`, `VoiceChatInputMode`.
- `InputReader` ScriptableObject, loaded with `Resources.Load<InputReader>("InputReader")` (path unchanged). Its `OnXxx(InputAction.CallbackContext)` methods feed `InputEvents`. Binding persistence is still stubbed (as before).
- `CursorPointerInput` static pointer/mouse/gamepad helper.
- Trap: inside any `namespace FriendSloppy.*` the simple name `Input` resolves to the namespace `FriendSloppy.Input`, not `UnityEngine.Input`. Write `UnityEngine.Input.GetKey(...)` there. Files outside a `FriendSloppy` namespace are unaffected.

## Networking (`FriendSloppy.Networking`) - Core, Input, Mirror

- `NetworkSingleton<T>`: `Instance` is null-safe (never throws, returns null + logs an error when absent) and re-resolves after the previous instance was destroyed (cache is reset in `OnDestroy`). No search while the app quits.
- `SeededRandomManager : NetworkSingleton<SeededRandomManager>, IRandomSource`: registers itself in `FathF.RandomSource` on Awake and unregisters on destroy. `InitializeSeed(int)` still has no caller in this repo.
- `PlayerSpawnManager`: events `OnAllPlayersSpawned`, `OnPlayerLateJoined`. Spawn state machine implemented in W2b (spawn on ready, late join, `spawnTimeout`); spawn points are `PlayerSpawnPoint` components. See [game-flow.md](game-flow.md).
- `FriendSloppyNetworkManager` (W2b): transport switch (KCP/Steam), hooks Mirror scene/ready/connect events into `PlayerSpawnManager`, events `SceneChangeStarted`, `ClientDisconnected`, `ClientErrored`, `HoldSceneActivation`.

## Lobby (`FriendSloppy.Lobby`) - com.rlabrecque.steamworks.net

- `LobbySettings` SO (`Resources/LobbySettings`): roster `players`, lobby code. No UI dependency. Static events `SettingsChanged(LobbySettings)` and `PlayerRemoved(ulong steamId)`.
- `PlayerInfo` (serializable, implements `IPlayerIdentity`), `IPlayerIdentity { ulong SteamId; string DisplayName; Color Color; }`.
- `SteamIdComponent`: `SetSteamID(ulong)` raises static event `SteamIdChanged(SteamIdComponent)`.
- `SteamManager` (Steamworks.NET template, now in namespace `FriendSloppy.Lobby`): `SteamManager.Initialized`. Every `SteamUser.*` call in the project is guarded with it (UIColorPalette).
- `SteamLobbyService` (W2b): friends-only lobby create/join/leave, overlay invite auto-join, host SteamID in lobby data, keeps `LobbySettings` roster in sync. See [game-flow.md](game-flow.md).
- UI side (stays in `Assets/Script`): `UIColorPalette` subscribes to `SettingsChanged`/`PlayerRemoved` (in OnEnable/OnDisable), `UIColorManager` subscribes to `SteamIdChanged` and refreshes when the component is on its own GameObject.

## SceneFlow (`FriendSloppy.SceneFlow`) - UniTask, Odin Attributes, URP Runtime, UnityEngine.UI

`BootstrapBase`, `BootstrapLoader`, `SceneDirector` (+ `SceneProgress`, renamed from the global `Progress`), `SceneTransitionPlan`, `SceneTransitionCaller`, `LoadingUIController`.
`Samples/` holds sample assets and scenes; `Samples/Editor/SceneSystemSampleBuilder.cs` (menu `Tools/Scene System/Create Sample Scenes`, asmdef `FriendSloppy.SceneFlow.Samples.Editor`) now writes to `Assets/FriendSloppy/SceneFlow/Samples`.

## Plugging into another project

1. Copy `Assets/FriendSloppy/<Module>` (with `.meta`) and `Assets/FriendSloppy.meta`.
2. Make sure the third-party asmdefs from the diagram exist: Mirror, `com.rlabrecque.steamworks.net`, `Unity.InputSystem`, UniTask, Odin (`Sirenix.OdinInspector.Attributes.dll`), URP, `UnityEngine.UI`. Copy only modules whose dependencies you have (Core has none).
3. Add `using FriendSloppy.<Module>;` in your code. Implement `IRandomSource` yourself if you do not want Networking.
4. Create `Resources/LobbySettings` and `Resources/InputReader` assets if you use those modules.

## Known open points

- `SteamManager.Initialized` creates a `SteamManager` GameObject if none exists (template behaviour).
- `Item.cs` still uses `NetworkSingleton<PlayerSpawnManager>.Instance` without a null check (W2a).
- Namespaces changed: `Extensions` -> `FriendSloppy.Core` / `FriendSloppy.Networking`, `SkyBrave_Toolkit.Scripts.*` -> `FriendSloppy.Core`.
