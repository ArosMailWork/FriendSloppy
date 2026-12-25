# Voice chat (UniVoice over Mirror, played through FMOD)

**Standalone module `Assets/ProximityVoice/`**, exportable as a `.unitypackage` for any project with Mirror and FMOD (user guide: its `README.md`, Vietnamese).

**RULE: module code must never reference FriendSloppy** (no `using`, asmdef reference or name in `.cs`/`.asmdef`; Export refuses). The game plugs in through public seams such as `VoiceHudIcon.KeyLabel`.

| Folder | Content (asmdef) |
|---|---|
| `Runtime/` | voice itself (`ProximityVoice`, namespace `ProximityVoice`) |
| `Plugins/` | native DLLs and licences |
| `Icons/` | HUD and overhead mic (`ProximityVoice.Icons`) |
| `Demo/` | walkable demo, scene built by `Tools/Proximity Voice/Create Demo Scene` (`ProximityVoice.Demo`) |
| `Tests/Editor/` | tests of the module (`ProximityVoice.Tests`); tests needing game settings stay in `Settings/Tests/Editor` |
| `Editor/` | Setup window, export, manifest merge; references none of UniVoice/Mirror/FMOD (`ProximityVoice.Editor`) |
Depends on: **UniVoice 4.12.0** (MIT, `com.adrenak.univoice`, UPM via scoped registry; pulls UniMic 3.4.0, Concentus-Unity 1.0.1, BRW 1.2.0), Mirror 96 (source in `Assets/Mirror`), FMOD for Unity.
UniVoice does networking and per-peer routing. This module does capture, clean-up, Opus, the jitter buffer, FMOD playback and the setup/API.

## Architecture

```mermaid
flowchart LR
  MIC[Microphone.Start<br/>VoiceMicInput] --> CH[VoiceCaptureChain<br/>mono, 48 kHz, high-pass, echo canceller,<br/>RNNoise, gentle auto gain,<br/>trim, limiter]
  CH --> TALK[TalkFilter<br/>empties frames while closed]
  TALK --> GATE[LevelGateFilter<br/>open mic only]
  GATE --> PROBE[SpeakingProbeFilter] --> ENC[VoiceCodec.EncodeFilter<br/>Opus 64 kbit/s + FEC]
  ENC -- Mirror unreliable, server relays --> OUT[FmodVoiceOutput.Feed<br/>one per peer]
  OUT --> JB[VoiceJitterBuffer<br/>reorder, decode, conceal, limit]
  JB -- FMOD thread --> STREAM[2D mono stream<br/>pan + distance: VoiceSpatial]
  STREAM --> GRP[ChannelGroup 'Voice'<br/>FMOD limiter -1 dB]
```

Peer id = Mirror `connectionId` (UniVoice's `IAudioClient<int>`; host = 0).
`VoiceChatManager.Update` ticks every `FmodVoiceOutput`: looks up the `VoicePlayer` registered under that peer id and feeds position, volume, global/3D flag and FX preset into `FmodVoicePlayback`.

## Files

| File | Role |
|---|---|
| `VoiceChatManager` | Singleton. Creates `MirrorServer`, `MirrorClient`, `UniMicInput`, `ClientSession<int>` (with `FmodVoiceOutput.Factory`), filters. API: talk modes, mic level, mute, per-peer volume/mute, presets, mic device, speaking events |
| `TalkGate` | pure state: talk mode + voice key -> mic open? |
| `MicLevelMeter` | pure maths: processed samples -> smoothed 0..1 loudness (-58..-12 dB) |
| `LevelGate` / `LevelGateFilter` | open-mic gate: loudness >= threshold plus 500 ms hold; the filter runs one frame behind so word starts are kept |
| `VoiceMicInput` | UniVoice input: records with Unity (UniMic 3.4 loses half of a stereo mic and clicks each second), runs the chain, 20 ms frames |
| `TalkFilter` | first send filter: empties frames while the mic is closed (the session stays enabled), so the encoder can end the burst |
| `Dsp/` | `VoiceCaptureChain` + `HighPassFilter`, `Native/EchoCanceller` (WebRTC AEC3; reference from `VoiceReference`), `Native/RnNoise` (neural suppressor + voice score, -14 dB between words; `NoiseSuppressor` = FFT Wiener, used only when the library is missing), `AutoGain` (WebRTC AGC2 rules: target LUFS, -18..+30 dB, slow, rises only on speech, never lifts noise above -50 dBFS), `PeakLimiter` (5 ms look-ahead, 50 ms release, ceiling -1.5 dBFS sending / -0.4 receiving, no waveform bending), `Fft`. Constants at the top of each file |
| `Net/` | `VoiceCodec` (`IVoiceEncoder`/`IVoiceDecoder`: native `Native/LibOpus`, managed Concentus fallback; `EncodeFilter`: media clock that counts every mic frame sent or not, 5 silence frames after speech), `VoiceJitterBuffer` (40..240 ms delay, never under one FMOD read + 20 ms = about 62 ms, lost packet rebuilt from the next one by FEC, concealment with fade, speed 1 ± 0.5 % to follow the sender's clock, frame blending to play off a pile-up (hard drop only past 1 s), `Gain` for volume above 100 %, `PeakLimiter.ForReceive` as safety) |
| `VoiceSpatial` | pure distance and ear gains |
| `FmodVoiceOutput` | `IAudioOutput` (UniVoice) + nested `Factory : IAudioOutputFactory`. One per remote peer |
| `FmodVoicePlayback` | FMOD user stream per peer (2D; decode buffer = 2 mixer blocks, min 2048 samples, `StreamBufferSamples`; smaller than the mixer block = crackle, even with all voice options off), shared `Voice` group with limiter, applies `VoiceSpatial` every frame |
| `FmodVoicePlayback` | FMOD user stream per peer (2D), shared `Voice` group with limiter (your own monitored voice: group `OwnVoice`), applies `VoiceSpatial` every frame |
| `VoicePlayer` | `NetworkBehaviour` on the player prefab: server-set `voicePeerId` SyncVar, FX preset SyncVar, global flag, `CmdRequestFx` |
| `VoiceFxPreset` / `VoiceFxChain` | DSP preset ScriptableObject / applies DSPs to a channel |
| `VoiceSettings` | serialised settings (input mode, mic, gain trim, noise suppression, echo cancellation, auto volume, gate threshold, voice volume, mute self) |

## Packaging
- Version: `Editor/ModuleInfo.Version` (+ `CHANGELOG.md`). `Tools/Proximity Voice/Export Package` (batch: `-executeMethod ProximityVoice.EditorTools.PackageExporter.Export`) writes `Builds/ProximityVoice-<version>.unitypackage`, never overwrites, and updates `Editor/FileList.txt` (commit it): current `guid path` lines plus `- path` for removed files, which Setup lists for the user to delete.
- Define constraints: Runtime, Icons, Demo and Tests need `PROXIMITYVOICE_UNIVOICE` (asmdef `versionDefines` on `com.adrenak.univoice`) and `MIRROR` (added by Mirror), so a project missing them compiles without errors.
- FMOD defines no symbol: Export adds `PROXIMITYVOICE_FMOD` to the constraints of the packaged asmdefs only (restored afterwards), and Setup adds the symbol to the target project once it sees the `FMODUnity` assembly. FriendSloppy needs neither.
- Keep `.meta` GUIDs: updates and existing scenes link by them. A moved file keeps its old path in projects that update.

## Setup

1. Packages: `Packages/manifest.json` has the scoped registry `https://registry.npmjs.org` (scope `com.adrenak`) and `com.adrenak.univoice` `4.12.0`. Unity resolves it on the next editor start (do not hand-edit `packages-lock.json`).
2. Define symbol: UniVoice's Mirror classes are wrapped in `#if MIRROR`. Mirror's own `PreprocessorDefine` (editor script) adds `MIRROR` and `MIRROR_89_OR_NEWER..MIRROR_96_OR_NEWER`; they are already stored in `ProjectSettings` for Standalone. No extra symbol needed. (`UNIVOICE_NETWORK_MIRROR` / `UNIVOICE_MIRROR_NETWORK` appear only in UniVoice comments.)
3. Scene: a Mirror `NetworkManager` must exist. Add `VoiceChatManager` to the first scene (DontDestroyOnLoad by default; auto-created otherwise). It sets UniVoice up on the first frame where `NetworkManager.singleton != null`.
4. Add `VoicePlayer` to the **player prefab** (next to `NetworkIdentity`). Optional: `Voice Anchor` (head), min/max distance.
5. FMOD: the scene needs an `FMOD Studio Listener`; `RuntimeManager` must be initialised.
6. Voice key: set `VoiceChatManager.Instance.PushToTalkHeld` from input code (raw held state, in every mode).
7. Presets: `Create > Proximity Voice > Voice FX Preset`, list them in `VoiceChatManager.presets` (index 0 = no effect). Empty list = built-ins 0 Default, 1 Chipmunk, 2 Deep, 3 Radio, 4 Wobble, 5 Robot, 6 Drunk. **Every client needs the same order**, the index is what is synced.

## API

- `VoiceChatManager.Instance`: `Settings`, `IsReady`, `Session` / `Client` / `AudioServer` (raw UniVoice objects), `LocalPeerId`, `PushToTalkHeld`, `IsMicOpen`, `MicLevel`, `Settings.muteSelf`, `ApplyInputSettings()` (call after changing input mode), `SetMicrophoneDevice(name)`, `GetMicrophoneDevices()`, `SetPeerVolume/GetPeerVolume(peerId)` (local), `SetPeerMuted/IsPeerMuted(peerId)` (via UniVoice voice settings, server stops relaying; volume and mute are cleared when the peer leaves, ids get reused), `PeerIds`, `SpeakingChanged(peerId, bool)`, `IsLocalSpeaking`, `IsPeerSpeaking(peerId)`, `GetPeerLevel(peerId)`, `TryGetPlayer(peerId, out VoicePlayer)`, `PresetCount/GetPreset/GetPresetName/IsValidPresetIndex`.
- `VoicePlayer`: `PeerId`, `IsSpeaking`, `VoiceLevel` (0..1, same scale as `MicLevel`; own player = `MicLevel`), `FxPresetIndex`, `IsGlobalVoice`, `[Server] SetFx(index, duration=0)`, `[Server] SetGlobalVoice(bool)`, `[Server] SetVoiceGain(db)`, `RequestFx(index)` -> `[Command] CmdRequestFx` (owner only, index validated, cooldown, reverts after `clientRequestedFxDuration`).
- `FmodVoicePlayback.VoiceGroup`: FMOD `ChannelGroup` "Voice" (global DSPs / bus routing).
- New capture stage: one field and one line in `VoiceCaptureChain.ProcessFrame`. No UniVoice output filter may be added: the jitter buffer expects the Opus packet.

## Distance and loudness
Per-peer level (`FmodVoicePlayback.Level`): measured on the decoded audio in the FMOD read callback, before volume and distance, smoothed by `MicLevelMeter`. FMOD stops reading the stream of a voice at volume 0 (it turns "virtual"), so channel and group volume never go below -80 dB (`InaudibleVolume`).

Gains are computed by `VoiceSpatial` (not FMOD 3D): full volume up to 8 m, silent from 50 m, in between along `VoicePlayer.falloff` (AnimationCurve, default ease in/out, editable on the player prefab). Other modules that should fade like a voice call `VoiceSpatial.DistanceGain(distance)` (default distances and curve, not a prefab's edited one). A speaker fully to one side: near ear 100 %, far ear 35 %; inside 1 m the direction matters less.

| distance | 0-8 m | 10 m | 15 m | 20 m | 30 m | 40 m | 45 m | 50 m |
|---|---|---|---|---|---|---|---|---|
| dB (default curve) | 0 | -0.1 | -0.7 | -1.9 | -6.7 | -17 | -28 | silent |

Boost per speaker like VRChat's voice gain: `[Server] VoicePlayer.SetVoiceGain(db)`, 0..24 dB, default 0. FMOD only turns voices down (channel volume <= 1); whatever goes above 100 % (boost, per-peer or voice volume) is amplified in the jitter buffer in front of its limiter.

Target loudness: `VoiceCaptureChain.TargetLoudness` = -16 LUFS (BS.1770), one constant to tune (the owner chose clean like Discord over the earlier -8 LUFS). Measured offline with Windows speech voices at -42 / -28 / -14 dBFS input: -15.4..-18.0 LUFS; synthetic syllables read about 2.5 dB lower. With noise suppression off a quiet talker in loud noise is not turned up (noise limit). Clean speech without the echo canceller: 18-24 dB signal to error (the limiter on peaky voices); with it the waveform figure is 6-9 dB from its phase shift (18-23 dB with a fixed filter allowed for). While another player's voice plays, the echo canceller also degrades the local voice (10-13 dB), even with headphones: WebRTC behaviour, not configurable through this library. `webrtc-apm.dll` cannot switch on WebRTC's own adaptive gain (`set_gain_controller2` takes only on/off). Not yet run in Unity or between two builds. Offline harness: `D:\project\FriendSloppy-voice-samples\harness`.

## Native libraries (`ProximityVoice/Plugins`, Windows x86_64, Git LFS)
`rnnoise.dll` (BSD-3), `opus.dll` (libopus 1.6.1), `webrtc-apm.dll`; licences in `ProximityVoice/Plugins/Licenses`. A library that cannot load leaves the managed code running and logs one warning. `rnnoise.dll` and `opus.dll` need the Visual C++ 2015-2022 runtime (`VCRUNTIME140.dll`); the Unity player build does not ship it.

## Log lines (`[Voice]`, no voice content)
`mic "name": rate, channels` / `sending mic audio to N peer(s)` (first frame of a burst, at most every 10 s) / `receiving audio from peer N` / `playing peer N: distance, volume` / warnings `audio from peer N cannot be heard: ...` and `cannot play a voice: FMOD ...`.

## Talk modes and microphone
`settings.inputMode` (append new values at the end): `PushToTalk` = hold to talk (menu default), `Toggle` = each press opens/closes (starts closed), `VoiceActivation` = open mic (the key mutes, starts unmuted). Open mic sends only frames whose PROCESSED loudness (same 0..1 scale as `MicLevel`) reaches `settings.openMicThreshold` AND RNNoise's voice score is >= 0.5, one frame early, then holds 500 ms. After speech 5 Opus silence frames are sent, then nothing. A mode change resets the toggle/mute.
- `bool IsMicOpen`: the ONE place that decides if you may be heard (microphone present, not `muteSelf`, `TalkGate` open). Drives `TalkFilter` and the HUD icon.
- `float MicLevel` (0..1): smoothed loudness of the processed frames (what others hear), also while the mic is closed (menu mic test).
- Device: `SetMicrophoneDevice(name)` restarts capture only if the effective device changes; an unplugged device falls back to the first one (checked every 1 s) and returns when plugged back. "Default" = first entry of `Microphone.devices`.

## Test with ParrelSync

1. Open the clone (ParrelSync) so two editors run. Host in one, Join (localhost) in the other; each needs its own microphone (or use one real mic + one clone with the mic disabled to hear only).
2. You never hear yourself (UniVoice does not loop back). Speak in editor A, listen in editor B (use headphones to avoid feedback).
3. Effect test: on the host call `player.SetFx(3)` (Radio) for the remote player's `VoicePlayer`; the other client hears the DSP.
4. Console should show `[VoiceChatManager] UniVoice ready (Mirror).` and `[MirrorClient] Initialized with ID ...`.

## Limitations / notes

- **Codec**: native libopus, "audio" application, voice signal, 64 kbit/s VBR, in-band FEC (10 % expected loss), which makes it run in hybrid mode; packets about 115 bytes, buffer limit 1100. Fallback when `opus.dll` cannot load: Concentus, CELT only (its SILK *encoder* distorts speech), no FEC to send; its decoder reads native packets and FEC correctly, so both kinds of player hear each other (`VoiceCodecTests`). Builds older than this one have not been tested against it: everyone uses the same build.
- Echo cancellation (on by default) removes only the voices of other players (never your own "hear my voice"): `VoiceReference` taps the FMOD `Voice` group after its limiter. Game sounds from the speakers are not removed. Tested with synthetic echo only, not with real speakers in a room. WebRTC's noise suppressor is off (measured worse after it than RNNoise alone).
- LAN tests: a client that joins in the same instant the host starts is missed by UniVoice's server (it subscribes one frame after hosting). Not reachable by a person; join a few seconds later in scripts.
- UniVoice's server relays to all clients (mute/deafen/tag filtering only, no distance culling) and trusts the sender id written by the client in the message (spoofable by a malicious client). Fix would need an embedded package change.
- "Hear my voice" (`VoiceChatManager.HearSelf`): second `FmodVoicePlayback`, 2D, processed frames through its own encoder and jitter buffer; any talk mode, no lobby needed, never sends. It plays on its own FMOD group `OwnVoice` (voice volume applies, DSPs added to `VoiceGroup` do not), which `VoiceReference` does not tap: with it in the echo reference the canceller removed the live voice (measured: 33-60 % of speech frames more than 10 dB down, crackle at sentence ends). So on loudspeakers the monitored voice is not cancelled and can echo or howl: use headphones.
- FX DSPs sit on the mono channel, before the ear gains.

## Host greeting
UniVoice greets the host's own voice client 100 ms after hosting starts. Hosting from the menu loads the online scene first, so the greeting was dropped and the host never had a voice id (could not talk). `VoiceChatManager.GreetHostClient` sends it again while the id is still -1.

## Teardown
`VoiceChatManager.OnDestroy` disposes outputs, session, server. When Play stops `NetworkManager` may already be destroyed, and UniVoice's `MirrorServer.Dispose` then throws on `NetworkManager.singleton.transport` after it has removed its listeners; only that exact case is ignored.

## Settings seam
`VoiceChatManager.Current` = existing instance or null (never creates). The Settings module writes `Settings` (mode/gain/volume), the microphone, calls `ApplyInputSettings()` and feeds `InputEvents.OnPushToTalkEvent` into `PushToTalkHeld` ([settings.md](settings.md)).

## Icons (`ProximityVoice/Icons`, asmdef `ProximityVoice.Icons`)
Optional part of the module, the voice runtime does not know it. Needs the runtime and TMP. Sprites are drawn in code (`VoiceIconSprites.Mic` / `Slash` / `KeyCap`); assign your own to replace them.
- `VoiceSpeakingIcon` (player prefab, needs `VoicePlayer`): billboard mic above the head (height 2.2 m, 0.35 m) while `VoicePlayer.IsSpeaking`; white body, green fills it from the bottom by `VoicePlayer.VoiceLevel`; never shown on yourself. Seen the same directly and in the mirror. Fill = two `SpriteRenderer`s, the upper one swapped between pre-cut slices (`VoiceIconSprites.BottomSlices`); the level-to-height mapping is `VoiceIconSprites.FillAmount`, shared with the HUD.
- `VoiceHudIcon` (any scene object): own overlay canvas, bottom-left. Closed = faded white mic + red slash; open = solid mic; green fills it from the bottom by `MicLevel`; key cap bottom-right shows what the static `VoiceHudIcon.KeyLabel` returns (long names shortened in `ShortNames`; null/empty = no cap). The game sets it in `App/Runtime/VoiceKeyLabel.cs` from the current `PushToTalk` binding (updates after a rebind). The canvas scales itself (1920x1080, Expand). Sprites, colours and font are serialized. Hidden until `VoiceChatManager.IsReady`.
Remove: delete `Icons/`, `VoiceKeyLabel.cs` and the two components (FPS test: `BuildVoice` + the two lines in `BuildPlayerPrefab`).
FPS test scene now has `VoiceChatManager`, `VoiceHudIcon`, an FMOD `StudioListener` on the camera and `VoicePlayer` + `VoiceSpeakingIcon` on `FPSPlayer`.

## Review notes (read-through, not run)
- The FPS test player prefab had no `VoicePlayer`, so remote voices would have had no 3D anchor: added.
- A modded client cannot spoof its peer id for 3D placement (the server writes `voicePeerId`), but UniVoice's relay still trusts the sender id (see Limitations).
- Mic capture starts as soon as `NetworkManager.singleton` exists, even if nobody joined: harmless, but the OS mic indicator lights up.

## Drunk voice with FMOD (step by step)
FMOD here = the built-in DSP effects of the FMOD core engine (no Studio project needed): each remote voice is an FMOD channel and `VoiceFxChain` plugs DSP units into it.
1. **It already exists**: preset index 6 `Drunk` = pitch down 0.88, slow deep flange (the wavering "wobbly pitch"), lowpass 3000 Hz (slurred, dull), light distortion. Used when `presets` in `VoiceChatManager` is left empty.
2. **Own tuning**: `Create > Proximity Voice > Voice FX Preset`, name it `Drunk`, add DSP rows in order (PITCHSHIFT -> FLANGE -> LOWPASS -> DISTORTION). Each row's parameters are `index = value`, the index is the number in FMOD's enum (e.g. `FMOD.DSP_PITCHSHIFT.PITCH` = 0). Drag the asset into `VoiceChatManager.presets`: then that list REPLACES the built-ins, so put `Default` at index 0 and keep the same order on every client.
3. **Switch it on**: only the server decides, for everybody: `GetComponent<VoicePlayer>().SetFx(drunkIndex, 8f)` (index from your list; the second number = seconds until it reverts to Default, 0 = until changed). Every client sees the changed `fxPresetIndex` and `VoiceChatManager.TickOutput` re-applies the DSPs on that speaker's channel; no audio is re-sent.
4. **When stunned**: call that line from the server code that staggers a player (e.g. inside the player's `ServerStagger`, with `staggerDuration + 2f` as the time). It is not wired yet: the stagger code lives on another branch; add the call after merging. Keep it optional (`TryGetComponent<VoicePlayer>`) so Player does not need to reference Voice.
5. **Trying quickly**: in Play mode on the host, run `player.SetFx(6)` on a remote player's `VoicePlayer` (inspector context menu / a test script); the other client hears it.
6. **Making it stronger/weaker**: lower `PITCH` (0.8) = slower, lower voice; higher flange `MIX` / lower `RATE` = more wavering; lower `LOWPASS` cutoff = more slurred. Pitch shift above ~1.5 or below ~0.6 starts to sound robotic.
7. **Fading**: `SetFx(index, duration, fadeSeconds)` glides between effects (old out, new in, FMOD wet/dry mix, `VoiceFxChain` + `VoiceFxFade`); `FxTimeLeft` = seconds left of a timed effect. The bar bottles use it, see [drunk.md](drunk.md).
