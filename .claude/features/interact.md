# Interact (press E on world objects)

Feature folder `Assets/FriendSloppy/Features/Interact/Runtime/`, asmdef `FriendSloppy.Features.Interact`, namespace `FriendSloppy.Features.Interact`.
References: `FriendSloppy.PlayerFeatures`, `Input`, `VFX` (Outline), `Mirror`, `Mirror.Components`. Nothing lower references it.

## What it does
The local player sphere-casts from the camera (`context.ViewCamera`, follows `ViewCameraChanged`). The best `IInteractable` in range becomes the target
(hover outline + UI prompt). E = interact, hold-type interactables fill a progress bar first. No interaction while `context.IsActionBlocked` (ragdoll, locked...).
Works with items in the hand (HandItems claims the hands only for item logic, not for E on world objects).

## Files
| File | Purpose |
|---|---|
| `PlayerInteract` | `IPlayerFeature` + `NetworkBehaviour` on the player. Raycast, hover/hold/interact. Events: `OnTargetInteractableChanged`, `OnHoldProgressChanged`, `OnWorldObjectInteracted` (press animation hook, only when hands are free). Tunables: `raycastDistance/Radius/BlockThreshold/Layer`. |
| `IInteractable`, `InteractableBase` | Contract + base class (NetworkBehaviour): name/tooltip/cursor/hold settings, outline on hover, server-validated commands (`IsSenderValid`), `ServerOnInteract` (authority) and `RpcOnInteract` (feedback on all clients), `PlaysPressAnimation`. |
| `InteractionCursorType` | Cursor id asked by an interactable (App maps it to a real cursor). |
| `Door` | Sample: `[SyncVar]` open flag, smooth hinge turn on every copy, `ServerToggle/ServerSetOpen`, `onToggled(bool)` UnityEvent (sounds), server range check `maxUseDistance`. |
| `PressButton` | Sample: server `onPressed` UnityEvent + optional `linkedDoor` toggle, client `onPressedClient` UnityEvent + push-in animation, `cooldown`, server range check. |
| `PlayerHandButtonAnimation` | Optional visual (moved from Player): hand bones press the object, listens to `OnWorldObjectInteracted`. Delete the component to lose only the animation. |

## Network flow
```
Local player                       Server                                  All clients
E on target: IInteractable.OnInteract -> CmdOnInteract(playerInteract)
  (requiresAuthority=false)        IsSenderValid (interactor belongs to sender)
                                   ServerOnInteract (Door: toggle SyncVar; PressButton: cooldown, range,
                                     onPressed, linked door) -> ClientRpcOnInteract -> RpcOnInteract (button feedback)
                                                                           SyncVar _isOpen -> every copy turns the hinge
```
Hover/hold commands follow the same pattern (`CmdOnHover`, `CmdOnHold`...). `PlayerInteract` stays a `NetworkBehaviour` because commands send it to the server.

## Press reach (visual)
On a press of anything with `PlaysPressAnimation`, `PlayerInteract` makes a free hand touch the aim hit point, using the hit's surface normal ([hands.md](hands.md)): at once locally, `CmdReach` -> `RpcReach` (point + normal) for the others (server drops points farther than `HandReachLimit.Distance`, 10 m). The point is on the collider, so a collider larger than the visual gets touched at the collider. Right hand; left one while an item is held; none while the hands are claimed by something else.

## Button click and door sound
`InteractableBase.ClicksOnPress` (false by default; true for `PressButton`, `ShopButton`, `PaintColorButton`): `PlayerInteract` plays `button_press` at the aim point, at once locally and through `CmdClick` / `RpcClick` for the others. A new button only overrides the property. Wardrobe targets have their own sounds. `Door` plays `door_open` on every client when it starts opening.

## Prefab setup
- Player: add `PlayerInteract` (set `raycastLayer`) to the root or a child; add `PlayerHandButtonAnimation` (optional). Controller untouched.
- Door: root object with `NetworkIdentity`, `Door`, a (non-trigger) collider on the object the player aims at; set `Hinge` (child whose pivot is the hinge edge; empty = the object itself), `Axis`, `Open Angle`. Register the prefab for spawning if spawned at runtime; scene objects need the NetworkIdentity only.
- PressButton: `NetworkIdentity`, `PressButton`, collider; optional `Visual` (moving part), `Linked Door`, UnityEvents. Interactable name/tooltip are on the `InteractableBase` fields.
- Add the player's interact layer to `raycastLayer` and make sure walls are in the mask (they block the ray).

## Hover outline
`InteractableBase` adds `VFX/Outline` (yellow, width 5, `OutlineAll`) on hover. Real URP shaders `FriendSloppy/OutlineMask` + `FriendSloppy/OutlineFill` and the materials
`Materials/OutlineMask|OutlineFill` live in `VFX/Runtime/Resources/` (work in every scene). Mask writes stencil 1 (no colour); Fill extrudes along the smooth normal (UV3, else normal)
by `_OutlineWidth/1000` of view depth, only where stencil != 1, colour `_OutlineColor`. Properties set by `Outline.cs`: `_OutlineColor`, `_OutlineWidth`, `_ZTest`.

## Target name label (`Features/InteractLabel`, asmdef `FriendSloppy.Features.InteractLabel`)
`InteractTargetLabel` (on a screen-space canvas object) subscribes to `PlayerFeatureHost.LocalPlayerReady`, gets the local `PlayerInteract` and shows
`InteractableName` + the tooltip in two TMP texts (`[E] ` is added by `promptFormat` only when the tooltip has no "[E]" yet; tooltips are full prompts for the other HUD) (child `root` toggled; hidden when no target / not `IsInteractable`). Texts, format, offset are serialized fields.
Hold progress is not shown here (use `OnHoldProgressChanged` in the HUD). Remove: delete `Features/InteractLabel/` and the component in the scene (the test scene builder references it: drop `BuildInteractHud` + asmdef entry).

## Add your own interactable
Derive from `InteractableBase`, override `ServerOnInteract` (check range, change state) and `RpcOnInteract` (local feedback). Do not reference HandItems.

## Remove the feature
Delete `Features/Interact/` and remove `PlayerInteract`/`PlayerHandButtonAnimation`/`Door`/`PressButton` components from prefabs. Also needed because they depend on it: `Features/HandItems` (items are interactables), `Features/CarryPlayer`, and in App/UI the `InteractHudBinding.cs` + its line in `LocalPlayerBinder` (+ asmdef reference). Player and Grab keep compiling.

## Known risks
- Server range checks use the player root position (feet) vs the object pivot: keep `maxUseDistance` generous.
- Behaviour change vs the old code: interaction is now blocked in every non-Free player state (ragdoll, locked/carried), not only ragdoll-with-body; interaction is no longer blocked while an item is in the hand.
