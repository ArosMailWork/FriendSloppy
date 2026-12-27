# Hand items (pick up, slots, use, throw)

**2 slots, no separate hand slot.** One slot is always selected; its item is in the hand (`holdingItem`). Pick-up goes into the
selected slot if empty, else the other empty one, else it replaces the selected item (which drops). Pure rules: `SlotRules` (tested
in `Tests/Editor`). An item with `IsOut` (thrown swap stone) reserves its slot: no throw, no replace, no knock-out; Q calls `ServerRecall`.

Feature folder `Assets/FriendSloppy/Features/HandItems/Runtime/`, asmdef `FriendSloppy.Features.HandItems`, namespace `FriendSloppy.Features.HandItems`.
References: Core, Input, Networking, Audio, VFX, `PlayerFeatures`, `FriendSloppy.Features.Interact`, Mirror, Mirror.Components, Unity.Localization, Unity.ResourceManager.
Removing `Interact` breaks it (items are interactables). Player and Grab do not reference it.

## Controls
| Input | Action |
|---|---|
| E on an `Item` | pick it up (slot rule above) |
| 1 / 2 (`OnItemSelectEvent`) | select that slot (empty slot = empty hand) |
| Scroll (`OnScrollEvent`) | select the other slot |
| Left mouse (`OnUseItemEvent`) | `Item.OnUseItem(bool)` of the held item (press and release) |
| Throw key (`OnThrowItemEvent`) | hold to charge (`OnThrowChargeChanged`; `PlayerInventory` is an `IThrowCharge`, shown by the `ThrowChargeHud` arc, see [grab.md](grab.md)), release to throw; right mouse (`OnGrabEvent` press) cancels. Only while an Item is in the hand: while the player GRABS a prop (right mouse, see [grab.md](grab.md)) the same key charges the grab throw instead |

`Item.ServerDrop()` also frees the item's slot (`PlayerInventory.ServerRemoveItem`), so any code may drop an item without leaving a ghost entry.
`Item.ServerGiveTo(inventory, slot)` puts a free item straight into a slot (stone gift, stand, scene change).

## Hands lock and blocking
- While an item is in the hand `PlayerInventory` owns the hands (`context.TryClaimHands(this)`), released when the hand is empty. Because of that Grab (right mouse) does nothing while an item is held, and while Grab owns the hands the inventory has no held item, so Q belongs to exactly one of them (the hands lock decides). Left mouse stays with `Item.OnUseItem`.
- Pick up / slot change / throw press are ignored when `context.IsActionBlocked` or when another feature owns the hands (`PlayerInventory.CanPickUp`, local check; the server cannot see the client-side hands lock).
- While holding it sets `context.SetSpeedMultiplier(this, 1 - item.slowPercent)` (the controller multiplies its speed by `context.SpeedMultiplier`).
- On knockback or on entering stagger `context.ServerKnockedBack(velocity after the hit)` is raised; the inventory (server) knocks the held item out: it starts where it is held, inherits that velocity (capped by `knockOutMaxVelocity` 4.5) plus `knockOutForce` 6 upwards with randomness (`ItemThrowSettings`). Bat in FPSTest lands about 5-10 m away. The other slot is untouched.
- While blocked on the server (staggered) `Item.ServerOnInteract` and `CmdSelectSlot` refuse (`IsBlockedOnServer`); a refused pick-up shows the model again on the client (`TargetPickUpRefused`).

## Files
| File | Purpose |
|---|---|
| `PlayerInventory` | `IPlayerFeature` + NetworkBehaviour: two slot SyncVars + selected index (`holdingItem`, `ItemIn(i)`, `SelectedSlot`, `EmptySlot`), `static ServerStarted`, `CmdRecallItem`, slot/scroll/throw input, server commands `CmdSelectSlot` (bounds check), `CmdThrowItem` (NaN/Infinity reject, velocity/force/torque clamps), events for the HUD (`OnLocalInventoryUpdated`, `OnThrowChargeChanged`, `OnClientItemPickup/Thrown`). |
| `Item` | `InteractableBase` subclass for pick-up objects: server pick-up/drop/throw/hand enter-exit, hand rig + tint (`IHandTint` from PlayerFeatures, implemented by `PlayerCosmetics`, followed live while held), `OnUseItem` hook, `CmdUseItem` (only the holder's connection). Derive for real items. |
| `ItemAction` | Data row shown by the held-item HUD (name, key, hold). |
| `SpawnableSO` | Spawnable id/name/description/prefab asset. |
| `ItemInteractLocalization` | Localised interact name/tooltip lookup used by `Item`; also the one gate (`IsAvailable`, `Add/RemoveLocaleListener`) for all item texts: without Localization settings (current state, English only) nothing touches `LocalizationSettings` and the authored English text is used at once. |
| `ItemThrowSettings` | Throw tuning asset (replaces `IItemThrowSettings`/PlayerSettings). |

## Settings
`PlayerInventory.throwSettings` (an `ItemThrowSettings` asset) -> else `Resources/ItemThrowSettings` -> else built-in defaults + a warning. Defaults are guesses: copy the old numbers from the `PlayerSettings` asset (its "Item Settings" fields are kept as legacy data, no longer read).

## Where a held item sits
- `PlayerInventory.handTransform` is the grip socket: any plain transform with unit WORLD scale; a held item becomes its child. In the FPS test it is `ViewPoint/Hands/Hand_R/GripSocket` (built by `HandsAssetBuilder`, see [hands.md](hands.md)), so the item follows walk bob, gestures and the camera with no lag and keeps its size (pocket, drop and throw keep world scale too). Without Hands, point it at any transform.
- `Item.gripPoint` (Vector3, item root local units, default 0) is the point of the item that lands on the socket; `Item.gripEuler` (default 0, was `MeleeWeapon.holdEuler`) is the item's rotation in the hand. `SetHandEnter` sets the root pose to `rotation = gripEuler`, `position = -(rotation * scaled gripPoint)`; the `Model` child stays at identity. Values are read on every hand enter (re-equip to see an inspector change).
- FPS test values: HandBall `gripPoint (-0.07,-0.13,-0.2)` (ball rests up/in front of the hand); Bat `gripPoint (0,0.15,0)`, `gripEuler (35,0,5)`.

## Network flow
```
E on item -> Item.OnInteract (needs inventory.CanPickUp) -> CmdOnInteract -> Item.ServerOnInteract -> ServerPickup
   Holder SyncVar, inventory.ServerAddItem (slot SyncVar) -> RpcPickup (parent to hand, kinematic, colliders off)
   client slot / selection hooks -> TryClaimHands + speed multiplier + HUD events
late join (client OnStartClient of PlayerInventory) -> Item.ClientRestoreHeld for both slots (Rpcs are not replayed; the server does nothing)
holder's client leaves or dies -> PlayerInventory (FriendSloppyNetworkManager.ServerClientDisconnecting) drops both slots before the player is destroyed
1/2 or scroll -> CmdSelectSlot(slot) -> server changes the selection, ServerHandExit/Enter
left mouse -> Item.TryUseItem -> OnUseItem locally + CmdUseItem -> RpcUseItem (other clients)
Throw release -> CmdThrowItem(vel, dir, force, torque) -> clamps -> Item.ServerThrow ; CmdOnItemThrown -> RpcOnItemThrown (SFX)
```

## Prefab setup
- Player: add `PlayerInventory` (root or child). Set `handTransform`, `pocketTransform`, `throwPosition`, optional `playerHands`, `throwSfxLoopComponent`, `localOnInventoryUpdate` GameEvent as before. Needs a Rigidbody on the root (inherited throw velocity). Assign an `ItemThrowSettings` asset (or put it in `Resources/`).
- Item: `NetworkIdentity`, `Rigidbody`, colliders, `Model` child (+ `HandRig` child optional), `Item` (or subclass), `SpawnableSO`, NetworkTransform/NetworkRigidbody as before. Register in NetworkManager spawnable prefabs.
- HUD: unchanged panels; `HandItemsHudBinding` (App) connects them when the player has a `PlayerInventory`.

## CarryPlayer add-on (`Features/CarryPlayer`, asmdef `FriendSloppy.Features.CarryPlayer`)
Unused: not on any prefab/scene; staggered players are carried by Grab (RMB or E, [grab.md](grab.md)).
`PlayerCarry : Item` (pick up a ragdolled player). It references Player, Interact and HandItems; Player knows nothing about it and signals through `PlayerController.StateChanged`. Delete the folder + the component to remove carrying.

## Events (plug-ins, e.g. `Features/ItemSounds`)
`Item.ServerPickedUp / ServerDropped / ServerHandEntered / ServerHandExited (PlayerInventory)`, `ServerThrown ()` (right before its drop), `UseTriggered (bool)` (every client). Pure notifications, raised after the matching virtual hook.

## Add-ons
`Features/Weapons` (`MeleeWeapon : Item`, LMB swing, see [weapons.md](weapons.md)) derives from `Item`; HandItems does not know it.

## Remove the feature
Delete `Features/HandItems/` (and `Features/CarryPlayer/`, which depends on it), remove `PlayerInventory`/`Item` components from prefabs, delete `App/Runtime/HandItemsHudBinding.cs` + its line in `LocalPlayerBinder` and the asmdef references in App/UI. UI scripts `InteractionUIPanel`, `HeldItemActionPanel`, `ItemInfo/*` use `PlayerInventory/Item/SpawnableSO` directly: delete them too or they will not compile. Interact, Grab and Player keep working.

## Known risks
- Item `NetworkTransform`/`NetworkRigidbody*` MUST have `syncDirection = ServerToClient` (the server simulates thrown items). Mirror's `Reset()` (AddComponent in the editor) defaults it to `ClientToServer`; then the host is not the owner and `NetworkRigidbodyUnreliable.FixedUpdate` forces `isKinematic = true` every physics step, so a thrown item froze mid-air with zero velocity. `FPSTestSceneBuilder.BuildHandBall` sets it; do the same on real item prefabs.
- Selecting the other slot (1/2, scroll) re-parents it to `handTransform` in `Item.SetHandEnter` (it used to stay under the pocket, away from the hand).
- Items have no server knowledge of the client-side hands lock: a modified client could still pick up while grabbing (harmless, Grab drops itself on `HandsChanged`).
- `Item.onThrowVfx` is optional (HandBall in FPSTest has none): `RpcOnThrow` returns early without it. An exception inside any `[ClientRpc]` makes Mirror disconnect that client (the host's own connection too), so Rpc bodies must never touch optional references unguarded.
- If the server gives an item while another feature owns the hands the claim fails silently (the item is in hand, the lock is not ours).
- `Item.OnEnable` tweens `modelTransform` scale from 0 to the Model's AUTHORED scale (captured in `OnAwake` as `_modelScale`; it used to tween to `Vector3.one`). Confirmed in Play: that made HandBall's 0.4 sphere a 1 m ball that filled the view (looked 'invisible/blocking'); now it is 0.4 and sits at the lower right of the view. `ShowModelOnPickUp => false` still disables the tween (`MeleeWeapon`).
- Held visibility: the Model is hidden locally on E (`OnLocalPickUp`) and shown again by `SetHandEnter` (Rpc). The held item sits under `handTransform`, which is under the ViewPoint so the camera binder keeps it visible. HandBall's 'invisible' look was the oversized scale above (fixed, checked in Play). The Bat swing moves the hand, not its Model (see [weapons.md](weapons.md)).

`ServerDropHoldingItem` returns the item it dropped (`holdingItem` is already null by then). The key 3 binding stays in the
input asset and is ignored.
