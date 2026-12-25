# Handcuffs

`Assets/FriendSloppy/Features/Handcuffs` (`Runtime`, `Editor`, `Tests/Editor`), asmdefs
`FriendSloppy.Features.Handcuffs[.Editor|.Tests]`. Runtime uses PlayerFeatures + Interact.

## Behaviour
- Synced on the player, no time limit. Cuffed = `PlayerContext.SetBlocked` on every copy: no grab, item use/pick up/throw, stones,
  chalk, candles, emotes or E interactions; walking, looking, jumping, talking and pinging stay. The held item drops
  (`RaiseServerKnockedBack`, pocket items stay).
- Cuffs + rope on the hands for everybody; the victim reads "Handcuffed! A friend must hold [E] to free you".
- A friend aims at them and holds E for 3 s; the server times it and breaks it off beyond `freeRange`.
- Aim target = trigger child `CuffAim` on the Default layer (the interact ray skips the Player layer), on only while cuffed.
- Server also refuses E interactions (`InteractableBase`, `PlayerInteract.IsBlockedOnServer`) and grabbing
  (`Grabbable.ServerTryHold`) of blocked players (cuffed, knocked out, tied, ghost).

## API
`ICuffable` (PlayerFeatures): `IsCuffed`, `[Server] ServerCuff()`. `PlayerHandcuffs`: `[Server] ServerFree()`;
it implements `IOutOfAction`.
`HandcuffsBuilder.AddToPlayer(playerRoot, leftHand, rightHand)` (called by `FPSTestSceneBuilder`, after the layers are set).
Numbers and texts: `Generated/HandcuffsSettings.asset`.

## Losing the round
The ritual itself loses the round when nobody can act any more (cuffed or sacrificed, see [ritual.md](ritual.md)); nothing to place in
the map. Rope is independent of cuffs ([rope.md](rope.md)): cuffs stay when a tie ends.

## Remove
Delete the folder, the builder line + asmdef entry.
