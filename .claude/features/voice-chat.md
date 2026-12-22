# Voice chat (proximity / global, routed through FMOD)

Code: `Assets/FriendSloppy/Voice/Runtime/` (asmdef `FriendSloppy.Voice`, namespace `FriendSloppy.Voice`).
Depends on: Mirror 96, FMOD for Unity (`FMODUnity`), Concentus 2.2.3 (Opus, `Plugins/Concentus/`, MIT/BSD, license included).
Architecture is modelled on Dissonance (comms object + transport + per-player playback), but the code is original.

## Architecture

```mermaid
flowchart LR
  subgraph Local client
    MIC[UnityMicrophoneSource<br/>48 kHz mono, 20 ms] --> CAP[VoiceCapture<br/>gain + VAD / PTT]
    CAP --> ENC[OpusCodec.Encode<br/>24 kbps VOIP]
    ENC --> TX[IVoiceTransport.SendVoice]
  end
  TX -- "VoicePacketMessage<br/>Channels.Unreliable" --> SRV
  subgraph Server
    SRV[MirrorVoiceTransport.OnServerPacket<br/>validate speakerNetId == sender.identity] --> RELAY[relay to every other ready connection]
  end
  RELAY -- Unreliable --> RX
  subgraph Remote client
    RX[MirrorVoiceTransport.OnClientPacket] --> MGR[VoiceChatManager<br/>netId -> VoicePlayer]
    MGR --> JB[JitterBuffer<br/>order, drop late, ~60 ms]
    JB --> DEC[OpusCodec.Decode<br/>PLC on loss]
    DEC --> RING[PcmRingBuffer<br/>SPSC, lock-free]
    RING -- FMOD thread --> CB[pcmreadcallback<br/>user stream Sound]
    CB --> CH[FMOD Channel<br/>3D from speaker transform]
    CH --> FX[VoiceFxChain<br/>PITCHSHIFT / DISTORTION / ECHO / ...]
    FX --> GRP[ChannelGroup 'Voice'] --> MASTER[FMOD master]
  end
```

Host mode: the host uses Mirror's local connection (no socket). Offline loopback: `LoopbackVoiceTransport` returns every packet to the sender, so you hear yourself with the selected effect.

## Files

| File | Role |
|---|---|
| `VoiceChatManager` | Singleton: settings, transport, preset list, per-player volume/mute, `SpeakingChanged` |
| `VoicePlayer` | `NetworkBehaviour` on the player prefab: capture (local) / playback (remote), FX SyncVar |
| `VoiceCapture` | mic -> gain -> gate (VAD with hangover, or push-to-talk) -> encode -> send |
| `IMicrophoneSource` / `UnityMicrophoneSource` | `Microphone.Start` looping clip, device select, resample to 48 kHz |
| `IVoiceCodec` / `OpusCodec` | Opus via Concentus (Span API) |
| `IVoiceTransport` / `MirrorVoiceTransport` / `LoopbackVoiceTransport` | packet transport |
| `VoicePacketMessage` | wire message + custom reader/writer |
| `JitterBuffer`, `PcmRingBuffer` | per-speaker ordering; thread-safe PCM hand-off to FMOD |
| `FmodVoicePlayback` | FMOD user-stream sound per speaker, shared `Voice` channel group |
| `VoiceFxPreset` / `VoiceFxChain` | DSP preset ScriptableObject / applies DSPs to a channel |

## Setup

1. FMOD: nothing special, but the scene needs an `FMOD Studio Listener` (it also feeds the Core listener used for 3D voices). `RuntimeManager` must be initialised (any FMOD event/bank use or the FMOD settings "Initialize on startup").
2. Add a `VoiceChatManager` to your first scene (DontDestroyOnLoad is on by default). If missing it is auto-created with defaults.
3. Add `VoicePlayer` to the **player prefab** (it needs the `NetworkIdentity` already there). Optionally set `Voice Anchor` (head) and min/max distance.
4. Nothing to add to `NetworkManager`: `MirrorVoiceTransport` registers its handlers by itself when the client/server becomes active (polled each frame, re-registered after Mirror clears handlers on shutdown).
5. Push-to-talk: set `Settings.inputMode = PushToTalk` and drive `VoiceChatManager.Instance.PushToTalkHeld` from your input code.
6. Optional presets: create assets via `Create > FriendSloppy > Voice FX Preset`, put them in `VoiceChatManager.presets` (index 0 = no effect). If the list is empty, built-ins are used: 0 Default, 1 Chipmunk, 2 Deep, 3 Radio, 4 Wobble, 5 Robot. **Every client must have the same list order**, the index is what gets synchronised.
7. Offline test: tick `Offline Loopback` on the manager and put a `VoicePlayer` on any scene object (with a `NetworkIdentity`). Change the effect with `SetFxOffline(index)`.

## API

- `VoiceChatManager.Instance`: `Settings` (mode, device, threshold, gain, master volume, mute self, bitrate, jitter), `PushToTalkHeld`, `SpeakingChanged(uint netId, bool)`, `SetPlayerVolume/GetPlayerVolume/SetPlayerMuted/IsPlayerMuted(netId)`, `PresetCount/GetPreset/GetPresetName`, `GetMicrophoneDevices()`, `SetMicrophoneDevice()`, `MirrorTransport.RelayFilter` (server-side recipient filter, e.g. distance culling).
- `VoicePlayer`: `[Server] SetFx(int index, float duration = 0)` (timed revert to 0), `[Server] SetGlobalVoice(bool)` (2D instead of 3D), `[Command] CmdRequestFx(int)` / `RequestFx(int)` (index validated, 0.5 s cooldown, can be disabled, reverts after `clientRequestedFxDuration`), `InputLevel`, `IsSpeaking`.
- `FmodVoicePlayback.VoiceGroup`: the FMOD `ChannelGroup` named "Voice" (add global DSPs or route it to a bus).

## Limitations / notes

- Server relays to every other ready client; distance culling only via `RelayFilter` (no built-in rooms/channels).
- Voice activation has no pre-roll, the first few ms of a word can be clipped; use a lower threshold.
- DSPs are inserted at the channel's HEAD (after the 3D panner). Pitch/echo therefore act on the spatialised signal.
- Wire format is not versioned; all peers must run the same module version.
- `Concentus.dll` is git-ignored by the user's global gitignore (`*.dll`); it was force-added.
- Not compiled/run in Unity when written: verify Opus init, `decodebuffersize` latency and FMOD thread callback on the first run.
