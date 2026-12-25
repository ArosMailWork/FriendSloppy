# FPS test scene (sample builder)

Generates a playable first-person multiplayer test (player prefab + scene) so the features can be tried without Steam/HUD/menu.
Folder `Assets/FriendSloppy/Samples/FPSTest/`: `Editor/FPSTestSceneBuilder.cs` (asmdef `FriendSloppy.Samples.FPSTest.Editor`, Editor only),
`Runtime/` (asmdef `FriendSloppy.Samples.FPSTest`: `FPSTestCameraBinder`, `FPSTestPlayerBody`), `Generated/` (output, safe to delete and rebuild).
Samples may reference anything; nothing references samples.

## Build
Menu `Tools/FriendSloppy/Build FPS Test`, or code `FPSTestSceneBuilder.Build()` (returns a multi-line report, no dialogs).
Idempotent: assets are overwritten in place, the scene is rebuilt from scratch. Aborts (report line "ABORTED") if another scene has unsaved changes.
Result scene: `Generated/FPSTest.unity` (also added to Build Settings, left open).

## How to test
- Single editor: open `FPSTest`, Play, click **Host** (top-left HUD). Walk around alone.
- Two players: ParrelSync clone: original = **Host**, clone = **Client** (address `localhost`). Both open `FPSTest`, press Play.
- On-screen help (`FPSTestCameraBinder.OnGUI`): word-wrapped, bottom-anchored above the `VoiceHudIcon` mic; its size constants mirror that icon's margin + size, update both together.
- Controls (also shown on screen): WASD, mouse, Space, Shift, Ctrl, E interact, hold RMB grab a prop, scroll = distance, hold Q while grabbing = charge throw (release = throw), MMB ping (hold = wheel, double tap = danger), LMB use held item (swing the bat), 1/2 or scroll = select slot, Q throw / call the swap stone back.

## What is in the scene
Floor 40 (x -20..20) x 60 m (z -20..40) + border walls; room 1 z -20..0, room 2 z 0..10, room 3 z 10..40 (see Rooms below). Ramp + platform (east), 6 stairs (west), 4 spawn points (`PlayerSpawnPoint`, z = -16),
6 grab crates (0.5-60 kg), 4 co-op carry props near the spawn (`CarryProps`, z = -12.5: ball 1 kg, box 5 kg, barrel 20 kg, heavy block 120 kg = needs 3 players at 45 kg lift each), wall A with a hand-opened door, wall B with a door opened by a red `PressButton` (south face, x = -3),
`InteractHUD` canvas (`ThrowChargeHud` charge arc under the crosshair + `GrabHud` "Too heavy" hint, see [grab.md](grab.md); crosshair dot + `InteractTargetLabel` name/prompt below the arc + `EmoteWheelUI` radial emote wheel, see [emotes.md](emotes.md); `PingHud` markers + `PingWheelUI`, see [ping.md](ping.md); the crosshair dot follows the Gameplay > Crosshair setting via `CrosshairBinding`), `MenuCanvas` (Esc menu + settings menu, sort order 100, Rolade fonts, see [settings-ui.md](settings-ui.md)), one pick-up `HandBall` (Item), one pick-up `Bat` (`MeleeWeapon`, lying at (1.5, -6), see [weapons.md](weapons.md); its Model has an Animator with empty placeholder clips), a directional light, camera, `NetworkManager` object, `FPSTestCameraBinder`, `VoiceChatManager` + `VoiceHudIcon` (see [voice-chat.md](voice-chat.md)).
All props are scene objects (NetworkIdentity), so `spawnPrefabs` is empty.
Every prop, the HandBall and the Bat carry `PropImpactSound` ([item-sounds.md](item-sounds.md)); HandBall and Bat also `HeldItemPush` ([item-push.md](item-push.md)).

`Managers` (NetworkIdentity + `PlayerSpawnManager` + `GameManager`): used when the main menu loads this scene as the online map ([game-flow.md](game-flow.md)), idle when playing the scene directly. `VoiceHudIcon` is its own object because the scene's `VoiceChatManager` destroys itself when the menu already made one.

**Bathroom corner** (`BuildBathroom`, south-west): paint tub at (-17.7, -18.5), colour panel on the west wall beside it (z = -16.4), 4 x 2 m mirror on the west wall (z = -13), wardrobe angled beside it (-18.6, -10.5, see [wardrobe.md](wardrobe.md)), see [paint-tub.md](paint-tub.md), [planar-mirror.md](planar-mirror.md). 

## Rooms (positions are constants in the builder; each module has a tick box, see [module-switches.md](module-switches.md))

| Room | Object | Centre (x, z) | Covers x / z |
|---|---|---|---|
| 1 | Expedition car and map board ([expedition.md](expedition.md)) | 7.5, -15 / 4.8, -17.2 | car 6.5..8.5 / -17.25..-12.75 |
| 2 | Bar (guests on -z, shelf against wall B) | 7, 8.4 | 4.95..9.05 / 7.55..9.75 |
| 2 | Giant piano | -12.5, 5 | -16.3..-8.7 / 3.95..6.05 |
| 2 | Big harp | 6, 2.5 | 4.65..7.35 / 2.3..2.7 |
| 3 | Basketball court | -10, 25 | -15.5..-4.5 / 16..34 (poles 0.6 m behind) |
| 3 | Bat rack + baseball stand | 4, 13 | 3.3..7 / 12.75..13.25 |

The old ramp platform (x 10..14, height 2.7) reaches into room 2 up to z 1.5. Room reset: one volume per room, inset by half a wall; buttons at (2.2, -0.25), (2.2, 0.25), (-4, 10.25). The player also gets `DrunkEffect` and `FallRespawn`.

Batch build (project closed in Unity):
`"C:/Program Files/Unity/Hub/Editor/6000.3.1f1/Editor/Unity.exe" -batchmode -projectPath D:/project/FriendSloppy -executeMethod FriendSloppy.Samples.FPSTest.Editor.FPSTestSceneBuilder.BuildBatch -logFile -`
(`BuildBatch` exits with code 1 when the build aborts or fails.)

## Player prefab `FPSPlayer` (layer `Player`, created in TagManager if missing)
NetworkIdentity, Rigidbody (interpolate, freeze X/Z rotation, gravity off: the controller has its own), CapsuleCollider (zero friction),
`NetworkRigidbodyUnreliable` (ClientToServer: the owner simulates, copies without authority become kinematic), `PlayerFeatureHost`
(ViewPoint child, Body), `PlayerController`, `FPSTestPlayerBody`, `PlayerInteract`, `PlayerGrabber`, `PlayerInventory` (2 slots, Hand/Pocket/ThrowPoint children; the grip socket is `Hands/Hand_R/GripSocket`, see [hand-items.md](hand-items.md)),
`PlayerInputReceiver` + `PlayerInput` (FriendSloppyInput, map Player, Invoke Unity Events, disabled) + `LocalPlayerInputActivator`
`PlayerEmotes` on the root (library from `EmotesAssetBuilder.Build()`, hold G for the wheel), `PlayerPing` (middle mouse, see [ping.md](ping.md)), `Hands` prefab (round hands, built by `HandsAssetBuilder.Build()` on every build, instance under ViewPoint; see [hands.md](hands.md); the camera binder keeps renderers under ViewPoint visible), with every action event of the map wired to `PlayerInputReceiver.OnXxx` (see [input.md](input.md)), capsule `BodyVisual`.
`PlayerStagger` + `StaggerImpactDetector` + a `Grabbable` (grabbable only while staggered, see [stagger.md](stagger.md)) are on the root; the `PlayerGrabber.aimMask` includes the Player layer so staggered players can be aimed at.
Interact masks = everything except the Player layer and Ignore Raycast. Pivot of the player = centre of the lower capsule sphere (controller convention).

## Why these choices
- **Plain Mirror `NetworkManager`** instead of `FriendSloppyNetworkManager`: that one spawns through `PlayerSpawnManager` only after a Mirror scene change; a single-scene test never changes scene. Plain manager + `autoCreatePlayer` + `PlayerSpawnPoint` start positions spawns players.
- **`NetworkRigidbodyUnreliable`** instead of Smooth Sync (no asmdef, cannot be referenced).
- **Sample camera binder** instead of `LocalManager` (needs HUD setup): uses `PlayerFeatureHost.LocalPlayerReady` + `SetViewCamera`. The own body is hidden by `OwnerViewHider` (only from the view camera).
- **`FPSTestPlayerBody`** sets `PlayerController.hasBody = true` on every copy; the controller only moves a player with `hasBody` and nothing in the project writes it yet.
- **`Generated/Resources/PlayerSettings.asset`**: `PlayerController` loads `Resources/PlayerSettings` and no such asset is in the repo.
- **Outline**: real shaders/materials live in `VFX/Runtime/Resources` (see [interact.md](interact.md)); the former stand-ins are gone.
- **Art**: materials use the toon shader `Roystan/ToonURP` (URP Lit fallback); TMP texts use Rolade fonts; see [art-assets.md](art-assets.md). Rebuild the scene after pulling.

**Shop** at (-13, 0, -17), see [shop.md](shop.md). **Stone stand** beside it at (-10.4, 0, -17), see [magic-stones.md](magic-stones.md). **Radio** at (-1, 0, -6), off at start, see [radio.md](radio.md).

**Stagger dummies** (`StaggerDummies`, 2 red capsule NPCs with a nose cube, z = -9, x = -2 / 2): `StaggerDummy` (own asmdef `Runtime/Stagger/FriendSloppy.Samples.FPSTest.Stagger`, because a Mirror NetworkBehaviour makes the weaver process its assembly and it rejects `FPSTestPlayerBody` writing the `hasBody` SyncVar), `StaggerImpactDetector`, `Grabbable`, server-simulated like props. Throw the 5 kg box hard at one -> it tumbles, then stands up; a small ball does nothing; grab it with RMB only while it is down. Both doors carry `SlamStagger` (a door swung into a player staggers them, see [stagger.md](stagger.md)).

Props use `NetworkTransformUnreliable` ServerToClient (the server simulates grabbed props); the grab beam uses `Features/Grab/Runtime/Resources/GrabBeam.mat` (see grab.md).
Builder note: `SetMask` writes `m_Bits` with `uintValue` (intValue clamped the mask to 0, so the grab aim ray hit nothing).

## Known gaps
- Steam/`PlayerProfile`/`SteamIdComponent`, HUD (`LocalManager`; the interaction label is a sample canvas), audio (FMOD) are not part of the test (voice chat is, see above).
- `HandBall`: no `SpawnableSO`, no hand rig (the round hand holds it), localisation falls back to the typed name. Untested at runtime.
- Cross-assembly write of the `hasBody` SyncVar field is a plain field write (not synced); each copy sets it itself.
- Unity was not run when this was written: report anything odd from the first Play to the next session.

## Player body (builder constants)
Capsule height 1.15 m, radius 0.4; `ViewPoint` 0.45 above the pivot (0.15 crouched). Hands 0.25 m (see [hands.md](hands.md)). Body colour, outfit and the default sunglasses come from `PlayerCosmetics` (see [cosmetics.md](cosmetics.md)); `BodyOutfit` / `HeadOutfit` are its anchors.

Shared shell: `FPSTestSceneBuilder.BuildPlayableScene` (player, network, voice, UI) and `AddCarryProp` / `AddHandItem` are also used by the [mansion map](mansion.md).
