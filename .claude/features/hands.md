# Hands (round floating hands, animator base)

Module `Assets/FriendSloppy/Features/Hands/`: `Runtime/` (asmdef `FriendSloppy.Features.Hands`, refs PlayerFeatures + Mirror) and
`Editor/` (asmdef `...Hands.Editor`, Editor only). Cartoon co-op style: two spheres (no arms). Locomotion motion is procedural (`HandMotion`), the Animator only plays gestures. Base of the
Emotes feature ([emotes.md](emotes.md)): plays any `AnimationClip` one-shot.

## Files
- `Runtime/PlayerHands.cs`: `IPlayerFeature` on `HandsRoot`.
- `Runtime/HandMotion.cs`: procedural motion layers (below), component on `HandsRoot`, optional (no component = static hands).
- `Editor/HandsAssetBuilder.cs`: menu `FriendSloppy/Hands/Build Assets`, or `HandsAssetBuilder.Build()` (returns the prefab). Idempotent.
- `Runtime/Generated/` (output, rebuildable): `HandMaterial.mat` (toon shader `Roystan/ToonURP`, URP Lit fallback; white), `Hands_Rest.anim` (static rest pose),
  `Hands_GesturePlaceholder.anim`, `HandsAnimator.controller`, `Hands.prefab`.

## Rig
`HandsRoot` (Animator + PlayerHands) under the player's `ViewPoint` (follows pitch/yaw on every copy) with `Hand_L`, `Hand_R`
(sphere 0.25 m, no collider, at +-0.4, -0.3, 0.72). Clips animate `localPosition` + `localRotation` of paths `Hand_L` / `Hand_R`. **Scale is NEVER keyed or changed** (no squash/stretch/swell/pop): hands only move and rotate.

## Animator
Base layer: `Locomotion` (static `Hands_Rest` clip, no parameters) and `Gesture` (placeholder clip).
AnyState -[trigger `Gesture`]-> Gesture (can transition to itself = restart); Gesture -[exit time 1]-> Locomotion;
Gesture -[trigger `StopGesture`]-> Locomotion.

## API (`PlayerHands`)
- `bool PlayGesture(AnimationClip clip)`: plays once (restarts a running one). False if clip null, component disabled or not initialised.
  Uses an `AnimatorOverrideController` that swaps the placeholder clip. Does NOT claim the hands lock; the caller decides.
- `void StopGesture()`, `bool IsGesturePlaying`, `event Action GestureFinished` (also fired by StopGesture).
- `Transform LeftHand, RightHand`; `void RefreshTint()` (re-reads `IHandTint`; runs by itself on `HandTintChanged`); `void SetAnimating(bool)`
  (pause/resume the Animator).
- Tint: first `IHandTint` on the player -> `MaterialPropertyBlock` (`_BaseColor` + `_Color`) on `handRenderers`, at Init.
  The toon shader colour property is `_Color` (already set), so no tint code change was needed.
- `enabled = false` hides the hands and stops the Animator (feature off).

## Procedural motion (`HandMotion`)
`LateUpdate` (after the Animator wrote the pose) adds an offset (position, rotation only) to `Hand_L`/`Hand_R`. Never accumulates: pose = base + offset,
where base = what the Animator wrote this frame; if the transform still equals what HandMotion wrote last frame (Animator off / property not rewritten)
the old offset is removed first (`Apply`). Fixed bug: the old scale offset multiplied the current scale every frame and grew to 100x or shrank to 0. Works on every copy:
velocity comes from the root position delta (remote copies are kinematic), look from the HandsRoot world yaw/pitch. While `PlayerHands.IsGesturePlaying` the gesture
OVERLAYS locomotion: all layers keep running on top of the clip pose; only breath + walk bob are scaled by `gestureMotionWeight` (default 0.5, so the gesture stays
readable), blended in/out smoothly at `gestureFade` (1/s). Sway, tilt and air stay at full weight. No extra accumulation guard is needed: during a gesture the
Animator rewrites the pose each frame (base differs from what we wrote, used as is); otherwise the old offset is removed first. All values below are serialized, grouped per layer:
1. **Breath** (`period`, `height`, `tilt`): slow sin on y + pitch, hands out of phase, fades while walking.
2. **Walk** (`strideLength`, `fullSpeed`, `sprintSpeed`, `sprintMultiplier`, `amplitude` xyz, `roll`, `easeIn`): phase advances by smoothed
   distance travelled / `strideLength` (steps sync with the ground, keeps running while the amplitude eases out). Figure-8: x = sin p,
   y = sin 2p, z = cos p, hands half a cycle apart (arm swing). Amplitude = smoothstep(speed/`fullSpeed`) x sprint multiplier.
3. **Sway** (`gain`, `max`, `settleTime`, `rotation`): yaw/pitch change pushes the hands the opposite way, critically damped spring returns.
4. **Tilt** (`gain`, `roll`, `maxAccel`, `follow`): hands trail strafe/forward acceleration (offset + roll).
5. **Air** (`groundCheck`, `lift`, `landKick`, `minFall`, `stiffness`, `damping`): grounded = ray down from the view point
   (`PlayerController` exposes no grounded flag; length must exceed eye height ~0.85 m, 0.55 m crouched; `groundCheck` 1.15). Airborne: hands float up `lift`;
   landing kicks an underdamped spring down by fall speed (ignored below `minFall`).
Damping is frame-rate independent (`1 - exp(-k dt)`, SmoothDamp, spring step capped at 33 ms). Add a layer = add its offset in `Evaluate`.

## Prefab setup
`HandsAssetBuilder` rest pose (`RestLeft`, `RestRight`, `HandSize`, hand names) is public: the Emotes builder starts/ends its clips there.
Run the builder, put `Hands.prefab` under the player's ViewPoint (zero local position). Player needs `PlayerFeatureHost`.
Local first-person view: do not hide renderers under the ViewPoint (the FPS test binder skips them).

## Add a clip (e.g. wave)
Make an `AnimationClip` that animates `Hand_L`/`Hand_R` `localPosition` + `localRotation` (path relative to HandsRoot; include
every property you touch for the whole clip; never add scale curves) -> `hands.PlayGesture(clip)`. A looping clip never ends: call `StopGesture()`.

## Risks / notes
- The Animator rewrites the hand transforms every frame, so it fights scripts that move them (e.g. `PlayerHandButtonAnimation` with
  DOTween). That component is not on the FPS test player; if used with these hands set `handBones` = `Hand_R`/`Hand_L` and wrap the press
  in `SetAnimating(false)` / `SetAnimating(true)`.
- HandItems/Interact do not reference this module. A held item is a child of `Hand_R/GripSocket` (localScale = 1/`HandSize`, so unit world scale under the 0.25 sphere; the hand scale is uniform, so no shear). The builder sets `inventory.handTransform` to it.
- `PlayerHands` implements `IHandSwing` (`PlayerFeatures`): `SwingRestPosition` is the authored right hand pose and `SetSwingOffset(position, rotation)` adds an extra pose to the right hand on top of `HandMotion` until set to zero/identity again (used by `MeleeWeapon`). Position and rotation only, never scale.
- Not run in Unity when written: verify by running the builder. After pulling this change run `FriendSloppy/Hands/Build Assets` (it deletes
  the old `Hands_Idle`/`Hands_Walk` clips, adds `Hands_Rest` and `HandMotion` to the prefab), then the FPS test builder.

## Remove
Delete `Features/Hands/`, the `HandsAssetBuilder` lines in `FPSTestSceneBuilder` (+ asmdef refs) and the Hands instance on the prefab.

## Press reach
`IHandReach.Reach(worldPoint, normal, leftHand)` (`PlayerFeatures`, implemented by `PlayerHands`): a hand flies to the surface point, its surface touches it (centre = point + normal x hand radius, radius read from the hand's scale, 0.125 m), holds 0.1 s and comes back. No arm-length limit (the hands have no arm mesh); only the safety cap `HandReachLimit.Distance` 10 m, shared with the server check in `CmdReach`. Time out = time back, 0.11 s (up to 0.7 m from the eye) to 0.17 s (3 m and more): 0.32-0.44 s total (`HandReach`: pure timing and target, tests in `Hands/Tests`). Position only, never scale. The point stays in world space while the player moves or turns (`HandMotion` runs at execution order 100, after the controller turned the ViewPoint). A press during a reach carries on from where the hand is (`HandReach.Offset`, one state per hand): no jump, and fast pressing keeps the hand out. Refused during a gesture, or for the right hand mid-swing; stagger, grab or a gesture cancels it. A hands-lock owner marked `IRightHandClaim` (held item) leaves the left hand free.
Old version tested 2026-12-24 on LAN both ways (left hand with an item, right when empty, scale unchanged). The touch-the-point version is only compiled and unit-tested, not yet seen in a running game.
