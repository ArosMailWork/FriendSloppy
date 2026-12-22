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
- Controls (also shown on screen): WASD, mouse, Space, Shift, Ctrl, E interact, hold LMB grab crate, scroll = distance, Q throw, 1/2/3 slots.

## What is in the scene
Floor 40x40 + border walls, ramp + platform (east), 6 stairs (west), 4 spawn points (`PlayerSpawnPoint`, z = -16),
6 grab crates (0.5-60 kg), wall A with a hand-opened door, wall B with a door opened by a red `PressButton` (south face, x = -3),
one pick-up `HandBall` (Item), a directional light, camera, `NetworkManager` object, `FPSTestCameraBinder`.
All props are scene objects (NetworkIdentity), so `spawnPrefabs` is empty.

## Player prefab `FPSPlayer` (layer `Player`, created in TagManager if missing)
NetworkIdentity, Rigidbody (interpolate, freeze X/Z rotation, gravity off: the controller has its own), CapsuleCollider (zero friction),
`NetworkRigidbodyUnreliable` (ClientToServer: the owner simulates, copies without authority become kinematic), `PlayerFeatureHost`
(ViewPoint child, Body), `PlayerController`, `FPSTestPlayerBody`, `PlayerInteract`, `PlayerGrabber`, `PlayerInventory` (3 slots, Hand/Pocket/ThrowPoint children),
`PlayerInputReceiver` + `PlayerInput` (FriendSloppyInput, map Player, Invoke Unity Events, disabled) + `LocalPlayerInputActivator`
with every action event of the map wired to `PlayerInputReceiver.OnXxx` (see [input.md](input.md)), capsule `BodyVisual`.
Interact/grab masks = everything except the Player layer and Ignore Raycast. Pivot of the player = centre of the lower capsule sphere (controller convention).

## Why these choices
- **Plain Mirror `NetworkManager`** instead of `FriendSloppyNetworkManager`: that one spawns through `PlayerSpawnManager` only after a Mirror scene change; a single-scene test never changes scene. Plain manager + `autoCreatePlayer` + `PlayerSpawnPoint` start positions spawns players.
- **`NetworkRigidbodyUnreliable`** instead of Smooth Sync (no asmdef, cannot be referenced).
- **Sample camera binder** instead of `LocalManager` (needs HUD setup): uses `PlayerFeatureHost.LocalPlayerReady` + `SetViewCamera`, hides the own body (shadow only).
- **`FPSTestPlayerBody`** sets `PlayerController.hasBody = true` on every copy; the controller only moves a player with `hasBody` and nothing in the project writes it yet.
- **`Generated/Resources/PlayerSettings.asset`**: `PlayerController` loads `Resources/PlayerSettings` and no such asset is in the repo.
- **Outline stand-ins** `Generated/Resources/Materials/OutlineMask|OutlineFill` (flat yellow unlit): `InteractableBase` adds an `Outline` that needs those Resources, which are missing from the repo. Hover = yellow tint. Delete when real ones exist.

## Known gaps
- Steam/`PlayerProfile`/`SteamIdComponent`, HUD (`LocalManager`, interaction prompt), audio (FMOD), voice are not part of the test.
- `HandBall`: no `SpawnableSO`, no hand rig (held item is invisible in hand), localisation falls back to the typed name. Untested at runtime.
- Cross-assembly write of the `hasBody` SyncVar field is a plain field write (not synced); each copy sets it itself.
- Unity was not run when this was written: report anything odd from the first Play to the next session.
