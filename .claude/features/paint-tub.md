# Paint tub + colour panel

Module `Assets/FriendSloppy/Features/PaintTub` (`FriendSloppy.Features.PaintTub`, refs Cosmetics + Interact + Mirror).

## Behaviour
- `PaintTub` (NetworkBehaviour, root): `[SyncVar]` palette index, changed only by `ServerSetColor`; late joiners get it.
  The paint blends to the new colour in `colorChangeTime` (0.4 s).
- Dyeing is local: each client checks its own player's feet (collider bottom) against the basin (`PaintLogic.IsInPaint`)
  and calls `PlayerCosmetics.SetColor` once per colour. Also when the colour changes while standing inside.
  Props and dummies have no `PlayerCosmetics`, so they are never dyed. No trigger collider (nothing to block rays).
- On dyeing: `CmdSplash` -> `RpcSplash` (particle burst in the paint colour, for everyone). No sound: the project has no
  SoundLibrary asset in this test scene.
- `PaintColorButton : InteractableBase` (child of the tub's NetworkIdentity): press E, server range check, sets the colour.
  Name = `PaintLogic.ColorName`, button colour from the palette with a small emission (readable on shaded walls).

## Building
`PaintTubBuilder.Build(tubPosition, panelPosition, panelForward, catalog, rimMat, paintMat, splashMat)` (Editor asmdef):
rim 0.35 m (below `maxStepHeight` 0.4: walk in/out or jump), inner 2 x 1.6 m, paint top 0.25 m, one button per palette
colour (rows of 5). Palette changed = rebuild the scene (extra buttons hide themselves).
`panelPosition` is the foot of the panel on the wall face.

## Remove
Delete the folder, the PaintTub lines in `BuildBathroom` + the asmdef ref of the FPS test builder, rebuild.

Tests: `Tests/Editor/PaintLogicTests.cs`.
