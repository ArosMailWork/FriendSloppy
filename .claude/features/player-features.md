# Player features (glue module) + first-person controller

Module `Assets/FriendSloppy/PlayerFeatures/Runtime/`, asmdef `FriendSloppy.PlayerFeatures` (references only `Mirror`).
Player, App and every `Features/*` module reference it; it references nothing but Mirror.

```mermaid
graph LR
  PlayerFeatures --> Player
  PlayerFeatures --> App
  Player --> App
```

## Architecture
- `IPlayerFeature { Init(PlayerContext); Shutdown(); }`: a feature is a component on the player prefab (root or child).
- `PlayerFeatureHost` (NetworkBehaviour, player root): builds `Context`, finds all features (`GetComponentsInChildren<IPlayerFeature>(true)`),
  calls `Init` once per copy and `Shutdown` once. `Register(feature)` adds a runtime feature (Init immediately if started).
  Static `LocalPlayerReady(host)` fires after the local player's features were initialised. `SetViewCamera(camera)` is called by
  `LocalPlayerBinder`.
- `PlayerController` (Player module) is a plain first-person controller. It only uses the host for the ViewPoint, the local camera,
  `SetBlocked(this, ...)` (ragdoll/locked = blocked), `SpeedMultiplier` and `RaiseServerKnockedBack`. It exposes `StateChanged` for optional add-ons.
- Remove a feature = delete its component/folder; controller untouched. Disable the component = feature off (the feature itself must
  honour `enabled`).

## PlayerContext API
`Root`, `Identity`, `IsLocal`, `IsServer`, `ViewPoint` (all copies, pitch+yaw applied), `Body` (may be null), `ViewCamera` (local only, else null),
`event ViewCameraChanged(Camera)`, `HandsOwner`, `HandsBusy`, `TryClaimHands(owner)`, `ReleaseHands(owner)`, `event HandsChanged(object)`,
`IsActionBlocked`, `SetBlocked(source, bool)`, `event BlockedChanged(bool)`, `IsLookBlocked` + `SetLookBlocked(source, bool)` (camera does not turn while any source blocks; cursor/movement unaffected; `PlayerController.OnAim` reads it; used by the emote wheel), `SpeedMultiplier` + `SetSpeedMultiplier(source, mult)` (product of all sources, read by the controller; 1 removes), `event ServerKnockedBack(Vector3)` + `RaiseServerKnockedBack` (server, raised by the controller), `Get<T>()` (root + children, inactive too, null if absent).

`PlayerContext.SetMoveFade` (math in `MoveFade`) fades movement in one horizontal direction, `SetSprintBlocked` / `SetJumpMultiplier` limit sprint and jump (heavy loads); `IRoomResettable.ServerOnRoomReset()` is called before a room reset.
Also in this module: `OwnerViewHider` (hides listed roots from the owner's first-person camera only), `IHandTint`, `IStaggerable` (server-side "knock this into a tumbling ragdoll", implemented by `PlayerStagger`, see [stagger.md](stagger.md)), `IGrabGate` (optional condition a component next to a `Grabbable` gives, e.g. "only while staggered"), `IHandledProp` ("does/did this player carry you?", implemented by `Grabbable`), `Upright.Nearest` (get-up rotation), `ISwapTarget` (non-player thing the swap stone can trade places with, [magic-stones.md](magic-stones.md)), `IPlayerName` (player supplies a display name; `PlayerProfile` implements it, [ping.md](ping.md) reads it), `IHandTint` (player supplies a hand colour; `PlayerProfile` implements it, HandItems reads it).

## Init timing
`OnStartClient` -> Init (so `IsLocal` is known). `OnStartServer` -> Init only when no client is active (dedicated server); on a host the
client path inits, and a guard makes it happen once. `OnStopClient/OnStopServer` -> Shutdown once. Read `InputEvents` only if `context.IsLocal`.

## Hands lock and blockers
- Only one feature holds the hands: `if (!ctx.TryClaimHands(this)) return;` ... `ctx.ReleaseHands(this);`. Owner is any object (use `this`).
- Blockers: `ctx.SetBlocked(this, true)`; blocked while any source blocks. Features check `ctx.IsActionBlocked` before starting an action.

## Writing a feature (sample)
```csharp
public class WaveFeature : MonoBehaviour, IPlayerFeature
{
    private PlayerContext _ctx;
    public void Init(PlayerContext context)
    {
        _ctx = context;
        if (_ctx.IsLocal) InputEvents.OnPingEvent += OnPing;
    }
    public void Shutdown() { if (_ctx.IsLocal) InputEvents.OnPingEvent -= OnPing; }
    private void OnPing()
    {
        if (!enabled || _ctx.IsActionBlocked || !_ctx.TryClaimHands(this)) return;
        // ... do the thing using _ctx.ViewPoint / _ctx.ViewCamera ...
        _ctx.ReleaseHands(this);
    }
}
```
(Commands/RPCs need a `NetworkBehaviour`: derive from it instead of MonoBehaviour.)

## First-person controller (`PlayerController`)
- Local player simulates (rigidbody), server writes SyncVars, owner reports via Commands (as before). `FixedUpdate` runs for the owner only.
- Look: `InputEvents.OnAimEvent` delta * `lookSensitivity`; yaw -> body (`MoveRotation` in FixedUpdate, Free state only), pitch -> `ViewPoint`
  (clamped by `pitchLimit`). Pitch is reported with `CmdSendPitch` every `pitchSendInterval` into SyncVar `_syncedPitch`; non-owner copies slerp
  `ViewPoint` to it. Remote body yaw still relies on the body's transform sync (SmoothSync/NetworkTransform on the prefab).
- Camera: in `LateUpdate` the local camera (`context.ViewCamera`) is set to `ViewPoint` position + rotation (no lag). In Free state `ViewPoint`
  world rotation is set from the exact look yaw/pitch; in ragdoll/locked it rides with the body.
- Cursor: locked+hidden while `InputEvents.ActiveLayer` is Default/SpawnBox (`lockCursorWhilePlaying`), released otherwise and on stop.
- Ragdoll/roll/lock/wake-up/knockback stay in the controller (shared `State`). Blocked = State != Free.
- Stagger: `PlayerStagger` (root, same module) puts the body in the Ragdoll state for a few seconds with the SERVER simulating it; the controller only checks `IsStaggered` (no input move/jump/crouch, the plain ragdoll timer does not get the player up).
- Get up: leaving Ragdoll turns body and view upright over `getUpDuration` (nearest upright, quaternion Slerp); no walk/jump until done. See [stagger.md](stagger.md).
- `PlayerHead` was removed (look is in the controller). `PlayerController.ViewPoint` replaces `head.transform`.

## Prefab setup
1. Player root: add `PlayerFeatureHost` (auto-added by `PlayerController`'s RequireComponent). Set `View Point` (eye child) and `Body`.
2. Remove the old `PlayerHead` component from the head child (script deleted) and clear `PlayerController.head` leftovers.
3. Add feature components (anything implementing `IPlayerFeature`) to the root or children.
4. Camera: `LocalPlayerBinder` passes `LocalManager.mainCamera` to the host on bind and when the camera is replaced.

## Features using the glue
See [emotes.md](emotes.md), [interact.md](interact.md), [hand-items.md](hand-items.md), [grab.md](grab.md). Hands lock: HandItems claims it while an item is held; Grab needs it free.

## LookSettings
`FriendSloppy.PlayerFeatures.LookSettings` (static: `Sensitivity` multiplier, `InvertY`, `Fov` (0 = leave camera), event `Changed`). `PlayerController` multiplies `lookSensitivity`, flips pitch and sets the view camera FOV from it; written by the Settings module ([settings.md](settings.md)).

## Crouch on other machines
`PlayerController` syncs crouch (`_syncedCrouch`) and eases one value on every copy: `ViewPoint` height (so hands, held item and the server's hit / throw origin follow) and `PlayerCrouchBody.SetDrop` (capsule collider + body mesh, feet stay; see [cosmetics.md](cosmetics.md#crouching) for the outfit). The owner stays crouched under a low ceiling (`HasRoomToStand`: ignores itself, its held / carried things and triggers) and the shape is frozen while ragdoll / staggered / Locked.
