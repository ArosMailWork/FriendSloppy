# Grab (physics carry)

Standalone feature, folder `Assets/FriendSloppy/Features/Grab/Runtime/`, asmdef `FriendSloppy.Features.Grab`, namespace `FriendSloppy.Features.Grab`.
References: `FriendSloppy.PlayerFeatures`, `FriendSloppy.Input`, `FriendSloppy.Networking` (only for the `ServerClientDisconnecting` event), `Mirror`, `Mirror.Components`. Nothing references it.

## What it does
Hold left mouse on a prop (spherecast from `ViewPoint`) -> it floats in front of the camera on a spring. Heavy props (mass > `referenceMass`) get a weaker spring: they lag and sag. Scroll = nearer/farther, release mouse = drop, Throw key = throw (weaker for heavy props). Auto-drop when the prop is farther than `breakDistance` from the hold point (after a grace time), when the hands are claimed by something else, when the player is blocked, when the input layer leaves Default, on Shutdown.

## Files
- `Grabbable.cs` (NetworkBehaviour on the prop): rules + authority + kinematic switching. Tunables: `canBeGrabbed`, `maxGrabRange`, `maxReleaseDrift`, `maxReleaseSpeed`, `holdDistanceOverride`, `carryStrength`. C# events `Grabbed` / `Released` (all copies) for SFX.
- `PlayerGrabber.cs` (MonoBehaviour, `IPlayerFeature` on the player): input, aiming, spring in FixedUpdate, throw, ignore collisions prop<->player while held, gizmo of the hold point (select the player). Tunables are serialized fields with tooltips.

## Controls
`InputEvents.OnUseItemEvent` (left mouse, grab on press / drop on release), `OnThrowItemEvent` (throw), `OnScrollEvent` (distance). Only while `InputLayer.Default`. Note: the item-use system also listens to UseItem; block it with `context.HandsBusy` (the grabber claims the hands).

## Network flow
```
Local player (PlayerGrabber)                 Server (Grabbable)                      Other clients
mouse down: spherecast, TryClaimHands
 CmdRequestGrab (requiresAuthority=false) -> checks: canBeGrabbed, free, sender has player,
                                              within maxGrabRange, sender holds nothing else
                                              AssignClientAuthority(sender), holderNetId=player netId
 <- ChangeOwner (isOwned, OnStartAuthority)                                         <- SyncVar holderNetId (hook)
 BeginHold: body simulated here                server copy kinematic, NetworkTransform  kinematic, interpolate
 FixedUpdate spring force                      receives ClientToServer snapshots ->     snapshots from server
mouse up / throw / break distance:
 CmdRelease(pos,rot,vel,angVel) ------------> holder only; RemoveClientAuthority, holderNetId=0,
                                              validate (NaN, drift, speed clamp), apply, simulate on server
Holder player despawned (server Update poll) or client disconnecting (FriendSloppyNetworkManager.ServerClientDisconnecting,
 raised BEFORE Mirror destroys the connection's owned objects) -> server releases the prop, it keeps living.
```

## Authority + kinematic table (every copy runs `Grabbable.ApplyHolderState`)
| Situation | Who simulates | Rigidbody | NetworkTransform syncDirection |
|---|---|---|---|
| Free | Server (host included) | server: non-kinematic; clients: kinematic | ServerToClient (server broadcasts) |
| Held by remote client | Holder client | holder: non-kinematic + Interpolate; server and others: kinematic | ClientToServer |
| Held by host player | Host | host: non-kinematic (isOwned); remote clients: kinematic | ClientToServer |
Rule: `simulating = isOwned || (holderNetId == 0 && isServer)`; `held = holderNetId != 0 || isOwned`. NetworkTransform only broadcasts from the server with ServerToClient (or a host with authority), so `syncDirection` is flipped at runtime on all copies; the server sets ClientToServer BEFORE `AssignClientAuthority` so NetworkTransform resets its buffers.

## Prefab setup
Prop: `NetworkIdentity`, `Rigidbody` (set mass), colliders, `NetworkTransformUnreliable` (any syncDirection, it is overwritten at runtime; keep Unreliable, Reliable is untested), `Grabbable`. Register the prefab in NetworkManager spawnable prefabs. Prop and level layers must be included in `PlayerGrabber.aimMask`.
Player: add `PlayerGrabber` on the player root or a child (the PlayerFeatures module finds `IPlayerFeature` and calls `Init`). Needs `PlayerContext.ViewPoint`, and the player must have a NetworkIdentity owned by the connection (`sender.identity`).

## Remove the feature
Delete `Assets/FriendSloppy/Features/Grab/`, remove `Grabbable`/`PlayerGrabber` components from prefabs (they show as Missing). Optional: `FriendSloppyNetworkManager.ServerClientDisconnecting` is then unused (harmless).

## Known risks
- Two players grabbing in the same frame: first Command wins, the second is rejected silently (the loser times out after `requestTimeout`).
- A grant arriving after the player gave up is dropped by a safety net in `PlayerGrabber.Update`.
- Cheating limits: server checks range, release drift and speed; the holder still has authority over the prop position while held (that is the trade-off of client authority).
- Rigidbody `interpolation` is switched at runtime (Interpolate while simulating, None otherwise).
