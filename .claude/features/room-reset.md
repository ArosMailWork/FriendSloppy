# Room reset (one button per room)

`Assets/FriendSloppy/Features/RoomReset` (asmdef `FriendSloppy.Features.RoomReset`): `RoomReset` (NetworkBehaviour on a room object),
`RoomResetRules` (volume test + cooldown, tested in `Tests/Editor`). Builder: `Samples/FPSTest/Editor/RoomResetBuilder.Build(name, volume, buttonPos, buttonRot)`.

## Behaviour
- Members (server, one frame after start): spawned objects with `NetworkIdentity` + `Rigidbody` + `NetworkTransformBase`, not a player, without `IRoomResetExempt` (shop goods), inside the box.
  Membership is by start position; runtime-spawned objects never join.
- `ResetRoom()` (server; button = `PressButton.onPressed`): cooldown, then per member: `IRoomResettable.ServerOnRoomReset()` on its components,
  held/pocketed `Item` dropped through `PlayerInventory`, velocity cleared, start pose, start-kinematic re-applied, `ServerTeleport`.
- Doors, purchases, money, cosmetics are not touched (no Rigidbody). Disabled component = button does nothing.
- `StaggerDummy` implements `IRoomResettable` (stands up). Held `Grabbable` props are released by their `IRoomResettable` implementation
  (branch `heavy-props-slow-you-carry-fallen-friend`); without it a holder pulls the prop back.

## Tunables
`RoomReset.center/size` (cyan gizmo), `cooldown` 3 s. Builder sets the same 3 s on the button. Label "Reset room", click = `button_press`.

## Items must be at the scene root
Every `Item` has to be saved without a parent (`FPSTestSceneBuilder.DetachItems` does it for the test scene; do the same in hand-made scenes). Picking up unparents it on the server, and Mirror sends a late joiner the local pose, so a parented item shows up offset.

No room object is ever destroyed: a smashed bottle is hidden, and a disconnecting player drops held and pocketed items first.
