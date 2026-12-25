# Sports (basketball court, bat rack, baseballs)

Runtime `Assets/FriendSloppy/Features/Sports/Runtime/` (asmdef `FriendSloppy.Features.Sports`), builder `Samples/FPSTest/Editor/SportsBuilder.cs`.
Not yet called by the scene builder.

## Integration (room 3: x -20..20, z 10..40)
```csharp
SportsBuilder.BuildBasketball(new Vector3(-10f, 0f, 25f)); // court 11 x 18 m along Z, hoops at z 16 / 34, poles 0.6 m behind
SportsBuilder.BuildBaseball(new Vector3(4f, 0f, 13f));     // rack 1.4 m wide, ball stand at x + 2.7; hit balls towards +Z
```
Call inside `FPSTestSceneBuilder.Build()` (materials folder, throw settings). Old stairs (z -10..-4.6) and ramp + platform (z -10..1.5) are not in the room.
The room itself (floor, walls) is not built here: today's floor ends at z 20 with `Border N` there.

## Parts
| File | Purpose |
|---|---|
| `SportsTuning` | rim / ball sizes, masses, bounce |
| `BattedBall` (on baseballs) | `IBatHittable`: a swing sets velocity = (look + up * `lift` 0.15) at `speed` 20 m/s; disable = ordinary prop |
| `RestUntilTaken` (on rack bats) | `IRoomResettable`: a reset drops and freezes the bat. Bats are built kinematic; `Item` makes them dynamic on the first drop |
| `PlayerFeatures/IBatHittable` | the seam `MeleeWeapon` calls (see [weapons.md](weapons.md)) |

## Numbers and why
- Rim 2.3 m (player 1.15 m, eye 0.85 m), rim radius 0.32 m for a 0.15 m ball radius (hole about twice the ball, wider than real).
- Items have no per-item throw values: throw speed = force / (mass + 1). Basketball mass 1.2 kg -> tap 2.3 m/s (never reaches the rim), full 9.1 m/s; a 55 deg throw from 3 / 4 / 5 m needs about 6.8 / 7.4 / 8 m/s.
- Baseball 0.15 kg -> 4.3 .. 17.4 m/s, continuous collision (no tunnelling). Momentum about 3 kg*m/s, under the stagger threshold 35: baseballs never stagger players.
- Switch off: do not call a Build method, or disable `BattedBall` / `RestUntilTaken`.

## Tests
`Sports/Tests/Editor/SportsTests.cs`. Not tried in Unity (scene look, rim bounce, rack stability, hit timing, LAN).
