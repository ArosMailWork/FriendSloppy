# Weapons (`Assets/FriendSloppy/Features/Weapons/Runtime`)

Asmdef `FriendSloppy.Features.Weapons`, namespace `FriendSloppy.Features.Weapons`. References Core/Input/Networking/Audio/VFX (needed by `Item`'s base chain), PlayerFeatures, Interact, HandItems, **Mirror** (every asmdef that touches an `Item` needs Mirror). HandItems does not know it: removable.
`IStaggerable` lives in `PlayerFeatures/Runtime/IStaggerable.cs` (`ServerStagger(Vector3 impulse, float duration)`), implemented by the player (separate work). Weapons only calls it.

## Controls
E on the weapon = pick up (it is an `Item`). Left mouse = swing (press only). Items in a pocket cannot swing.

## `MeleeWeapon : Item` tunables (all public fields, defaults for the Bat)
| Field | Default | Meaning |
|---|---|---|
| `reach` / `radius` | 1 / 0.7 m | hit sphere centre = eye + forward * reach, so it covers ~0.3 to 1.7 m in front |
| `hitMask` | everything | layers a swing can hit (triggers ignored) |
| `swingTime` / `hitDelay` / `cooldown` | 0.4 / 0.18 / 0.7 s | animation length / when the server checks the hit / min time between swings |
| `playerImpulse` / `upwardBias` | 9 / 3 m/s | velocity change on a staggerable target: horizontal look direction * 9 + up * 3 |
| `staggerDuration` | 2 s | tumble time (0 = the target's default) |
| `propImpulse` | 12 N*s | `ForceMode.Impulse` on a loose non-kinematic Rigidbody (mass matters: a 1 kg prop gets 12 m/s, 20 kg gets 0.6 m/s), direction = look + 0.2 up |
| `gripPoint` / `gripEuler` (from `Item`) | 0 / 0 (Bat: (0,0.15,0) / (35,0,5)) | where the hand holds the weapon / its rotation in the hand (+Y of the model = along the weapon), see [hand-items.md](hand-items.md) |
| `swingEuler` / `swingOffset` / `swingCurve` | (100,0,35) / (-0.14,0.02,0.1) / wind-up then strike | hand arc: extra rotation (around the grip point) + hand travel, scaled by the curve (0..1 over swingTime, negative = wind-up) |

## Network flow
```
LMB -> Item.TryUseItem -> MeleeWeapon.OnUseItem(true) on the holder only:
    local cooldown ok -> swing visual at once + CmdSwing()
CmdSwing (server): sender must own the holder, item in hand, server cooldown (cooldown*0.8) ->
    RpcSwing() (visual on every client except the holder) + coroutine: wait hitDelay ->
    still held? -> OverlapSphere from the HOLDER'S ViewPoint on the server (client sends no aim) ->
    per collider: skip own body + the weapon; IStaggerable (GetComponentInParent) -> ServerStagger once per target;
    else non-kinematic Rigidbody (not a player) -> AddForce Impulse once per body ->
    any hit -> RpcHit(point) -> `MeleeWeapon.Hit` C# event on every client (hook sounds / VFX).
```
Props must be server-simulated (NetworkTransform/Rigidbody `syncDirection = ServerToClient`, see hand-items.md).
The swing sound: use `ItemSounds.usePress` (plays on every client on press), no code needed.

## Visuals
The swing moves the holder's right hand through `IHandSwing` (set in `Update`, applied by `HandMotion` in `LateUpdate`); the weapon is a child of the grip socket, so it travels with the hand. A holder without hands falls back to animating the `Model` child around the grip point. Never scale. The Model child must stay at scale 1 (the Item base class would tween it to 1; `MeleeWeapon` turns that tween off via `ShowModelOnPickUp`).

## Add a new weapon
Duplicate the Bat object/prefab in the FPS test (or build a prefab: `NetworkIdentity`, `Rigidbody`, collider, `Model` child at scale 1 with meshes along +Y, set `gripPoint` on the handle, `NetworkRigidbodyUnreliable` with `syncDirection = ServerToClient`, `MeleeWeapon`, optional `ItemSounds`), change the numbers above. Another behaviour (ranged etc.) = another class deriving `Item`; no registration needed.

## Remove the feature
Delete `Features/Weapons/`, the `Bat` object (`BuildBat` + `_batMat` in `FPSTestSceneBuilder`, the asmdef reference in `FriendSloppy.Samples.FPSTest.Editor`). `IStaggerable` can stay.

## Known notes
- Tested live in Unity (host, 2026-12-22, before the grip socket change): Bat picked up, visible in hand as an upright club (handle ~0.64 m ahead, head near the top of the view; default pose kept). Swing at a Stagger Dummy 1 m away: dummy tumbles at ~9 m/s, flies ~8 m, up again after ~2.3 s. Swing at the 5 kg box (view pitched down 25 deg): box gets ~2.4 m/s (12 N*s / 5 kg) and slides ~0.3 m; heavy 120 kg block gets a `Hit` but barely moves. Cooldown OK (press 0.3 s after a swing is ignored, press 0.9 s after works). Swing at nothing: no `Hit`, no errors. Notes: the eye is 1.6 m high, so low props (box top 0.6 m) need a downward look to be inside the hit sphere; dummies fly far because the tumble has no air drag (tune `playerImpulse`).
- Tested 2026-12-23 (host, device-level input): LMB swing moves the hand ~17 cm and the bat tip ~1.3 m, Stagger Dummy flies ~8 m, the 5 kg box is only nudged (~0.25 m: raise `propImpulse` if it should fly).
- Hit direction is the server's copy of the holder's ViewPoint (pitch synced by `PlayerController`, may lag a little).
- A player that does not implement `IStaggerable` is ignored (its owner simulates it); props held by Grab are server bodies and can be knocked.
