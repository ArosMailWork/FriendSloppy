# Cosmetics (body colour + outfit)

Module `Assets/FriendSloppy/Features/Cosmetics` (`FriendSloppy.Features.Cosmetics`, refs PlayerFeatures + Mirror).
One body colour + 7 slots: Hat, Clothes, Glasses, Necklace, Shoes, Hands, Face. Everything is free.

## Public API (`PlayerCosmetics`, player root)
- `Look` (`CosmeticLook`: `Color32 color`, `Get(slot)`, "" = none; previews not included), `Catalog`, `event LookChanged` (every copy).
- Owner only, return false when refused: `SetColor(Color32)`, `Equip(slot, id)`, `Unequip(slot)`, `Preview(slot, id)` (local try-on,
  "" = bare slot), `CancelPreview()` (all slots). `Equip` also ends that slot's preview.
- `IHandTint` (`TryGetHandColor`, `HandTintChanged`): the ONLY hand colour source (`PlayerHands` and held `Item` hand meshes follow it).

## Sync and saving
- Server authoritative: one `[SyncVar] CosmeticLook`; Commands validate (`CosmeticCatalog.IsValid`, colour must be in the palette).
  Late joiners get it with the spawn. New player: items marked `wornByDefault` (sunglasses) + first palette colour nobody wears.
- Saved on this machine: PlayerPrefs `cosmetics.look`, versioned JSON, slot names + item ids + colour hex. Written on each owner
  change, restored in `Init` via `CmdRestore` (unknown id = none, colour not in palette = keep the assigned one).

## Data: adding an item
Add an entry to `Runtime/Generated/CosmeticCatalog.asset`: unique `id` (never rename), name, slot, prefab (no colliders), anchor:
- `Body`: player pivot (lower capsule sphere centre; radius 0.4, ground y -0.4).
- `Head`: upper capsule sphere centre (y 0.35), turns with look yaw AND pitch (so it never sinks into the capsule); eyes at y +0.1.
- `Hands`: one copy per hand, hand centre, in metres. Hands themselves are never scaled.
The drawn capsule is stretched in height, so the top of the head is a flattened dome, wider than a sphere around the
`Head` origin: place things that hug the forehead with `OnHead()` (builder), and bend wide cloth with `Wrap()`.

Wrist items are thin rings of beads (a solid disc would cover the owner's view). Players change clothes at the
[wardrobe](wardrobe.md). Placeholders + palette: `FriendSloppy/Cosmetics/Build Assets` (`CosmeticsAssetBuilder`, overwrites its own 69 entries, keeps others;
palette written only when empty). `FPSTestSceneBuilder` calls `CosmeticsAssetBuilder.AddTo` and uses `Sunglasses()` for the dummies.

Placeholder counts: Hat 16, Clothes 12, Face 11, Glasses 10, Shoes 8, Necklace 7, Hands 5. The first three per slot are in
`CosmeticsAssetBuilder.cs`, the rest in its `.Hats/.Clothes/.Face/.Accessories.cs` parts. `Describe()` lists them without
writing assets (used by tests).

## Crouching
The body gets shorter in the middle only (`PlayerCrouchBody`: capsule collider + its own copy of the body mesh, feet stay).
`PlayerCrouchBody.CrouchDrop` (`IBodyCrouch`) = `headHeight - headHeightCrouch`, eased; maths in `PlayerFeatures/BodyCrouch.cs`
(`CrouchShape`, tests `PlayerFeatures/Tests/Editor/CrouchShapeTests.cs`). `PlayerCosmetics` follows it in `LateUpdate`:
`Head` anchor and Necklace move down rigidly, Shoes stay, Clothes are squeezed between `TorsoBottom` and `NeckHeight`
(direct child parts of the prefab: non-ball upright parts get shorter, the rest only move). A clothes item made of one
mesh with no children just moves down, so build clothes from parts. Owner: crouch is polled in `PlayerController`, stays on
under a low ceiling, and is frozen while ragdoll/staggered/locked state.

## Owner view / cameras
No layer. `PlayerFeatures/OwnerViewHider` makes the listed roots (`BodyVisual`, `BodyOutfit`, `HeadOutfit`) shadows-only while the
local player's `ViewCamera` renders; every other camera (a mirror) sees the full player. Hand items stay visible to the owner.

## Remove
Delete the folder, the `CosmeticsAssetBuilder` lines + asmdef ref in the FPS test builder, rebuild. Hands turn white.

Tests: `Tests/Editor/CosmeticTests.cs`, `CosmeticItemsTests.cs` (totals, ids, default).

- Without a saved look, the first default look is remembered for the run, so a re-spawn (scene change) keeps the colour.
