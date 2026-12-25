# Handcuffs

`Assets/FriendSloppy/Features/Handcuffs` (`Runtime`, `Editor`, `Tests/Editor`, `Glue`), asmdefs
`FriendSloppy.Features.Handcuffs[.Editor|.Tests|.Ritual]`. Runtime uses PlayerFeatures + Interact.

## Behaviour
- Synced on the player, no time limit. Cuffed = `PlayerContext.SetBlocked` on every copy: no grab, item use/pick up/throw, stones,
  chalk, candles, emotes or E interactions; walking, looking, jumping, talking and pinging stay. The held item drops
  (`RaiseServerKnockedBack`, pocket items stay).
- Cuffs + rope on the hands for everybody; the victim reads "Handcuffed! A friend must hold [E] to free you".
- A friend aims at them and holds E for 3 s; the server times it and breaks it off beyond `freeRange`.
- Aim target = trigger child `CuffAim` on the Default layer (the interact ray skips the Player layer), on only while cuffed.
- Server also refuses E interactions of blocked players (`InteractableBase`, `PlayerInteract.IsBlockedOnServer`).

## API
`ICuffable` (PlayerFeatures): `IsCuffed`, `[Server] ServerCuff()`. `PlayerHandcuffs`: `[Server] ServerFree()`,
`static event ServerAllCuffed` (every connected player cuffed; alone = as soon as caught).
`HandcuffsBuilder.AddToPlayer(playerRoot, leftHand, rightHand)` (called by `FPSTestSceneBuilder`, after the layers are set).
Numbers and texts: `Generated/HandcuffsSettings.asset`.

## Losing the round
`Glue/CuffsFailRitual` (own asmdef) calls `RitualManager.ServerFail()` on `ServerAllCuffed`. Put it on an object of the ritual map.

## Known gap
`Grabbable`'s server check does not look at the block yet; the client refuses and releases. Fix in `Grabbable.ServerTryHold`:
reject when `player.GetComponent<PlayerFeatureHost>().Context.IsActionBlocked`.

## Remove
Delete the folder, the builder line + asmdef entry and `CuffsFailRitual` objects.

## Out of action
`PlayerHandcuffs` implements `IOutOfAction`; the ritual loses the round when nobody can act (see [ritual.md](ritual.md)). `ServerAllCuffed` and the `Handcuffs/Glue` asmdef were removed. Rope is independent of cuffs ([rope.md](rope.md)).
