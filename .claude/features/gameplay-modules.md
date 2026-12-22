# Gameplay modules: Interaction, Player, UI, App

Extracted from `Assets/Script` in task W2a. Root `Assets/FriendSloppy/<Module>/Runtime/`, asmdef `FriendSloppy.<Module>`,
namespace `FriendSloppy.<Module>`. Files moved with `git mv` (+ `.meta`), so GUIDs and scene/prefab references are unchanged.
`Assets/Script` now only holds `Ults/Scene Switcher v2` (editor tool). `ScriptableGameEvents.cs` (empty stub, GUID unused) was deleted.

```mermaid
graph LR
  Core --> Interaction
  Input --> Interaction
  Networking --> Interaction
  Audio --> Interaction
  VFX --> Interaction
  Interaction --> Player
  Lobby --> Player
  Interaction --> UI
  Lobby --> UI
  Player --> App
  UI --> App
  Interaction --> App
```

| asmdef | References |
|---|---|
| `FriendSloppy.Interaction` | Core, Input, Networking, Audio, VFX, Mirror, Mirror.Components, Unity.Localization, Unity.ResourceManagement |
| `FriendSloppy.Player` | Core, Input, Lobby, Interaction, PlayerFeatures, Mirror, Mirror.Components, com.rlabrecque.steamworks.net, Unity.TextMeshPro |
| `FriendSloppy.UI` | Core, Input, Lobby, Interaction, Mirror, com.rlabrecque.steamworks.net, Unity.TextMeshPro, UnityEngine.UI, Unity.Localization, Unity.ResourceManagement |
| `FriendSloppy.App` | Core, Input, Interaction, Player, PlayerFeatures, UI, Mirror |

Interaction never references Player/UI/App; Player never references UI/App; nothing references App.
DOTween is a precompiled dll (auto-referenced). Smooth Sync has no asmdef, so `Item` finds the `SmoothSyncMirror`
component by type name (`FindBehaviourByTypeName`) instead of referencing it.

## Interaction (`FriendSloppy.Interaction`)

Files: `IInteractable`, `InteractableBase`, `Item`, `ItemAction`, `PlayerInteract`, `PlayerInventory`, `SpawnableSO`,
`ItemInteractLocalization` (used by `Item`), and the seam types below. Item and inventory live in one assembly because
Mirror's `Item.Holder` SyncVar needs the concrete `PlayerInventory` type.

| Type | Purpose |
|---|---|
| `IInteractionBlocker` | `bool IsInteractionBlocked`. `PlayerController` implements it; `PlayerInteract` finds it with `GetComponent`. |
| `IHandTint` | `TryGetHandColor(out Color)`. `PlayerProfile` implements it; `Item.SetPickedUp` tints `handMesh` through it. |
| `IItemThrowSettings` | Throw tuning read by `PlayerInventory` from `Resources/PlayerSettings` (the `PlayerSettings` asset implements it). |
| `InteractionCursorType` | Cursor an interactable asks for (same value order as the old `CursorManager.CursorType`). App maps it to a real cursor. |
| `Item.ShowModelOnPickUp` | `protected virtual bool`, true in `Item`, false in `PlayerCarry` (controls the pop-in scale tween in `OnEnable`). |

Interaction API keeps the concrete `PlayerInteract` (not an `IInteractor`): the methods are called from `[Command]`s and a
Mirror command can only send a `NetworkBehaviour`, not an interface.

`PlayerInteract` events (all local-player only):

| Event | When |
|---|---|
| `OnTargetInteractableChanged(IInteractable)` | target (or its data) changed; null = nothing targeted |
| `OnHoldProgressChanged(float)` | every frame while a target exists (0 when not holding) |
| `OnItemHoverStarted(Item)` / `OnItemHoverEnded(Item)` | hovering an item that has a `SpawnableSO` |
| `OnWorldObjectInteracted(Transform)` | pressed a non-item interactable with empty hands (hand press animation) |

`PlayerInteract.ViewCamera` must be set by the composition root (it is null-safe: no camera = no raycast).

Server rules:
- Every `[Command(requiresAuthority = false)]` in `InteractableBase` takes `NetworkConnectionToClient sender = null` and checks
  `IsSenderValid(playerInteract, sender)` (the interactor's `connectionToClient` must equal the sender). `Item.CmdUseItem`
  requires the sender to be the connection of the item's `Holder`.
- `PlayerInventory.CmdSelectSlot` bounds-checks the slot. `CmdThrowItem` rejects NaN/Infinity and clamps velocity
  (`IItemThrowSettings.MaxThrowInheritedVelocity`), force and torque (min/max from settings); direction is normalized.
- `PlayerInventory.ServerThrowItemRandomly(Vector3 holderVelocity)` no longer needs `PlayerController`.
- `Pockets.Callback` is unsubscribed in `OnStopClient`.
- `Item` null-guards `NetworkSingleton<PlayerSpawnManager>.Instance`.

## Player (`FriendSloppy.Player`)

Files: `PlayerController`, `PlayerCarry`, `PlayerProfile`, `PlayerReferences`, `PlayerBuff`,
`PlayerHandButtonAnimation`, `PlayerSettings`.

- `PlayerController` is now a plain first-person controller (look, move, sprint, jump, crouch, step climb) that publishes `ViewPoint` and
  action blocking through `FriendSloppy.PlayerFeatures`; `PlayerHead` was removed. See [player-features.md](player-features.md).
- `PlayerProfile.ClientStarted` / `ClientStopped` (static `Action<NetworkIdentity>`): replace the old `LocalManager.RegisterPlayer` call. App listens.
- `PlayerHandButtonAnimation` subscribes itself to the local `PlayerInteract.OnWorldObjectInteracted`.
- `PlayerSettings` implements `IItemThrowSettings`; new field `maxThrowInheritedVelocity` (default 50).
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
On `PlayerProfile.ClientStarted` it registers the player; if it is the local player, `LocalPlayerBinder.Bind` connects:
- `PlayerInventory` -> `InteractionUIPanel` / `HeldItemActionPanel` (`SetPlayerInventory`)
- `PlayerInteract.OnTargetInteractableChanged` -> prompt name, tooltip, `CursorManager` (via `InteractionCursorType` mapping)
- `OnHoldProgressChanged` -> hold bar; `OnItemHoverStarted/Ended` -> `ItemPriceDisplayManager` / `ItemDescriptionDisplayManager`
- `PlayerFeatureHost.SetViewCamera` (the controller makes the camera follow `ViewPoint`), `PlayerInteract.ViewCamera` and the description camera = `LocalManager.mainCamera` (refreshed when the camera is replaced)

Scene-name rules are serialized on `LocalManager`: `destroyOnScenes` (default `NetworkSetupScene`, `MainMenuScene`) and
`hideCursorOnScenes` (default `HomeScene`). Nothing in Interaction/Player/UI uses `MonoSingleton<LocalManager>` any more.

## Wiring in a scene
1. Player prefab: `PlayerController`, `PlayerInventory`, `PlayerInteract`, `PlayerProfile`, `SteamIdComponent`, ... as before (same GUIDs, nothing to re-add).
2. HUD root: `LocalManager` with `InteractionUIPanel`, `HeldItemActionPanel` (children are auto-found) and a `CursorManager`.
3. Optional: one `ItemPriceDisplayManager` and one `ItemDescriptionDisplayManager` in the scene (found with `FindFirstObjectByType` when the local player binds).
4. Required Resources: `PlayerSettings`, `LobbySettings`, `ColorSettings`, `InputReader`, `Camera`, `ItemDescriptionSettings` (paths unchanged).
