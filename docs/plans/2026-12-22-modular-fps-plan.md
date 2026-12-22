# Plan: Modular multiplayer framework + FPS/friendslop test scene
Created 2026-12-22 by Manager session. **Read this first when resuming.**

## Goal (from Sếp)
1. Split tightly-coupled code in `Assets/Script` into reusable plug-and-play modules: Interaction, Audio(SFX/FMOD), VFX(pool/particle), GameManager, Core, Input, Networking, Lobby(Steam), UI, Player.
2. Reuse SkyMail framework (`D:\project\SkyMail-Mobile\Assets\0.Main\Scripts`: SceneDirector/Bootstrap already copied to `Assets/Script/scene system`; Basic Manager = Pool/Particle; FmodSoundController) and make it work with Mirror.
3. Verify against Mirror 96.0.1 + Smooth Sync 3.41 (source in `Assets/Mirror`, `Assets/Smooth Sync/README.txt`).
4. Voice chat: ORIGINAL implementation with Dissonance-like architecture (reference = decompiled game in `C:\Users\APC\Downloads\voice chat\Assembly-CSharp`, architecture only, never copy code). Mic -> Opus(Concentus) -> Mirror unreliable -> FMOD Core playback with DSP voice filters (pitch/wobble/radio/distortion), networked FX presets.
5. FPS test scene, friendslop physics style (like R.E.P.O / Gamble With Your Friends): move, pick up/throw props, interact (doors/buttons), enter a networked minigame, light shooting + health + respawn. Host/Join LAN via KCP (ParrelSync) AND Steam lobby (FizzySteamworks).

## Decisions (Sếp answered 2026-12-22)
- Git clean at `381a62d` before dispatch.
- Workers cannot run Unity. Sếp merges branches and checks compile in Unity Editor, reports errors back.
- Voice: rebuild Dissonance-like framework routed through FMOD for voice distortion filters.
- FPS scope: all of move/shoot/health, pickup/interact, KCP LAN, Steam lobby. Focus on interaction + minigame, shooting is secondary.

## Research (done, read these instead of re-reading code)
- `docs/research/code-graph.md` - inventory, dependency graph (mermaid), 25 coupling hotspots, network usage, module split proposal, 21 risks/bugs.
- `docs/research/reference-study.md` - SkyMail Pool/Particle/FMOD API, Dissonance architecture, minigame GameBase pattern, Mirror/SmoothSync facts and physics pitfalls.

## Conventions (given to every worker)
- Module root: `Assets/FriendSloppy/<Module>/` (Runtime/, Editor/ if needed), asmdef `FriendSloppy.<Module>`, namespace `FriendSloppy.<Module>`.
- Move files with `git mv` INCLUDING `.meta` (keeps GUIDs so scenes/prefabs keep references). Never rename a class without its file.
- Do not put namespaces on classes derived from Odin `SerializedMonoBehaviour/SerializedScriptableObject`.
- Module asmdefs may reference only third-party asmdefs + lower FriendSloppy modules (no cycles). Anything still in `Assets/Script` is Assembly-CSharp and CANNOT be referenced from an asmdef.
- Only W1a commits the shared `Assets/FriendSloppy.meta`; others must not (avoid add/add conflict). Merge W1a first.
- Every task creates/updates `.claude/features/<slug>.md` and adds a row to `.claude/features/README.md`.
- Server-authoritative: validate sender in every `[Command(requiresAuthority=false)]`.

## Target dependency direction
Core <- Input, Audio, VFX, Networking, Lobby <- Interaction(Items+Inventory) <- Player <- UI <- Game(GameManager, Minigames) <- App/Samples. Voice depends only on Mirror+FMOD (+Core optional).

## Waves (each wave starts after Sếp merges previous wave; workers branch from last commit)
| Wave | Task | Role/model | Status | Branch |
|---|---|---|---|---|
| 0 | code graph research | researcher/haiku | done | task/code-graph-friendsloppy-10774ce9 (no changes, discard) |
| 0 | reference study | researcher/haiku | done | task/reference-study-skymail-voice-mirror-11fabfef (no changes, discard) |
| 1 | W1a Core+Input+Networking+Lobby+SceneFlow modules | fullstack/sonnet | merged to Dev (3f0d70e) | task/w1a-core-input-net-lobby-modules-8e1c2c5e |
| 1 | W1b Voice module (new, standalone) | fullstack/sonnet | merged to Dev (b49c3f3) | task/w1b-voice-chat-module-78b940ef |
| 1 | W1c Audio+VFX modules (move SFX/Outline, port SkyMail FMOD + Pool/Particle, networked feedback) | fullstack/sonnet | merged to Dev (c34f771) | task/w1c-audio-vfx-modules-36afbbba |
| 2 | W2a Interaction+Inventory+Player+UI decoupling (hotspots #1-#25, bugs #2,#3,#4,#6,#7,#17) | fullstack/sonnet | done, waiting merge (d50ccae,095b80e) | task/w2a-interaction-player-ui-modules-424f16f1 |
| 2 | W2b GameManager + spawn flow + network bootstrap (Bootstrap->Menu->Host/Join KCP|Steam->online scene with SceneDirector loading UI) | fullstack/sonnet | done, waiting merge (8db63d2) | task/w2b-gamemanager-spawn-network-bootstrap-71b1b636 |
| 3 | W3a Gameplay: Health/Damage, hitscan gun Item, door/button interactables, MinigameBase + 1 sample minigame | fullstack/sonnet | done, waiting merge (8db63d2) | task/w2b-gamemanager-spawn-network-bootstrap-71b1b636 |
| 3 | W3b FPS test scene editor builder (menu item generates scenes/prefabs/NetworkManager) + voice on player prefab | fullstack/sonnet | todo (after W3a) | |
| 4 | Review whole branch set vs Mirror/SmoothSync rules | reviewer/opus | todo | |

## Resume checklist
1. `mcp__orchestrator__list_tasks` to see statuses. 2. Update the table above. 3. Dispatch next wave only after Sếp merged the previous one.

## Notes
- wait_tasks truncates reports at ~5k chars. Full report: last long assistant text in `C:\Users\APC\.claude\projects\C--Users-APC-AppData-Roaming-local-agentdesk-app-worktrees-<taskId>\*.jsonl`.

- Worker reports saved in `docs/reports/W*.md`.
- Manifest fixed 2026-12-22 (230d379): added inputsystem 1.17.0, URP 17.3.0, localization 1.5.8, test-framework 1.6.0, ugui 2.0.0 (editor 6000.3.1f1 bundled versions). Compile errors readable from %LOCALAPPDATA%/Unity/Editor/Editor.log.
- Merge order wave1: W1a -> W1c -> W1b (W1a+W1c both add usings in Item.cs/PlayerInventory.cs/InteractableBase.cs: trivial conflicts).
- W1a note: namespace FriendSloppy.Input shadows UnityEngine.Input inside FriendSloppy.* namespaces; use UnityEngine.Input explicitly.
- W1c: SFXPhysicsObject now server-only collision SFX (ServerPlayHit); NetworkAudio/NetworkVfx are scene objects with NetworkIdentity, RPC by FNV-1a int id.
- W1b: Concentus 2.2.3 dll force-added (global gitignore *.dll).

- 2026-12-22: Wave 1 cherry-picked onto `Dev` with new commit convention (see root CLAUDE.md). Next waves branch from Dev.

- 2026-12-22 wave 2 done. Only conflict W2a vs W2b: `.claude/features/README.md` (each adds a row, keep both). Merge W2a then W2b.
- W2a: Smooth Sync has no asmdef -> Item toggles "SmoothSyncMirror" by type name. DOTween Rigidbody ext replaced by DOTween.To+MoveRotation. Unverified asmdef names: Unity.TextMeshPro, UnityEngine.UI, Unity.Localization, Unity.ResourceManagement.
- W2b: transport chosen by swapping Transport.active before start (one transport per session). Network objects live in MenuScene (not Bootstrap). Scene wiring steps in `.claude/features/game-flow.md` (W3b builder must follow them).
- 2026-12-22 Sếp: Dissonance core is NOT available (decompiled game only has 9 Mirror-integration files; asset cache only has free "Dissonance For Mirror Networking"). Do not restore paid Dissonance from decompiled code. Decision: use UniVoice (MIT, adrenak) + FMOD output bridge in FriendSloppy.Voice, keep FMOD voice FX presets. Task W1b2 `dcb6bcfc` branch task/w1b2-univoice-fmod-bridge-dcb6bcfc.
- Sếp to discard old review tasks already folded into Dev: 10774ce9, 11fabfef, 8e1c2c5e, 78b940ef, 36afbbba.
- W1b2 done (c0ec980): UniVoice 4.12.0 via npm scoped registry, FmodVoiceOutput : IAudioOutput, no package edits. Known gap: UniVoice MirrorServer trusts client sender id (spoofing), no jitter buffer, no proximity cutoff.
- W2c input remake (4291c6e4, task/w2c-player-input-receiver-4291c6e4): PlayerInput Unity Events on prefab -> PlayerInputReceiver -> pushes into static InputEvents (Sếp choice), local only; InputReader = rebind service, API kept. Only touches Input module + new Networking/LocalPlayerInputActivator. Manager may NOT merge; Sếp approves in Orchestrator panel.
- W2c done (d405805). Sếp must wire PlayerInput Unity Events on player prefab (see input.md).
