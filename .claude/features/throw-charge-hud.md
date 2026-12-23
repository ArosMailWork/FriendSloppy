# Throw charge HUD

Module `Assets/FriendSloppy/Features/ThrowChargeHud/Runtime/`, asmdef `FriendSloppy.Features.ThrowChargeHud` (refs PlayerFeatures, Mirror, UnityEngine.UI). One indicator for every throw.

- `ThrowChargeHud` (on the HUD canvas): on `PlayerFeatureHost.LocalPlayerReady` collects the local player's `IThrowCharge` components and shows whichever is charging.
- `ChargeArcGraphic`: mesh-drawn anti-aliased arc under the crosshair (dark outline, dim track, coloured fill, round ends); no sprite or texture.
- `IThrowCharge` (`PlayerFeatures`): `IsCharging`, `Charge01` (0 while the press could still be a tap; `PlayerGrabber` keeps reporting the voted charge while a joint throw is pending). Implemented by `PlayerInventory` (held item) and `PlayerGrabber` (grabbed prop). A new throwing feature only implements it.

Tunables: `showDelay` 0.12 s (a tap shows nothing), fade 0.08 / 0.12 s, white -> yellow -> orange, full-charge pulse 8 % at 3 Hz; arc radius 34, width 5, sweep 130 deg, outline 1.5.
The FPS test builder (`BuildThrowChargeHud`) adds it to `InteractHUD`; the target label sits 72 units below the crosshair and "Too heavy" at -132 so nothing overlaps.

Remove: delete the folder, `BuildThrowChargeHud` and the asmdef reference in the FPS test builder.

The real game HUD (`UI/InteractionUIPanel`) still has its own throw indicator and was not changed.
