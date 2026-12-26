# Feature docs

One file per feature/module. Read the matching file BEFORE changing code of that feature, update it AFTER.

| Feature | File | Summary |
|---|---|---|
| Core, Input, Networking, Lobby, SceneFlow modules | [core-modules.md](core-modules.md) | Low-level reusable asmdef modules under `Assets/FriendSloppy/`: singletons, SO events, input hub, seeded RNG, Steam lobby data, scene transitions. |
| Audio | [audio.md](audio.md) | FMOD one-shot/loop, SoundLibrary, `NetworkAudio` (server -> client RPC by id), bus volume, server-only physics SFX. |
| VFX | [vfx.md](vfx.md) | Outline, Pool/PoolManager, pooled particles via ParticleLibSO, `NetworkVfx` (server -> client RPC by id). |
| Player, UI, App modules | [gameplay-modules.md](gameplay-modules.md) | Player movement/profile, HUD panels + cursors, and the `App` composition root (`LocalManager` + `LocalPlayerBinder` + per-feature HUD bindings). Interaction was split into the two features below. |
| Game flow | [game-flow.md](game-flow.md) | Host/Join (KCP LAN or Steam lobby), `FriendSloppyNetworkManager`, server-driven player spawning, loading screen during Mirror scene change, `GameManager` state. |
| Main menu | [main-menu.md](main-menu.md) | Menu scene builder, main screen (Steam create/join, LAN, settings) and lobby screen. |
| Voice chat | [voice-chat.md](voice-chat.md) | Standalone module `Assets/ProximityVoice` (never references the game). UniVoice 4.12 (UniMic -> Opus -> Mirror) -> own FMOD `IAudioOutput` per peer (3D + DSP voice FX presets). |
| Input | [input.md](input.md) | PlayerInput (Unity Events) -> PlayerInputReceiver -> `InputEvents` hub; InputReader = rebind/persistence; local-only activator; prefab wiring steps. |
| Player features (glue) | [player-features.md](player-features.md) | `FriendSloppy.PlayerFeatures`: `IPlayerFeature` + `PlayerContext` (view point, camera, hands lock, action blockers) + `PlayerFeatureHost`; the FPS `PlayerController` knows nothing about features. |
| Stagger | [stagger.md](stagger.md) | Player knocked into a tumbling ragdoll (`PlayerStagger`, `IStaggerable`), server simulates the body, heavy-hit trigger (`StaggerImpactDetector`), staggered players can be grabbed (`IGrabGate`), test dummies. Doors slammed into players stagger them too (`SlamStagger`, `Features/SlamStagger`). |
| Grab | [grab.md](grab.md) | Plug-and-play physics grab & carry (`Features/Grab`): `Grabbable` prop + `PlayerGrabber` feature, spring carry, throw, client authority while held, server-validated. |
| Throw charge HUD | [throw-charge-hud.md](throw-charge-hud.md) | Arc under the crosshair while a throw charges (`Features/ThrowChargeHud`, `IThrowCharge`): held items and grabbed props. |
| Interact | [interact.md](interact.md) | Plug-and-play press-E interaction (`Features/Interact`): `PlayerInteract` feature, `InteractableBase`, sample `Door` + `PressButton`. |
| Hand items | [hand-items.md](hand-items.md) | Pick up items, slots 1/2 + scroll, use (left mouse), throw (`Features/HandItems`): `PlayerInventory` feature + `Item`; hands lock + speed multiplier; CarryPlayer add-on. |
| Instruments | [instruments.md](instruments.md) | Giant walkable piano + big harp (`Features/Instruments`): one `Instrument` component, notes heard by everyone, builder `InstrumentsBuilder`. |
| Interact label | [interact.md](interact.md) | Crosshair name/prompt label (`Features/InteractLabel`): `InteractTargetLabel` listens to `PlayerInteract.OnTargetInteractableChanged`. |
| Item push | [item-push.md](item-push.md) | `HeldItemPush` on an `Item` (`Features/ItemPush`): the held item nudges loose props, server decides, force by speed and mass. |
| Item sounds | [item-sounds.md](item-sounds.md) | One `ItemSounds` component on an `Item` (`Features/ItemSounds`): impact / pickup / drop / throw / use / held + state loops, sounds picked by name (`SoundId` dropdown) from the `SoundLibrary`. |
| Magic stones | [magic-stones.md](magic-stones.md) | Hand items for magic (`Features/MagicStones`): swap stone, hypnosis stone, scanner gate that throws stone carriers out; use costs team mana. |
| Weapons | [weapons.md](weapons.md) | `MeleeWeapon : Item` (`Features/Weapons`): bat/club swung with left mouse, server hit check, `IStaggerable` stagger for players, knocks props away; data-driven swing pose. |
| Sports | [sports.md](sports.md) | `Features/Sports` + `SportsBuilder`: basketball court with physical rims, bat rack, baseballs that a swing hits at 20 m/s. |
| Voice icons | [voice-chat.md](voice-chat.md) | Mic icon above a speaking player + your own mic state icon on the HUD (`ProximityVoice/Icons`, sprites drawn in code). |
| Hands | [hands.md](hands.md) | Round floating hands (`Features/Hands`): `PlayerHands` feature + Animator (idle/walk blend, `PlayGesture(clip)` one-shot); builder `FriendSloppy/Hands/Build Assets`. |
| Cosmetics | [cosmetics.md](cosmetics.md) | Synced and saved body colour + 7 outfit slots (`Features/Cosmetics`): `PlayerCosmetics`, data catalogue, placeholder builder `FriendSloppy/Cosmetics/Build Assets`. |
| Paint tub | [paint-tub.md](paint-tub.md) | Tub of paint + colour panel (`Features/PaintTub`): synced paint colour, jumping in dyes your own player. |
| Wardrobe | [wardrobe.md](wardrobe.md) | Clothes shop corner (`Features/Wardrobe`): page per slot, local try-on in the mirror, E to wear / take off, free. |
| Planar mirror | [planar-mirror.md](planar-mirror.md) | Real reflection for URP scenes (`Features/PlanarMirror`), renders only when a viewer is near and looking. |
| Emotes | [emotes.md](emotes.md) | Radial emote wheel (hold G) playing networked gesture clips on the round hands (`Features/Emotes`): `PlayerEmotes`, `EmoteWheelUI`, `EmoteSO`/`EmoteLibrarySO`, builder `FriendSloppy/Emotes/Build Assets`. |
| Ping | [ping.md](ping.md) | Apex-style ping on middle mouse (`Features/Ping`): tap = contextual, double tap = danger, hold = wheel; `PlayerPing` + `PingHud` markers + `PingWheelUI`; data table `PingTypes`. |
| FPS test scene | [fps-test-scene.md](fps-test-scene.md) | Editor builder `Tools/FriendSloppy/Build FPS Test`: FPSPlayer prefab + FPSTest scene (host/client, crates, doors, button, hand ball) under `Samples/FPSTest`. |
| Art assets | [art-assets.md](art-assets.md) | Toon shader, Rolade fonts, UI animations copied from team project SkyMail into `Assets/FriendSloppy/Art`; how the FPS test builder uses them. |
| Toon lighting | [toon-lighting.md](toon-lighting.md) | Toon shader without baking: light layers per room, light floor, shadows of the nearest lamps, brightness check. |
| Settings | [settings.md](settings.md) | `FriendSloppy.Settings`: `SettingDef`/`SettingsService` registry on PlayerPrefs + self-registering groups (controls, screen, graphics, post-processing, audio buses, voice, gameplay). |
| Settings UI | [settings-ui.md](settings-ui.md) | `UI/Settings`: `EscapeMenu` (Resume/Settings/Leave/Quit) + `SettingsMenu` built at runtime from the settings registry (slider/toggle/choice/rebind rows, confirm dialog), `CrosshairBinding`. |
| Team shop | [shop.md](shop.md) | Team wallet, buy and unlock outfits at a counter (throw goods into the basket, buy / refresh buttons). |
| Radio | [radio.md](radio.md) | Hand item that plays a synced music loop (`Features/Radio`): `Radio : Item`, voice distance curve, builder `RadioBuilder.Create`. |
| Module switches | [module-switches.md](module-switches.md) | One asset with a tick box per module for the FPS test scene (`Tools/FriendSloppy/Modules`). |
| Room reset | [room-reset.md](room-reset.md) | `Features/RoomReset`: per-room box volume + button that puts the room's networked objects back at their start pose; `IRoomResettable` hook. |
| Fall respawn | [fall-respawn.md](fall-respawn.md) | `Features/FallRespawn`: 10 s below the kill height -> back to a spawn point. |
| Drunk | [drunk.md](drunk.md) | Bar bottles (`Features/Drunk`): smash or throw to break, everyone nearby gets a nausea screen and a drunk voice for 30 s; builder `BarBuilder.Build`. |
| Expedition | [expedition.md](expedition.md) | `Features/Expedition`: map board + truck in the waiting room, travel to the map, quota, round result (`ExpeditionSession.ReportResult`); builder `ExpeditionBuilder`. |
| Team status HUD | [team-status.md](team-status.md) | `Features/TeamStatus`: team money (top left) and DAY (top right) synced to every client; builder `TeamStatusBuilder`. |
| Inventory HUD | [inventory-hud.md](inventory-hud.md) | `Features/InventoryHud`: 2 slot boxes bottom right with item pictures and names, the selected one framed; display only. |
| Ritual | [ritual.md](ritual.md) | `Features/Ritual`: ritual round (mana circle that burns items, 1-3 side circles with chalk and candles, 1-3 living sacrifices, 5 min timer, HUD), builder `RitualBuilder`. |
| Mansion map | [mansion.md](mansion.md) | Editor builder `Tools/FriendSloppy/Build Mansion Scene` (`Samples/Mansion`): interior house from data tables (rooms, furniture, props, lights, markers) on the shared playable-scene shell. |
| NPCs | [npc.md](npc.md) | `Features/Npc`: NavMesh built at run time, wanderers and the heretic hunter |
| Ghost | [ghost.md](ghost.md) | `Features/Ghost`: dead players watch the living as ghosts (`PlayerGhost`), revival altar in the waiting room. |
| Handcuffs | [handcuffs.md](handcuffs.md) | `Features/Handcuffs`: cuffed player is blocked, a friend frees them; nobody able to act = round lost |
| Rope | [rope.md](rope.md) | `Features/Rope`: hand item that ties a knocked-out body for 90 s; sold at the stone stand, travels between maps |
