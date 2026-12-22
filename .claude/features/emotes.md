# Emotes (radial wheel + hands gestures)

Module `Assets/FriendSloppy/Features/Emotes/`: `Runtime/` (asmdef `FriendSloppy.Features.Emotes`; refs PlayerFeatures, Features.Hands, Input, Mirror,
TextMeshPro, UI) and `Editor/` (asmdef `...Emotes.Editor`). Built on [hands.md](hands.md) (`PlayerHands.PlayGesture`).

## Controls
Hold the emote key (action `EmoteWheel`, default **G**) -> the wheel opens and the camera stops turning (cursor stays locked). Move the mouse
towards a slot (slot 0 on top, then clockwise) -> it highlights and its name shows in the centre. Release -> the emote plays.
Release with nothing highlighted (mouse inside the deadzone) = cancel. Refused when `IsActionBlocked`, the hands are busy (item held/grab) or look is already blocked (the ping wheel is open);
the wheel closes by itself if that starts while open.

## Files
- `Runtime/EmoteSO.cs`: displayName, icon (optional), clip.
- `Runtime/EmoteLibrarySO.cs`: ordered list = wheel slots.
- `Runtime/PlayerEmotes.cs`: `NetworkBehaviour` + `IPlayerFeature` (put on the player root). Fields: `library`, `deadzone`, `maxRadius`, `serverCooldown`.
  Events for UIs: static `LocalWheelOpened/LocalWheelClosed(PlayerEmotes)`, instance `SelectionChanged(int)` (-1 = none); `Library`, `IsWheelOpen`, `SelectedIndex`.
- `Runtime/EmoteWheelUI.cs`: builds the slots at runtime from the library (icon, else name), highlight + centre name. Sits on an always-active canvas
  object; `root` (a child) is toggled.
- `Editor/EmotesAssetBuilder.cs`: menu `FriendSloppy/Emotes/Build Assets`, `Build()` (idempotent) -> `Runtime/Generated/` clips `Emote_Wave/Point/Clap/ThumbsUp.anim`,
  `Emote_*.asset`, `EmoteLibrary.asset` (order: Wave, Point, Clap, Thumbs up). Clips animate `Hand_L`/`Hand_R` `m_LocalPosition` + `m_LocalRotation` (never scale: accents are position overshoot / rotation tilt), start and end at the Hands rest pose.

## Mixing with locomotion
A gesture does not freeze the hands: `HandMotion` keeps adding walk bob/breath (scaled by `gestureMotionWeight`, default 0.5), sway, tilt and air on top of the clip,
so emotes mix with walking/running. Tune the weight on the `HandMotion` component. Clips stay position/rotation only (no scale).

## Look block (glue)
`PlayerContext.SetLookBlocked(source, bool)` / `IsLookBlocked`; `PlayerController.OnAim` ignores mouse delta while blocked. The wheel sets it on open and clears it on
close/Shutdown/disable. The wheel reads the same `OnAimEvent` delta into its own vector. See [player-features.md](player-features.md).

## Network flow
Owner: release -> checks -> `TryClaimHands(this)` -> `PlayGesture(clip)` locally (instant) -> `CmdPlayEmote(index)`.
Server: validates index in range + `serverCooldown` -> `[ClientRpc(includeOwner = false)] RpcPlayEmote(index)` -> every other copy calls `PlayGesture` on its own hands.
The owner releases the hands lock on `PlayerHands.GestureFinished`. Remote copies never claim the lock. The library must have the same order on all clients (index is sent).

## Add an emote
Create an `AnimationClip` (see hands.md "Add a clip") + `EmoteSO` (Create > FriendSloppy > Emotes > Emote), append it to the `EmoteLibrarySO`. No code.
Re-running the builder rebuilds the 4 default emotes and resets the library to those 4 (re-add custom ones after, or edit the builder).

## Setup on a player prefab
`PlayerFeatureHost` + `PlayerHands` (Hands prefab under ViewPoint) + `PlayerEmotes` with `library` assigned; HUD: `EmoteWheelUI` with `root` (child RectTransform) and `centerText`.

## Remove
Delete `Features/Emotes/`, the `PlayerEmotes`/`EmoteWheelUI` lines + asmdef refs in `FPSTestSceneBuilder`. The look-block seam in the glue can stay.

## Notes
- Not run in Unity when written: run `Tools/FriendSloppy/Build FPS Test` and check clips/wheel.
- Aim delta sign: +y = up on screen (same as the controller's pitch = -delta.y).
