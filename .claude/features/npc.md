# NPCs (wanderer, heretic hunter)

`Assets/FriendSloppy/Features/Npc` (`Runtime`, `Editor`, `Tests/Editor`), asmdefs `FriendSloppy.Features.Npc[.Editor|.Tests]`.
Runtime uses PlayerFeatures + Audio only; the builder adds `StaggerImpactDetector` (Player) and `Grabbable` (Grab).

## Behaviour
- `NpcBody` (server brain, clients follow `NetworkTransformUnreliable`): `IStaggerable` + `IGrabGate`. Stagger = agent off, body
  tumbles, gets up by `StaggerRecovery`, back to the nearest NavMesh point that connects to where it walked. One player can carry it
  while down. The mana circle skips it (IStaggerable).
- A standing NPC ignores collisions with standing players and props slower than `solidPropSpeed`: it shoves nothing and blocks no
  door. Staggered bodies and fast props still hit it. It is on the `Player` layer (player probes skip it).
- Bat hit (`IBatVictim`): wanderer down 10 s, hunter 3 s and then he chases the attacker. A wanderer always gets up in panic. Tied (Rope) = stays down. A downed or tied wanderer can be a living sacrifice (see [ritual.md](ritual.md)); the hunter cannot be tied or sacrificed. The hunter ignores players who cannot act.
- `WandererNpc`: far random points, short pauses, sometimes sprints; flees `panicSeconds` from a hard impact, stagger or chase
  within `panicRadius`.
- Hunter look (`NpcBuilder`): the coat capsule ends at the neck (top 1.15) so the great helm and its state visor are not buried in it.
- `HunterNpc`: Patrol (`NpcPatrolPoint`s, else random points) -> Suspicious (noise or running player) -> Chase (view cone + line
  of sight; crouching = `crouchViewRange`) -> Search (8 s) -> Patrol. Catch = `ServerStagger` + `ICuffable.ServerCuff`, then Rest
  6 s. Ignores players who cannot act (cuffed, sacrificed). Visor colour = state; `spotSound` when he starts a chase.

## Hearing
Every `GameSfx` sound plays on the host, so NPCs listen to `GameSfx.Played` (impacts of at least `hardImpactVolume`, bat hits,
bottle break, stagger). Silent things call `NpcNoise.ServerEmit(position, NoiseKind.Stone)` on the server. Magic stones do not yet.

## NavMesh
`NpcNavMesh` (one per map) builds on the server when the first NPC spawns, from the non-trigger colliders under its `roots`
(anything with a Rigidbody or NetworkIdentity is left out, so closed doors are not obstacles). No navigation package.

## API
- `NpcBody`: `[Server] ServerStagger`, `[Server] ServerTeleport(Vector3)`, `CanTeleport`, `IsStaggered`. `HunterNpc.State`.
- `NpcNoise.ServerEmit`.
- `NpcBuilder`: `AddWanderer(pos, network)`, `AddHunter(pos, network)`, `AddNavMesh(params roots)`, `AddPatrolPoint(pos)`.
  Positions are on the floor. Prefabs + `NpcSettings.asset` (all numbers) go to `Features/Npc/Generated/`.
- Limits: at most 1 hunter + 8 wanderers (senses run every `thinkInterval`). Settings asset is created once: change values there.

## Wiring a map
After the NetworkManager exists: `AddNavMesh(static roots)`, `AddPatrolPoint` on every floor, `AddHunter`, `AddWanderer` x N; save
the scene. The calling asmdef references `FriendSloppy.Features.Npc.Editor`. Not placed in any scene yet.

## Remove
Delete the folder and the builder calls.
