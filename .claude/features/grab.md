# Grab (physics carry, co-op)

Standalone feature, folder `Assets/FriendSloppy/Features/Grab/Runtime/`, asmdef `FriendSloppy.Features.Grab`, namespace `FriendSloppy.Features.Grab`.
References: `FriendSloppy.PlayerFeatures`, `FriendSloppy.Input`, `Mirror`, `Mirror.Components`, `Unity.TextMeshPro`, `UnityEngine.UI` (HUD). Nothing references it. It does NOT reference Hands: the beam starts at an offset from the holder's `ViewPoint`.

## What it does
HOLD right mouse on a prop (aim from `ViewPoint`: the prop exactly under the crosshair wins, else a 0.25 m spherecast, so a dropped item lying just below the line of sight does not swallow the grab) = carry it, release = drop. While carrying: scroll = nearer/farther, HOLD Q = charge the throw (0..1 over `chargeTime`), release Q = throw (a tap = small throw). Several players can hold the SAME prop; each lifts up to `playerStrength` kg, so a 120 kg block needs 3 players (45 kg each). A prop heavier than the holders' total strength cannot be lifted (it drags/sags) and the HUD shows "Too heavy".

## Files
- `Grabbable.cs` (NetworkBehaviour on the prop; also `IHandledProp` so a carried or just-released prop never staggers its carrier, see [stagger.md](stagger.md)): holders SyncList, server simulation (spring forces), validation, throw, beams, ignore-collision with holders. Tunables below. C# events `Grabbed` / `Released` (all copies, held by anyone / by nobody).
- `PlayerGrabber.cs` (MonoBehaviour, `IPlayerFeature`): local input, aiming, state machine Idle/Pending/Holding, sends the hold target, charge + throw. `PlayerGrabber.Local` = local instance (HUD reads it).
- `GrabBeam.cs` (on a child object of the prop, one per holder, made/destroyed by `Grabbable` on every copy): energy beam, see below. Look = `Resources/GrabBeam.mat` + `Resources/GrabBeam.shader` (`FriendSloppy/GrabBeam`).
- `GrabHud.cs` (on the HUD canvas): "Too heavy" text, polls `PlayerGrabber.Local`.
- Throw charge UI: separate module, see [throw-charge-hud.md](throw-charge-hud.md). `PlayerGrabber` is one of its `IThrowCharge` sources.

## Controls
`InputEvents.OnGrabEvent` (Grab action: right mouse / gamepad left trigger; press = grab, release = drop), `OnThrowItemEvent` (Q: charge/throw, only while grabbing), `OnScrollEvent` (distance). Only while `InputLayer.Default`. Left mouse (`UseItem`) is NOT used by Grab any more (held items use it). Q ownership: while an Item is in the hand the inventory owns Q (and Grab cannot start: hands lock); while grabbing Grab owns the hands and the inventory has no item, see [hand-items.md](hand-items.md).

## Network flow (server-authoritative)
```
Holder client (PlayerGrabber)               Server (Grabbable)                              Everyone
RMB down: thin ray, then spherecast, TryClaimHands
 CmdRequestGrab(anchorLocal) ------------> checks: canBeGrabbed, maxHolders, not already holder,
                                           rate limit, one prop per player, player within maxGrabRange
                                           of the anchor, anchor on the prop, NaN reject
                                           -> holders.Add({playerNetId, anchorLocal})        SyncList -> beam + ignore-collision
while holding, ~sendRate Hz:
 CmdUpdateHold(targetWorld) (unreliable) -> sender is holder, finite, within maxGrabRange of the sender's player,
                                           min interval; stores the target
                                           FixedUpdate: per holder AddForceAtPosition at its anchor (see below)
 RMB up / blocked / hands taken / UI layer: CmdRelease() -> remove holder
 Q release: CmdThrow(direction, charge) -> remove holder, charge clamped 0..1, impulse (VelocityChange) along direction
Server alone: holder's player gone/disconnected, silent > 1.5 s, or grab point farther than breakDistance from its target (after breakGraceTime) -> holder removed.
Prop transform: NetworkTransformUnreliable ServerToClient; clients' Rigidbody is kinematic (server simulates always).
```
Simulation per holder (n holders): spring `k = (mass/n) * spring`, damping against the holder player's velocity (`IOwnerVelocity`: a remote holder's server copy is kinematic, so the owner-reported speed is used, capped at 12 m/s); the SPRING force is capped at `playerStrength * strengthMultiplier * 9.81` N, damping is added on top. Gravity stays on. Angular velocity damped and clamped. Throw speed = `Lerp(throwMinSpeed, throwMaxSpeed, charge) * clamp(strength*mult / mass, minThrowScale, 1)`.
`IsTooHeavy` / `LiftCapacity` = `mass > holders * playerStrength * strengthMultiplier`, computed on every copy from the SyncList.

## No statics for server state (domain reload is OFF)
Project Settings > Editor > Enter Play Mode Options disables domain reload (fast Play, keep it), so C# statics survive into the next Play session while `Time.time` restarts near 0 and netIds repeat. A static rate-limit table once made the server silently reject every grab in the second session. `Grabbable` therefore keeps NO static server state: the request rate limit is per prop instance, and "one prop per player" scans `NetworkServer.spawned`. Keep it that way; a static that is truly needed must be reset with `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.

## Tunables (defaults)
`Grabbable` (per prop): `canBeGrabbed` true, `maxGrabRange` 6 m, `maxHolders` 4, `holdDistanceOverride` 0, `playerStrength` 45 kg, `strengthMultiplier` 1, `spring` 80, `dampingRatio` 1, `maxAngularSpeed` 8, `angularDamping` 4, `breakDistance` 3.5 m, `breakGraceTime` 0.75 s, `throwMinSpeed` 3, `throwMaxSpeed` 16, `minThrowScale` 0.1, `beam` (`GrabBeam.Style`): see Beam.
`PlayerGrabber`: `grabRange` 4, `grabRadius` 0.25, `aimMask`, hold distance 1..3.5 m, `scrollStep` 0.35, `sendRate` 20 Hz, `chargeTime` 1.2 s, `regrabCooldown` 0.25, `requestTimeout` 2.

## Beam (`GrabBeam`)
Cubic Bezier hand -> anchor, 28 points, LineRenderer (Stretch uv). The two inner control points chase the straight line (1/3, 2/3) with `Vector3.SmoothDamp` (critically damped, frame-rate independent), pushed along the holder's view forward and sagged by load (`mass / LiftCapacity`), so turning the camera or a lagging prop bends the beam like a soft hose. Runs on every copy for every holder (staggered players included). Strain 0..1 (smoothed 0.2 s): 1 when `IsTooHeavy`, else grows when the anchor is pulled off the holder's aim ray (60%..100% of `breakDistance`; clients do not know the real target). Strain = noise jitter on the middle points, faster pulses, color toward `_WarnColor`.
`GrabBeam.Style` (per prop, field `beam` on Grabbable): `width` 0.03, `endWidthScale` 0.55, `originOffset` (0.25,-0.25,0.35), `sag` 0.08, `pull` 0.12, `handLag` 0.07 s, `objectLag` 0.16 s, `strainJitter` 0.05 m, `strainPulseBoost` 3. Constants in the script: 28 segments, jitter frequency.
Shader `FriendSloppy/GrabBeam` (URP unlit, additive, no ZWrite): `_Color`/`_WarnColor` (HDR), `_Intensity`, `_PulseSpeed` (base speed, read by the script), `_PulseCount`, `_PulseSharpness`, `_Strain` and `_Phase` (script-driven via MaterialPropertyBlock). Edit `Resources/GrabBeam.mat` to restyle every beam. The old `beamMaterial` field is gone (the test builder no longer makes `GrabBeam.mat`).

## Prefab setup
Prop: `NetworkIdentity`, `Rigidbody` (set mass), colliders, `NetworkTransformUnreliable` (syncDirection ServerToClient), `Grabbable`. Register scene/prefab as usual. Prop and level layers must be in `PlayerGrabber.aimMask`.
Player: `PlayerGrabber` on the player root or a child; needs `PlayerContext.ViewPoint` and the player `PlayerFeatureHost`. The Input action `Grab` must be wired to `PlayerInputReceiver.OnGrab` (the test builder wires every action automatically).
HUD: put `GrabHud` on a screen canvas (builder: `BuildGrabHud` text + `BuildThrowChargeHud` arc).

## Grabbing a staggered player
The player prefab has a `Grabbable` too (`manageBodyMode` off: the body's authority belongs to `PlayerStagger`). It is grabbable ONLY while staggered: `Grabbable.CanBeGrabbed` = `canBeGrabbed` AND the optional `IGrabGate` (PlayerFeatures) on the same object (`PlayerStagger.CanBeGrabbed` = staggered, same on every copy). The server refuses requests while the gate is closed, releases every holder when it closes, and tells the gate when the first holder arrives / last leaves (`ServerHeldChanged`: the player cannot get up while held). A player cannot grab itself. `PlayerGrabber` aims with a non-alloc spherecast and skips its own colliders, so its `aimMask` may include the Player layer (the test builder does). Player mass 70 kg vs `playerStrength` 45: one holder drags, two lift (`strengthMultiplier` on the player's Grabbable tunes it). Details: [stagger.md](stagger.md).

## Remove the feature
Delete `Assets/FriendSloppy/Features/Grab/`, remove `Grabbable`/`PlayerGrabber`/`GrabHud` components (they show as Missing). The `Grab` input action and `OnGrabEvent` may stay (unused).

## Known risks
- Grabbing a REAL staggered player (two machines) was not tested live, see [stagger.md](stagger.md) for the ParrelSync steps.
- Host-only was tested live; multi-player lifting (2-3 holders) must be tried with ParrelSync.
- Holder lag: the target is sent at `sendRate` over an unreliable channel; the server keeps the last one (silence > 1.5 s drops the holder).
- A late server grant after the client gave up is released by the safety net in `PlayerGrabber.Update`.
- The holder player's collisions with the prop are ignored on every copy while held (reconciled each LateUpdate from the SyncList).
- `HandBall` (Item) stays kinematic after an inventory throw in the test scene (seen live; HandItems is untouched by this change).
