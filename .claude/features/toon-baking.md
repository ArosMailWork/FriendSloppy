# Toon lighting bake

"Baking" means Unity computes something once and saves it. Here **only shadows are baked**. The lamp light itself is
computed every frame by the toon shader, in hard bands, so the look is the same with or without the bake.

## How it works
- Lamps are `Mixed` in **Shadowmask** mode: the bake stores, per surface point, how much each lamp is shadowed.
- `Art/Shaders/Toon URP.shader`
  - Light = bands (`_ShadowSteps`, 4) x light colour x distance fade x baked shadow.
  - Static objects read the shadow from the **shadowmask** (a texture); moving objects (players, props) read the
    occlusion stored in **light probes** (samples floating in the rooms).
  - `BAKED_SHADOW_EDGE` (0.1) sets how soft a baked shadow edge is: small = crisp.
  - Main (directional) light: `MAIN_SHADOW_EDGE` (0.1) does the same for its realtime shadow; `MAIN_LIGHT_FLOOR` (0.3)
    is the least main light any surface gets (cast shadow and dark side). Both do nothing without a directional light.
  - The main light glint is only added to lit faces (with `_Glossiness` 0 it is a flat +1 on the whole face).
  - `PC_RPAsset` shadow distance is 90 m so shadows do not end inside the 40 x 60 m test room. A value the player saved
    with the Graphics "Shadow distance" slider overrides it.
  - There is no `Meta` pass and no bounce light.
- A surface point has 4 shadow channels, so overlapping lamps compete. A lamp without a channel casts no baked
  shadow: it keeps a realtime shadow if its `Lamp` row asks for one, else it casts none (its light can pass through walls).

## Mansion, step by step
1. `Tools/FriendSloppy/Build Mansion Scene` (removes the previous bake).
2. `Tools/FriendSloppy/Bake Mansion Lighting`.
3. Play and compare. Commit the scene, `Generated/Mansion/` (lighting data) and `Generated/MansionLighting.lighting`.

Batch mode (close the editor first; no `-nographics` and no `-quit` for the bake):
```
Unity.exe -batchmode -quit -projectPath <project> -executeMethod FriendSloppy.Samples.Mansion.Editor.MansionSceneBuilder.BuildBatch -logFile build.log
Unity.exe -batchmode -projectPath <project> -executeMethod FriendSloppy.Samples.Mansion.Editor.MansionBake.BakeBatch -logFile bake.log
```
Success = `OK: mansion baked` in the log, followed by the shadow channel of every lamp. Exit code 1 = failure
(search for `FAILED`). `retrying without the shadow of lamp N` is normal: the tool gives up one lamp and bakes again.

What the bake step does (`Editor/MansionBake.cs`, constants at the top):
- `ContributeGI` (takes part in the bake) on `House`, `Stairs`, `Railings`, `Furniture`, `Decor` only, never on
  networked or physics objects.
- Thin and tiny renderers use probes. Lightmap UVs (second UV set) are generated for generated meshes.
- Light probe grid in every room; CPU lightmapper, shadowmask, 16 texels per metre (24 before the house doubled), no bounces.
- Baked lamps get `shadowStrength` 0 so no realtime shadow map is rendered for them.
- Result of 2026-12-26 (bigger house, 16 texels): about 10 min, 9 lightmaps, 2441 probes, 12 of 40 lamps with baked shadows.
- Result of 2026-12-25 (small house, 24 texels): 8 lightmaps, 938 probes, 9 of 23 lamps with baked shadows, 1 (main cellar lamp) with a
  realtime shadow.

## Another scene by hand
1. Use `Roystan/ToonURP` materials. Mark non-moving scenery `Contribute GI`; its meshes need lightmap UVs
   (`Generate Lightmap UVs` on imported models).
2. Set lamps to `Mixed` with soft shadows.
3. Add a `Light Probe Group` for moving objects.
4. `Window > Rendering > Lighting`: Mixed Lighting mode `Shadowmask`, directional mode `Non-Directional`, then
   `Generate Lighting`.
5. Check for lamps that got no channel (more than 4 shadowed lamps overlapping).

## Troubleshooting
| Symptom | Fix |
|---|---|
| Too dark / too bright | `MansionLighting.Brightness`, then build and bake again |
| More or fewer light bands | `_ShadowSteps` on the materials and the shader default (no new bake needed) |
| A lamp lights nothing | It is inside a mesh (check decor around it): move the lamp or the mesh |
| Jagged shadow edges | Raise `TexelsPerMetre` |
| Black or random patches | Overlapping lightmap UVs: check the mesh in Scene view `Baked Lightmap` mode |
| Players not shadowed | Light probes missing near them |
| Baked shadows missing in a build only | `Project Settings > Graphics`: `Keep Shadowmask` on, scene in Build Settings |
