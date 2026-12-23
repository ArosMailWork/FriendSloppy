# Voice chat (UniVoice over Mirror, played through FMOD)

Code: `Assets/FriendSloppy/Voice/Runtime/` (asmdef `FriendSloppy.Voice`, namespace `FriendSloppy.Voice`).
Depends on: **UniVoice 4.12.0** (MIT, `com.adrenak.univoice`, UPM via scoped registry; pulls UniMic 3.4.0, Concentus-Unity 1.0.1, BRW 1.2.0), Mirror 96 (source in `Assets/Mirror`), FMOD for Unity.
UniVoice does capture, Opus, networking and per-peer routing. This module only adds: FMOD playback (3D + FX DSPs), peer-id -> player-object mapping, and a setup/API component.

## Architecture

```mermaid
flowchart LR
  subgraph Local client
    MIC[UniMic Mic.Device<br/>20 ms frames] --> IN[UniMicInput]
    IN --> VAD[LevelGateFilter<br/>only in open mic mode]
    VAD --> PROBE[SpeakingProbeFilter]
    PROBE --> ENC[ConcentusEncodeFilter<br/>Opus VOIP]
    ENC --> TX[MirrorClient.SendAudioFrame]
  end
  TX -- "MirrorMessage<br/>Channels.Unreliable" --> SRV
  subgraph Server
    SRV[MirrorServer.OnReceivedMessage<br/>mute / deafen / tag filtering] --> RELAY[forward to recipients]
  end
  RELAY -- Unreliable --> RX
  subgraph Remote client
    RX[MirrorClient.OnReceivedPeerAudioFrame] --> DEC[ConcentusDecodeFilter<br/>per peer]
    DEC --> OUT[FmodVoiceOutput.Feed<br/>IAudioOutput, one per peer]
    OUT --> RING[PcmRingBuffer<br/>pre-buffer + latency cap]
    RING -- FMOD thread --> CB[pcmreadcallback<br/>user stream Sound, mono]
    CB --> CH[FMOD Channel<br/>3D at VoicePlayer.Anchor]
    CH --> FX[VoiceFxChain<br/>PITCHSHIFT / DISTORTION / ECHO / ...]
    FX --> GRP[ChannelGroup 'Voice'] --> MASTER[FMOD master]
  end
```

Peer id = Mirror `connectionId` (UniVoice's `IAudioClient<int>`; host = 0).
`VoiceChatManager.Update` ticks every `FmodVoiceOutput`: looks up the `VoicePlayer` registered under that peer id and feeds position, volume, global/3D flag and FX preset into `FmodVoicePlayback`.

## Files

| File | Role |
|---|---|
| `VoiceChatManager` | Singleton. Creates `MirrorServer`, `MirrorClient`, `UniMicInput`, `ClientSession<int>` (with `FmodVoiceOutput.Factory`), filters. API: talk modes, mic level, mute, per-peer volume/mute, presets, mic device, speaking events |
| `TalkGate` | pure state: talk mode + voice key -> mic open? |
| `MicLevelMeter` | pure maths: raw samples -> smoothed 0..1 loudness (-50..-10 dB) |
| `LevelGate` | pure open-mic gate: loudness >= threshold, plus 500 ms hold; sensitivity -> threshold |
| `FmodVoiceOutput` | `IAudioOutput` (UniVoice) + nested `Factory : IAudioOutputFactory`. One per remote peer |
| `FmodVoicePlayback` | FMOD user-stream sound per peer, shared `Voice` channel group, mono down-mix, pre-buffer / underrun handling |
| `PcmRingBuffer` | lock-free SPSC ring (main thread writes, FMOD thread reads) |
| `VoicePlayer` | `NetworkBehaviour` on the player prefab: server-set `voicePeerId` SyncVar, FX preset SyncVar, global flag, `CmdRequestFx` |
| `VoiceFxPreset` / `VoiceFxChain` | DSP preset ScriptableObject / applies DSPs to a channel |
| `VoiceSettings` | serialised settings (input mode, mic, gain, master volume, mute self, encode freq, bitrate, pre-buffer) |

## Setup

1. Packages: `Packages/manifest.json` has the scoped registry `https://registry.npmjs.org` (scope `com.adrenak`) and `com.adrenak.univoice` `4.12.0`. Unity resolves it on the next editor start (do not hand-edit `packages-lock.json`).
2. Define symbol: UniVoice's Mirror classes are wrapped in `#if MIRROR`. Mirror's own `PreprocessorDefine` (editor script) adds `MIRROR` and `MIRROR_89_OR_NEWER..MIRROR_96_OR_NEWER`; they are already stored in `ProjectSettings` for Standalone. No extra symbol needed. (`UNIVOICE_NETWORK_MIRROR` / `UNIVOICE_MIRROR_NETWORK` appear only in UniVoice comments.)
3. Scene: a Mirror `NetworkManager` must exist. Add `VoiceChatManager` to the first scene (DontDestroyOnLoad by default; auto-created otherwise). It sets UniVoice up on the first frame where `NetworkManager.singleton != null`.
4. Add `VoicePlayer` to the **player prefab** (next to `NetworkIdentity`). Optional: `Voice Anchor` (head), min/max distance.
5. FMOD: the scene needs an `FMOD Studio Listener`; `RuntimeManager` must be initialised.
6. Voice key: set `VoiceChatManager.Instance.PushToTalkHeld` from input code (raw held state, in every mode).
7. Presets: `Create > FriendSloppy > Voice FX Preset`, list them in `VoiceChatManager.presets` (index 0 = no effect). Empty list = built-ins 0 Default, 1 Chipmunk, 2 Deep, 3 Radio, 4 Wobble, 5 Robot, 6 Drunk. **Every client needs the same order**, the index is what is synced.

## API

- `VoiceChatManager.Instance`: `Settings`, `IsReady`, `Session` / `Client` / `AudioServer` (raw UniVoice objects), `LocalPeerId`, `PushToTalkHeld`, `IsMicOpen`, `MicLevel`, `Settings.muteSelf`, `ApplyInputSettings()` (call after changing input mode / bitrate / frequency / gain), `SetMicrophoneDevice(name)`, `GetMicrophoneDevices()`, `SetPeerVolume/GetPeerVolume(peerId)` (local), `SetPeerMuted/IsPeerMuted(peerId)` (via UniVoice voice settings, server stops relaying; volume and mute are cleared when the peer leaves, ids get reused), `PeerIds`, `SpeakingChanged(peerId, bool)`, `IsLocalSpeaking`, `IsPeerSpeaking(peerId)`, `TryGetPlayer(peerId, out VoicePlayer)`, `PresetCount/GetPreset/GetPresetName/IsValidPresetIndex`.
- `VoicePlayer`: `PeerId`, `IsSpeaking`, `FxPresetIndex`, `IsGlobalVoice`, `[Server] SetFx(index, duration=0)`, `[Server] SetGlobalVoice(bool)`, `RequestFx(index)` -> `[Command] CmdRequestFx` (owner only, index validated, cooldown, reverts after `clientRequestedFxDuration`).
- `FmodVoicePlayback.VoiceGroup`: FMOD `ChannelGroup` "Voice" (global DSPs / bus routing).
- Extra filters: `Session.AddOutputFilter<T>` / `Session.InputFilters` (UniVoice API) still work, e.g. RNNoise.

## Distance and loudness
`FMOD_3D_INVERSETAPEREDROLLOFF`, min 2 m, max 40 m (`VoicePlayer`). Measured Windows output peak with a 0.5 test tone: 1 m 0.33, 2 m 0.33, 5 m 0.13, 10 m 0.067, 20 m 0.033, 40 m 0, 45 m 0. Left/right pans fully to that speaker at 90 degrees.

## Log lines (`[Voice]`, no voice content)
`mic "name": rate, channels` / `sending mic audio to N peer(s)` (first frame of a burst, at most every 10 s) / `receiving audio from peer N` / `playing peer N: distance, volume` / warnings `audio from peer N cannot be heard: ...` and `cannot play a voice: FMOD ...`.

## Talk modes and microphone
`settings.inputMode` (append new values at the end): `PushToTalk` = hold to talk (menu default), `Toggle` = each press opens/closes (starts closed), `VoiceActivation` = open mic (the key mutes, starts unmuted). Open mic sends only frames whose loudness (same 0..1 scale as `MicLevel`) reaches `settings.openMicThreshold`, then holds 500 ms; rejected frames are empty, like UniVoice VAD rejects. A mode change resets the toggle/mute.
- `bool IsMicOpen`: the ONE place that decides if you may be heard (microphone present, not `muteSelf`, `TalkGate` open). Drives `Session.InputEnabled` and the HUD icon.
- `float MicLevel` (0..1): smoothed local loudness from raw frames after gain (`Mic.Device.OnFrameCollected`), so it also moves while the mic is closed (use it for a menu mic test).
- Device: `SetMicrophoneDevice(name)` restarts capture only if the effective device changes; an unplugged device falls back to the first one (checked every 1 s) and returns when plugged back. "Default" = first entry of `Microphone.devices`.
- UniMic 3.4.0 `Mic.AvailableDevices` throws `InvalidOperationException` when a device was removed; `VoiceChatManager.AvailableDevices()` retries.

## Test with ParrelSync

1. Open the clone (ParrelSync) so two editors run. Host in one, Join (localhost) in the other; each needs its own microphone (or use one real mic + one clone with the mic disabled to hear only).
2. You never hear yourself (UniVoice does not loop back). Speak in editor A, listen in editor B (use headphones to avoid feedback).
3. Effect test: on the host call `player.SetFx(3)` (Radio) for the remote player's `VoicePlayer`; the other client hears the DSP.
4. Console should show `[VoiceChatManager] UniVoice ready (Mirror).` and `[MirrorClient] Initialized with ID ...`.

## Limitations / notes

- **Encode rate is fixed at 16 kHz** (`VoiceSettings.EncodeFrequency`). Concentus-Unity 1.0.1 decodes 24 kHz VOIP at 32 kbit/s (hybrid mode) as silence (-85 dB); every build before 2026-12-23c was mute because of it. Guarded by `Settings/Tests/Editor/VoiceCodecTests`. Old and new builds cannot hear each other properly: everyone needs the new one.
- Microphones with more than 2 channels are not supported by the Opus encoder; UniMic 3.4 also reads only part of each frame from multi-channel mics (package code). All mics seen so far record mono.
- UniVoice has no sequence numbers or jitter buffer: packets travel unreliable and are decoded in arrival order. Loss/reorder causes small artifacts; we only pre-buffer (`prebufferMs`) and cap latency (`maxBufferedMs`).
- UniVoice's server relays to all clients (mute/deafen/tag filtering only, no distance culling) and trusts the sender id written by the client in the message (spoofable by a malicious client). Fix would need an embedded package change.
- "Hear my voice" (`VoiceChatManager.HearSelf`): second `FmodVoicePlayback`, 2D, fed from the same raw mic frames as the meter; any talk mode, no lobby needed, never sends.
- DSPs are inserted at the channel HEAD (after the 3D panner): pitch/echo act on the spatialised signal.
- `ConcentusEncodeFilter` encodes at `encodeFrequency` (default 24 kHz); the FMOD stream is created at the frame's frequency and re-created if it changes.
- Not compiled/run in Unity when written (no editor available): check compile, UniVoice asmdef GUID warnings (FishNet/NGO refs), FMOD callback and latency on first run.

## Host greeting
UniVoice greets the host's own voice client 100 ms after hosting starts. Hosting from the menu loads the online scene first, so the greeting was dropped and the host never had a voice id (could not talk). `VoiceChatManager.GreetHostClient` sends it again while the id is still -1.

## Teardown
`VoiceChatManager.OnDestroy` disposes outputs, session, server. When Play stops `NetworkManager` may already be destroyed, and UniVoice's `MirrorServer.Dispose` then throws on `NetworkManager.singleton.transport` after it has removed its listeners; only that exact case is ignored.

## Settings seam
`VoiceChatManager.Current` = existing instance or null (never creates). The Settings module writes `Settings` (mode/gain/volume), the microphone, calls `ApplyInputSettings()` and feeds `InputEvents.OnPushToTalkEvent` into `PushToTalkHeld` ([settings.md](settings.md)).

## Icons (`Features/VoiceIcons`, asmdef `FriendSloppy.Features.VoiceIcons`)
Optional module, Voice does not know it. Needs Voice, Input (key name) and TMP. Sprites are drawn in code (`VoiceIconSprites.Mic` / `Slash` / `KeyCap`); assign your own to replace them.
- `VoiceSpeakingIcon` (player prefab, needs `VoicePlayer`): billboard mic above the head (height 2.2 m, 0.35 m) while `VoicePlayer.IsSpeaking`; never shown on yourself.
- `VoiceHudIcon` (any scene object): own overlay canvas, bottom-left. Closed = faded white mic + red slash; open = solid mic; green fills it from the bottom by `MicLevel`; key cap bottom-right shows the current `PushToTalk` binding (updates after a rebind; long names shortened in `ShortNames`). Sprites, colours and font are serialized. Hidden until `VoiceChatManager.IsReady`.
Remove: delete the folder and the two components (FPS test: `BuildVoice` + the two lines in `BuildPlayerPrefab`).
FPS test scene now has `VoiceChatManager`, `VoiceHudIcon`, an FMOD `StudioListener` on the camera and `VoicePlayer` + `VoiceSpeakingIcon` on `FPSPlayer`.

## Review notes (read-through, not run)
- The FPS test player prefab had no `VoicePlayer`, so remote voices would have had no 3D anchor: added.
- A modded client cannot spoof its peer id for 3D placement (the server writes `voicePeerId`), but UniVoice's relay still trusts the sender id (see Limitations).
- Mic capture starts as soon as `NetworkManager.singleton` exists, even if nobody joined: harmless, but the OS mic indicator lights up.

## Drunk voice with FMOD (step by step)
FMOD here = the built-in DSP effects of the FMOD core engine (no Studio project needed): each remote voice is an FMOD channel and `VoiceFxChain` plugs DSP units into it.
1. **It already exists**: preset index 6 `Drunk` = pitch down 0.88, slow deep flange (the wavering "wobbly pitch"), lowpass 3000 Hz (slurred, dull), light distortion. Used when `presets` in `VoiceChatManager` is left empty.
2. **Own tuning**: `Create > FriendSloppy > Voice FX Preset`, name it `Drunk`, add DSP rows in order (PITCHSHIFT -> FLANGE -> LOWPASS -> DISTORTION). Each row's parameters are `index = value`, the index is the number in FMOD's enum (e.g. `FMOD.DSP_PITCHSHIFT.PITCH` = 0). Drag the asset into `VoiceChatManager.presets`: then that list REPLACES the built-ins, so put `Default` at index 0 and keep the same order on every client.
3. **Switch it on**: only the server decides, for everybody: `GetComponent<VoicePlayer>().SetFx(drunkIndex, 8f)` (index from your list; the second number = seconds until it reverts to Default, 0 = until changed). Every client sees the changed `fxPresetIndex` and `VoiceChatManager.TickOutput` re-applies the DSPs on that speaker's channel; no audio is re-sent.
4. **When stunned**: call that line from the server code that staggers a player (e.g. inside the player's `ServerStagger`, with `staggerDuration + 2f` as the time). It is not wired yet: the stagger code lives on another branch; add the call after merging. Keep it optional (`TryGetComponent<VoicePlayer>`) so Player does not need to reference Voice.
5. **Trying quickly**: in Play mode on the host, run `player.SetFx(6)` on a remote player's `VoicePlayer` (inspector context menu / a test script); the other client hears it.
6. **Making it stronger/weaker**: lower `PITCH` (0.8) = slower, lower voice; higher flange `MIX` / lower `RATE` = more wavering; lower `LOWPASS` cutoff = more slurred. Pitch shift above ~1.5 or below ~0.6 starts to sound robotic.
