# Audio (`Assets/FriendSloppy/Audio/Runtime`)

Asmdef `FriendSloppy.Audio`, namespace `FriendSloppy.Audio`. References only `Mirror` and `FMODUnity`. No Odin, no FriendSloppy.Core.

## Files
| File | Role |
|---|---|
| `SFXManager` | Static FMOD one-shot helpers (`SFXOneShot`, `...WithParameters`, `...3DAttached`). The component is optional (keeps itself across scenes). |
| `SFXParams` | FMOD parameter name/value struct. |
| `SFXPhysicsObject` | Collision impact SFX for physics props. **Server-only detection** (see below). |
| `SFXLoopComponent` | Networked looping FMOD instance on an object (`LoopSFX`, `RpcLoopSFX`). |
| `FmodSoundManager` (+ `FmodSoundEntry`, `FmodParameterSetter`, `FmodParameterOverrides`) | Per-object named sound bank. One-shots fire-and-forget, loops tracked by name (`StopSound`, `SetParameter`). Local only. |
| `DynamicAudioManager` | Self-installing singleton (creates itself after the first scene load; Master falls back to the FMOD core master group when no banks are loaded): discovers all FMOD buses, `SetBusVolume/GetBusVolume/SetBusMute` by friendly name. |
| `SoundLibrary` | ScriptableObject name -> `EventReference`. Network id = stable FNV-1a hash of the name (`SoundLibrary.GetId`). |
| `NetworkAudio` | Server -> all clients sound broadcast + client-local play. `Library` getter. |
| `SoundId` (+ `Audio/Editor/SoundIdDrawer`) | Serializable library name with an Inspector dropdown; `SoundLibrary.Default` finds the library (NetworkAudio, else `Resources/SoundLibrary`). Used by [item-sounds](item-sounds.md). |

## Setup
1. Create a `SoundLibrary` (Create > FriendSloppy > Audio > Sound Library) and add `name -> event` entries. Server and clients must ship the same asset.
2. In the online scene add a GameObject with `NetworkIdentity` + `NetworkAudio`, assign the library. Must be a **scene object** (not spawned at runtime), only one per scene.
3. Optional: `DynamicAudioManager` on a first-scene object; `FmodSoundManager` on any object that owns named sounds.

## Network usage
```csharp
// Server only ([Server] methods): everybody (incl. host) hears it
NetworkAudio.Instance.PlayAt("door_slam", transform.position);
NetworkAudio.Instance.PlayOn(netIdentity, "hit_flesh");        // follows the object
NetworkAudio.Instance.PlayAt(eventRef, pos);                    // EventReference must exist in the library
// Local, nothing sent (UI sounds, prediction)
NetworkAudio.Instance.PlayLocal("ui_click", pos);
```
RPCs use `Channels.Unreliable` and carry only an `int` id (+ position / NetworkIdentity). Unknown ids log a warning and are skipped.

## SFXPhysicsObject decision (risk #5)
The former `CmdPlayHit/CmdPlayPlayerHit` were `[Server]`, not `[Command]`: client-detected hits were silently dropped.
Chosen fix: **server-authoritative**. World props are simulated by the server (Smooth Sync `transformSource = Server`); remote clients only receive interpolated transforms, so their local collisions are unreliable and would double-trigger. Methods were renamed `ServerPlayHit/ServerPlayPlayerHit`, collision callbacks return early when `!isServer`, and the ClientRpcs are unreliable. A client-to-server `[Command]` was rejected: it would give clients a way to spam sounds / fake magnitudes and still needs the server to re-validate. Consequence: with no running server (offline, not spawned) props are silent.

## Notes
- `FmodSoundEntry.StopOnDestroy` is now honored (false = release only; do not disable for loops).
- `SFXLoopComponent.CmdLoopSFX` is still `requiresAuthority = false` with no caller (pre-existing; any client can toggle a loop).
- The SkyMail Odin drawers/inspector tools (`SpellTechFmodUtils`, drawers) were not ported; `FmodEventTrigger` dropped (empty).

## Settings seam
`DynamicAudioManager.BusesReady`, event `BusesDiscovered` (raised after discovery reset all buses to 1) and `BusNames`; the Settings module registers one volume slider per bus and re-applies saved volumes there ([settings.md](settings.md)).

## Placeholder game sounds (`GameSfx`)
`Audio/Runtime/GameSfx.cs`: WAV files in `StreamingAssets/Sfx` played 3D through FMOD core, local only (callers already run on every client). No FMOD events or library needed. Sounds: `bat_swing`, `bat_hit_player`, `bat_hit_object`, `stagger`, `item_impact`. Replace a sound = overwrite its file; add one = a constant + a row in `Table`. Full volume to 2 m, silent from 30 m, at most 4 starts of one sound per 0.2 s. Uses the `SFX` bus volume only if that bus exists, plays on the master group. Tests: `Audio/Tests`.
