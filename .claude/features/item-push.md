# Item push (`Assets/FriendSloppy/Features/ItemPush`)

Asmdef `FriendSloppy.Features.ItemPush`, namespace `FriendSloppy.Features.ItemPush` (refs HandItems, PlayerFeatures, Mirror). A held item nudges loose props it touches; the melee hit ([weapons.md](weapons.md)) shares the maths.

## Files
- `Runtime/HeldItemPush.cs`: component on an `Item` (the Bat and HandBall in FPSTest have it).
- `Runtime/PushMath.cs`: pure functions `HitSpeed`, `NudgeSpeed`, `BehindWall`. Tests in `Tests/Editor/PushMathTests.cs`.

## How it works
Server only, `FixedUpdate`, only while the item is in a hand (not pocketed). The item's own disabled colliders (sphere / capsule / box) give the shape for an overlap query, so nothing is switched on. Item movement (walking, turning, swinging) gives the speed. Skips players, dummies (`IStaggerable`), kinematic bodies and props behind a wall. The velocity is written directly (not `AddForce`), so an item with several colliders does not push twice in one step.

| Field | Default | Meaning |
|---|---|---|
| `maxSpeed` | 1.5 m/s | cap per push direction; a sweep that changes direction can add up to about 2 m/s (stagger needs 3) |
| `fullPushMass` | 5 kg | up to this mass the full nudge, heavier ones proportionally less |
| `ignoreMass` | 30 kg | heavier props are not nudged |
| `margin` | 0.05 m | reach beyond the item surface |

## Add / remove
Add: put `HeldItemPush` on any `Item`. Remove: delete the folder, the components, the `AddComponent` lines in `FPSTestSceneBuilder` + asmdef ref, and move `PushMath` use out of `MeleeWeapon`.

## Tested (2026-12-24, two Windows builds over LAN on one PC, scripted)
Host holding the Bat: 1 kg ball pushed about 0.9 m (none with the component disabled), 120 kg block not pushed (moved 4 cm in the same setup). Client holding the HandBall: the server pushed the ball (1.5 m/s). Sweeps were view turns; walking into props was not tried.
