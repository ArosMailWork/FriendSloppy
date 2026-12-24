# Stagger (tumbling ragdoll) + grabbing staggered players

Code: `Assets/FriendSloppy/Player/Runtime/PlayerStagger.cs`, `StaggerImpactDetector.cs` (module Player), `Features/SlamStagger/Runtime/SlamStagger.cs`, `PlayerFeatures/Runtime/IStaggerable.cs`, `IGrabGate.cs`, `IHandledProp.cs`, `Upright.cs` (glue), small hooks in `Features/Grab` (`Grabbable`, `PlayerGrabber`). Sample: `Samples/FPSTest/Runtime/Stagger/StaggerDummy.cs`.

## What it does
A hard hit knocks the player into the existing Ragdoll state: the body tumbles and rolls for `defaultDuration` seconds, then the player gets up. No input movement, jump or crouch while down; the camera rides the body. Getting up is smooth (see Get up). Other players can grab the staggered body (RMB, see [grab.md](grab.md)) and drag, lift or throw it; while it is held the player cannot get up, after the last release it gets up after `recoverDelayAfterRelease`.

## Triggers
- Entering stagger plays `GameSfx.Stagger` on every copy (`PlayerStagger.Apply`, see [audio.md](audio.md)); heard on host and client in the 2026-12-24 LAN test.
- `IStaggerable.ServerStagger(Vector3 impulse, float duration)` (server only, impulse = velocity change, duration 0 = default). Any weapon calls this on `GetComponentInParent<IStaggerable>()`. Calling it again while down adds the impulse and extends the timer.
- `StaggerImpactDetector` (server, `OnCollisionEnter`): only a body flying INTO the target counts. speed = the other body's own pre-impact velocity along the contact normal (`relativeVelocity` + our velocity cached in FixedUpdate; zero for the kinematic server copy of a remote player). Staggers when speed >= `minPropSpeed` (3) AND mass x speed >= `momentumThreshold` (35), so walking/sprinting into resting or slowly moving props never does. A prop this player holds, or released/threw < `ownPropGrace` (0.5 s) ago, is ignored (`IHandledProp`, implemented by `Grabbable`); one swung by someone else counts. Ignores static/kinematic things, a standing player/dummy (walking into each other), anything while already down, and has a `cooldown` (1 s). Knock speed = momentum x `knockPerMomentum` clamped 3..9 m/s, direction away from the hitter plus `upBias`. A player's own held prop also never collides (Grab ignores those collisions).
- `SlamStagger` (`Features/SlamStagger`, server, FixedUpdate): for things moved by Transform / kinematic that raise no collision events (the swinging door). Same maths as the detector (momentum = `weight` x relative speed >= `momentumThreshold`, knock = momentum x `knockPerMomentum` clamped 3..9 m/s, `upBias`), speed = movement of its colliders between physics steps, overlap box per collider. Defaults: `weight` 60 kg, `momentumThreshold` 90, `retriggerDelay` 1.5 s. It ignores a target that is already down and a simulated (non-kinematic) Rigidbody on its own object: **rigidbody hits belong only to `StaggerImpactDetector`, so one hit never staggers twice** (thrown crates need no extra component). Remove: delete the folder, the door components and the builder's `SlamStagger` line + asmdef entry.

## Held item is knocked out
On ENTERING stagger (not on repeated hits) `ServerStagger` raises `PlayerContext.ServerKnockedBack(body velocity + impulse)`; HandItems throws the item in the hand (see [hand-items.md](hand-items.md)). Player does not reference HandItems. Pocket items stay.
The server copy is also `SetBlocked` while staggered (a remote owner's controller state does not block it), so server commands can refuse pick-ups. A grabbed prop is released by the owner's grabber when the state turns Ragdoll.

## Authority flow
```
server: ServerStagger -> _staggered = true (SyncVar), Apply(true)
  every copy (SyncVar hook, idempotent): NetworkTransform/NetworkRigidbody syncDirection = ServerToClient, ResetState() (buffers cleared)
    server  : rigidbody dynamic, constraints none, damping + friction material, velocity = owner's last reported one, impulse + spin; gravity added by PlayerStagger for a remote owner (host: the controller does it)
    owner   : rigidbody kinematic (Mirror does it), PlayerController.State = Ragdoll (blocks features, grabber drops)
    others  : kinematic, follow the server snapshots
server: timer ends AND nobody holds it AND recoverDelayAfterRelease passed -> _staggered = false
  every copy: direction back to ClientToServer, ResetState()
    owner : rigidbody dynamic again, State = Free (controller gets up), TargetEndStagger hands over the server's velocity only (the pose stays as shown: no jump)
    server: rigidbody kinematic again (follows the owner)
```
Direction is changed BEFORE the kinematic/authority changes. The SyncVar hook and the end RPC may arrive in either order (Apply is idempotent). On the host (owner = server) the same code runs once.
`PlayerController.DelayedDisableRagdoll` does not get a staggered player up (PlayerStagger does).

## Get up (`PlayerController`, owner only)
Every way out of Ragdoll (stagger end, ragdoll timer, WakeUp) goes through `BeginGetUp` when State becomes Free.
- Target = `Upright.Nearest(rotation)`: shortest arc that stands the body up, yaw only (exactly upside down: flips around the body's right axis). `_yaw` = that yaw, so the player faces where the body ends; pitch is kept.
- Body: `Quaternion.Slerp` with smoothstep over `getUpDuration` (0.6 s) around its pivot (lower capsule sphere), still dynamic; horizontal velocity and upward bounce are cancelled. Walking, jumping and step climb are blocked until upright; other actions are not.
- View: `LookRotation * Slerp(oldViewOffset, identity)`, so the first frame equals the old view, roll fades to 0 and the mouse works during the get-up.
- Remote copies just follow the synced transform. `StaggerDummy` uses the same `Upright.Nearest` (turns at `rightingSpeed`).

## Grab a staggered player
`PlayerStagger` implements `IGrabGate`: the player's `Grabbable` (builder-added, `manageBodyMode` off) is grabbable only while `_staggered`. Server checks it on every grab request, closes all holds when it turns false, and calls `ServerHeldChanged` so the timer waits. Players cannot grab themselves. Mass 70 kg vs 45 kg strength: one holder drags, two lift. Throwing works like any prop: a lone holder cannot throw, two throw together (see grab.md, Throwing).

## Tunables (defaults)
`PlayerStagger`: `defaultDuration` 3.5 s, `recoverDelayAfterRelease` 1.2 s, `tumbleSpin` 5 rad/s, `linearDamping` 0.4, `angularDamping` 0.6, `staggerFriction` 0.7 (the normal capsule is frictionless). `PlayerController.getUpDuration` 0.6 s. `StaggerImpactDetector`: `momentumThreshold` 35, `knockPerMomentum` 0.08, `minKnockSpeed` 3, `maxKnockSpeed` 9, `upBias` 0.35, `minPropSpeed` 3, `ownPropGrace` 0.5 s, `cooldown` 1 s, `duration` 0. Player `Grabbable.strengthMultiplier` 1. `StaggerDummy`: `defaultDuration` 3, `recoverDelayAfterRelease` 1, `rightingSpeed` 360 deg/s.

## Prefab setup
Player: `PlayerStagger` (needs `PlayerController`, Rigidbody and the body `NetworkTransform`/`NetworkRigidbody` on the same object), optional `StaggerImpactDetector`, `Grabbable` with `manageBodyMode` off, `PlayerGrabber.aimMask` including the Player layer. The test builder does all of it. Remove: delete `PlayerStagger`/detector/the player's `Grabbable` components and the files; the controller null-checks `PlayerStagger`.

## Verified live (host, Unity 6000.3, FPS test scene)
- `ServerStagger((5,3,0), 2)` on the host player: Ragdoll, `syncDirection` ServerToClient, spin up to 4.9 rad/s, tumbled ~2.5 m, back to Free after 2.0 s, rotation upright 0.5 s later. Holding W while down: no input movement; after getting up 4.2 m/s walking.
- 5 kg box at 10 m/s at a dummy: staggered (tumbled, stood up after ~3 s). 1 kg ball at 16 m/s (momentum 16): nothing.
- RMB on a standing dummy: refused. On a staggered dummy: held, stayed staggered for 5 s of holding (duration 2 s), released -> up after ~1.2 s.
- Impact rules: 20 walk/sprint runs into the resting 20 kg barrel and 120 kg block: 0 staggers (was 20/20). Carrying, turning, bumping, dropping/throwing the barrel on yourself: 0. Thrown: barrel 8 m/s 1, 5 kg box 12 m/s 1, 1 kg ball 16 m/s 0, barrel 4 m/s while running into it 1, 2 m/s 0.
- Get-up at 60 fps (back, face down, side, upside down, tilted): at most 8 deg and 0.18 m per frame (was 173 deg, 0.9 m), final roll 0, yaw = nearest upright.
- EditMode tests: all pass.

## Tested over LAN on one PC (Editor + build, both host directions)
Stagger by bat, held item knocked out, pocket kept, get-up, no view snap, grabbing a staggered player.

## Old ParrelSync checklist
1. Open `FPSTest` in the main editor (Host) and the ParrelSync clone (Client, address `localhost`), press Play in both.
2. In the host editor Game view run (or a temporary button): `Mirror.NetworkServer.connections` -> the client player's `PlayerStagger.ServerStagger(new Vector3(4,3,0), 0)`. Expect on the client: camera tumbles with the body, WASD does nothing, `syncDirection` ServerToClient, then gets up and walks with no snap.
3. Stagger the client player again and, as the host player, aim at the lying body and hold RMB: beam, body follows the hold point; hold 2 players (client cannot, it is down; use a third editor or the dummy) to lift. The client must stay down while held and get up ~1.2 s after release.
4. Check the host does NOT see the client body jitter at the stagger start/end (buffers reset) and the client's own view keeps the camera on the body.

## Known risks
- Remote-owner handoff uses `serverVelocity` (reported by the owner at its send rate), so the start velocity can lag slightly.
- Impact trigger depends on the server seeing `OnCollisionEnter` with the kinematic server copy of a remote player.
- A tumbling body hitting resting heavy props can re-stagger after the cooldown ends (only when not already down).
- Dummies live in their own asmdef because the Mirror weaver rejects cross-assembly writes to SyncVars in the FPSTest assembly.
