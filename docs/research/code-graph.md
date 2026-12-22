# Code analysis: Unity 6 multiplayer project (`Assets/Script/`, `Assets/Scripts/`)

Read-only analysis. No files were edited. The `agents/researcher.md` file named in the instructions does not exist, so I followed the task directly. Scope is 69 C# files, excluding `Assets/Script/Ults/Scene Switcher v2` (10 editor-only files, independent of the rest).

Versions verified: **Mirror 96.0.1** (`Assets/Mirror/version.txt`), **Smooth Sync 3.41** (`Smooth Sync/README.txt`), SteamManager template 1.0.13 (file header).

---

## 1. File inventory

Base: MB = MonoBehaviour, NB = NetworkBehaviour, SO = ScriptableObject, P = plain C#, S = static class.

| Path (under `Assets/`) | Class(es) | Base | Responsibility |
|---|---|---|---|
| Script/Controller/Base/Cursor/BaseCursor.cs | BaseCursor | MB (abstract) | Cursor visuals: texture cursor or software UI cursor |
| Script/Controller/Base/Cursor/BaseCursorManager.cs | BaseCursorManager (+CursorType, CursorData) | MonoSingleton (abstract) | Abstract cursor manager; no subclass in scope |
| Script/Controller/Base/Cursor/CursorData.cs | enum CursorType (global), CursorData | P | Global cursor enum and data; used by BaseCursor/UICursorSimple |
| Script/Controller/Base/Cursor/CursorManager.cs | CursorManager (+CursorType, CursorData) | MonoSingleton | Sprite cursor; set by interaction code |
| Script/Controller/Base/Cursor/CursorPointerInput.cs | CursorPointerInput | S | Input System pointer/mouse helper |
| Script/Controller/Base/Cursor/UICursorSimple.cs | TagCursorMapping, UICursorSimple | BaseCursor | Tag-based hover cursor; static Instance |
| Script/Controller/Base/Event Data/ScriptableGameEvents.cs | ScriptableGameEvents | MB | Empty stub |
| …/Scriptable_Game_Events/GameEvent.cs | GameEvent | SO | Void event channel |
| …/Scriptable_Game_Events/GameEventListener.cs | GameEventListener | MB | Maps GameEvent to UnityEvent responses |
| …/Scriptable_Game_Events/StringGameEvent.cs | StringGameEvent | SO, IGameEvent | String event channel |
| …/Scriptable_Game_Events/StringGameEventListener.cs | StringGameEventListener | MB | String event listener |
| …/Scriptable_Game_Events/AudioClipGameEvent.cs | AudioClipGameEvent | SO | AudioClip event channel |
| …/Scriptable_Game_Events/AudioClipGameEventListener.cs | AudioClipGameEventListener | MB | Plays clip on an AudioSource |
| …/Scriptable_Game_Events/IGameEvent.cs | IGameEvent | interface | Raise() contract |
| …/Scriptable_Variables/FloatVariable.cs | FloatVariable | SO | Shared float; no in-scope use |
| …/Scriptable_Variables/IntVariable.cs | IntVariable | SO | Shared int; no in-scope use |
| Script/Controller/Base/Event Data/SpawnableSO.cs | SpawnableSO | SO | Item identity (`[UniqueID] spawnableID`) and prefab |
| …/UniqueIDAttribute.cs | UniqueIDAttribute | PropertyAttribute | Marks int fields for ID assignment |
| …/UniqueIDManager.cs | UniqueIDManager | S | Reflection-based ID assignment; editor-time tool in runtime assembly |
| Script/Controller/Base/InputReader.cs | InputReader | SO | Input System callbacks → `InputEvents`; rebind (persistence stubbed) |
| Script/Controller/Base/SFXManager.cs | SFXManager | MB | Static FMOD one-shot helpers |
| Script/Controller/Base/SFXParams.cs | SFXParams | P (struct) | FMOD parameter name/value |
| Script/Controller/Base/SFXPhysicsObject.cs | SFXPhysicsObject | NB | Collision-driven impact SFX |
| Script/Controller/Base/SFXLoopComponent.cs | SFXLoopComponent | NB | Looping FMOD instance on an object |
| Script/Controller/Base/Interact/IInteractable.cs | IInteractable | interface | Hover/hold/interact contract |
| …/InteractableBase.cs | InteractableBase | NB, IInteractable | Hover/hold/interact Command/Server plumbing; adds Outline |
| …/Item.cs | Item | InteractableBase | Pickup, hold, drop, throw, hand/pocket visuals |
| …/ItemAction.cs | ItemAction | P | Action label/key shown in hand UI |
| …/PlayerInteract.cs | PlayerInteract | NB | Client raycast for interactables, hold logic, prompt/cursor UI |
| …/PlayerInventory.cs | PlayerInventory | NB | Held item + 1..N pockets (SyncList), throw charge |
| …/InteractionUIPanel.cs | InteractionUIPanel | MB | Prompt name, tooltip keys, hold bar, throw-force bar |
| …/HeldItemActionPanel.cs | HeldItemActionPanel | MB | Action hints for held item / default |
| …/KeyButtonManager.cs | KeyButtonManager | MB | Creates key-icon and text elements |
| …/Outline.cs | Outline | MB | Mesh outline via materials; mutates shared meshes |
| …/ItemInfo/ItemDescriptionDisplayManager.cs | ItemDescriptionDisplayManager | MB | World-space description cards |
| …/ItemInfo/ItemPriceDisplayManager.cs | ItemPriceDisplayManager | MB | Price canvases (text logic commented out) |
| …/ItemInfo/ItemDescriptionSettings.cs | ItemDescriptionSettings (+ItemDescriptionData) | SO | Description lookup table |
| …/ItemInfo/ItemDescriptionLocalization.cs | ItemDescriptionLocalization | S | Localized description fetch |
| …/ItemInfo/ItemInteractLocalization.cs | ItemInteractLocalization | S | Localized prompt name/tooltip fetch |
| …/ItemInfo/Tooltip.cs | TooltipElementType, TooltipElement, TooltipKeyParser | P/S | Parses `[E]` tokens; resolves key via InputReader |
| Script/Controller/Base/Steam Stuffs/LobbySettings.cs | LobbySettings | SO | Lobby roster, lobby code, player colors |
| …/PlayerInfo.cs | PlayerInfo | P | Name, steamId, color |
| …/SteamIdComponent.cs | SteamIdComponent | MB | Holds steamId; triggers UIColorManager |
| …/UIColorManager.cs | UIColorManager | MB | Applies palette/player colors to UI and renderers |
| …/UIColorPalette.cs | UIColorPalette | SO | Palette of tones and player colors |
| Script/Controller/GameUlts.cs | FathF | S | Misc helpers (random, Rigidbody teleport, math) |
| Script/Controller/InputEvent.cs | InputLayer, VoiceChatInputMode, InputEvents | S | Static input event hub and active input layer |
| Script/Controller/PlayerController.cs | PlayerController | NB | Movement, ground check, ragdoll, lock, TargetRpc effects |
| Script/Controller/PlayerHead.cs | PlayerHead | NB | Look rotation from aim input |
| Script/Controller/PlayerCarry.cs | PlayerCarry | Item | Player-as-item (carry/throw another player) |
| Script/Controller/PlayerProfile.cs | PlayerProfile | NB | Name, steamId, avatar (Steam); nametag |
| Script/Controller/PlayerReferences.cs | PlayerReferences | P | Cached references per player (LocalManager list) |
| Script/Controller/PlayerSettings.cs | PlayerSettings | SO | Movement and item-throw tuning |
| Script/Controller/PlayerBuff.cs | PlayerBuff | MB | Empty stub |
| Script/Controller/PlayerHandButtonAnimation.cs | PlayerHandButtonAnimation | NB | Hand press animation, NetworkAnimator |
| Script/Controller/Singleton Extension/MonoSingleton.cs | MonoSingleton<T> | MB (generic) | Local singleton (namespace `Extensions`) |
| …/NetworkSingleton.cs | NetworkSingleton<T> | NB (generic) | Networked singleton (namespace `Extensions`) |
| …/LocalManager.cs | LocalManager | MonoSingleton | DontDestroyOnLoad composition of camera, UI panels, player list |
| …/PlayerSpawnManager.cs | PlayerSpawnManager | NetworkSingleton | Spawn/registration state machine (spawn routines stubbed) |
| …/SeededRandomManager.cs | SeededRandomManager | NetworkSingleton | Seeded RNG (no networking members) |
| Script/SpringPositionFollower.cs | SpringPositionFollower | MB | Spring-follow for hand position |
| Script/scene system/BootstrapBase.cs | BootstrapBase | SO (abstract) | Base for bootstrap steps |
| …/BootstrapLoader.cs | BootstrapLoader (+BootstrapStage) | MB | Runs bootstrap stages, then loads next scene |
| …/SceneDirector.cs | SceneDirector, Progress | SO / P | Transition state, progress, loading scene name |
| …/SceneTransitionPlan.cs | SceneTransitionPlan | P | Load/unload orchestration |
| …/SceneTransitionCaller.cs | SceneTransitionCaller (+SceneLoadData) | MB | Inspector entry point for transitions |
| …/LoadingUIController.cs | LoadingUIController | MB | Loading screen fade and progress |
| …/Samples/Editor/SceneSystemSampleBuilder.cs | SceneSystemSampleBuilder | S (editor) | Menu tool that builds sample scenes |
| Scripts/Steamworks.NET/SteamManager.cs | SteamManager | MB | Steamworks init/shutdown (template) |

**Editor-only, independent (not analysed):** `Ults/Scene Switcher v2/Editor/*` (10 files).

---

## 2. Dependency graph

### Project-class references

| Class | Depends on (project classes) |
|---|---|
| PlayerController | PlayerInventory, PlayerCarry (via `_pc`), PlayerSettings, PlayerHead, SFXPhysicsObject (Behaviour field), InputEvents |
| PlayerCarry | Item (base), PlayerController, PlayerProfile, PlayerHandButtonAnimation, SpringPositionFollower |
| PlayerInteract | PlayerController, PlayerInventory, Item, IInteractable, PlayerHandButtonAnimation, InputEvents, LocalManager, CursorManager, ItemPriceDisplayManager, ItemDescriptionDisplayManager |
| PlayerInventory | Item, PlayerController, PlayerSettings, SFXLoopComponent, GameEvent, InputEvents, LocalManager |
| PlayerHead | InputEvents |
| PlayerProfile | LocalManager, SteamManager, SteamIdComponent, GameEvent |
| PlayerReferences | PlayerProfile, PlayerController, PlayerBuff, PlayerCarry (commented out), PlayerHead (via controller) |
| Item | InteractableBase, PlayerInventory, PlayerCarry (`is`), PlayerProfile, LobbySettings, PlayerInfo, SFXPhysicsObject, PlayerSpawnManager, ItemAction, SpawnableSO, InputEvents, ItemInteractLocalization |
| InteractableBase | IInteractable, Outline, PlayerInteract, CursorManager.CursorType |
| IInteractable | PlayerInteract, CursorManager.CursorType |
| InteractionUIPanel | KeyButtonManager, PlayerInventory, TooltipKeyParser, InputEvents |
| HeldItemActionPanel | PlayerInventory, Item, ItemAction |
| KeyButtonManager | none |
| Outline | none (Resources materials) |
| TooltipKeyParser | InputReader |
| ItemDescriptionDisplayManager | Item, ItemDescriptionSettings, ItemDescriptionLocalization, LocalManager, SpawnableSO |
| ItemPriceDisplayManager | Item |
| ItemDescriptionSettings | SpawnableSO, ItemDescriptionLocalization |
| ItemDescriptionLocalization / ItemInteractLocalization | none |
| LocalManager | MonoSingleton, UICursorSimple, InteractionUIPanel, HeldItemActionPanel, PlayerReferences, BaseCursor |
| PlayerSpawnManager | NetworkSingleton, LobbySettings |
| SeededRandomManager | NetworkSingleton |
| FathF (GameUlts) | NetworkSingleton<SeededRandomManager> |
| InputReader | InputEvents |
| InputEvents | none (receives from InputReader, consumed by many) |
| SFXPhysicsObject | SFXManager, SFXParams |
| SFXManager | SFXParams |
| SFXLoopComponent | none |
| LobbySettings | UIColorPalette, PlayerInfo |
| UIColorPalette | LobbySettings (param), NetworkIdentity (key) |
| UIColorManager | UIColorPalette, LobbySettings, PlayerProfile, SteamIdComponent |
| SteamIdComponent | UIColorManager |
| CursorManager | MonoSingleton |
| BaseCursor | CursorData (global) |
| UICursorSimple | BaseCursor, CursorPointerInput |
| GameEventListener / StringGameEventListener / AudioClipGameEventListener | GameEvent / StringGameEvent / AudioClipGameEvent |
| UniqueIDManager | UniqueIDAttribute |
| SceneDirector | BootstrapBase, Progress |
| BootstrapLoader | BootstrapBase |
| SceneTransitionCaller | SceneDirector, SceneTransitionPlan |
| SceneTransitionPlan | SceneDirector, LoadingUIController |
| LoadingUIController | SceneDirector |
| SceneSystemSampleBuilder | none found in scope |
| No project references | PlayerSettings, PlayerHandButtonAnimation, Outline, KeyButtonManager, SpringPositionFollower, PlayerBuff, ScriptableGameEvents, SteamManager, SFXLoopComponent, MonoSingleton, NetworkSingleton, PlayerInfo, ItemAction |

Singleton and static access counts: `MonoSingleton<LocalManager>` in 5 files, `MonoSingleton<CursorManager>` in 1 (PlayerInteract), `NetworkSingleton<…>.Instance` in 3 places (Item.cs:257/263, GameUlts.cs:62/142), `InputReader.Instance` in 1 (Tooltip.cs:75), `SceneDirector.Instance` in 5 places, `SFXManager` static in 2 files.

### Mermaid (`graph LR`, grouped by folder)

```mermaid
graph LR
  subgraph SF["scene system"]
    BootstrapBase; BootstrapLoader; SceneDirector; SceneTransitionCaller; SceneTransitionPlan; LoadingUIController
  end
  subgraph SP["Controller/Singleton Extension"]
    MonoSingleton; NetworkSingleton; LocalManager; PlayerSpawnManager; SeededRandomManager
  end
  subgraph EV["Controller/Base/Event Data"]
    GameEvent; GameEventListener; StringGameEvent; StringGameEventListener; AudioClipGameEvent; AudioClipGameEventListener; SpawnableSO; UniqueIDManager
  end
  subgraph CU["Controller/Base/Cursor"]
    CursorManager; BaseCursor; UICursorSimple; CursorPointerInput; CursorData
  end
  subgraph ST["Controller/Base/Steam Stuffs"]
    LobbySettings; UIColorPalette; UIColorManager; SteamIdComponent; PlayerInfo
  end
  subgraph AU["Controller/Base (audio/input)"]
    SFXManager; SFXParams; SFXPhysicsObject; SFXLoopComponent; InputReader; InputEvents
  end
  subgraph IN["Controller/Base/Interact"]
    IInteractable; InteractableBase; Item; PlayerInteract; PlayerInventory; Outline; InteractionUIPanel; HeldItemActionPanel; KeyButtonManager; ItemAction
  end
  subgraph IT["Controller/Base/Interact/ItemInfo"]
    ItemDescriptionDisplayManager; ItemPriceDisplayManager; TooltipKeyParser; ItemDescriptionSettings; ItemDescriptionLocalization; ItemInteractLocalization
  end
  subgraph PL["Controller (player)"]
    PlayerController; PlayerCarry; PlayerHead; PlayerProfile; PlayerReferences; PlayerSettings; PlayerHandButtonAnimation; PlayerBuff
  end
  subgraph CR["Controller root / Script root"]
    FathF; SpringPositionFollower
  end
  subgraph SCR["Scripts/Steamworks.NET"]
    SteamManager
  end

  PlayerController --> PlayerInventory
  PlayerController --> PlayerSettings
  PlayerController --> PlayerHead
  PlayerController --> SFXPhysicsObject
  PlayerController --> InputEvents
  PlayerCarry --> Item
  PlayerCarry --> PlayerController
  PlayerCarry --> PlayerProfile
  PlayerCarry --> PlayerHandButtonAnimation
  PlayerCarry --> SpringPositionFollower
  PlayerReferences --> PlayerProfile
  PlayerReferences --> PlayerController
  PlayerReferences --> PlayerCarry
  PlayerReferences --> PlayerBuff
  PlayerHead --> InputEvents
  PlayerProfile --> LocalManager
  PlayerProfile --> SteamManager
  PlayerProfile --> SteamIdComponent
  PlayerProfile --> GameEvent
  PlayerInteract --> PlayerController
  PlayerInteract --> PlayerInventory
  PlayerInteract --> Item
  PlayerInteract --> IInteractable
  PlayerInteract --> PlayerHandButtonAnimation
  PlayerInteract --> InputEvents
  PlayerInteract --> LocalManager
  PlayerInteract --> CursorManager
  PlayerInteract --> ItemPriceDisplayManager
  PlayerInteract --> ItemDescriptionDisplayManager
  PlayerInventory --> Item
  PlayerInventory --> PlayerController
  PlayerInventory --> PlayerSettings
  PlayerInventory --> SFXLoopComponent
  PlayerInventory --> GameEvent
  PlayerInventory --> InputEvents
  PlayerInventory --> LocalManager
  Item --> InteractableBase
  Item --> PlayerInventory
  Item --> PlayerCarry
  Item --> PlayerProfile
  Item --> LobbySettings
  Item --> SFXPhysicsObject
  Item --> PlayerSpawnManager
  Item --> ItemAction
  Item --> SpawnableSO
  Item --> InputEvents
  Item --> ItemInteractLocalization
  InteractableBase --> IInteractable
  InteractableBase --> Outline
  InteractableBase --> PlayerInteract
  InteractableBase --> CursorManager
  InteractionUIPanel --> KeyButtonManager
  InteractionUIPanel --> PlayerInventory
  InteractionUIPanel --> TooltipKeyParser
  InteractionUIPanel --> InputEvents
  HeldItemActionPanel --> PlayerInventory
  HeldItemActionPanel --> Item
  HeldItemActionPanel --> ItemAction
  TooltipKeyParser --> InputReader
  ItemDescriptionDisplayManager --> Item
  ItemDescriptionDisplayManager --> ItemDescriptionSettings
  ItemDescriptionDisplayManager --> ItemDescriptionLocalization
  ItemDescriptionDisplayManager --> LocalManager
  ItemPriceDisplayManager --> Item
  ItemDescriptionSettings --> SpawnableSO
  ItemDescriptionSettings --> ItemDescriptionLocalization
  LocalManager --> MonoSingleton
  LocalManager --> UICursorSimple
  LocalManager --> InteractionUIPanel
  LocalManager --> HeldItemActionPanel
  LocalManager --> PlayerReferences
  LocalManager --> BaseCursor
  PlayerSpawnManager --> NetworkSingleton
  PlayerSpawnManager --> LobbySettings
  SeededRandomManager --> NetworkSingleton
  FathF --> SeededRandomManager
  CursorManager --> MonoSingleton
  BaseCursor --> CursorData
  UICursorSimple --> BaseCursor
  UICursorSimple --> CursorPointerInput
  SFXPhysicsObject --> SFXManager
  SFXManager --> SFXParams
  SFXPhysicsObject --> SFXParams
  InputReader --> InputEvents
  LobbySettings --> UIColorPalette
  UIColorPalette --> LobbySettings
  UIColorManager --> UIColorPalette
  UIColorManager --> LobbySettings
  UIColorManager --> PlayerProfile
  UIColorManager --> SteamIdComponent
  SteamIdComponent --> UIColorManager
  GameEventListener --> GameEvent
  StringGameEventListener --> StringGameEvent
  AudioClipGameEventListener --> AudioClipGameEvent
  UniqueIDManager --> SpawnableSO
  BootstrapLoader --> BootstrapBase
  SceneDirector --> BootstrapBase
  SceneTransitionCaller --> SceneDirector
  SceneTransitionCaller --> SceneTransitionPlan
  SceneTransitionPlan --> SceneDirector
  SceneTransitionPlan --> LoadingUIController
  LoadingUIController --> SceneDirector
```

---

## 3. Coupling hotspots

| # | Location | Coupling | Suggested seam |
|---|---|---|---|
| 1 | PlayerController.cs:97-98, 302-305, 561 | Reads `PlayerInventory` (`holdingItem.slowPercent`) and calls `_pi.ServerThrowItemRandomly()`. Movement knows the inventory. | Pass `slowPercent` through an `IMoveModifier` or `PlayerState` event. Move knockback throw into PlayerInventory as `ServerThrowRandomly(Vector3 velocity, …)`, so PlayerInventory no longer needs `PlayerController`. |
| 2 | PlayerInventory.cs:38, 49, 137-143 | `_pc` (PlayerController) used only for `serverVelocity`. Inventory depends on the Player module and creates a cycle. | Take the velocity as a parameter (see #1). |
| 3 | PlayerController.cs:18, 480-483 | Directly enables `SFXPhysicsObject` (Behaviour field) per state. | Listen to `State` change event; let SFX component subscribe. |
| 4 | PlayerInventory.cs:35, 273, 291 | Owns `SFXLoopComponent` and drives throw loop audio directly. | Raise `OnThrowChargeChanged` already exists; SFX module subscribes to it (no direct reference). |
| 5 | PlayerInventory.cs:33, PlayerProfile.cs:19 | `GameEvent` fields (ScriptableObject events). Good pattern but used inconsistently (only two events, rest are C# events). | Standardise on one channel type (SO event or C# event), not both. |
| 6 | PlayerInteract.cs:35 | Reads `_pc.State` and `_pc.hasBody` to lock interaction when ragdolled. | `IInteractionBlocker` interface implemented by PlayerController; PlayerInteract depends only on the interface. |
| 7 | PlayerInteract.cs:42-44, 53, 57-58, 82-87, 218-256 | Directly drives CursorManager, LocalManager camera/UI panels, and `FindFirstObjectByType` for price/description managers. | Keep `OnTargetInteractableChanged` (already exists); UI module subscribes and owns cursor/prompt. PlayerInteract only raises the event. |
| 8 | Item.cs:122 | `this is not PlayerCarry` – base class knows its subclass. | Virtual property `ShowModelOnPickUp` (true in Item, false in PlayerCarry). |
| 9 | Item.cs:17 vs 319, 335 | Item references `PlayerInventory` type directly (Holder SyncVar, TryGetComponent). Required by Mirror (SyncVar needs a concrete type), so this is a cycle-maker, not just a smell. | Keep concrete type but put Item and PlayerInventory in the same asmdef (see §5). |
| 10 | Item.cs:43, 63, 541-543 | Knows `SFXPhysicsObject` and calls `SetPlayerThrowCooldown()`. | `OnDropped` event on Item; SFX subscribes. |
| 11 | Item.cs:64, 476-484 | Loads `LobbySettings` and `PlayerProfile` to tint the hand mesh with the player's color. Item knows Steam lobby state. | `IHandTint` provided by holder (PlayerInventory raises `OnHandColorChanged`); Lobby/Steam module supplies color. |
| 12 | Item.cs:257, 263 | `NetworkSingleton<PlayerSpawnManager>.Instance.OnPlayerLateJoined` from a gameplay item. | Item subscribes to a server event on `NetworkServer` side via `IServerEvents`; PlayerSpawnManager exposes event. Also a null-risk (see §6). |
| 13 | PlayerCarry.cs:91 | `GetComponent<PlayerProfile>().playerName` with no null check. | Read name from the profile via interface; guard for null. |
| 14 | SteamIdComponent.cs:12-14 | Calls `UIColorManager.ApplyColors()` directly. | `OnSteamIdChanged` event; UI subscribes. |
| 15 | UIColorManager.cs:85-87, 289-297 | Reads `PlayerProfile` and `SteamIdComponent` and `LobbySettings`, three different identity sources, and one lookup result is discarded (line 87). | Single `IPlayerIdentity` (steamId, color) provided by Lobby module. |
| 16 | LobbySettings.cs:44, 72, 89, 59 (UIColorPalette) | Lobby data calls `Resources.Load` for UI palette and `UpdateLocalPlayerColor`. Lobby knows UI. | Lobby raises `SettingsChanged`; UI listens. Remove `Resources.Load` from LobbySettings. |
| 17 | UIColorPalette.cs:31, 33, 58 | `NetworkIdentity` dictionary keys inside a SO; `UnityEngine.Random` in `NPCColor`; Steam call. | Move per-player map out of SO; keep SO data-only. |
| 18 | InteractableBase.cs:12; IInteractable.cs:17 | Interaction API uses `CursorManager.CursorType` (UI enum). | Move cursor-type enum to Core or to the Interaction module; UI maps it. |
| 19 | InteractableBase.cs:72-190; IInteractable.cs:19-44 | All interaction methods take concrete `PlayerInteract`. Items cannot be used by non-player interactors. | `IInteractor` interface (`Transform`, `PlayerInventory`-free). |
| 20 | Tooltip.cs:75-77 | `TooltipKeyParser` calls `InputReader.Instance.GetBindingDisplayName("Interact", 0)`, hard-coded action name. | Inject `Func<string, string>` binding resolver. |
| 21 | HeldItemActionPanel.cs:92-93, 113-114, 130 | UI reads `Item.isInPocket`, `Item.itemActions` directly. | Item exposes `IReadOnlyList<ItemAction>` and `IsHeld` via a view interface. |
| 22 | LocalManager.cs:40-50 | Hard-coded scene names (`NetworkSetupScene`, `MainMenuScene`, `HomeScene`) inside a global camera/UI manager. | SceneFlow raises `SceneChanged(name)` event; LocalManager listens. |
| 23 | LocalManager.cs:12-17 + PlayerInteract/PlayerInventory/PlayerProfile | LocalManager is a global service locator used by 5 files. | Composition root only (in the App module); other modules take injected references or events. |
| 24 | InputEvent.cs:14-66 | 25+ static `Action` events, static `ActiveLayer`; consumers subscribe in OnEnable across unrelated modules. | Keep as a typed input module with a single `IInputSource`; subscribe via interface, not static fields. |
| 25 | SFXManager static / SFXPhysicsObject.cs:117, 145 | Static audio facade used directly in networked components. | `IAudioPlayer` injected via LocalManager or [SerializeField]. |

---

## 4. Networking usage

Mirror version: **96.0.1**. `isOwned`, `isLocalPlayer`, `isServer`, `connectionToClient`, `NetworkServer.active`, `[Command(requiresAuthority = false)]`, and `TargetRpc` are all current API. **No `hasAuthority` usage found.** No obsolete Mirror API found in scope.

| File | SyncVar | Command | ClientRpc | TargetRpc | [Server] | Authority checks |
|---|---|---|---|---|---|---|
| PlayerController.cs | `_state`(20), `hasBody`(21), `isGrounded`(22), `serverVelocity`(23) | CmdOnLand(728), CmdOnJump(751) | RpcOnLand(734), RpcOnJump(757) | TargetTeleport(515), TargetRotate(540), TargetKnockback(565), TargetLock(595), TargetLockHead(631), TargetWakeUp(654) | ServerTeleport(503), ServerRotate(528), ServerKnockback(552), ServerLock(583), ServerLockHead(619), ServerWakeUp(642) | `isLocalPlayer` 137, 737, 760; `netIdentity.connectionToClient` in Server methods |
| Item.cs | `Holder` hook OnHolderChanged (31) | CmdUseItem (700, requiresAuthority=false) | RpcPickup 453, RpcDrop 512, RpcHandEnter 606, RpcHandExit 650, RpcOnThrow 368, RpcSetEnabled 421, RpcUseItem 706 | — | 13 methods (266-696) | `isOwned` 286, 524; `isServer` 455, 514, 608, 652; `Holder.isLocalPlayer` 308, 710 |
| InteractableBase.cs | — | CmdOnHover 87, CmdOnHoverExit 114, CmdOnHold 135, CmdOnHoldExit 156, CmdOnInteract 170 (all requiresAuthority=false) | ClientRpcOnInteract 185 | — | ServerOnHover 90, ServerOnHoverExit 117, ServerOnHold 138, ServerOnHoldExit 159, ServerOnInteract 173 | `isLocalPlayer` 57 |
| IInteractable.cs | — | — | — | — | 21, 26, 31, 36, 41 (attributes on interface members, see §6) | — |
| PlayerInventory.cs | `holdingItem` hook (25); `Pockets` SyncList (28) | CmdSelectSlot 185, CmdOnItemThrown 277, CmdThrowItem 307 | RpcSetItemParent 217 (no caller), RpcOnItemThrown 280 | — | ServerAddItem 93, ServerRemoveItem 119, ServerDropHoldingItem 126, ServerThrowItemRandomly 136, ServerRemoveItemFromPocket 145, ServerThrowItem 311 | `isLocalPlayer` 63, 168, 283 |
| PlayerCarry.cs | — | CmdSetInteractable 82 | RpcOnPickedUp 29, RpcSetInteractable 88 | TargetOnDropped 47, TargetOnThrow 64 | — (overrides lack `[Server]`, e.g. ServerThrow 56) | `isLocalPlayer` 33 |
| PlayerProfile.cs | `playerName`, `steamId`, `steamProfilePicture` (Texture2D, 11-13), `hasSynced` hook OnSync (15) | — | — | — | — | `isLocalPlayer` 37, `isServer` 70 |
| PlayerHandButtonAnimation.cs | `NetworkAnimator` field (9) | CmdPressButton 51 | RpcPressButton 54 | — | — | `isLocalPlayer` 57 |
| PlayerHead.cs | — | — | — | — | — | `isLocalPlayer` 19, 31 |
| PlayerInteract.cs | — | — | — | — | — | `isLocalPlayer` 76 |
| SFXLoopComponent.cs | — | CmdLoopSFX 16 (requiresAuthority=false; no caller) | RpcLoopSFX 19 | — | — | — |
| SFXPhysicsObject.cs | — | — | RpcPlayHit 109, RpcPlayPlayerHit 138 | — | **CmdPlayHit 97, CmdPlayPlayerHit 126 (named Cmd but not [Command])** | — |
| PlayerSpawnManager.cs | — | — | — | TargetLockPlayerInputs 233, TargetSceneTransition 256 (no callers) | 39, 76, 90, 112, 126, 150, 169, 224, 236, 245, 262, 271 | `NetworkServer.active`; `NetworkServer.connections`; `RemovePlayerForConnection` 61 |
| NetworkSingleton.cs / SeededRandomManager.cs | — | — | — | — | — | Base class only, no network members |

**Smooth Sync:** `SmoothSyncMirror` is used only in `Item.cs` (lines 9, 42, 62, 469-472, 536-539). Items disable it while held and re-enable on drop. `NetworkRigidbodyUnreliable` is toggled the same way (lines 41, 61, 464-467, 531-534). Players do not use Smooth Sync in scope.

**Authority style:** `[Server]` methods all start with `if (!NetworkServer.active) { Debug.LogWarning(...); return; }`. Mirror's weaver (`Mirror/Editor/Weaver/Processors/ServerClientAttributeProcessor.cs`) generates the same guard, so the hand-written copies are redundant (harmless).

**Spawning:** no `NetworkServer.Spawn` or `AddPlayerForConnection` in scope. Spawn logic is stubbed (§6).

---

## 5. Proposed module split

Current state: **no asmdef exists under `Script/` or `Scripts/`**. Everything is in `Assembly-CSharp`. `Samples/Editor` is auto-treated as editor code by Unity's `Editor` folder convention.

Key finding: a naive split creates **cycles**. The ones that matter:
- `Item ↔ PlayerInventory` (mutual references; Mirror SyncVar `Holder` needs a concrete type).
- `PlayerController ↔ PlayerInventory` (inventory reads `_pc.serverVelocity`).
- `PlayerInteract → PlayerController` vs `PlayerCarry : Item` in Player (Player → Interaction).

**Recommendation: merge Inventory into Interaction as one asmdef, named `Items`.**
- Pro: removes the cycle without interfaces; keeps the SyncVar type; fewer asmdefs to maintain.
- Con: Items becomes larger and harder to reuse without inventory.
- Alternative (keep separate): PlayerInventory depends on an `IHoldable` interface, and Item holds `NetworkIdentity` for the SyncVar. This is invasive; I do not recommend it for a first pass.

| Module (folder + asmdef) | Files moving in | Dependencies to cut | Exposes | References |
|---|---|---|---|---|
| **Core** `Core/SkyBrave.Core` | MonoSingleton.cs, GameEvent family (GameEvent, StringGameEvent, AudioClipGameEvent, listeners, IGameEvent), FloatVariable, IntVariable, FathF (GameUlts.cs; remove `NetworkSingleton<SeededRandomManager>` use → `IRandomSource` interface), SpringPositionFollower, UniqueIDAttribute, CursorType enum | None; keep free of Mirror/FMOD/Odin | `MonoSingleton<T>`, `GameEvent`, `IRandomSource`, `FathF` | UnityEngine only |
| **Networking** `Networking/SkyBrave.Networking` | NetworkSingleton.cs, PlayerSpawnManager.cs, SeededRandomManager.cs (convert to MonoSingleton, not NetworkBehaviour) | PlayerSpawnManager → LobbySettings (line 35, unused); spawn routines are stubs | `NetworkSingleton<T>`, `PlayerSpawnManager` events (`OnAllPlayersSpawned`, `OnPlayerLateJoined`) | Core, Mirror |
| **Lobby** (add) `Lobby/SkyBrave.Lobby` | LobbySettings.cs, PlayerInfo.cs, SteamIdComponent.cs, `Assets/Scripts/Steamworks.NET/SteamManager.cs` | LobbySettings → UIColorPalette (Resources, lines 44, 72, 89) → use `SettingsChanged` event instead | `LobbySettings`, `IPlayerIdentity` (steamId, color) | Core, Steamworks.NET |
| **Audio** `Audio/SkyBrave.Audio` | SFXManager.cs, SFXParams.cs, SFXPhysicsObject.cs, SFXLoopComponent.cs | Keep Mirror parts (NetworkBehaviours) in `Audio` with Mirror reference, or move to `Audio.Networked` | `IAudioPlayer`, `SFXManager` (static facade kept) | Core, FMODUnity, Mirror |
| **VFX** `VFX/SkyBrave.VFX` | Outline.cs; `onThrowVfx` logic extracted from Item.cs:367-375 | Outline references only Resources | `Outline`, `IOutlineable` | Core |
| **Input** `Input/SkyBrave.Input` | InputEvent.cs (`InputEvents`, `InputLayer`), InputReader.cs, CursorPointerInput.cs | Replace static `Action` hub over time with an `IInputSource` | `InputEvents`, `IInputSource`, `IInteractionInput` | Core, Unity Input System |
| **Items** (Interaction + Inventory, merged) `Items/SkyBrave.Items` | IInteractable.cs, InteractableBase.cs, Item.cs, ItemAction.cs, PlayerInteract.cs, PlayerInventory.cs, SpawnableSO.cs, UniqueIDManager (editor-only, move to Editor asmdef) | Item → PlayerCarry (`is`, line 122) → virtual property; Item → PlayerProfile/LobbySettings (lines 476-484) → `IHandTint`; Item → SFXPhysicsObject (541-543) → `OnDropped` event; PlayerInventory → PlayerController (38, 137-143) → parameter; PlayerInteract → PlayerController (35) → `IInteractionBlocker`; PlayerInteract → LocalManager / CursorManager / UI (42-58, 82-87, 147-172, 218-256) → events; PlayerInventory → SFXLoopComponent → event; PlayerInventory → GameEvent (33) → event | `IInteractable`, `IInteractor`, `IItemHolder`, `IInteractionBlocker`, `IHandTint` | Core, Networking, Input, VFX, Audio |
| **Player** `Player/SkyBrave.Player` | PlayerController.cs, PlayerHead.cs, PlayerCarry.cs (depends on Items), PlayerProfile.cs, PlayerReferences.cs, PlayerBuff.cs, PlayerHandButtonAnimation.cs, PlayerSettings.cs (movement part; split throw values into `ItemThrowSettings` owned by Items) | PlayerProfile → LocalManager (35, 58) and SteamManager (43-48) → Lobby identity interface; PlayerController → PlayerInventory (302-305) → `IItemHolder`; PlayerCarry → PlayerController (`_pc.State`) → same class, OK | `PlayerController` (`State`, `OnClientJumped/Landed/Crouched`), `IInteractionBlocker`, `IPlayerIdentity` consumer | Core, Networking, Input, Items, Lobby (interface only), Audio (optional) |
| **UI** `UI/SkyBrave.UI` | InteractionUIPanel.cs, HeldItemActionPanel.cs, KeyButtonManager.cs, Tooltip.cs (TooltipKeyParser), ItemDescriptionDisplayManager.cs, ItemPriceDisplayManager.cs, ItemDescriptionSettings.cs, ItemDescriptionLocalization.cs, ItemInteractLocalization.cs, CursorManager.cs, BaseCursor.cs, BaseCursorManager.cs, CursorData.cs (global), UICursorSimple.cs, UIColorManager.cs, UIColorPalette.cs | Items ← UI (Item.isInPocket, itemActions) → view interface; TooltipKeyParser → InputReader → injected resolver; UIColorManager → PlayerProfile/SteamIdComponent/LobbySettings → `IPlayerIdentity` | Views for prompts and cursor; `CursorManager` | Core, Input, Items, Lobby (interface), Unity Localization, TextMeshPro, UnityEngine.UI |
| **SceneFlow** (existing, unchanged folder) `scene system/SkyBrave.SceneFlow` | BootstrapBase.cs, BootstrapLoader.cs, SceneDirector.cs, SceneTransitionCaller.cs, SceneTransitionPlan.cs, LoadingUIController.cs | LocalManager (scene-name branching) moves to Composition via SceneFlow events | `SceneDirector`, `SceneTransitionPlan`, scene-change event | UniTask, Odin Inspector, URP (LoadingUIController line 6, 62) |
| **Composition** (add, top-level) `App/SkyBrave.App` | LocalManager.cs, glue for scene-change events and UI panel injection | Nothing depends on it | — | All of the above (top of graph) |

**Dependency direction (no cycles):**

```
Core ← Networking ← (Items, Player, Lobby, Audio-networked)
Core ← Input ← (Items, Player, UI)
Core ← VFX ← Items
Core ← Audio ← (Items, Player, UI)
Core ← Lobby ← (Player, UI) [interfaces only]
Items ← Player ← UI
SceneFlow (independent)
App → everything
```

Check: `Items` must not reference `Player`, `UI`, or `App`. `Player` may reference `Items`. `UI` may reference `Items`, `Input`, and interfaces from `Lobby`.

Note: moving `LocalManager` to `App` means `Items` and `UI` must receive its panels by `[SerializeField]` or events, not by singleton lookup.

---

## 6. Risks

**Moving files and renaming (scenes/prefabs):**
- Namespaces: only `Extensions` (MonoSingleton.cs, NetworkSingleton.cs) and `SkyBrave_Toolkit.Scripts.Scriptable_Game_Events` / `Scriptable_Variables` (event and variable SOs). Everything else is global. Moving a `.cs` together with its `.meta` keeps GUIDs, so prefab and scene references survive.
- Renaming a class **without** renaming its file breaks MonoBehaviour/SO links (Unity maps script to class by file name). Namespace changes are safe for `m_Script` GUID references. No `[SerializeReference]` in scope, so no assembly-qualified names are serialized.
- Moving scripts into a new asmdef changes their assembly but not their GUID. Any editor script (Scene Switcher, SceneSystemSampleBuilder) that uses these types needs an asmdef reference.
- `Resources.Load` by name, which must keep its path: `PlayerSettings`, `LobbySettings`, `ColorSettings`, `InputReader`, `Camera`, `EmptyPlayer`, `ItemDescriptionSettings`, `Materials/OutlineMask`, `Materials/OutlineFill`.
- Hard-coded scene names: `LocalManager.cs:40` (`NetworkSetupScene`, `MainMenuScene`, `HomeScene`); `BootstrapLoader.cs:24` default `MenuScene`.
- `SceneSystemSampleBuilder.cs:21` writes to `Assets/scene system/Samples`, but the folder is at `Assets/Script/scene system`. Verify before running that tool.
- `Progress` class (SceneDirector.cs:54) is in the global namespace and collides with `System.Progress<T>` in files with `using System;`. Rename it to `SceneProgress` when moving into a namespace.
- Asmdef references needed (names not verified for Odin, Unity Localization, and DOTween in this tree): UniTask, Odin Inspector, FMODUnity (`Plugins/FMOD/FMODUnity.asmdef` exists), URP, Steamworks.NET (`com.rlabrecque.steamworks.net.asmdef` exists), Mirror (`Mirror/Core/Mirror.asmdef` exists), Smooth Sync (namespace `Smooth`).

**Bugs and risks found (pre-existing; not fixed):**
1. **Spawning is a no-op.** `PlayerSpawnManager.cs:225-231, 245-252, 262-269` contain `SpawnRoutine`, `InitialSpawnSequenceRoutine`, `SpawnTimeoutRoutine`, each with a comment that the state machine was stripped and `yield return null`. `_spawning` is never cleared. `OnAllPlayersSpawned` is only raised from `TryInitializeIfComplete` (line 127), which has no caller.
2. **Unauthenticated Commands.** `InteractableBase.cs:87, 114, 135, 156, 170` and `Item.cs:700` use `requiresAuthority = false` and take a client-supplied `PlayerInteract` / no sender check. Any client can trigger pickup, hover or use on another player's behalf. Fix: validate `playerInteract.connectionToClient == connectionToClient` on the server.
3. **Out-of-range slot index.** `PlayerInventory.cs:185-190, 201` (`CmdSelectSlot`) indexes `Pockets[slot]` without a bounds check. A malformed slot throws on the server.
4. **Client-supplied throw physics.** `PlayerInventory.cs:307-309` takes velocity/force/torque from the client without clamping.
5. **SFX Commands that never reach the server.** `SFXPhysicsObject.cs:97, 126` are named `Cmd*` but are `[Server]` and not `[Command]`. Hit SFX from client-side collisions is dropped. Only server-simulated collisions play.
6. **SyncVars written by the owner.** `PlayerController.cs:459` writes `serverVelocity` (and `_state`, `hasBody`, `isGrounded`) on the owning client. Mirror does not replicate client writes to SyncVars, so `PlayerInventory.cs:139` reads an unreplicated value on the server. Verify.
7. **Wrong random range.** `PlayerController.cs:682, 691` use `UnityEngine.Random.Range(-5f, -5f)`, which always returns -5. Probably meant `(-5f, 5f)`.
8. **Null risks.** `NetworkSingleton.cs:15, 51-55`: `_hadInstance` is never reset on destroy, so `Instance` returns null without re-searching. `Item.cs:257, 263` use it without a null check. `PlayerProfile.cs:35, 58` and `PlayerInventory.cs:69-70` use `MonoSingleton<LocalManager>.Instance` without a null check. `PlayerCarry.cs:91` uses `GetComponent<PlayerProfile>()` unguarded. `InteractionUIPanel.cs:70, 74, 78` uses `keyButtonManager` unguarded.
9. **Non-deterministic random fallback.** `SeededRandomManager.cs:21-24, 79-83` silently falls back to `UnityEngine.Random` when not initialised. `InitializeSeed` has no in-scope caller. Clients can diverge.
10. **Steam calls without a guard.** `LobbySettings.cs:69, 86` and `UIColorPalette.cs:58` call `SteamUser.GetSteamID()` with no `SteamManager.Initialized` check.
11. **SteamManager side effect.** `SteamManager.cs:28-37` creates a new GameObject from the `Instance` getter; `Initialized` (40-44) calls it.
12. **Shared mesh mutation.** `Outline.cs:159-183, 212-219` writes UVs and submesh count into shared `Mesh` assets at runtime; all instances share the change.
13. **Localization table names differ.** `ItemDescriptionLocalization.cs:8` uses `SFS_Items_Localization`; `ItemInteractLocalization.cs:8` uses `GWYF_Items_Localization`. Verify both tables exist, or lookups silently fall back.
14. **Dead or stubbed paths:** `Item.cs:193` (`ShouldLocalizeInteractName` returns false, slug lookup commented out); `ItemPriceDisplayManager.cs:136-139` (price text never set; `CalculatePrice` commented out, references `GameManager`/`GachaSphere`); `UIColorManager.cs:85-87` (result discarded); `PlayerHead.cs` (`CacheInvertSettings` empty, `_invertX/_invertY` unused); `PlayerSpawnManager.cs:13, 35` (`_lobbySettings` loaded, never used).
15. **Interface attributes.** `IInteractable.cs:21-41` put `[Server]` on interface members. Mirror does not apply these; the attribute is inert there (implementations carry their own).
16. **Naming trap.** `InteractableBase.cs:185-188`: the real ClientRpc is `ClientRpcOnInteract`; `RpcOnInteract` is a plain virtual method that the ClientRpc calls.
17. **Accumulating subscription.** `PlayerInventory.cs:61` subscribes to `Pockets.Callback` and never unsubscribes (no `OnStopClient`).
18. **Editor code and inspector-only refs.** `UniqueIDManager` is an editor-time tool compiled into the runtime assembly. Move it to an Editor asmdef.
19. **Unused in scope (keep or delete after checking external callers):** `PlayerSpawnManager`: `ServerOnSceneChanged`, `RegisterConnection`, `OnClientSceneReady`, `ServerOnDisconnected`, `TryInitializeIfComplete`, `GetSpawnIndexFor`, `TargetLockPlayerInputs`, `TargetSceneTransition`, `OnPlayerLateJoined` (never raised). `PlayerController`: `ServerTeleport`, `ServerKnockback`, `ServerLockHead`, `ServerWakeUp`, `TriggerRagdoll`. `PlayerInventory.RpcSetItemParent`, `ServerDropHoldingItem`. `SFXLoopComponent.CmdLoopSFX`, `ModulatePitch`. `GameUlts`: `DelayedCall`, `GetUniqueRandomNumbers`, `RotateArrayDown`. Empty stubs: `ScriptableGameEvents`, `PlayerBuff`. Unused SOs: `FloatVariable`, `IntVariable`, `StringGameEvent` (no in-scope listener usage beyond definition), `AudioClipGameEvent`. `BaseCursorManager` has no subclass.
20. **Two cursor systems.** `CursorManager` (Image-based, used by PlayerInteract and InteractableBase) and `BaseCursor`/`UICursorSimple` (used by LocalManager). Three enums named `CursorType` exist: `CursorManager.CursorType`, `BaseCursorManager.CursorType`, and global `CursorType`. Any move must keep them distinct.
21. **Texture2D SyncVar.** `PlayerProfile.cs:13` syncs a full `Texture2D`. Mirror has a `Texture2D` writer (`NetworkWriterExtensions.cs:417`), so it compiles, but it sends raw pixels to every client. Check bandwidth.
