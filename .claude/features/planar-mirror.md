# Planar mirror

Module `Assets/FriendSloppy/Features/PlanarMirror` (`FriendSloppy.Features.PlanarMirror`, URP only, no game references).

## How it renders
The viewer's eye is reflected behind the glass; a hidden camera there looks straight through the glass with an off-centre
frustum whose near plane is the glass (`MirrorMath.ReflectedEye`). No culling flip or oblique projection needed. The quad
shows that texture flipped in u. Rendered in `LateUpdate` (order 1000) with `RenderPipeline.SubmitRenderRequest`, i.e.
outside the main camera's render, so `OwnerViewHider` does not hide the owner from it (previews and held items show).

## Component (`PlanarMirror`, root: origin = glass centre, +z = into the room)
`surface` (quad, material with shader `FriendSloppy/PlanarMirrorGlass`), `size`, `viewer` (empty = Camera.main),
`textureHeight` 1024 (width follows the glass), `fullDistance` 10 m, `offDistance` 13 m, `maxFrameRate` 0 = every frame
(a cap makes the image lag when moving), `farClip` 60. 4x MSAA. Camera and texture are released in `OnDisable`.

## Near, far and off
- Distance is measured to the nearest point of the glass (`MirrorMath.DistanceToGlass`), not its centre.
- `MirrorMath.ReflectionAmount`: 1 up to `fullDistance`, smooth fade to 0 at `offDistance`, 0 behind the glass. It only
  depends on position, so there is no popping or edge flicker and no hysteresis is needed.
- Amount > 0 and glass in view: rendered that frame; `IsActive` is true. Otherwise the shader shows the "off" glass
  (silver-blue + two glints, colours `_OffColor` / `_ShineColor` on the material), same as before the first render.
  An old picture is never left on the glass; nothing is rendered.
- The shader ships in a build because the scene's glass material references it.

## Limits
No mirror-in-mirror (another mirror shows its last texture at its own current fade), no post-processing in the reflection,
one viewer. Cost in Editor at 1080p: about +1.5 ms near, +2.1 ms in the fade band, 0 when off.

## Building / remove
`PlanarMirrorBuilder.Build(position, forward, size, frameMat, glassMat)`. Remove: delete the folder, the mirror lines in
`BuildBathroom` + the asmdef ref of the FPS test builder, rebuild.

Tests: `Tests/Editor/MirrorMathTests.cs` (geometry + fade).
