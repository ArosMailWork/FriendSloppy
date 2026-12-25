# Fall respawn

`Assets/FriendSloppy/Features/FallRespawn` (asmdef `FriendSloppy.Features.FallRespawn`): `FallRespawn` on the player root, `FallTimer` (tested).
Add to the player with `RoomResetBuilder.AddFallRespawn(prefab)`.

- Server: below `killHeight` (-5, world y) for `delay` (10 s) without a break -> `NetworkManager.GetStartPosition()`,
  `NetworkTransform.ServerTeleport` (all copies incl. owner) + `TargetRpc` that moves the owner's body and clears its velocity.
- Held items stay (children of the player). Fall speed is not capped.
- Implements `IFallRespawn`: while enabled, `PlayerStagger.fallLimitY` (-30) stands down, so staggered players also wait 10 s,
  land, then recover as usual. Component off/absent = the old stagger rule applies.
