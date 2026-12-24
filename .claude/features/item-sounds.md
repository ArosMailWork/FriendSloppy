# Item sounds (`Assets/FriendSloppy/Features/ItemSounds/Runtime`)

Asmdef `FriendSloppy.Features.ItemSounds`, namespace `FriendSloppy.Features.ItemSounds`. References HandItems + Audio (+ Mirror, FMODUnity). HandItems/Audio do not know it: removable.
Editor dropdown: `Audio/Editor/SoundIdDrawer.cs` (asmdef `FriendSloppy.Audio.Editor`).

## Setup in 3 steps
1. **Library**: create a `SoundLibrary` (Create > FriendSloppy > Audio > Sound Library), add `name -> FMOD event` rows, save it as `Assets/Resources/SoundLibrary.asset` (found automatically, no scene wiring) or assign it to the scene's `NetworkAudio`. Lookup order (`SoundLibrary.Default`): `NetworkAudio.Instance.Library` -> `Resources/SoundLibrary`.
2. **Item**: add `ItemSounds` to the item prefab (root, next to `Item`; `Item` is required).
3. **Pick sounds** in the Inspector dropdowns (each slot lists the library names, "(none)" = silent, red "(missing!)" = name no longer in the library). Done; everyone in the session hears it.

## Triggers (slots)
| Slot | When | Notes |
|---|---|---|
| `impact` | collision, server-detected | `minVelocity`..`maxVelocity` mapped to 0..1 and sent to FMOD parameter `intensityParameter` (default `Intensity`, empty = not sent); `impactCooldown`; ignored while held and 0.3 s after spawn |
| `pickup` / `drop` / `throwSound` | server events of `Item` | a throw plays only `throwSound` (the drop it causes is silent) |
| `usePress` / `useRelease` | holder presses / releases use (left mouse) | played locally on every client |
| `heldLoop` | item in a hand (not pocket) | starts on hand enter, stops on drop / throw / stash |
| `stateLoop` | `SetStateLoop(true)` | e.g. a machine humming while on |
Each slot has optional fixed FMOD `parameters` (name/value). No sound / missing id = silent; a name missing from the library logs ONE warning per name.

## API
```csharp
GetComponent<ItemSounds>().SetStateLoop(true);   // server only; synced to late joiners; stopped on destroy/disable
```

## Network flow
- One-shots: server event (Item.ServerPickedUp/Dropped/Thrown or the impact collision) -> `ItemSounds.RpcPlay(slot byte, intensity)` (unreliable) -> every client resolves the id from its own copy of the prefab + library and plays 3D attached to the item. Only 1 byte + 1 float travel; no `NetworkAudio` instance needed.
- Use: `Item.UseTriggered(bool)` fires on the holder immediately (no latency) and on other clients via the existing `RpcUseItem`: no extra network messages, no double play on the holder.
- Loops: `_heldLoopOn` / `_stateLoopOn` are SyncVars; the hook (and `OnStartClient`/`OnEnable`, and the host path in setters) calls an idempotent `RefreshLoops` that starts/stops a local FMOD instance attached to the item. Late joiners get the SyncVar state.
- Impact detection is server-only (same reasoning as `SFXPhysicsObject`, see audio.md). Works for Grab-carried props too (they are server-simulated bodies). Do not put `SFXPhysicsObject` on the same item.

## Item API additions (HandItems, no behaviour change)
`event ServerPickedUp / ServerDropped / ServerHandEntered / ServerHandExited (PlayerInventory)`, `event ServerThrown ()` (fires right before the drop it causes), `event UseTriggered (bool pressed)` (every client).

## Add a new trigger
Add a value to `Slot`, a `ItemSoundSlot` field and a case in `GetSlot`, subscribe to the server event in `OnStartServer` (or a new `Item` event) and call `ServerPlay(slot, 0)`.

## Remove the feature
Delete `Features/ItemSounds/` and the `ItemSounds` components on prefabs, remove the `FriendSloppy.Features.ItemSounds` reference + the `AddComponent` line in `FPSTestSceneBuilder`/its asmdef. Optional: delete the unused `Item` events and `Audio/Editor`, `SoundId`.

## Known notes
- Late join: `Item.ServerOnPlayerLateJoined` re-calls `ServerHandEnter` for every held item (pre-existing), so a pocketed item's held loop can start for that moment.
- FPSTest: no FMOD events exist in the project cache yet, so HandBall gets `ItemSounds` with empty slots (silent). Re-run the builder to add it to the scene file.

## Prop impact (`PropImpactSound`)
For any loose networked rigidbody, no `Item` or library needed: the server takes the speed along the contact normal, `ClientRpc` (unreliable), every client plays `GameSfx.ItemImpact` with volume and pitch by speed (silent below 1.5 m/s, full from 9, cooldown 0.2 s, quiet 0.5 s after spawn). Skipped while held, or when the object's `ItemSounds` has an impact sound of its own. On every prop, HandBall and Bat in FPSTest.
Tested 2026-12-24 over LAN: low drop 0.18, 3.5 m drop 0.73 volume; impacts started on the client too (checked by events, not by ear).
