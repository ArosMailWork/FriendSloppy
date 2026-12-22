# Hands (round floating hands, animator base)

Module `Assets/FriendSloppy/Features/Hands/`: `Runtime/` (asmdef `FriendSloppy.Features.Hands`, refs PlayerFeatures + Mirror) and
`Editor/` (asmdef `...Hands.Editor`, Editor only). Cartoon co-op style: two spheres (no arms) driven by an Animator. Base of the
Emotes feature ([emotes.md](emotes.md)): plays any `AnimationClip` one-shot.

## Files
- `Runtime/PlayerHands.cs`: `IPlayerFeature` on `HandsRoot`.
- `Editor/HandsAssetBuilder.cs`: menu `FriendSloppy/Hands/Build Assets`, or `HandsAssetBuilder.Build()` (returns the prefab). Idempotent.
- `Runtime/Generated/` (output, rebuildable): `HandMaterial.mat` (URP Lit, white), `Hands_Idle.anim` (loop), `Hands_Walk.anim` (loop),
  `Hands_GesturePlaceholder.anim`, `HandsAnimator.controller`, `Hands.prefab`.

## Rig
`HandsRoot` (Animator + PlayerHands) under the player's `ViewPoint` (follows pitch/yaw on every copy) with `Hand_L`, `Hand_R`
(sphere 0.12 m, no collider, at +-0.22, -0.22, 0.4). Clips animate `localPosition`/`localScale` of paths `Hand_L` / `Hand_R`.

## Animator
Base layer: `Locomotion` (1D blend tree Idle(0)/Walk(1) on float `Speed`) and `Gesture` (placeholder clip).
AnyState -[trigger `Gesture`]-> Gesture (can transition to itself = restart); Gesture -[exit time 1]-> Locomotion;
Gesture -[trigger `StopGesture`]-> Locomotion.

## API (`PlayerHands`)
- `bool PlayGesture(AnimationClip clip)`: plays once (restarts a running one). False if clip null, component disabled or not initialised.
  Uses an `AnimatorOverrideController` that swaps the placeholder clip. Does NOT claim the hands lock; the caller decides.
- `void StopGesture()`, `bool IsGesturePlaying`, `event Action GestureFinished` (also fired by StopGesture).
- `Transform LeftHand, RightHand`; `void RefreshTint()` (re-reads `IHandTint`, call when the colour changes); `void SetAnimating(bool)`
  (pause/resume the Animator).
- `Speed` = horizontal root position delta / dt / `maxSpeed` (position, not Rigidbody velocity: remote copies are kinematic).
- Tint: first `IHandTint` on the player -> `MaterialPropertyBlock` (`_BaseColor` + `_Color`) on `handRenderers`, at Init.
- `enabled = false` hides the hands and stops the Animator (feature off).

## Prefab setup
`HandsAssetBuilder` rest pose (`RestLeft`, `RestRight`, `HandSize`, hand names) is public: the Emotes builder starts/ends its clips there.
Run the builder, put `Hands.prefab` under the player's ViewPoint (zero local position). Player needs `PlayerFeatureHost`.
Local first-person view: do not hide renderers under the ViewPoint (the FPS test binder skips them).

## Add a clip (e.g. wave)
Make an `AnimationClip` that animates `Hand_L`/`Hand_R` `localPosition`/`localRotation`/`localScale` (path relative to HandsRoot; include
every property you touch for the whole clip) -> `hands.PlayGesture(clip)`. A looping clip never ends: call `StopGesture()`.

## Risks / notes
- The Animator rewrites the hand transforms every frame, so it fights scripts that move them (e.g. `PlayerHandButtonAnimation` with
  DOTween). That component is not on the FPS test player; if used with these hands set `handBones` = `Hand_R`/`Hand_L` and wrap the press
  in `SetAnimating(false)` / `SetAnimating(true)`.
- HandItems/Interact are untouched. A held item and the hands show at once (no hiding yet).
- Not run in Unity when written: verify by running the builder.

## Remove
Delete `Features/Hands/`, the `HandsAssetBuilder` lines in `FPSTestSceneBuilder` (+ asmdef refs) and the Hands instance on the prefab.
