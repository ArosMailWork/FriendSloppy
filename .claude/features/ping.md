# Ping (Apex-style)

Module `Assets/FriendSloppy/Features/Ping/Runtime/`, asmdef `FriendSloppy.Features.Ping` (refs PlayerFeatures, Input, Features.Interact, Mirror,
Mirror.Components, TextMeshPro, UI). Nothing references it except the FPS test builder.

## Controls (action `Ping`: middle mouse / gamepad right stick press, rebindable)
| Input | Result |
|---|---|
| Tap | ping the aimed point; the type comes from what was hit |
| Double tap | the same point becomes a red **Danger** ping |
| Hold (>= 0.25 s) | radial wheel: Go here, Danger, Pick this up, Need help. Release = send; release in the centre = cancel |

Tap type: player -> `Player` (their name), pick-up item -> `Pick this up` (item name), other interactable -> `Use this` (name), anything else -> `Go here`.
Aiming at the sky / nothing: nothing happens (the wheel does not open either).
Works with full hands and while grabbing (never claims the hands lock), and while ragdolled/carried. Not while a menu or another input layer is active.
Replying to / acknowledging a ping does not exist (decided, do not add).

## Event order (`PlayerPing`)
1. Press: the aim (point, target, type) is captured. Nothing is shown yet. The camera still turns.
2. Release before 0.25 s: tap. If this press started within 0.3 s after the previous tap's release, send `Danger` at the **first** tap's point; else send the contextual ping.
3. Double tap = therefore two sends: the contextual one at once, then Danger at the same point. `PingHud` removes the same player's ping at an identical point, so Danger replaces it.
4. Still held at 0.25 s: the wheel opens (camera stops turning), no tap ping was ever sent. The wheel pings the point captured at press.
5. Menu / input layer change while held: cancelled; the later release is ignored (the receiver always forwards releases).

## Files
| File | Purpose |
|---|---|
| `PingTypes.cs` | The table of types (id, label, color, icon, lifetime, in wheel, shows target name). |
| `PingShapes.cs` | Icons drawn in code (no assets, no font glyphs). |
| `PlayerPing.cs` | `NetworkBehaviour` + `IPlayerFeature` on the player: input, aim ray, wheel selection, Command/Rpc. `static event PingShown(PingData)` (sound hook; no audio yet). |
| `PingHud.cs` | HUD canvas: pooled markers (disc + icon, title, distance, owner), screen-edge clamp + arrow, pop-in / fade, world beam, following targets, max 3 per player. |
| `PingWheelUI.cs` | The wheel. A compact copy of the emote wheel idea (not shared, so the modules stay independent). |

## Network flow
```
Owner: show locally at once -> CmdPing(typeId, point, target NetworkIdentity)
Server: known type, finite point, <= 110 m from the sender, rate limit (5 in a row, +2/s), target spawned and within 5 m of the point (else dropped)
        -> RpcPing (all clients except the owner) -> PingShown -> PingHud
```
The server keeps no list: each client applies the 3-per-player limit and lifetimes itself. Late joiners do not see old pings. A leaver's pings time out.
The owner applies the same rate limit before sending, so their screen matches the others'.

## Following and removal
A marker with a target follows it (point stored in the target's local space) and is removed when the target is destroyed, despawned, inactive (pocketed),
or is a pick-up item that stopped being interactable (picked into a hand). "Pick-up item" = `InteractableBase.PlaysPressAnimation == false`, so Ping does not reference HandItems.
An interactable with `PlaysPressAnimation == false` that is not an item would be treated as one.

## Player name
`IPlayerName` (PlayerFeatures; `PlayerProfile` implements it), else "Player <n>" (server gives the smallest free number). The test player has no `PlayerProfile`.

## Other wheels
Open wheels block mouse look (`PlayerContext.SetLookBlocked`); Ping and Emotes both refuse to open while look is already blocked, so only one is open.

## Add a type
Add an id constant and one entry to `PingTypes.All` (new icon = one method in `PingShapes`). `InWheel = true` puts it in the wheel. To send it from a tap, also set it in `PlayerPing.FindAim`.

## Tuning constants
`PlayerPing`: `MaxRange`, `ServerRangeSlack`, `MaxTargetOffset`, `HoldTime`, `DoubleTapTime`, `Burst`, `RefillPerSecond`; serialized `deadzone`, `maxRadius`.
`PingHud`: `MaxPerPlayer`, `PopTime`, `PopScale`, `FadeTime`, `BeamHeight`, `BeamWidth`, `BaseSize`, `EdgeMargin`. `PingTypes`: colors, lifetimes. `PingWheelUI`: sizes.

## Setup
`PlayerPing` on the player root (with `PlayerFeatureHost`). HUD canvas: `PingHud` (`container` = stretched full-screen child; fonts, beam material) and
`PingWheelUI` (`root` child, `centerText`, font). The test builder does it (`BuildPingHud`); re-run `Tools/FriendSloppy/Build FPS Test`.

## Remove
Delete `Features/Ping/`, the `PlayerPing` line, `BuildPingHud` + its call, the `using` in `FPSTestSceneBuilder` and the asmdef reference. `IPlayerName` may stay.

## Risks
- Not run in Unity when written (compiled with the Unity C# compiler only, without the Mirror weaver).
- The marker is not hidden behind walls on purpose; the world beam is.
- On a moving target, other clients may place the point slightly off (their copy lags the sender's).
- A double tap after moving the aim still puts Danger on the first point.
