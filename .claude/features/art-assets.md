# Art assets (toon shader, fonts, UI animations)

Copied from the team project SkyMail-Mobile (`Assets/0.Main/1.Assets/`) with their `.meta` files (GUIDs kept so SDF fonts
keep their `.ttf`/atlas and controllers keep their clips). Source note: team-internal assets, same team; the shader is
based on the Roystan toon tutorial shader.

## Shader - `Assets/FriendSloppy/Art/Shaders/Toon URP.shader`
- Name: `Roystan/ToonURP`. Source `Materials/Toon URP.shader` (the newer URP 17 version: Forward+ cluster loop, SRP Batcher
  CBUFFER, `UniversalPipeline` tag, `_SHADOWS_SOFT_*` keywords). The older `Materials/Shaders/Toon URP.shader` was NOT copied.
- Properties: `_Color` (base colour), `_MainTex`, `_AmbientColor`, `_Glossiness`, `_RimColor` (HDR), `_RimAmount`,
  `_RimThreshold`, `_Segmented`, `_ShadowSmoothness`, `_ShadowStrength`, `_ShadowSteps`, `_EmissionColor`, `_EmissionStrength`,
  `_EmissionMap`, `_Cutoff`, `_Smoothness` (alpha cut).
- Main light: toon bands x light colour x sharpened shadow, faded at the URP shadow distance. The SkyMail global
  `_LightMultiply` was removed (nothing here set it, so the sun and its shadows were invisible).
- Rim (and main specular) are cut in shadow; rim only on curved surfaces (`fwidth(normal)`), because on flat floors it
  drew a bright ring around the camera.
- Includes only URP package files (Core/Lighting/Shadows.hlsl), nothing outside the folder.
- To verify when Unity compiles (URP 17): `GetAdditionalLightsCount`/`LIGHT_LOOP_BEGIN` need Forward+ keyword
  `_CLUSTER_LIGHT_LOOP` (declared); `_SHADOWS_SOFT_LOW/MEDIUM/HIGH` keywords; `[ToggleUI]` drawer; if pink, check the Console
  for deprecated-macro errors and the pipeline asset's rendering path.

## Fonts - `Assets/FriendSloppy/Art/Fonts/`
- Rolade TMP SDF assets (Black, Bold, Light, Medium, Regular, Thin + Italic variants, ~2 MB each for upright ones) and `font/*.ttf`.
- Italic Light/Medium/Regular/Thin SDF assets are tiny (dynamic atlas, not baked).
- They use TMP's standard SDF shader (GUID 68e6...), so TMP Essential Resources must be imported (`Assets/TextMesh Pro`, untouched).

## UI animations - `Assets/FriendSloppy/Art/UI/Animation/`
`Button Animator.controller`, `Toggle Animator.overrideController`, clips: Default Toggle On/Off, Highlighted Toggle,
Pressed Toggle, Selected Toggle, ToggleOn, ToggleOff. Copied for later (settings/menu); not used by any scene yet.

## How the FPS test builder uses them
- `FPSTestSceneBuilder`: `LitShader()` = `Shader.Find("Roystan/ToonURP")` -> URP Lit -> Standard. Sets `_Color` (+ `_BaseColor`
  if present) and `_AmbientColor`. Outline materials (VFX Resources) are untouched.
- `HandsAssetBuilder`: hand material uses the toon shader the same way; `PlayerHands` tint already sets `_Color`.
- Texts: `MakeLabelText` loads `Rolade-Bold SDF` (names) / `Rolade-Medium SDF` (prompt). `EmoteWheelUI` has a serialized
  `TMP_FontAsset font` (null = TMP default) for the labels it creates in code; the builder assigns Rolade-Bold.
- After pulling: let Unity import, then re-run `Tools/FriendSloppy/Build FPS Test` and `FriendSloppy/Hands/Build Assets`.

## Lighting
The toon shader draws realtime light in 4 bands (`_ShadowSteps`) with light layers, lamp shadows and a light floor: see [toon-lighting.md](toon-lighting.md).
