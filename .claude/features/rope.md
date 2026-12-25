# Rope (tying bodies)

`Assets/FriendSloppy/Features/Rope/` (`Runtime`, `Editor`, `Tests/Editor`), asmdefs `FriendSloppy.Features.Rope[.Editor|.Tests]`.

## Rules
- Hand item `RopeItem`, bought at the stand in the waiting room (`RopeSettings.price` 100 team money), one use, travels between maps (`ITravellingItem`, see [magic-stones.md](magic-stones.md)).
- Rope selected + look at a knocked-out wanderer or player within 2.5 m + hold E 1.5 s = tied (E does not carry then). Standing bodies cannot be tied; the hunter never ("He cannot be tied").
- Tied = stays down 90 s (countdown above the body, rope rings for everybody). The player cannot act or use items; talking and looking around work.
- Ends: time out, a friend looks and holds E 3 s (no rope needed; E does not carry a tied body), or the ritual takes the body. Right mouse drags it as usual. Swap stone and hypnosis work; the tie stays.
- Cuffs and rope are independent. While the cuffs prompt is aimed at, E frees the cuffs first.

## Code
`Tieable` (`ITieable`, on player and wanderer prefabs: `ServerTie`, `ServerUntie`, `IsTied`, `SecondsLeft`), `RopeHands` (player prefab: aim, hold, `ICarryVeto`, own screen text), `RopeItem`, `RopeRules` (pure), `RopeSettings`.
Bodies only ask `ITieable.IsTied` (`PlayerStagger`, `NpcBody`, `PlayerController` look).

## Wiring
`RopeBuilder.AddToPlayer(root)`, `AddTieableToPrefabOf(npcInstance)`, `StandGood()` (builds prefab, adds it to the item catalog, returns the stand entry). Generated: `Features/Rope/Generated/`.

## Remove
Delete the folder and the builder calls.
