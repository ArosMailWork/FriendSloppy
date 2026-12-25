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
| `cooldown` | 0.7 s | min time between swings (the swing itself lasts `swing.Duration` = 0.55 s) |
| `playerImpulse` / `upwardBias` | 9 / 3 m/s | velocity change on a staggerable target: horizontal look direction * 9 + up * 3 |
| `staggerDuration` | 2 s | tumble time (0 = the target's default) |
| `propImpulse` / `maxPropSpeed` | 20 N*s / 11 m/s | loose Rigidbody: new speed = min(max, impulse / mass) (1 kg: 11 m/s, 5 kg: 4, 20 kg: 1) via `PushMath` ([item-push.md](item-push.md)); keep impulse below 35 |
| `sweepSide` | 0.35 | share of the push sideways with the right-to-left sweep (plus 0.2 up) |
| `ballWindow` | 0.12 s | `IBatHittable` colliders ([sports.md](sports.md)) skip the normal push; a second server routine checks for them every physics step from hit time -window to +window and calls `ServerBatHit(look)` once per ball. Nothing else gets the window |
| `gripPoint` / `gripEuler` (from `Item`) | 0 / 0 (Bat: (0,0.15,0) / (35,0,5)) | where the hand holds the weapon / its rotation in the hand (+Y of the model = along the weapon), see [hand-items.md](hand-items.md) |
| `swing` (`HorizontalSwing`) | see below | the hand sweep; the server waits `swing.HitTime` (~0.21 s, the moment the bat head crosses the screen centre) before the hit check, no separate hit delay number |

## Network flow
```
LMB -> Item.TryUseItem -> MeleeWeapon.OnUseItem(true) on the holder only:
    local cooldown ok -> swing visual at once + CmdSwing()
CmdSwing (server): sender must own the holder, item in hand, server cooldown (cooldown*0.8) ->
    RpcSwing() (visual on every client except the holder) + coroutine: wait swing.HitTime ->
    still held? -> OverlapSphere from the HOLDER'S ViewPoint on the server (client sends no aim) ->
    per collider: skip own body + the weapon; IStaggerable (GetComponentInParent) -> ServerStagger once per target;
    else non-kinematic Rigidbody (not a player, not behind a wall) -> velocity change once per body ->
    any hit -> RpcHit(point, player, prop) -> hit sounds + `MeleeWeapon.Hit` C# event on every client (hook VFX).
```
Props must be server-simulated (NetworkTransform/Rigidbody `syncDirection = ServerToClient`, see hand-items.md).
Sounds (`GameSfx`, see [audio.md](audio.md)): `bat_swing` on every copy when the swing starts, `bat_hit_player` / `bat_hit_object` from `RpcHit`. An `ItemSounds.usePress` sound would play on top.

## Visuals (`HorizontalSwing.cs`)
Right-to-left sweep computed in view space: the hand orbits a virtual shoulder `pivot` (0.14, -0.18, 0.1) on a plane tilted by `axisTilt` (0, 7 deg); the bat axis = hand angle + `wristLag`, at `elevation`. Rotations are quaternions, only position + rotation, never scale.

| Key pose (angle, radius, height, wristLag, elevation) | Value | Phase time |
|---|---|---|
| rest | taken from the hand rest pose + `gripEuler` | |
| `windUp` | 38, 0.42, 0.03, 48, 40 | `windUpTime` 0.13 s (ease out) |
| `strikeEnd` | -32, 0.45, 0.05, -40, 6 | `strikeTime` 0.13 s (accelerating, `strikeSnap` 1.7) |
| `followEnd` | -48, 0.43, 0.01, -28, 4 | `followTime` 0.12 s (decelerating) |
| rest | | `recoverTime` 0.17 s, lower arc (`recoverDip` 0.04 m) |

Cubic spline with zero speed at every key except the end of the strike, so velocity stays continuous. A new phase = one more key + time. `headDistance` 0.65 m only places the hit moment.
The hand moves through `IHandSwing` (`SwingRestPosition`, `SetSwingOffset`), set in `Update`, applied by `HandMotion` in `LateUpdate` on top of bob/sway; the weapon is a child of the grip socket. A holder without hands gets the same motion on the `Model` child. Pocket / drop / throw mid-swing resets at once. The Model child must stay at scale 1 (`ShowModelOnPickUp` = false).
**Parallel weapon animation:** optional `Animator` on the `Model` child gets the trigger `Swing` with every swing (every copy). The test builder makes `Samples/FPSTest/Generated/Animations/Bat.controller` (Idle + Swing, write defaults off) with EMPTY clips `BatIdle`/`BatSwing`; an artist may fill them (created once, not overwritten; they live in `Generated`, so move them out before deleting that folder). No Animator = nothing happens.

## Add a new weapon
Duplicate the Bat object/prefab in the FPS test (or build a prefab: `NetworkIdentity`, `Rigidbody`, collider, `Model` child at scale 1 with meshes along +Y, set `gripPoint` on the handle, `NetworkRigidbodyUnreliable` with `syncDirection = ServerToClient`, `MeleeWeapon`, optional `ItemSounds`), change the numbers above. Another behaviour (ranged etc.) = another class deriving `Item`; no registration needed.

## Remove the feature
Delete `Features/Weapons/`, the `Bat` object (`BuildBat` + `_batMat` in `FPSTestSceneBuilder`, the asmdef reference in `FriendSloppy.Samples.FPSTest.Editor`). `IStaggerable` can stay.

## Known notes
- Tested live in Unity (host, 2026-12-22, before the grip socket change): Bat picked up, visible in hand as an upright club (handle ~0.64 m ahead, head near the top of the view; default pose kept). Swing at a Stagger Dummy 1 m away: dummy tumbles at ~9 m/s, flies ~8 m, up again after ~2.3 s. Swing at the 5 kg box (view pitched down 25 deg): box gets ~2.4 m/s (12 N*s / 5 kg) and slides ~0.3 m; heavy 120 kg block gets a `Hit` but barely moves. Cooldown OK (press 0.3 s after a swing is ignored, press 0.9 s after works). Swing at nothing: no `Hit`, no errors. Notes: the eye is 1.6 m high, so low props (box top 0.6 m) need a downward look to be inside the hit sphere; dummies fly far because the tumble has no air drag (tune `playerImpulse`).
- Tested 2026-12-23 (host, device-level input): LMB swing moves the hand ~17 cm and the bat tip ~1.3 m, Stagger Dummy flies ~8 m, the 5 kg box is only nudged (~0.25 m: raise `propImpulse` if it should fly).
- Hit direction is the server's copy of the holder's ViewPoint (pitch synced by `PlayerController`, may lag a little).
- A player that does not implement `IStaggerable` is ignored (its owner simulates it); props held by Grab are server bodies and can be knocked.
- Tested 2026-12-23 (host, device input, horizontal sweep): bat tip x range 2.09 m vs y 0.65 m, bat crosses the centre at 0.21 s, hand scale stays 0.12, rest pose identical after. Dummy hit once (9.4 m/s, reacts 0.235 s after press), 5 kg box moves 0.23 m. Remote hits tested over LAN (Editor + build), both directions; the remote swing animation was not judged by eye.

- Tested 2026-12-24 (two Windows builds over LAN on one PC, scripted): swing and both hit sounds started on host and client; 1 / 5 / 20 / 120 kg props left at about 11 / 4-5 / 1.5 / 0 m/s (a swing can add the held-item nudge on top). Sounds were checked by their start events (speakers muted), not by ear.

## Knock-out time per target
`MeleeWeapon` asks the target (`IBatVictim`): player 5 s (`PlayerStagger.batKnockoutSeconds`), wanderer 10 s, hunter 3 s (`NpcSettings`); `staggerDuration` is only for targets without it (dummies). A new hit while down restarts the time.
