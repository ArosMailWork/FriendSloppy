# Ghost (death and revival)

`Assets/FriendSloppy/Features/Ghost` (`Runtime`, `Editor`, `Tests/Editor`), asmdefs `FriendSloppy.Features.Ghost[.Editor|.Tests]`.
A sacrificed player becomes a ghost (`Glue/SacrificeMakesGhost`, asmdef `FriendSloppy.Features.Ghost.Ritual`; revival also
clears the sacrifice flag, a new round never revives). A ghost is `IOutOfAction`, so it counts as not able to act.

## API (`PlayerGhost`, player root, NetworkBehaviour)
- `[Server] ServerBecomeGhost()`: the player is dead. Ignored for a ghost.
- `[Server] ServerRevive()` (at a spawn point) / `ServerRevive(position)` (pivot position).
- `bool IsGhost` (synced); also `IOutOfPlay.IsOutOfPlay`.
- `static event Action<PlayerGhost> ServerGhostChanged`: after become / revive (read `IsGhost`); not raised for a scene change
  or a disconnect. Cleared when Play mode starts: subscribe at run time and unsubscribe when done.

## Behaviour
- Becoming a ghost: both slots drop on the spot (thrown swap stone too), cuffs, stagger and grabs end, a puff and the
  `ritual_burn` sound.
- The player object stays. Body / outfit / hands are inactive, solid colliders off, body kinematic and **parked at
  `parkHeight` (y = 1000) above the death spot**, so NPCs, gates, circles, buttons and weapons never meet it.
  `PlayerContext.SetBlocked` stops grab, items, E and emotes; `PlayerController.Suspended` stops walking and its camera.
- Own view: camera behind a living player (never through level geometry), LMB / RMB = next / previous, watched one dies or
  leaves = next; nobody living = the camera stays, free look. FMOD ears move to the watched player (`GhostEars` object).
  HUD (bottom centre, clear of the ritual panel): "You are dead" / "Watching: Name".
- Others see a half-transparent figure in the player's colour beside the watched player. The voice plays from the figure
  (`VoicePlayer.AnchorOverride`). The speaking mic icon stays with the hidden body, so ghosts show none.
- Scene change: the server store (key = connection, like the magic stones; reset per host session) spawns them as ghosts again,
  already parked in the spawn message. Late joiners get the synced state.

## Revival altar (`RevivalAltar`, `GhostBuilder.AddRevivalAltar(position, rotation, font)`)
Scene object of the waiting room. A living player holds E 3 s: all ghosts of the room appear on free spots in rings around it.
No living player (and nobody still loading): the same after 3 s. Free. Sign with the number of ghosts; dim and inactive without.

## Seams outside the module
- `PlayerFeatures/IOutOfPlay` + `OutOfPlay.Is(component)`: asked by the car (not counted), handcuffs ("all cuffed" ignores
  ghosts, no cuffing), stagger, ping and the swap stone. A new feature that counts players should ask it too.
- `PlayerController.Suspended`, `PlayerStagger.ServerEndStagger()`, `VoicePlayer.AnchorOverride`.

## Numbers and texts
`Generated/GhostSettings.asset` (created by the builder; fields and defaults in `Runtime/GhostSettings.cs`).

## Wiring
FPSTest builder: `GhostBuilder.AddToPlayer(root, bodyRoots...)` must be the LAST component added to the player root, and the
altar in room 1 at (12.5, 0, -16). Both behind the module switch `ghostAndRevival`.

## Remove
Delete the folder, the two builder lines, the switch and the asmdef reference. The seams are harmless without it.
