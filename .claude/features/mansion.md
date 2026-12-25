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
- Mana per prop is in `MansionProps` (small 1-3, heavy 8-15, total 155); `baseQuota` 60 is in `MapCatalog`. The quota grows
  x1.25 per win; `MansionRitual.CapQuota` limits it to 75 % of the map's mana (116), so it stays reachable.

## Files (all in `Editor/`)
`MansionLayout` rooms, doors, stairs, gallery, rails, spawns | `MansionFurniture` static pieces | `MansionDecor` decor | `MansionProps` prop
looks, props, markers | `MansionLighting` lamps (`Brightness` = global knob) | `MansionGeometry` + `MansionChecks`
pure maths and data checks (also `Tests/MansionLayoutTests`) | `MansionSceneBuilder(.Contents)` turns data into objects.

## Decor (sample: Hall only)
`MansionDecor` holds data rows and expands them into boxes / turned shapes (pure maths, no colliders);
`MansionSceneBuilder.BuildDecor` (called at the end of `BuildFurniture`) merges them into one static mesh per colour
with lightmap UVs under the root `Decor` (meshes are stored inside the scene), and replaces the look of the gallery
railings (their colliders stay).
- Another room: add its name to `Panelled` (planks, skirting, wainscot, door frames, ceiling beams, stair rails) and add
  `WallItem` (window, painting, sconce, frame), `Rugs`, `Chandeliers` rows. A sconce's light is a `Lamp` row.
  Wainscot skips doors and floor furniture touching the wall by itself; windows and paintings are placed by hand.
- `MansionChecks.CheckDecor`: decor stays in its room, clear of doorways, markers and props (flat floor decor excepted,
  nothing at all on the main circle).

## Rooms (x from..to, z from..to; level height 3.5 m)
| Level | Room | x | z | Theme |
|---|---|---|---|---|
| 0+1 | Hall (double height, fireplace, sofas, gallery, two grand flights) | -7..7 | 0..12 | wine red |
| 0 | Dining | -16..-7 | 0..12 | green |
| 0 | Library | 7..15 | 0..12 | navy |
| 0 | Corridor | -16..15 | 12..15 | beige / red floor |
| 0 | Kitchen | -16..-6 | 15..23 | butter yellow |
| 0 | Laundry | 1..9 | 15..22 | pale blue |
| -1+0 | StairsEast / StairsWest | -2..1 / -6..-3 | 15..25 | grey |
| -1 | CellarCorridor | -8..8 | 25..28 | mossy stone |
| -1 | Cellar (10x10, empty middle) | -6..4 | 28..38 | brick brown |
| 1 | Bedroom1 / Bathroom | -14..-7 | 0..6 / 6..12 | plum / mint |
| 1 | Bedroom2 / Trophy (piano, cups) | 7..14 | 0..6 / 6..12 | terracotta / mustard |

Routes: two hall doors to the corridor, two grand flights, two basement stairs (corridor and kitchen), two cellar doors,
a door between each pair of upper rooms.

## Markers (root `Markers`)
`MagicCircle`, `SideCircle_1..6`, `Chalk_1..3`, `Candle_1..12`. Circles sit at floor height; chalk and candles at the
top of the furniture under them. No `HudRoot`.

## How to
- Add a room: a `Room` row in `MansionLayout` next to an existing one (shared edge) + a `Door` row. Add a `Lamp`.
  Walls, floor, ceiling and door holes are generated; each room owns a 0.1 m wall, so colours stay per room.
- Add furniture: a `Piece` row. Add a prop: a `Prop` row (existing `PropKind`, or a new one made of `Part`s).
  All kinds are dragged; kinds of 30 kg or more count as heavy (data checks). Height is taken from the furniture underneath.
- Then run the checks (Test Runner, EditMode). The builder also refuses to build while they report problems.

## Limits
Look checked by screenshots and reachability by a capsule flood fill; stair feel and carrying through the stairwells need a play test.
Fall respawn's kill height is -5; the basement floor is -3.5.

## Baked lighting
Optional step after building: menu `Tools/FriendSloppy/Bake Mansion Lighting` (`Editor/MansionBake.cs`). Only lamp shadows
are baked (lamps become Mixed + Shadowmask), the light stays realtime; rebuilding the scene returns it to unbaked. Details: [toon-baking.md](toon-baking.md).

## Hall floor
Planks cover the ground floor and every `Slab` of a `Panelled` room (the gallery floors).
