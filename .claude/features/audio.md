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

## Game sounds (`GameSfx`)
`Audio/Runtime/GameSfx.cs`, FMOD only, local (callers already run on every client). `Play(name, position)` = 3D (full to 1.5 m, then -6 dB per doubling via `VoiceSpatial.Rolloff`; silent from `Ranges` in GameSfx: impacts 20 m, door/stagger 16, default 15, button/swing 12; all world sounds x `WorldVolume` 0.5; distance volume is set once at the start, FMOD only pans; FMOD bank events keep their own attenuation), `PlayUi(name)` = 2D, works while paused. At most 4 starts of one sound per 0.2 s. Every name in `GameSfx.Names` has an entry (volume + optional FMOD event) in `Audio/Resources/SoundLibrary.asset` and a wav `StreamingAssets/Sfx/<name>.wav`. No event = the wav; event missing / bank not loaded = the wav plus one warning. Wav volume follows Master (and `SFX` when that bus exists); an event follows its own bus routing. `GameSfx.Played` reports every start.

| Name | Plays when |
|---|---|
| `bat_swing` | a bat is swung |
| `bat_hit_player` / `bat_hit_object` | the bat hits a player / a prop |
| `stagger` | a player is staggered |
| `item_impact` | a loose prop or item hits something (louder when faster) |
| `wd_tab` | a wardrobe category tab is pressed |
| `wd_close` / `wd_open` | wardrobe doors shut / swing open (each tab or page press) |
| `wd_wear` / `wd_off` | an outfit item is put on / taken off |
| `shop_buy` / `shop_deny` | purchase done / refused (also: locked item in the wardrobe) |
| `shop_refresh` | the shop goods change (one deep thump) |
| `button_press` | E on a world button (shop, door button, paint colours) |
| `door_open` | a `Door` starts opening |
| `ui_hover` / `ui_click` | menu widgets (main menu, Esc menu, settings) |

### Replace a sound, no code
**A. Overwrite the wav** (keep the file name; mono, 16 bit; existing files peak at -6 dBFS):
1. Unity Project window: `Assets/StreamingAssets/Sfx/`.
2. In Explorer, copy your file over `<name>.wav`. Press Play, or rebuild. In a built game the same file is `FriendSloppy_Data/StreamingAssets/Sfx/<name>.wav` (restart the game, no rebuild).

**B. Use an FMOD event** (needs an FMOD Studio project with banks; this repo has none yet):
1. FMOD Studio: make a one-shot event (not looping; 3D spatialiser for world sounds, 2D for `ui_*`), assign it to a bank, File > Build.
2. Unity: FMOD > Edit Settings, set the Studio Project Path, then FMOD > Refresh Banks.
3. Project window: `Assets/FriendSloppy/Audio/Resources/SoundLibrary`, click it. Inspector: Entries, open the entry with the sound's name.
4. `Event Ref`: press the magnifier and pick the event. `Volume` 0..1 applies to it too. Empty it to go back to the wav.

The synthesized files (`shop_refresh`, `button_press`, `door_open`, `wd_open`, `ui_hover`, `ui_click`) come from `Audio/Tools~/make_sfx.py`; running it overwrites them.
Add a sound: constant + `Names` in `GameSfx`, a library entry, a wav (tests check all three). Menu widgets get their sounds from `UiKit` (`UI/Settings/UiSound`).
