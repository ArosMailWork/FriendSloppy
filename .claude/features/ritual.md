# Ritual (mana circle, side circles, timer)

`Assets/FriendSloppy/Features/Ritual/` (`Runtime`, `Editor`, `Tests/Editor`), asmdefs `FriendSloppy.Features.Ritual[.Editor|.Tests]`.
Uses Interact, HandItems, Grab, PlayerFeatures. Rules of one round only: no map, waiting room or scene travel. Wired into the mansion (see [mansion.md](mansion.md)).

## Rules
- Server `RitualManager.ServerBegin(manaQuota, sideCircleCount)`: picks 1..3 (and at most the spots present) `SideCircle`s at random, 300 s clock.
- Success = mana >= quota AND all chosen circles complete (ends at once). Time out = failure (wins a same-tick tie). `ServerFinished(bool)` once per round.
- `ManaCircle` burns free `Item`s and unheld `Grabbable`s inside its box/radius, only while a round runs. Never players, staggered bodies/dummies, chalk, candles; each object once. Mana = `ManaValue.mana`, else round(mass x 2) clamped 1..100. Mana is not the shop wallet.
- `SideCircle`: hold E with chalk (3 s, server-timed, progress kept; stops on release, look away, walk off, stagger, chalk put away), then E with a candle per slot (3). Candle is consumed; chalk is not.
- Chalk/candle return to their start pose 10 m below it.

## Public API
| Type | Members |
|---|---|
| `RitualManager` | `[Server] ServerBegin(int, int)`, `[Server] ServerAddMana(int)`, `static event Action<bool> ServerFinished`, `static Instance`, `Mana`, `ManaQuota`, `EndTime` (NetworkTime.time), `TimeLeft`, `Running`, `Succeeded`, `SideCirclesDone`, `SideCirclesTotal`, `Settings` |
| `SideCircle : InteractableBase` | `IsActive`, `DrawProgress`, `IsDrawn`, `CandleCount`, `IsComplete`, `[Server] ServerSetActive(bool)` |
| `RitualBuilder` (editor) | `AddManaCircle(pos, parent, network)`, `AddSideCircle(pos, parent, network)`, `AddChalk(pos, network)`, `AddCandle(pos, network)`, `AddManager(parent, network)`, `AddHud(canvas)` (optional args may be left out) |

## Files (`Runtime`)
`RitualManager` (round), `RitualRules` (pure, tested), `RitualSettings` (all defaults), `ManaCircle` + `ManaValue` + `BurnEffect` (sound = `GameSfx.RitualBurn`, `ritual_burn.wav` from `make_sfx.py`), `SideCircle`, `RitualItem` -> `Chalk`, `Candle`, `RitualHud` (English text, no localisation).

## Wiring
1. Editor builder calls `RitualBuilder.Add*` (asmdef reference to `FriendSloppy.Features.Ritual.Editor`). Prefabs, materials and `RitualSettings.asset` go to `Features/Ritual/Generated/`; prefabs are added to the scene's `NetworkManager.spawnPrefabs` (call after the NetworkManager exists). Save the scene afterwards (Mirror scene ids).
2. Place the circles on the floor, pivot at floor level. Place at least `candlesPerCircle x circles` candles (9) and one chalk; burnt or used objects do not come back.
3. Player needs `PlayerInteract` (ray mask includes Default) + `PlayerInventory`.
4. Server code: after the map's scene objects are spawned call `RitualManager.Instance.ServerBegin(quota, count)`; subscribe `RitualManager.ServerFinished` (cleared on every Play start).

## Remove
Delete `Features/Ritual/` and the builder calls / scene objects. No other module references it.

## Known limits
- The hover outline on side circles is unverified (thin floor pieces); the crosshair label is the reliable cue.
- A second `ServerBegin` restarts the round but does not bring consumed candles back.
- The hold bar is only visible if the HUD shows `PlayerInteract.OnHoldProgressChanged`; the drawing on the floor shows progress either way.
