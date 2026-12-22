# Research report: SkyMail framework, voice-chat reference, Mirror + Smooth Sync

**Files changed:** none (read-only task, no commits). The researcher agent file at `C:\Users\APC\.claude\agents\researcher.md` did not exist, so I followed the task text only.

## A. SkyMail framework (`D:\project\SkyMail-Mobile\Assets\0.Main\Scripts`)

**Basic Manager**
- **Dependencies:** UniTask (`Cysharp.Threading.Tasks`) for async despawn and delays. Odin Inspector only in `ParticleLibSO` and `ParticlePlayer`. No DOTween in this folder (DOTween appears only in `SaveSlotSnapshotLoader`, `UISaveAnim`, `StatSliderUI`). Singletons are `PoolManager.Instance` and `ParticleManager.Instance`, set in `Awake`.
- **`Pool : MonoBehaviour`:** holds a `Stack<GameObject>` for one prefab. `TakeFromPool()` returns an inactive object. `Spawn(pos, rot, despawnTime, parent)` pops or instantiates, then activates it. `Despawn(obj)` calls `doDespawn`, a `UniTaskVoid` that deactivates the object and pushes it back. `Count()`.
- **`PoolManager` (singleton):** one `Pool` per prefab in a dictionary, created on demand with default size 30. Public API: `Spawn`, `TakeFromPool`, `Despawn`, `GetPoolCount`, `Preload(prefab, qty, parent)`. `Despawn` on an object without `GameUnit` destroys it instead.
- **`GameUnit`:** a small component with `pool` and `transform` fields. `Pool` adds it to every instance to link the object back to its pool.
- **`Spawner`, `TestObj`:** test-only spawn loop.
- **Particles:** `ParticleManager.SpawnParticle<T>(name, pos, forward, parent)` looks up a prefab in `ParticleLibSO` (a dictionary keyed by name), adds `GameUnit` to the prefab if missing, and spawns it via `PoolManager`. `PoolEffect(name, pos, forward, delay = 3s)` spawns, waits, then despawns. `ParticlePlayer` (MonoBehaviour) picks a name from a dropdown and calls `Play(Transform)`.
- **Pitfalls:**
  - `Pool` is a `MonoBehaviour` but is created with `new Pool(...)`. It works only because it is never attached as a component. It should be a plain class.
  - `PoolManager.Spawn`'s `DespawnTime` is ignored (the auto-despawn call is commented out). Callers must despawn manually.
  - `GameUnit.transform` hides the built-in `Component.transform`.
  - `SpawnParticle` mutates the prefab asset by adding `GameUnit`.

**FmodSoundController** (namespace `SpellTech.Audio`, FMODUnity + Odin)
- **`FmodSoundManager` (MonoBehaviour, no singleton):** holds a serialized list of `FmodSoundEntry` and builds a name lookup in `Awake`.
  - `PlaySound(string)` and `PlayDefinedSound(string)` use the inspector parameters.
  - `PlayWithParameters(string, List<FmodParameterSetter>)` overrides them from code.
  - `PlaySound(EventReference)` is a fire-and-forget `PlayOneShotAttached`.
  - `PlayWithOverrides(FmodParameterOverrides)` creates, starts and releases immediately.
  - `StopSound(name)` uses `AllowFadeout` to choose fade or immediate stop.
  - `SetParameter(name, param, value)` works only on looping instances.
- **How playback works:** one-shot events are created, attached to the GameObject with `AttachInstanceToGameObject`, started, then released. Looping events are kept in `activeInstances` keyed by sound name. Starting a looping sound again stops and releases the old instance. `OnDestroy` stops and releases all tracked instances.
- **Data types:** `FmodSoundEntry` (name, `EventReference`, `AllowFadeout`, `StopOnDestroy`, `HasCustomParameters`, parameter list). `FmodParameterSetter` (struct: `Name`, `Value`). `FmodParameterOverrides` (struct: `FmodEvent`, `Parameters`).
- **Stub:** `FmodEventTrigger` is an empty MonoBehaviour.
- **`DynamicAudioManager` (singleton, DontDestroyOnLoad):** waits for `RuntimeManager.IsInitialized`, then discovers every bus in all loaded banks and stores them by friendly name (last path segment, or "Master"). Public API: `SetBusVolume`, `GetBusVolume` (returns -1 on failure), `SetBusMute`.
- **Pitfalls:**
  - `StopOnDestroy` is declared but never read.
  - `PlayDefinedSound` and `PlayWithParameters` duplicate the same logic.
  - The `DynamicAudioManager` bus config does not change `busConfigurations` on mute.

**SceneDirector vs `Assets/Script/scene system` in this repo**
- **Identical** (byte-for-byte): `SceneDirector.cs`, `SceneTransitionCaller.cs`, `SceneTransitionPlan.cs`, `LoadingUIController.cs`.
- **One line differs** in `Samples/Editor/SceneSystemSampleBuilder.cs`: the SkyMail copy uses `UnityEngine.Rendering.GraphicsSettings` fully qualified. The local copy uses a `using` and the short name.
- **`BootstrapBase.cs` is identical**, but it lives in `API/` in SkyMail, not in the SceneDirector folder.
- **`BootstrapLoader.cs` differs** only by one trailing space on the class declaration line.
- **Samples:** the `Samples/Scenes/*.unity` set (Bootstrap, LoadingScene, Menu, Scene1, Scene2) matches by name. I did not compare the scene file contents.

**Other folders (one line each)**
- **`API`:** Bootstrap base, loader and stages, plus Firebase database requests. Partly generic, but tied to a project-specific letter/message schema, and contains placeholder test URLs.
- **`CamShake`:** Generic trauma-based camera shake with a singleton and a `ScriptableObject` data asset. Reusable.
- **`Setting System`:** Generic settings framework (appliers, SO-backed items, persistence). Largely reusable, with a "need refactor" UI folder.
- **`Ults`:** Mixed bag of utilities (dynamic events, graph tooling, terrain exporter, spell-tech plugin hooks). Reuse selectively; the spell-tech and graph parts are project-specific.
- **`UI`:** Mostly project-specific (joystick visualizers, menus, save/load). The line renderer and slider generator are reusable.
- **`Controller`:** Project-specific (player, plane/glider, ball, save/snapshot system, cameras). Only the camera and pause pieces look generic.

## B. Voice-chat reference (`C:\Users\APC\Downloads\voice chat\Assembly-CSharp`)

**Important:** the Dissonance SDK core is **not** in this folder. Only the Mirror integration (`Dissonance/Integrations/MirrorIgnorance`, plus the demo controller) and the offline network (`Dissonance/Integrations/Offline/OfflineCommsNetwork.cs`) are here. `FMODVoicePlayback`, `FMODMicrophoneInput`, `DissonanceComms`, `IDissonancePlayer` and `IVoiceBroadcastTrigger` are referenced but their definitions are missing.

**Layering (Mirror integration)**
- **Comms abstraction:** `MirrorIgnoranceCommsNetwork : BaseCommsNetwork<Server, Client, MirrorConn, ...>` picks server, client, or host mode each frame from `NetworkServer.active` and `NetworkClient.active`. It also keeps a loopback queue so a host's own voice bypasses the network.
- **Server:** `MirrorIgnoranceServer` registers a handler for `DissonanceNetworkMessage`. Received packets are wrapped as `MirrorConn` (a struct around `NetworkConnection`) and passed to the core server. Outgoing packets go to each recipient's connection, and only if `IsConnected`.
- **Client:** `MirrorIgnoranceClient` sends to `NetworkClient.connection`. Received messages are unwrapped and passed to the core.
- **Message:** `DissonanceNetworkMessage` is a Mirror `NetworkMessage` struct holding one `ArraySegment<byte>` packet. It uses a pooled 1024-byte buffer and must be disposed after use. Custom reader and writer extensions serialize it.
- **Channels:** reliable-sequenced is Mirror channel 0 and is used by `SendReliable`. Unreliable is channel 1 and is used by `SendUnreliable`. Voice frames go unreliable.
- **Player tracking:** `MirrorIgnorancePlayer : NetworkBehaviour, IDissonancePlayer`. It has a `[SyncVar] _playerId`, a `CmdSetPlayerName` and `RpcSetPlayerName`, and gets its name from `DissonanceComms.LocalPlayerName`. It registers with the comms object (`TrackPlayerPosition`) so positional audio can read its position and rotation.

**Voice flow (mic → playback → effects)**
1. **Capture:** the SDK's FMOD recording input captures the mic. `InputSettingsApplier` sets its gain from the settings slider. Encoding happens in the SDK, which is not here.
2. **Send:** the encoded packet goes to `SendVoice` on the comms network, then to the client transport (`SendReliable` or `SendUnreliable`).
3. **Network:** `NetworkConnection.Send<DissonanceNetworkMessage>` on channel 0 or 1 → server `OnMessageReceived` → core routing per room or proximity → per-recipient `Send` on channel 0 or 1.
4. **Receive:** the client handler calls `NetworkReceivedPacket`, and the SDK decodes it into `VoicePacketReceived`. Decoding is SDK code, not here.
5. **Playback:** each remote player has an `FMODVoicePlayback` component (SDK). `VoipManipulation` sets its `OutputBusID` to one of seven FMOD bus GUIDs (index 0–6, mapped in `GetVoipBusID`).
6. **Effects:** `VoipManipulation` sets FMOD parameters on that bus through `RuntimeManager.StudioSystem.setParameterByNameWithLabel`:
   - `"FX n"` takes a label from the `VoipFX` enum: `Default`, `Wobble`, `Low`, `High`, `Radio`.
   - `"NO MOUTH n"` is a mouth effect toggle.
   The actual DSP (filters, distortion) is authored in the FMOD Studio project, not in this code.
7. **Who decides an effect:** `PlayerVoiceFX` (NetworkBehaviour) sends `CmdStartVoiceFX` (no authority needed) → server → `RpcStartVoiceFX` to all clients → `VoipManipulationManager.AssignPlayerVoipFX` stores a desired effect per player → each `VoipManipulation` applies it. Timed effects use `RpcStartTimedVoiceFX` with a coroutine and an "overridable" flag.

**Root files**
- `DissonanceSingleton`: an empty `MonoSingleton<DissonanceSingleton>` holder. The real comms object is found with `DissonanceComms.GetSingleton()`.
- `Microphone.cs`: a `ConsumableItem` pickup, not the voice capture. It measures mic amplitude via `CmdSendMicAmplitude` into `SyncVar`s, converts it to a charge (thresholds 0.1–0.5), and triggers the Radio effect.
- `MicrophoneDevicesProvider`: a `ScriptableObject` that lists `UnityEngine.Microphone.devices` as dropdown options, with a "System Default" entry.
- `LocalVoiceBroadcastIndicator`: fades a `CanvasGroup` in and out when any `IVoiceBroadcastTrigger` reports broadcasting.
- `EscapeMenuVoiceList`: builds a per-player volume list from `DissonanceComms` player events. Volumes are saved by Steam ID through `PlayerVoiceVolumePersistence`.

**Minigame / interaction architecture**
- **Entry and bets (server-side):** `GameBase : NetworkBehaviour` is the base for every table game (Minesweeper, Keno, DuckRace, Crash, Baccarat, Blackjack, Roulette, HiLo). A player interacts through `PlayerInteract`, which calls `[Server] TryStartGame(PlayerInteract)`. That stores the player profile, checks the bet against `MinBet`/`MaxBet` (`BigNumber`), and debits `MoneyManager.TryChangeBalance` before calling the virtual `StartGame()`.
- **Results (server-side):** `Payout(multiplier, changeType, data, bet)` is server-only. It adjusts winnings with buffs (`TipsyFortune`, `InspiringMelody`, `Immunity`) and upgrades (`GamblersConfidence`, `BonusDraw`), then credits the balance. `ServerSimulatePayout` exists for testing. Randomness uses `GetSeededRandom`.
- **Sync:** the bet is synced as mantissa and exponent (`Network_currentBetM`/`E`). Display state uses `[SyncVar(hook=...)]` (for example, Crash's multiplier and crashed flag, Minesweeper's mine count). Server logic is marked `[Server]`. Visual feedback goes out via `[ClientRpc]`, such as `RpcEndGameFeedBacks(multiplier)`. Player intents use `[Command(requiresAuthority = false)]` (for example DuckRace's bet placement).
- **Feedback and audio:** each game has a `CasinoGameFeedbacks`-style presenter and FMOD SFX through `FMODUnity`.
- **Outliers:** `Card` is a visual `NetworkBehaviour` token with one hooked `SyncVar` for card data. `Bongo` is an `Item`. `Coordinator` (`ConsumableItem`) and `ElevatorManager` (`NetworkSingleton`) hold shared state rather than being `GameBase` games.

## C. Mirror + Smooth Sync (this repo)

**Mirror**
- **Version:** 96.0.1 (`Assets/Mirror/version.txt`).
- **Transports present:** KCP (kcp2k), Telepathy, SimpleWeb, FizzySteamworks (its sources are present and Steamworks.NET is in `Assets/com.rlabrecque.steamworks.net`), Threaded, Edgegap (relay and lobby), Encryption (`ThreadedEncryptionKcpTransport`), Latency, Multiplex, Middleware.
- **Managers:** `NetworkManager`, `NetworkRoomManager`, `NetworkLobbyManager`, and `NetworkManagerHUD` are all available in `Assets/Mirror/Core` and `Components`.
- **Components:** `NetworkRigidbody` and `NetworkTransform` exist, plus `PredictedRigidbody` and lag compensation. These are alternatives to Smooth Sync that I did not evaluate.

**Smooth Sync**
- **Version:** Plugin Version 3.41 (`Assets/Smooth Sync/README.txt`). The only docs are the README (no PDF or other markdown). Source is included.
- **Component:** `SmoothSyncMirror : NetworkBehaviour` (in `Smooth Sync Asset/SmoothSyncMirror.cs`). `SmoothControllerMirror` is a separate `MonoBehaviour` that registers handlers.
- **Key settings:**
  - `transformSource`: `Owner` or `Server`. `Owner` lets the client with authority send state. `Server` lets the server decide, while clients can still send Commands.
  - `whenToUpdateTransform`: `Update` or `FixedUpdate`. The source comment says `FixedUpdate` suits physics.
  - `interpolationBackTime` (default 0.1 s), `sendRate` (30), `networkChannel` (default Unreliable).
  - `extrapolationMode` (default Limited, with a 5 s time limit and an optional distance limit).
  - Per-channel sync modes (`syncPosition`, `syncRotation`, `syncScale`, `syncVelocity`, `syncAngularVelocity`) and compression flags.
  - `childObjectToSync`: a child needs two `SmoothSyncMirror` components on the parent, one that points at the child and one left blank.
- **Public methods:** `teleport()`, `teleportOwnedObjectFromOwner()`, `clearBuffer()`, `stopEasing()`, `forceStateSendNextFixedUpdate()`, `addState()`, `ResetLocalTime()`, and the `validateStateMethod` hook for checking incoming states.
- **Authority and sync:** the README says to call `clearBuffer()` on every instance when the network owner changes, or enable `isSmoothingAuthorityChanges` (adds an extra byte to handle it automatically). `OnStartAuthority` teleports the owned object.

**Physics pickup pitfalls**
- **Non-owner Rigidbodies:** the code writes `rb.linearVelocity` and `rb.angularVelocity` on non-owners (around lines 1078 and 1263). It does **not** set `isKinematic`; the kinematic checks are commented out. A dynamic body on a non-owner client will therefore also simulate locally and fight the synced state.
- **Kinematic conflict:** setting velocity on a kinematic body is likely ignored. I did not confirm this in Unity 6, so test it in the Smooth Sync example scene before choosing a setup.
- **Authority handoff:** when a pickup changes holder, call `clearBuffer()` on all instances, or enable `isSmoothingAuthorityChanges`. Without this, the interpolation buffer keeps stale states.
- **Who simulates:** use `transformSource = Server` for world pickups the server simulates. Use `Owner` only for objects a client controls.
- **Child objects:** each synced child needs its own pair of components, as described above.
- **Gravity:** extrapolation adds gravity only when `rb.useGravity` is on, so non-owner pickups keep gravity only if the flag is set.

## Open items (not verified)
- The Dissonance SDK core and the FMOD voice playback/recording classes are not in the reference folder, so the encoder, the codec, and the exact DSP chain cannot be confirmed from this code.
- I did not run any project or the Smooth Sync example scene, so the kinematic/velocity behaviour above is from reading the code.
- I did not compare the `.unity` scene contents or `PlayerVoiceVolumePersistence` internals.
