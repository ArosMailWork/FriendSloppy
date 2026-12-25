# Instruments (giant floor piano, big harp)

Feature folder `Assets/FriendSloppy/Features/Instruments/`, asmdef `FriendSloppy.Features.Instruments` (refs Audio, Features.Interact, FMODUnity, Mirror).
Piano: E on a key or walk onto it. Harp: E only (aim at a string).

| File | Purpose |
|---|---|
| `Runtime/Instrument` | One `NetworkBehaviour` + `IInteractable` for both: note list, play surface (the root's BoxCollider), stepping, hover tint, dip / string swing + glow, networking. |
| `Runtime/InstrumentMaths` | Pure: piano / harp layouts, pitch, note under a point, step retrigger, `NoteRateLimiter`, synth (harmonics / Karplus-Strong), distance rolloff. |
| `Runtime/InstrumentAudio` | FMOD playback of synthesized samples (one per note, made on first use), SFX + Master volume, 24 voices. |
| `Samples/FPSTest/Editor/InstrumentsBuilder` | `BuildPiano(pos, rot)`, `BuildHarp(pos, rot)`; size constants at the top. |

## Behaviour
- The key/string is computed from the camera ray (E) or the player's feet (collider bottom centre; the transform is 0.4 m higher), so there is one collider and one `NetworkIdentity` per instrument, no component per key.
- Standing still does not repeat; leaving a key and coming back does. 4 cm edge margin against flicker.
- Network: local play at once -> `CmdPlay(byte)` -> server checks range (6 m) and rate (12/s, burst 8, per player per instrument) -> `TargetRpc` to every ready connection except the sender. No server statics.
- Sound: volume 0.35, full to 1.5 m, -6 dB per doubling, silent at 20 m (set when the note starts).
- Switch off: disable the `Instrument` component (or do not build it). Remove: delete the feature folder, `InstrumentsBuilder` and its asmdef line.

## Footprints (builder defaults, x * z)
- Piano 7.6 x 2.1 m, keys 5 cm high (black 9 cm, no collider of their own). White key 0.5 x 2 m, C4..C6 (25 keys). Black keys at local +z.
- Harp 2.7 x 0.4 m, 2.6 m tall. 15 strings C3..C5, 0.14 m apart (red = C). Low strings at local -x.

## Add an instrument
New layout function in `InstrumentMaths`, a value in `InstrumentSound` with its synth in `InstrumentAudio.TryLoad`, and a builder method calling `Instrument.Configure`.
