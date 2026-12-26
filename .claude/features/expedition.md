# Expedition (map board, car, quota, travel)

`Assets/FriendSloppy/Features/Expedition` (`FriendSloppy.Features.Expedition`, `.Editor`, `.Tests`). The online scene (FPSTest) is the
waiting room. It does not know the maps' round rules.

## Flow
1. Map board: host presses E = next map. Name, description, quota are synced. Clients get "Only the host can choose".
2. Truck (`ExpeditionCar`): nothing to press. Every player in play has to stand in the cargo bed (server checks the player
   pivot against the box `zoneCenter`/`zoneSize`). Two signs (outer above the rear, inner on the
   front wall) show `Players x/y`. All in (someone still loading counts as outside; players out of play, `IOutOfPlay` = ghosts,
   are not counted) -> both show a red 5..1 countdown (server time `_departAt`, one `GameSfx` tick per second; stepping out /
   join = back to the counter, then 5 again) -> loading screen + scene change (`ChangeSceneCovered`, see [game-flow.md](game-flow.md)).
3. Map: the round calls `ExpeditionSession.ReportResult(bool)`. Success: quota level +1, 5 s, back to the waiting room.
   Failure: 5 s, `FailureCutscene()` (empty, the place for the cutscene), then `NetworkBootstrap.Leave()`: everybody lands in the
   main menu with "The ritual failed." (`NetworkBootstrap.AnnounceEndReason`, sent 0.5 s before the host stops).

A scene missing from Build Settings: the board says so, the truck shows "Map not available" and does not leave.

## Public API
- `MapCatalog` (asset `Data/MapCatalog.asset`, created by the builder): `maps[]` = id, displayName, description, scene, baseQuota.
  Add a map = add an entry + its scene to Build Settings.
- `ExpeditionSession` (static, server): `SelectedMap`, `MapIndex`, `QuotaLevel`, `CurrentQuota` (= base * 1.25^level),
  `OnExpedition`, `ReportResult(bool)` (ignored twice, outside a map or while a scene loads). Reset by every new host session
  (`FriendSloppyNetworkManager.ServerSession`). Server only: clients see the quota on the board only.
- Day on the HUD = `ExpeditionRules.Day(QuotaLevel)` (1 in a new session, +1 per won round), synced by [team-status.md](team-status.md).
- `ExpeditionBuilder.AddCar(position, rotation, font = null)`, `AddMapBoard(position, rotation, font = null)`: root scene objects
  in the open scene; position is on the floor; the board reads from its local +Z side. No extra state object is needed.
- Tunables: waits and growth at the top of `ExpeditionSession`, `departSeconds` on the truck, `baseQuota` in the catalog.

## Wiring a scene
Wired: car + board in room 1 of FPSTest (module switch `expedition`); the mansion reports through `MansionRitual` (see [mansion.md](mansion.md)).
- Waiting room: call `AddCar` and `AddMapBoard` (add `FriendSloppy.Features.Expedition.Editor` to the calling asmdef). Both need the
  player's interact layer (default layer mask of `PlayerInteract`).
- Map scene: `PlayerSpawnPoint`s, `Managers` (NetworkIdentity + PlayerSpawnManager + GameManager), the same per-scene HUD / camera /
  Esc menu objects as FPSTest, added to Build Settings at the catalog path.

## What travels
- Items in the two slots and grabbed props: **no** (destroyed with the scene). Exception: magic stones are kept per player and
  restored into the same slots ([magic-stones.md](magic-stones.md)).
- Players are destroyed and spawned again. Late joiners spawn in the current map.
- Team wallet and unlocks: kept by `TeamShop` for the session. `TeamShop.Instance` is null in a map without a shop: rewards go
  through `TeamShop.ServerPay` (see [shop.md](shop.md)); `PlayerCosmetics.UnlockRule` is off there.
- Cosmetics: the saved look, or the first default look of this run.

## Remove
Delete the folder and the two builder calls.

All player-facing text is English (the map is called "Mansion"); no locale assets exist, so no language setting is shown.
