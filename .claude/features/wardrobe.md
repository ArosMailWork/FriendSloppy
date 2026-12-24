# Wardrobe (try on and wear outfits)

Module `Assets/FriendSloppy/Features/Wardrobe` (asmdef `FriendSloppy.Features.Wardrobe`, refs Cosmetics, Interact,
PlayerFeatures, VFX, Mirror, TMP). Uses only the public API of Cosmetics. Locking comes from `PlayerCosmetics.IsUnlocked`. No networking of its own.

## Behaviour
- One icon tab per `CosmeticSlot` (enum order) above the cells. Aiming at a tab shows the slot name; E opens page 1 of it.
  The open tab has a gold plate with a dark icon. The wardrobe starts on the first slot.
- 9 cells (3 x 3) per page; a slot has as many pages as it needs; an empty slot has one empty page.
- `<` / `>` are fixed buttons at both ends of the title board (E), wrap inside the open slot. Title: slot name + `page x / y`.
- Every tab or page press: doors shut (0.25 s), content swaps, stay shut 0.1 s, doors open (0.25 s); title fades with
  them. Pressing again is always allowed (last choice wins; an opening door turns back). Cells cannot be aimed at, previewed
  or worn unless the doors are fully open. Disabling mid-animation jumps to open with the chosen content.
- Two folding doors (2 leaves x 0.28 m each side, y 0.16-1.125) cover the cells only; open, each folded pair stands
  35 degrees forward beside the cabinet. No colliders.
- The hand reaches for every wardrobe press (`PlayerInteract.ReachForTarget`), unless the hands are busy with something
  that claims both (grab, emote).
- Aiming at an item: yellow outline + name/prompt + `PlayerCosmetics.Preview` (only you; visible in the mirror).
  Looking away, walking off or a blocked state cancels it.
- E wears the item (synced by `PlayerCosmetics`); E on the worn item takes it off. Worn = green "WORN" plate.
- Items not bought yet (see [shop](shop.md)) show "LOCKED" (dark red plate, `WardrobeCell.lockedMaterial`): try-on works, E does not wear. Sounds `wd_*` via `GameSfx` ([audio](audio.md)).
- Page, marks and preview are local, so several players can use it at once.

## Files
| File | Purpose |
|---|---|
| `Runtime/Wardrobe` | Tabs, pages, content from the catalogue at runtime, preview, wear / take off |
| `Runtime/WardrobeCell` | Item model scaled into the cell (colliders removed; hand items sit on a stand-in hand), worn mark |
| `Runtime/WardrobePageButton` | Fixed `<` / `>` button |
| `Runtime/WardrobeDoor` | Pose of one folding door (visual only) |
| `Runtime/WardrobeTransition` | Pure shut / swap / open timing, durations at the top (tests in `Tests/Editor`) |
| `Runtime/WardrobeTab` | Category tab; `Wardrobe` clones one inactive template per slot at start |
| `Runtime/WardrobeIcons` | White category icons drawn in code (one shape per slot) |
| `Runtime/WardrobeInteractable` | `IInteractable` on a plain MonoBehaviour: `InteractableBase` would send hover/press commands |
| `Runtime/WardrobePages` | Pure paging state: open slot + page (tests in `Tests/Editor`) |
| `Editor/WardrobeBuilder` | Builds the cabinet (3 x 3 cells + tab template) from primitives; sizes are constants at the top |

## Extend
New item = new entry in `CosmeticCatalog` (no code, no scene rebuild). More cells = change `Columns` / `RowY` and rebuild.
New slot = append to `CosmeticSlot`: its tab appears without a rebuild (tabs share `TabsWidth`), showing the first letter
until it has an icon.

Real icon art: on the scene's `Wardrobe` component set `Icons`, element = slot index (Hat 0, Clothes 1, Glasses 2,
Necklace 3, Shoes 4, Hands 5, Face 6); a white sprite, any size (it is fitted to the tab, and tinted dark when open).
Empty elements keep the drawn icon. A scene rebuild clears the list, so then set it in the builder too.

## Traps
- The player picks the target whose pivot is closest to the aim line, so keep tab and cell pivots apart (`TabY`).
- 3D text built from an editor script must set `anchoredPosition3D`; `localPosition` alone is not saved reliably.
- To replace only the wardrobe in FPSTest, call `WardrobeBuilder.Build` from a temporary editor script (do not re-run the
  full scene builder).

Checked 2026-12-24 (batch Play Mode, 1.3 m and 2 m): shut doors cover every cell, open doors leave cells, tabs, title
and mirror free, last quick press wins, the hand reaches on every press; `<` / `>` accept about 8 degrees off centre at
1.3 m and 4-6 degrees at 2 m. Not tried by hand.

## Placement (FPSTest)
`FPSTestSceneBuilder`: `WardrobePosition`, `WardrobeYaw`. The mirror shows you straight along its normal, so the wardrobe
is turned about 57 degrees away from it: standing 1.3-2 m in front you see the cabinet and yourself. Keep that if moved.

## Remove
Delete the folder, the `WardrobeBuilder.Build` call + asmdef ref in the FPS test builder, rebuild.
