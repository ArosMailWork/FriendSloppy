# Grab (physics carry, co-op)

Standalone feature, folder `Assets/FriendSloppy/Features/Grab/Runtime/`, asmdef `FriendSloppy.Features.Grab`, namespace `FriendSloppy.Features.Grab`.
References: `FriendSloppy.PlayerFeatures`, `FriendSloppy.Input`, `Mirror`, `Mirror.Components`, `Unity.TextMeshPro`, `UnityEngine.UI` (HUD). Nothing references it. It does NOT reference Hands: the beam starts at an offset from the holder's `ViewPoint`.

## What it does
HOLD right mouse on a prop (aim from `ViewPoint`: the prop exactly under the crosshair wins, else a 0.25 m spherecast, so a dropped item lying just below the line of sight does not swallow the grab) = carry it, release = drop. The prop is held at one fixed distance in front of the view (`holdDistance` 2 m, or the prop's `holdDistanceOverride`); the player cannot change it and scroll does nothing while grabbing (the inventory ignores it too: hands lock). A prop too big for that is held farther: at least its bounds half diagonal + `holdClearance`, up to `maxHoldDistance` (`CarryRules.HoldDistance`). While carrying: HOLD Q = charge the throw (0..1 over `chargeTime`), release Q = throw (a tap = small throw; weight and number of holders decide whether it flies, see Throwing). Several players can hold the SAME prop; each lifts up to `playerStrength` kg, so a 120 kg block needs 3 players (45 kg each). A prop heavier than the holders' total strength is dragged along the floor (see Weight).

## Weight (heavy props)
Heavier = slower, never stuck. share = mass / holders.
- Speed curve (`CarryRules.SpeedMultiplier`): 1 up to 5 kg, then `1 / (1 + ((share - 5) / 34)^1.25)`, never below 0.18: 15 kg 0.82, 45 kg 0.45, 60 kg 0.36, 110 kg 0.20, 120 kg+ 0.18. Walk, sprint and crouch are all scaled.
- Holder (`PlayerGrabber`, holder's machine, `slowByLoad`): the factor follows a change in `speedBlendSeconds` (0.2 s), release frees at once. Dragged (share above the holder strength, 45 kg): no sprint, jump x `heavyJumpMultiplier`.
- Holder fade (share above 5 kg): when the player is more than 0.8 m farther from the grab point than at grab time, walking AWAY from it fades to zero at 1.6 m (`CarryRules.AwayAllowed`, `PlayerContext.SetMoveFade`). Back and sideways stay free.
- Lifted and loaded: the pull target moves at most `holderWalkSpeed * speed * liftFollowFactor`, so a turned view does not whip the prop. A helper joining or leaving restarts it from the prop's place.
- Dragged (`Grabbable.ServerDrag`): no springs; the server sets the horizontal velocity toward the hold points (cap `holderWalkSpeed * speed * dragCatchUp`), along the ground normal on ramps, gravity on, obstacles up to `stepHeight` climbed, kept nearly upright, yaw toward the holders at `dragTurnRate * speed`. The hold breaks only when a holder is `maxGrabRange` away from the grab point, never for lagging.
- Carried players and NPCs keep their feel (`BodySpeedMultiplier`, strength 360: a few percent; no fade, drag or throw scaling).

## Carry with E (staggered players/dummies)
`PlayerGrabber.carryWithInteract`: Interact on a body within `carryRange` (3 m) sends `CmdRequestCarry`; it is held at `carryOffset` (0.45, -0.35, 1.1 from the eyes, yaw only) with no button held. E again = put down, hold/release Q = throw. RMB is ignored meanwhile. Exclusive (`CarryRules.CanJoin`): refused while anybody holds the body, and nobody can join. Same server simulation, get-up and release rules as a grab.

The mana value label of a looked-at or dragged prop belongs to Ritual (`ManaPropHud`, reads `PlayerGrabber.Local.HeldProp` and `TryAim(range, out hit)`, the same aim as grabbing, see [ritual.md](ritual.md)); Grab does not depend on it.

## Room reset
`Grabbable` implements `IRoomResettable`: `ServerOnRoomReset()` releases every holder.

## Files
- `CarryRules.cs`: pure weight/carry rules, tests in `Tests/Editor/CarryRulesTests.cs`.
- `Grabbable.cs` (NetworkBehaviour on the prop; also `IHandledProp` so a carried or just-released prop never staggers its carrier, see [stagger.md](stagger.md)): holders SyncList, server simulation (spring forces), validation, throw, beams, ignore-collision with holders. Tunables below. C# events `Grabbed` / `Released` (all copies, held by anyone / by nobody).
- `ThrowVote.cs`: pure logic of the joint throw (window, strength check, averaging); tests in `Features/Grab/Tests/Editor/ThrowVoteTests.cs` (asmdef `FriendSloppy.Features.Grab.Tests`).
- `PlayerGrabber.cs` (MonoBehaviour, `IPlayerFeature`): local input, aiming, state machine Idle/Pending/Holding, sends the hold target, charge + throw. `PlayerGrabber.Local` = local instance (HUD reads it).
- `GrabBeam.cs` (on a child object of the prop, one per holder, made/destroyed by `Grabbable` on every copy): energy beam, see below. Look = `Resources/GrabBeam.mat` + `Resources/GrabBeam.shader` (`FriendSloppy/GrabBeam`).
- Throw charge UI: separate module, see [throw-charge-hud.md](throw-charge-hud.md). `PlayerGrabber` is one of its `IThrowCharge` sources.

## Controls
`InputEvents.OnGrabEvent` (Grab action: right mouse / gamepad left trigger; press = grab, release = drop), `OnThrowItemEvent` (Q: charge/throw, only while grabbing). Only while `InputLayer.Default`. Left mouse (`UseItem`) is NOT used by Grab any more (held items use it). Q ownership: while an Item is in the hand the inventory owns Q (and Grab cannot start: hands lock); while grabbing Grab owns the hands and the inventory has no item, see [hand-items.md](hand-items.md).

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
 RMB up: CmdRelease(keepVote: true); blocked / hands taken / UI layer: CmdRelease(false) -> remove holder
 Q release: CmdThrow(direction, charge) -> see Throwing; a failed vote answers the voter with TargetThrowFailed
Server alone: holder's player gone/disconnected, silent > 1.5 s, or grab point farther than breakDistance from its target (after breakGraceTime) -> holder removed.
Prop transform: NetworkTransformUnreliable ServerToClient; clients' Rigidbody is kinematic (server simulates always).
```
Simulation per holder (n holders): spring `k = (mass/n) * spring`, damping against the holder player's velocity (`IOwnerVelocity`: a remote holder's server copy is kinematic, so the owner-reported speed is used, capped at 12 m/s); the SPRING force is capped at `playerStrength * strengthMultiplier * 9.81` N, damping is added on top. Gravity stays on. Angular velocity damped and clamped.
`IsDragged` = `mass > holders * playerStrength * strengthMultiplier` (`LiftCapacity`), computed on every copy from the SyncList.

## Throwing (server decides)
Throw speed = `Lerp(throwMinSpeed, throwMaxSpeed, charge)` x the speed curve of the share (not for bodies), along the direction. A dragged prop only gets a short push (`pushSpeed`).
- **One holder**: thrown (or pushed) at once.
- **Several holders**: each Q release is a vote (look + charge). The first opens a `throwWindow` (0.5 s); it resolves when the window ends or every holder has voted. Only the VOTERS count: for a lifted prop `voters * strength >= mass`, else nothing happens; a dragged prop is pushed by any vote. Direction = average of the normalized looks, NOT re-normalized (diverging = weaker; shorter than 0.1 = fail). Charge = average. A successful throw releases ALL holders.
- Voter releases RMB during the window: stays a holder until it resolves, vote counts (pressing RMB again keeps the hold). Voter disconnects, is staggered, goes to a UI layer or is dropped by the break distance: vote lost. One vote per holder per window.
- Client (`PlayerGrabber`): with 2+ holders it stays Holding after release and the charge arc stays at the voted charge until the prop is thrown or the server says it failed (fallback timeout window + 1 s).

## No statics for server state (domain reload is OFF)
Project Settings > Editor > Enter Play Mode Options disables domain reload (fast Play, keep it), so C# statics survive into the next Play session while `Time.time` restarts near 0 and netIds repeat. A static rate-limit table once made the server silently reject every grab in the second session. `Grabbable` therefore keeps NO static server state: the request rate limit is per prop instance, and "one prop per player" scans `NetworkServer.spawned`. Keep it that way; a static that is truly needed must be reset with `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.

## Tunables (defaults)
`Grabbable` (per prop): `canBeGrabbed` true, `maxGrabRange` 6 m, `maxHolders` 4, `holdDistanceOverride` 0, `playerStrength` 45 kg, `strengthMultiplier` 1, `spring` 80, `dampingRatio` 1, `maxAngularSpeed` 8, `angularDamping` 4, `calmHeldBody` true (players/dummies: `bodyMaxAngularSpeed` 2.5, `bodyAngularDamping` 10), `breakDistance` 3.5 m, `breakGraceTime` 0.75 s, `throwMinSpeed` 3, `throwMaxSpeed` 16, `throwWindow` 0.5 s, `holderWalkSpeed` 5, `liftFollowFactor` 2, `dragCatchUp` 1.25, `dragGain` 5, `dragAcceleration` 8, `dragTurnRate` 4, `uprightGain` 6, `dragLeanDegrees` 6, `stepHeight` 0.2, `stepLiftSpeed` 1.5, `pushSpeed` 2, `beam` (`GrabBeam.Style`): see Beam.
`PlayerGrabber`: `grabRange` 4, `grabRadius` 0.25, `aimMask`, `holdDistance` 2 m, `holdClearance` 0.6 m, `maxHoldDistance` 3.5 m, `sendRate` 20 Hz, `chargeTime` 1.2 s, `slowByLoad` true, `heavyJumpMultiplier` 0.6, `speedBlendSeconds` 0.2, `regrabCooldown` 0.25, `requestTimeout` 2.

## Beam (`GrabBeam`)
Cubic Bezier hand -> anchor, 28 points, LineRenderer (Stretch uv). The two inner control points chase the straight line (1/3, 2/3) with `Vector3.SmoothDamp` (critically damped, frame-rate independent), pushed along the holder's view forward and sagged by load (`mass / LiftCapacity`), so turning the camera or a lagging prop bends the beam like a soft hose. Runs on every copy for every holder (staggered players included). Strain 0..1 (smoothed 0.2 s): 1 when `IsDragged`, else grows when the anchor is pulled off the holder's aim ray (60%..100% of `breakDistance`; clients do not know the real target). Strain = noise jitter on the middle points, faster pulses, color toward `_WarnColor`.
`GrabBeam.Style` (per prop, field `beam` on Grabbable): `width` 0.03, `endWidthScale` 0.55, `originOffset` (0.4,-0.3,0.7), `sag` 0.08, `pull` 0.12, `handLag` 0.07 s, `objectLag` 0.16 s, `strainJitter` 0.05 m, `strainPulseBoost` 3. Constants in the script: 28 segments, jitter frequency.
Shader `FriendSloppy/GrabBeam` (URP unlit, additive, no ZWrite): `_Color`/`_WarnColor` (HDR), `_Intensity`, `_PulseSpeed` (base speed, read by the script), `_PulseCount`, `_PulseSharpness`, `_Strain` and `_Phase` (script-driven via MaterialPropertyBlock). Edit `Resources/GrabBeam.mat` to restyle every beam. The old `beamMaterial` field is gone (the test builder no longer makes `GrabBeam.mat`).

## Prefab setup
Prop: `NetworkIdentity`, `Rigidbody` (set mass), colliders, `NetworkTransformUnreliable` (syncDirection ServerToClient), `Grabbable`. Register scene/prefab as usual. Prop and level layers must be in `PlayerGrabber.aimMask`.
Player: `PlayerGrabber` on the player root or a child; needs `PlayerContext.ViewPoint` and the player `PlayerFeatureHost`. The Input action `Grab` must be wired to `PlayerInputReceiver.OnGrab` (the test builder wires every action automatically).
HUD: only the throw charge arc (`BuildThrowChargeHud`).

## Grabbing a staggered player
One player alone carries and throws a staggered player/dummy (get-up rule: [stagger.md](stagger.md)). `PlayerGrabber` treats an `IStaggerable` target as a body: anchor = center of mass (not the aim hit), target raised by `bodyLift` (0.5 m), otherwise the long body drags on the floor and gets up. `Grabbable` releases and refuses a holder who is staggered. `PlayerController` ground, jump and step probes ignore the body the player is carrying (`IsSelfOrCarried`), so nobody can fly by standing on it.

The player prefab has a `Grabbable` too (`manageBodyMode` off: the body's authority belongs to `PlayerStagger`). It is grabbable ONLY while staggered: `Grabbable.CanBeGrabbed` = `canBeGrabbed` AND the optional `IGrabGate` (PlayerFeatures) on the same object (`PlayerStagger.CanBeGrabbed` = staggered, same on every copy). The server refuses requests while the gate is closed, releases every holder when it closes, and tells the gate when the first holder arrives / last leaves (`ServerHeldChanged`: the player cannot get up while held). A player cannot grab itself. `PlayerGrabber` aims with a non-alloc spherecast and skips its own colliders, so its `aimMask` may include the Player layer (the test builder does). `strengthMultiplier` 8 on the player's and dummy's Grabbable lets one holder lift and throw them; heavy props keep the 45 kg per holder rule. Details: [stagger.md](stagger.md).

## Remove the feature
Delete `Assets/FriendSloppy/Features/Grab/`, remove `Grabbable`/`PlayerGrabber` components (they show as Missing). The `Grab` input action and `OnGrabEvent` may stay (unused).

## Known risks
- Carrying a REAL staggered player was tested with two batch-mode players on one PC, not by hand: the feel (swing, camera, beam) is not judged.
- Three holders (120 kg block) were never tried with three real players: unit tests only.
- While a released voter is still pending (max 0.5 s) the one-prop rule still counts that hold: grabbing ANOTHER prop in that time is refused and the request times out after 2 s.
- Holder lag: the target is sent at `sendRate` over an unreliable channel; the server keeps the last one (silence > 1.5 s drops the holder).
- A late server grant after the client gave up is released by the safety net in `PlayerGrabber.Update`.
- The holder player's collisions with the prop are ignored on every copy while held (reconciled each LateUpdate from the SyncList).
- `HandBall` (Item) stays kinematic after an inventory throw in the test scene (seen live; HandItems is untouched by this change).
