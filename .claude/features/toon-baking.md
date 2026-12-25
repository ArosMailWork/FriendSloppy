# Toon lighting bake

"Baking" means Unity computes the lamp light once and saves it, instead of every frame. Result: lamps cast soft
shadows and bounce off walls for free.

## How it works
- `Art/Shaders/Toon URP.shader`
  - Static objects read a **lightmap** (a texture holding the light on their surface).
  - Moving objects (players, props) read **light probes** (light samples floating in the rooms).
  - Both are banded like the realtime toon light, but softly. Knobs: `BAKED_BAND_EDGE`, `BAKED_BAND_STRENGTH`.
  - The `Meta` pass gives the lightmapper each surface's colour and emission.
- `ToonBakedProbes` (component in `Samples/Mansion/Runtime`) switches probe reading on while the baked scene is
  loaded. Scenes without it, and without lightmaps, look as before.
- Baked lamps are no longer realtime lights, so nothing is counted twice. Candles and burn light are added on top.

## Mansion, step by step
1. `Tools/FriendSloppy/Build Mansion Scene`.
2. `Tools/FriendSloppy/Bake Mansion Lighting`.
3. Play and compare. Commit the scene, `Generated/Mansion/` (lighting data) and `Generated/MansionLighting.lighting`.

Batch mode (close the editor first; no `-nographics` for the bake):
```
Unity.exe -batchmode -quit -projectPath <project> -executeMethod FriendSloppy.Samples.Mansion.Editor.MansionSceneBuilder.BuildBatch -logFile build.log
Unity.exe -batchmode -projectPath <project> -executeMethod FriendSloppy.Samples.Mansion.Editor.MansionBake.BakeBatch -logFile bake.log
```
Exit code 1 means failure; search the log for `FAILED`.

What the bake step does (`Editor/MansionBake.cs`, constants at the top):
- `ContributeGI` (takes part in the bake) on `House`, `Stairs`, `Railings`, `Furniture`, `Decor` only.
- Thin and tiny renderers (book spines, posts, table legs) use probes, to avoid noisy patches.
- Lamps: Baked, soft shadows on all of them, intensity x `LampBoost`.
- Light probe grid in every room, lightmap UVs (second UV set, unique per surface) for generated meshes.
- Lighting settings: CPU lightmapper, 12 texels per metre, 2 bounces, no directional maps,
  64 direct / 512 indirect samples.
- Measured 2026-12-25: bake about 5 min (CPU), 4 lightmaps, 938 probes, 14 MB in `Generated/Mansion/`. The committed
  mansion scene is the baked one. Baked brightness is about the same as unbaked, so `LampBoost` 1.3 stays.
- Building the scene also rewrites the ritual prefabs (commit them with the scene, it references their new ids) and the
  cosmetics item prefabs (id churn only: restore them with git).

## Another scene
1. Use `Roystan/ToonURP` materials. Mark non-moving scenery `Contribute GI`; its meshes need lightmap UVs
   (`Generate Lightmap UVs` on imported models).
2. Set lamps to `Baked` (not `Mixed`: that counts them twice with this shader).
3. Add a `Light Probe Group` and, on any object, `ToonBakedProbes`.
4. `Window > Rendering > Lighting > Generate Lighting`.

## Troubleshooting
| Symptom | Fix |
|---|---|
| Too dark / too bright | `MansionLighting.Brightness` or `LampBoost`, then build and bake again |
| A lamp lights nothing | It is inside a mesh (check decor around it): move the lamp or the mesh |
| Blotches on walls | Raise sample counts, or lower `BAKED_BAND_STRENGTH` (now 0.4, edge 0.35: more samples alone did not help the ceiling) |
| Band edges too hard | Raise `BAKED_BAND_EDGE` |
| Black or random patches | Overlapping lightmap UVs: check the mesh in Scene view `Baked Lightmap` mode |
| Players too dark | `ToonBakedProbes` or probes missing |
| Light leaks between rooms on players | Probes are blended across walls; adjust `ProbeSpacing` / `ProbeWallGap` |
| Lightmaps missing in a build only | `Project Settings > Graphics > Lightmap Modes` must be Automatic with the scene in Build Settings |
