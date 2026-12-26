# Toon lighting

All lamp light is computed every frame by the toon shader in hard bands. **Nothing is baked** (baking took about 10
minutes per try): no lightmaps, no light probes. Shader: `Assets/FriendSloppy/Art/Shaders/Toon URP.shader`.

## Shader
- Lamp light = bands (`_ShadowSteps`, 4) x light colour x distance fade x lamp shadow. `LAMP_SHADOW_EDGE` (0.1) sets how
  soft a shadow edge is. The light's shadow strength is applied after sharpening, so shadows can fade.
- Light layers: a lamp lights only renderers that share a rendering layer with it (same test as URP Lit).
- `_ToonLightFloor` (global): the least light any surface gets, `max(lamps + material ambient, floor)`. Black unless a
  `LightFloor` component sets it, so other scenes are not affected.
- Main (directional) light: `MAIN_SHADOW_EDGE` (0.1), `MAIN_LIGHT_FLOOR` (0.3). Both do nothing without a directional
  light. The glint is only added to lit faces.
- No `Meta` pass, no bounce light.

## Mansion: no light through walls
- A lamp lights its own room plus the rooms behind a door that its range reaches (`MansionGeometry.LitRooms`). Floors
  and walls without a door always stop it.
- URP offers 32 rendering layers, and only the ones named in `ProjectSettings/TagManager.asset` work (all 32 are named).
  Layer 0 is on every mansion renderer, so lights with the default mask (candles, burn effect) light everything, also
  through walls. Lamps share layers 1-31 by graph colouring (`MansionGeometry.LampColours`, 18 colours for 55 lamps).
- Scenery gets its mask from the builder (`BuildRoomLights`). Everything else gets the mask of the room it stands in from
  `Runtime/RoomLights` (checked 5 times a second); outside every room = all layers.

## Mansion: brightness
- `MansionLighting.LightFloor` = guaranteed minimum (`Runtime/LightFloor`), `Brightness` = every lamp.
- `MansionChecks.CheckBrightness` estimates the lamp light on a grid over every room's floor
  (`MansionGeometry.FloorLight`: toon bands and URP falloff, no shadows) and fails below an average of `MinRoomLight`
  or a darkest spot of `MinSpotLight`.

## Mansion: shadows near the player
`Runtime/NearLampShadows`: the N lamps nearest to the camera, in its room or a neighbouring one, cast shadows and fade
over 0.3 s; a lamp that casts counts 1.5 m nearer. Never more than N at once (a new one waits for the old to fade).
N = graphics setting "Lamp shadows" (0/1/2/4, see [settings.md](settings.md)).

A point light needs 6 shadow maps. Lamps use the Medium tier (512 px, `PC_RPAsset`): up to 2 lamps = 12 maps in a 2048
atlas (16 fit), 4 lamps = 24 maps in a 4096 atlas (64 fit, about 32 MB of video memory).

## Troubleshooting
| Symptom | Fix |
|---|---|
| Too dark / too bright | `MansionLighting.LightFloor` (dark spots only) or `Brightness`, then build again |
| A room lit by a lamp behind a wall | Rebuild the scene; check the lamp's row is in the right room |
| "Not enough light layers" | Shorten lamp ranges (all 32 rendering layers are the limit) |
| A lamp lights nothing | It is inside a mesh, or its rendering layer has no name in Tags and Layers |
| Moving object unlit or wrongly lit | It takes the room of its renderer's centre (`RoomLights`) |
| Shadow edges jagged or swimming | Raise the lamp's shadow tier in `BuildLamps` (and the atlas size) |
| No lamp shadows | Graphics > Lamp shadows is Off, or the URP asset has additional light shadows off |
