# Voice chat (UniVoice over Mirror, played through FMOD)

Code: `Assets/FriendSloppy/Voice/Runtime/` (asmdef `FriendSloppy.Voice`, namespace `FriendSloppy.Voice`).
Depends on: **UniVoice 4.12.0** (MIT, `com.adrenak.univoice`, UPM via scoped registry; pulls UniMic 3.4.0, Concentus-Unity 1.0.1, BRW 1.2.0), Mirror 96 (source in `Assets/Mirror`), FMOD for Unity.
UniVoice does capture, Opus, networking and per-peer routing. This module only adds: FMOD playback (3D + FX DSPs), peer-id -> player-object mapping, and a setup/API component.

## Architecture

```mermaid
flowchart LR
  subgraph Local client
    MIC[UniMic Mic.Device<br/>20 ms frames] --> IN[UniMicInput]
    IN --> VAD[SimpleVadFilter<br/>only in VoiceActivation mode]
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
| `VoiceChatManager` | Singleton. Creates `MirrorServer`, `MirrorClient`, `UniMicInput`, `ClientSession<int>` (with `FmodVoiceOutput.Factory`), filters. API: PTT, mute, per-peer volume/mute, presets, mic device, speaking events |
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
6. Push-to-talk: `settings.inputMode = PushToTalk` and set `VoiceChatManager.Instance.PushToTalkHeld` from input code.
7. Presets: `Create > FriendSloppy > Voice FX Preset`, list them in `VoiceChatManager.presets` (index 0 = no effect). Empty list = built-ins 0 Default, 1 Chipmunk, 2 Deep, 3 Radio, 4 Wobble, 5 Robot. **Every client needs the same order**, the index is what is synced.

## API

- `VoiceChatManager.Instance`: `Settings`, `IsReady`, `Session` / `Client` / `AudioServer` (raw UniVoice objects), `LocalPeerId`, `PushToTalkHeld`, `Settings.muteSelf`, `ApplyInputSettings()` (call after changing input mode / bitrate / frequency / gain), `SetMicrophoneDevice(name)`, `GetMicrophoneDevices()`, `SetPeerVolume/GetPeerVolume(peerId)` (local), `SetPeerMuted/IsPeerMuted(peerId)` (via UniVoice voice settings, server stops relaying), `SpeakingChanged(peerId, bool)`, `IsLocalSpeaking`, `IsPeerSpeaking(peerId)`, `TryGetPlayer(peerId, out VoicePlayer)`, `PresetCount/GetPreset/GetPresetName/IsValidPresetIndex`.
- `VoicePlayer`: `PeerId`, `IsSpeaking`, `FxPresetIndex`, `IsGlobalVoice`, `[Server] SetFx(index, duration=0)`, `[Server] SetGlobalVoice(bool)`, `RequestFx(index)` -> `[Command] CmdRequestFx` (owner only, index validated, cooldown, reverts after `clientRequestedFxDuration`).
- `FmodVoicePlayback.VoiceGroup`: FMOD `ChannelGroup` "Voice" (global DSPs / bus routing).
- Extra filters: `Session.AddOutputFilter<T>` / `Session.InputFilters` (UniVoice API) still work, e.g. RNNoise.

## Test with ParrelSync

1. Open the clone (ParrelSync) so two editors run. Host in one, Join (localhost) in the other; each needs its own microphone (or use one real mic + one clone with the mic disabled to hear only).
2. You never hear yourself (UniVoice does not loop back). Speak in editor A, listen in editor B (use headphones to avoid feedback).
3. Effect test: on the host call `player.SetFx(3)` (Radio) for the remote player's `VoicePlayer`; the other client hears the DSP.
4. Console should show `[VoiceChatManager] UniVoice ready (Mirror).` and `[MirrorClient] Initialized with ID ...`.

## Limitations / notes

- UniVoice has no sequence numbers or jitter buffer: packets travel unreliable and are decoded in arrival order. Loss/reorder causes small artifacts; we only pre-buffer (`prebufferMs`) and cap latency (`maxBufferedMs`).
- UniVoice's server relays to all clients (mute/deafen/tag filtering only, no distance culling) and trusts the sender id written by the client in the message (spoofable by a malicious client). Fix would need an embedded package change.
- No offline loopback / self-monitoring any more.
- DSPs are inserted at the channel HEAD (after the 3D panner): pitch/echo act on the spatialised signal.
- `ConcentusEncodeFilter` encodes at `encodeFrequency` (default 24 kHz); the FMOD stream is created at the frame's frequency and re-created if it changes.
- Not compiled/run in Unity when written (no editor available): check compile, UniVoice asmdef GUID warnings (FishNet/NGO refs), FMOD callback and latency on first run.

## Settings seam
`VoiceChatManager.Current` = existing instance or null (never creates). The Settings module writes `Settings` (mode/gain/volume), calls `ApplyInputSettings()` and feeds `InputEvents.OnPushToTalkEvent` into `PushToTalkHeld` ([settings.md](settings.md)).
