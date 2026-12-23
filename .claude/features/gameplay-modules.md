# Gameplay modules: Player, UI, App (+ the features they host)

Root `Assets/FriendSloppy/<Module>/Runtime/`, asmdef `FriendSloppy.<Module>`, namespace `FriendSloppy.<Module>`. The old `Interaction` module
was split into plug-and-play features (task T2), moved with `git mv` (+ `.meta`, GUIDs unchanged):
- [interact.md](interact.md) `Features/Interact` (`FriendSloppy.Features.Interact`): IInteractable, InteractableBase, PlayerInteract, InteractionCursorType, Door, PressButton, PlayerHandButtonAnimation.
- [hand-items.md](hand-items.md) `Features/HandItems` (`FriendSloppy.Features.HandItems`): Item, ItemAction, PlayerInventory, SpawnableSO, ItemInteractLocalization, ItemThrowSettings.
- `Features/CarryPlayer` (`FriendSloppy.Features.CarryPlayer`): `PlayerCarry : Item` (see hand-items.md).
Removed: `IInteractionBlocker` (use `PlayerContext.SetBlocked`), `IItemThrowSettings` (HandItems has `ItemThrowSettings`). `IHandTint` moved to `PlayerFeatures`.

```mermaid
graph LR
  PlayerFeatures --> Player
  PlayerFeatures --> Interact
  Interact --> HandItems
  PlayerFeatures --> HandItems
  PlayerFeatures --> Grab
  Player --> CarryPlayer
  HandItems --> CarryPlayer
  Interact --> CarryPlayer
  Interact --> UI
  HandItems --> UI
  Interact --> App
  HandItems --> App
  Player --> App
  UI --> App
```
(Core/Input/Networking/Audio/VFX are lower modules used by the features as listed below.)

| asmdef | References |
|---|---|
| `FriendSloppy.Features.Interact` | Input, VFX, PlayerFeatures, Mirror, Mirror.Components |
| `FriendSloppy.Features.HandItems` | Core, Input, Networking, Audio, VFX, PlayerFeatures, Features.Interact, Mirror, Mirror.Components, Unity.Localization, Unity.ResourceManager |
| `FriendSloppy.Features.CarryPlayer` | Core, Player, PlayerFeatures, Features.Interact, Features.HandItems, Mirror, Mirror.Components |
| `FriendSloppy.Player` | Core, Input, Lobby, PlayerFeatures, Mirror, Mirror.Components, com.rlabrecque.steamworks.net, Unity.TextMeshPro |
| `FriendSloppy.UI` | Core, Input, Lobby, Features.Interact, Features.HandItems, Mirror, com.rlabrecque.steamworks.net, Unity.TextMeshPro, UnityEngine.UI, Unity.Localization, Unity.ResourceManagement |
| `FriendSloppy.App` | Core, Input, Features.Interact, Features.HandItems, Player, PlayerFeatures, UI, Mirror |

Rules: Player never references a feature or UI/App; no feature references UI/App; nothing references App. UI and App are the composition layer
and DO reference the Interact/HandItems features (HUD panels read `PlayerInventory`/`Item`/`SpawnableSO`; bindings read `PlayerInteract`).
Deleting HandItems/Interact therefore also means deleting their HUD scripts (listed in each feature doc); Player, Grab keep compiling.
DOTween is a precompiled dll (auto-referenced). Smooth Sync has no asmdef, so `Item` finds `SmoothSyncMirror` by type name.

## Player (`FriendSloppy.Player`)

Files: `PlayerController`, `PlayerProfile`, `PlayerReferences`, `PlayerBuff`, `PlayerSettings`
(`PlayerCarry` moved to `Features/CarryPlayer`, `PlayerHandButtonAnimation` to `Features/Interact`).

- `PlayerController` is now a plain first-person controller (look, move, sprint, jump, crouch, step climb) that publishes `ViewPoint` and
  action blocking through `FriendSloppy.PlayerFeatures`; `PlayerHead` was removed. See [player-features.md](player-features.md).
- `PlayerProfile.ClientStarted` / `ClientStopped` (static `Action<NetworkIdentity>`): replace the old `LocalManager.RegisterPlayer` call. App listens.
- `PlayerSettings` no longer implements an item interface; its "Item Settings" fields are legacy (HandItems reads `ItemThrowSettings`).
- `PlayerController` exposes `StateChanged` (used by CarryPlayer); slow-down while holding and knockback item drops go through `PlayerContext` (`SpeedMultiplier`, `ServerKnockedBack`). Hand colour (`IHandTint`) comes from `PlayerCosmetics` (see [cosmetics.md](cosmetics.md)), not `PlayerProfile`.
- Replication: only the server writes SyncVars. `serverVelocity` is sent by the owner through `CmdSendVelocity`; the owner keeps its
  live state in `_localState` and reports changes with `CmdSetState`; the replicated `_state` is what the server and other clients read
  through `State`. `isGrounded` is a plain owner-only field. `hasBody` is server-written (nothing writes it yet).
- `PlayerController` does not use DOTween's physics module (it lives in Assembly-CSharp): the wake-up rotation uses `DOTween.To` with `MoveRotation`.

## UI (`FriendSloppy.UI`)

Files: `InteractionUIPanel`, `HeldItemActionPanel`, `KeyButtonManager`, `UIColorManager`, `UIColorPalette`,
`ItemInfo/{Tooltip (TooltipKeyParser), ItemDescriptionDisplayManager, ItemPriceDisplayManager, ItemDescriptionLocalization, ItemDescriptionSettings}`,
`Cursor/{CursorManager, BaseCursor, BaseCursorManager, CursorData, UICursorSimple}`.

- `TooltipKeyParser.BindingNameResolver` (`Func<string,int,string>`): injected by App; without it `[E]` falls back to "E".
- `ItemDescriptionDisplayManager.SetCamera(Camera)`; falls back to `Camera.main`.
- Three cursor enums still exist and are distinct: global-in-namespace `CursorType`, `CursorManager.CursorType`, `BaseCursorManager.CursorType`.
- `UIColorManager` no longer reads `PlayerProfile` (UI does not reference Player); it uses `SteamIdComponent` + `LobbySettings` as before.

## App (`FriendSloppy.App`)

`LocalManager` (still the DontDestroyOnLoad HUD/camera root, `MonoSingleton<LocalManager>`) plus `LocalPlayerBinder`.
On `PlayerProfile.ClientStarted` it registers the player; if it is the local player, `LocalPlayerBinder.Bind` connects it. `LocalPlayerBinder` only does the camera and loops over `IHudBinding`s (one file per feature HUD part; each finds its feature with `context.Get<T>()` and does nothing when absent):
- `HandItemsHudBinding`: `PlayerInventory` -> `InteractionUIPanel` / `HeldItemActionPanel` (`SetPlayerInventory`); price/description canvases for a hovered `Item` (from `PlayerInteract.OnTargetInteractableChanged`)
- `InteractHudBinding`: target name, tooltip, hold bar, cursor
- `PlayerFeatureHost.SetViewCamera(LocalManager.mainCamera)`: the controller follows it and `PlayerInteract` reads it from the context; the description camera is set too (refreshed when the camera is replaced)

Scene-name rules are serialized on `LocalManager`: `destroyOnScenes` (default `NetworkSetupScene`, `MainMenuScene`) and
`hideCursorOnScenes` (default `HomeScene`). Nothing in the features/Player/UI uses `MonoSingleton<LocalManager>` any more.

## Wiring in a scene
1. Player prefab: `PlayerController`, `PlayerInventory` (HandItems), `PlayerInteract` (Interact), `PlayerHandButtonAnimation`, `PlayerCarry` (CarryPlayer, optional), `PlayerProfile`, `SteamIdComponent`, ... as before (same GUIDs, nothing to re-add).
2. HUD root: `LocalManager` with `InteractionUIPanel`, `HeldItemActionPanel` (children are auto-found) and a `CursorManager`.
3. Optional: one `ItemPriceDisplayManager` and one `ItemDescriptionDisplayManager` in the scene (found with `FindFirstObjectByType` when the local player binds).
4. Required Resources: `PlayerSettings`, `LobbySettings`, `ColorSettings`, `InputReader`, `Camera`, `ItemDescriptionSettings` (paths unchanged) and, new, `ItemThrowSettings` (or assign it on `PlayerInventory`).
