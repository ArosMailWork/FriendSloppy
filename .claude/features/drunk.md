# Drunk (bar bottles, nausea screen, drunk voice)

Module `Assets/FriendSloppy/Features/Drunk/` (asmdef `FriendSloppy.Features.Drunk`). Bar builder: `Samples/FPSTest/Editor/BarBuilder.cs`.

## Flow
- `Bottle : Item, IRoomResettable`: E picks up, left mouse smashes (hand motion, server breaks it after 0.25 s on the surface in view, else the ground in front). Q throw arms it: the first thing hit at >= `breakSpeed` breaks it (the thrower is ignored).
- Break (server): drop, SyncVar `_broken` (hidden, no colliders, kinematic; late joiners correct; never destroyed), Rpc sound + local `BottleShards`, then every player within `drunkRadius` (body line feet..eye) gets `DrunkEffect.ServerGetDrunk()`.
- `ServerOnRoomReset()` makes it whole; another module restores the pose.
- `DrunkEffect` (player, `IPlayerFeature`): SyncVars start/end in `NetworkTime`. Another bottle restarts the duration, no stacking, strength continues from the current value.
  - Screen (local view camera only): `DrunkScreenPass` enqueued from `beginCameraRendering`, shader `Runtime/Resources/DrunkScreen.shader`. Only the picture moves; aim and overlay UI are untouched. Nothing is enqueued while sober.
  - Voice (server): `VoicePlayer.SetFx(Drunk, 0, fadeIn)`, `voiceFadeOut` before the end it glides back to the previous effect (with its remaining time).

## Tunables (defaults)
`DrunkEffect`: duration 30, fadeIn 2, screenFadeOut 2.5, voiceFadeOut 2, wave 0.012, swirl 0.25, sway 0.01, voicePreset "Drunk" (fallback index 6).
`Bottle`: drunkRadius 3, breakSpeed 3, smashReach 1.4.

## Wiring
`BarBuilder.Build(position, rotation)` (counter, shelf, 4 stools, 6 bottles; footprint x ±2.05, z -0.85..1.35, customers on -z) and `BarBuilder.AddDrunkEffect(playerPrefabRoot)`. Bottles are scene objects: save the scene so they get a sceneId.

## Off / remove
Off: disable `DrunkEffect`, or do not build the bar. Remove: delete the folder, `BarBuilder.cs`, the asmdef reference in the FPSTest editor asmdef and the two `bottle_*` sounds.

## Tests
`Tests/Editor/DrunkTests.cs` (strength curve, restart, radius, voice fade). Shader and Play mode behaviour are untested.
