# Planar mirror

Module `Assets/FriendSloppy/Features/PlanarMirror` (`FriendSloppy.Features.PlanarMirror`, URP only, no game references).

## How it renders
The viewer's eye is reflected behind the glass; a hidden camera there looks straight through the glass with an off-centre
frustum whose near plane is the glass (`MirrorMath.ReflectedEye`). No culling flip or oblique projection needed. The quad
shows that texture flipped in u. Rendered in `LateUpdate` (order 1000) with `RenderPipeline.SubmitRenderRequest`, i.e.
outside the main camera's render, so `OwnerViewHider` does not hide the owner from it (previews and held items show).

## Component (`PlanarMirror`, root: origin = glass centre, +z = into the room)
`surface` (quad, unlit material with `_BaseMap`), `size`, `viewer` (empty = Camera.main), `textureHeight` 1024 (width
follows the glass), `maxDistance` 8 m, `maxFrameRate` 0 = every frame (a cap makes the image lag when moving), `farClip` 60.
Renders only when the viewer is near, in front and the glass is in its view; `IsActive` tells. 4x MSAA. Camera and texture
are released in `OnDisable`.

## Limits
No mirror-in-mirror (another mirror shows its last frame), no post-processing in the reflection, one viewer.
Cost measured in Editor at 1080p: about +1.3 ms per frame while visible.

## Building / remove
`PlanarMirrorBuilder.Build(position, forward, size, frameMat, glassMat)`. Remove: delete the folder, the mirror lines in
`BuildBathroom` + the asmdef ref of the FPS test builder, rebuild.

Tests: `Tests/Editor/MirrorMathTests.cs`.
