# Ritual (mana circle, side circles, timer)

`Assets/FriendSloppy/Features/Ritual/` (`Runtime`, `Editor`, `Tests/Editor`), asmdefs `FriendSloppy.Features.Ritual[.Editor|.Tests]`.
Uses Interact, HandItems, Grab, PlayerFeatures. Rules of one round only: no map, waiting room or scene travel. Wired into the mansion (see [mansion.md](mansion.md)).

## Rules
- Server `RitualManager.ServerBegin(manaQuota, sideCircleCount)`: picks 1..3 (and at most the spots present) `SideCircle`s at random, 300 s clock.
- Order: mana >= quota AND all chosen circles complete -> **sacrifice stage** -> all living sacrifices given = **ready to finish**; the round goes on so players can collect more. Hold E 2 s on the main circle = success. Time out = failure, ready or not. Spending mana below the quota pauses the stage (sacrifices given stay counted). `ServerFinished(bool)` once per round.
- **Living sacrifices:** 1..3 per round (`sacrificesMin/Max`), synced, on the HUD from the start. Only in the sacrifice stage the circle (tinted `sacrificeColor`) takes an `ISacrificable` that lies knocked out or tied inside, held by nobody, for 1 s: wanderer (+15 mana, burns and disappears) or player (+25 mana, `ServerPlayerSacrificed`, nothing else happens to the player). Never the hunter or dummies.
- **Self-sacrifice:** a free player standing in the circle during the stage holds E 3 s (not while carrying, aiming at a body or at anything usable; a key already held does not count).
- **Lost** also when no connected player can act (`PlayerActivity.CanAct`: cuffed or sacrificed; tied does not count). If the last one who can act is the last sacrifice needed, the round succeeds at once.
- `ManaCircle` burns unheld `Grabbable`s inside its box/radius, only while a round runs. Hand items (`Item`, so also chalk and candles) are never burnt, nor players or staggered bodies/dummies; each object once. Mana = `ManaValue.Current`, else round(mass x 2) clamped 1..100.
- Impacts (server): a hit faster than `impactMinSpeed` (3.5 m/s, along the contact normal) takes `impactLossPerSpeed` (6 %) of the start value per extra m/s, at least 1; never below 20 % of the start value (rounded up, at least 1). `impactCooldown` 0.5 s, nothing in the first `impactQuietSeconds` (3 s) after spawn. The hit sound is the prop's `PropImpactSound`.
- Surplus = mana - quota. On success it is worth `moneyPerSurplusMana` (5) team money each; Ritual only reports it (`SurplusMoney`), the map pays.
- HUD (`ManaPropHud`): "Blue vase   Mana 11/15" (object name, current/start) under the crosshair when the local player looks at a prop with a `ManaValue` within `manaLookRange` (6 m; `PlayerGrabber.TryAim`, so same aim as grabbing and walls block it) and on the dragged prop even off the crosshair; red with "-3" after a loss (also shortly after release); "Ready! Hold [E]..." + surplus under the countdown; result summary (mana/quota, surplus, money, or "No money earned").
- Round HUD (`RitualHud`, only while a round runs, 1920x1080, `UiKit.ScaleCanvas`): top centre "RITUAL ENDS IN" + countdown (no panel, shadowed text, `warningColor` in the last seconds); top right, below the DAY text of [team-status.md](team-status.md), the mana (big, green; "/ quota" red until reached) and the checklist box, which slides open (`checklistOpenSeconds`, unscaled; only once the loading screen is being revealed, input layer not `Cutscene`) and stays open.
- Checklist rows come from `RitualRules.Checklist` (pure, tested; read through `RitualManager.Checklist()`): mana circle + side circles (both current while gathering), sacrifices, finish. Done = ticked green (comes off again when mana drops), current = white + highlight, later = grey, total 0 = hidden. A new step = one more line there; the HUD copies its template row as needed.
- `SideCircle`: hold E with chalk (3 s, server-timed, progress kept; stops on release, look away, walk off, stagger, chalk put away), then E with a candle per slot (3). The candle is consumed when placed; the chalk is consumed when its circle reaches 100 % (one chalk = one circle, kept if drawing stops halfway).
- Chalk/candle return to their start pose 10 m below it.

## Public API
| Type | Members |
|---|---|
| `RitualManager` | `[Server] ServerBegin(int, int)`, `[Server] ServerAddMana(int)`, `[Server] bool ServerTrySpendMana(int)` (false: no round or not enough), `[Server] bool ServerTryFinish()`, `[Server] ServerFail()` (lose the running round at once), `[Server] bool ServerTrySacrifice(ISacrificable)`, `Stage`, `SacrificesNeeded`, `SacrificesLeft`, `static event Action<bool> ServerFinished`, `static Instance`, `Mana`, `ManaQuota`, `Ready`, `Surplus`, `SurplusMoney`, `EndTime` (NetworkTime.time), `TimeLeft`, `Running`, `Succeeded`, `SideCirclesDone`, `SideCirclesTotal`, `Settings` |
| `ManaValue : NetworkBehaviour` | `mana` (start value), `Current`, `LastLoss`, `LastLossTime` |
| `SacrificablePlayer` (player prefab) | `static event Action<NetworkIdentity> ServerPlayerSacrificed`, `IsSacrificed`, `[Server] ServerRestore()` (also called for everybody by `ServerBegin`) |
| `SideCircle : InteractableBase` | `IsActive`, `DrawProgress`, `IsDrawn`, `CandleCount`, `IsComplete`, `[Server] ServerSetActive(bool)` |
| `RitualBuilder` (editor) | `AddManaCircle(pos, parent, network)`, `AddSideCircle(pos, parent, network)`, `AddChalk(pos, network)`, `AddCandle(pos, network)`, `AddManager(parent, network)`, `AddHud(canvas)` (optional args may be left out) |

## Files (`Runtime`)
`RitualManager` (round), `RitualRules` (pure, tested), `RitualSettings` (all defaults), `ManaCircle` + `ManaValue` + `BurnEffect` (sound = `GameSfx.RitualBurn`, `ritual_burn.wav` from `make_sfx.py`), `ManaCircleFinish` (interactable on the main circle; its trigger collider is on only while ready), `SideCircle`, `SacrificablePlayer`, `RitualItem` -> `Chalk`, `Candle`, `RitualHud`, `RitualChecklistRow`, `ManaPropHud` (English text, no localisation).

## Wiring
1. Editor builder calls `RitualBuilder.Add*` (asmdef reference to `FriendSloppy.Features.Ritual.Editor`). Prefabs, materials and `RitualSettings.asset` go to `Features/Ritual/Generated/`; prefabs are added to the scene's `NetworkManager.spawnPrefabs` (call after the NetworkManager exists). Save the scene afterwards (Mirror scene ids).
2. Place the circles on the floor, pivot at floor level. Place at least `candlesPerCircle x circles` candles (9) and one chalk per side circle (3); burnt or used objects do not come back.
3. Player needs `PlayerInteract` (ray mask includes Default) + `PlayerInventory` + `PlayerGrabber`.
4. Server code: after the map's scene objects are spawned call `RitualManager.Instance.ServerBegin(quota, count)`; subscribe `RitualManager.ServerFinished` (cleared on every Play start).

## Remove
Delete `Features/Ritual/` and the builder calls / scene objects. No other module references it.

## Known limits
- The hover outline on side circles is unverified (thin floor pieces); the crosshair label is the reliable cue.
- A second `ServerBegin` restarts the round but does not bring consumed candles back.
- The hold bar is only visible if the HUD shows `PlayerInteract.OnHoldProgressChanged`; the drawing on the floor shows progress either way.
