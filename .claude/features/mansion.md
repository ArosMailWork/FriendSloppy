# Mansion map

`Assets/FriendSloppy/Samples/Mansion` (asmdef `FriendSloppy.Samples.Mansion.Editor`): editor builder for the interior-only
low poly mansion. Menu `Tools/FriendSloppy/Build Mansion Scene`; batch `-executeMethod
FriendSloppy.Samples.Mansion.Editor.MansionSceneBuilder.BuildBatch`. Output `Samples/Mansion/Generated/Mansion.unity`
(+ materials), added to Build Settings. Player prefab, network, voice, UI and menus come from
`FPSTestSceneBuilder.BuildPlayableScene` (shared with the FPS test; the prefab lives in `FPSTest/Generated`).
It is the only place where Ritual and Expedition meet.

## Ritual and expedition
- `MansionMagic.Build` (called at the end of `BuildRitual`) adds the magic stones and the scanner gates ([magic-stones.md](magic-stones.md)).
- `MansionSceneBuilder.BuildRitual` puts the manager, HUD, main and side circles, chalk and candles on the `Markers`.
- `Runtime/MansionRitual` (asmdef `FriendSloppy.Samples.Mansion`, server only): when the map is loaded it starts the round with
  `ExpeditionSession.CurrentQuota` (or its `defaultQuota`, taken from the MapCatalog, when the scene is opened directly) and
  1-3 side circles; `ServerFinished` -> `TeamShop.ServerPay(SurplusMoney)` on success, then `ExpeditionSession.ReportResult`.
- Every prop is a dragged `Grabbable` with a `ManaValue` (none is a hand item).
- Mana per prop is in `MansionProps` (small 1-3, heavy 8-15, total 269); `baseQuota` should be 105 (40 %, still 60 until changed) is in `MapCatalog`. The quota grows
  x1.25 per win; `MansionRitual.CapQuota` limits it to 75 % of the map's mana (201), so it stays reachable.

## Files (all in `Editor/`)
`MansionLayout` rooms, doors, stairs, gallery, rails, spawns | `MansionFurniture` static pieces | `MansionDecor` decor | `MansionProps` prop
looks, props, markers | `MansionLighting` lamps (`Brightness`, `LightFloor`) | `MansionGeometry` + `MansionChecks` + `MansionRouteChecks`
pure maths and data checks (also `Tests/MansionLayoutTests`) | `MansionSceneBuilder(.Contents)` turns data into objects.

## Decor (sample: Hall only)
`MansionDecor` holds data rows and expands them into boxes / turned shapes (pure maths, no colliders);
`MansionSceneBuilder.BuildDecor` (called at the end of `BuildFurniture`) merges them (and the books on every shelf) into one static mesh per room
and colour under the root `Decor` (meshes are stored inside the scene), and replaces the look of the gallery
railings (their colliders stay).
- Another room: add its name to `Panelled` (planks, skirting, wainscot, door frames, ceiling beams, stair rails) and add
  `WallItem` (window, painting, sconce, frame), `Rugs`, `Chandeliers` rows. A sconce's light is a `Lamp` row.
  Wainscot skips doors and floor furniture touching the wall by itself; windows and paintings are placed by hand.
- `MansionChecks.CheckDecor`: decor stays in its room, clear of doorways, markers and props (flat floor decor excepted,
  nothing at all on the main circle).

## Floor plan (level height 3.5 m; x east, z north; exact numbers in `MansionLayout`)
31 rooms, 60 doors, 10 flights, 55 lamps, ~2660 m2 of floor. Maps are not to scale; `[S]` = stairs.

Level -1 (cellar; down by the two `[S]` stairwells from Corridor and Kitchen)
```
z38  +---------+-----------+------------+
     | Crypt   | Cellar    | WineCellar |
z28  +---------+-----------+------------+
     |        CellarCorridor           |
z25  +------------[S]--[S]-------------+
```
Level 0 (ground)
```
z40              +----------------+
                 | Ballroom [S][S]|            (two storeys)
z28 +----+-------+----------------+--------+----+
    |    |          NorthCorridor          |    |
z25 |    +------+---+---+--------+         |    |
    |West|Kitchen|[S]|[S]| Laundry        |East|
    |Gal.|       |   |   |                |Gal.|
z15 |[S] +-------+---+---+----------------+ [S]|
    |    |            Corridor            |    |
z12 |    +----------+----------+----------+    |
    |    |  Dining  | Hall[S][S]| Library |    |
z0  +----+----------+----------+----------+----+
```
Level 1 (upper; ring of four corridors)
```
z40              +----------------+
                 | Ballroom void  |  balconies + bridge at its south end
z28 +----+-------+----------------+--------+----+
    |    |            UpperNorth           |    |
z25 |Up. +-------+-------+---------+-------+Up. |
    |West|Nursery|Sewing | Landing |Guest  |East|
    |    |  [S]  |       |         |  [S]  |    |
z15 |    +-------+-------+---------+-------+    |
    |    |            UpperHall            |    |
z12 |    +----------+----------+-----------+    |
    |    | Bathroom |   Hall   |  Trophy   |    |
    |    | Bedroom1 |  gallery |  Bedroom2 |    |
z0  +----+----------+----------+-----------+----+
```
Level 2: `Attic` (x -9..8, z 17..25), entered from the landings at the top of the Nursery and GuestRoom flights.

Stairs: Hall 2, Ballroom 2 (to the balconies), ServantStair and EastStair (outside the galleries), cellar 2, attic 2.
The Hall is the unchanged centre.

## Layout rules (checked by `MansionChecks` + `MansionRouteChecks`)
- A floor larger than 20 m2 has at least two ways out (door or stair); removing any one door cuts off at most one room.
- A 0.4 m radius player can walk between all doors and stair ends of a floor, and reach the markers.
- Slab edges above a drop have a rail (`MansionLayout.Rails` hall gallery, `LandingRails` elsewhere).
- Every room has a lamp, at most 56 lamps; flights are z-direction only.
- Every room has enough lamp light for its size and the light layers suffice ([toon-lighting.md](toon-lighting.md)).
- The long corridors have two extra lamps near their ends (one middle lamp left the ends black).
- Props, markers, stones and furniture rest on the room's **base** floor: nothing can be placed on a balcony or landing.

## Markers (root `Markers`)
`MagicCircle`, `SideCircle_1..9` (all floors), `Chalk_1..5`, `Candle_1..18`; NPC data for later:
`NpcSpawn_1..8`, `HunterSpawn_1` (Crypt), `Patrol_1..20` (empty objects, nothing reads them yet).
Circles and NPC points sit at floor height; chalk and candles at the top of the furniture under them.

## How to
- Add a room: a `Room` row in `MansionLayout` next to an existing one (shared edge) + a `Door` row. Add a `Lamp`.
  Walls, floor, ceiling and door holes are generated; each room owns a 0.1 m wall, so colours stay per room.
- Add furniture: a `Piece` row. Add a prop: a `Prop` row (existing `PropKind`, or a new one made of `Part`s).
  All kinds are dragged; kinds of 30 kg or more count as heavy (data checks). Height is taken from the furniture underneath.
- Then run the checks (Test Runner, EditMode). The builder also refuses to build while they report problems.

## Limits
Look checked by screenshots and reachability by a capsule flood fill; stair feel and carrying through the stairwells need a play test.
Fall respawn's kill height is -5; the basement floor is -3.5.

## Lighting
No baking. All lamps are realtime; `RoomLights` keeps them out of other rooms, `LightFloor` guarantees a minimum
brightness and `NearLampShadows` gives the nearest lamps shadows. Scenery is static for batching and occlusion only.
Details: [toon-lighting.md](toon-lighting.md).

## Hall floor
Planks cover the ground floor and every `Slab` of a `Panelled` room (the gallery floors).

## Bats
Markers `Bat_1..3` (Hall beside the start, EastGallery, Ballroom): the FPS test bat (`FPSTestSceneBuilder.BuildBat`). Bats do not travel between maps. Wanderer prefabs get `Tieable` here (`RopeBuilder.AddTieableToPrefabOf`).
