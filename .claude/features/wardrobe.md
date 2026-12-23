# Wardrobe (try on and wear outfits)

Module `Assets/FriendSloppy/Features/Wardrobe` (asmdef `FriendSloppy.Features.Wardrobe`, refs Cosmetics, Interact,
PlayerFeatures, VFX, Mirror, TMP). Uses only the public API of Cosmetics. Everything is free. No networking of its own.

## Behaviour
- One page = one slot (enum order); more items than cells = further pages of that slot; an empty slot keeps one page.
- The two open doors are the page buttons (E on `<` / `>`), wrap around.
- Aiming at an item: yellow outline + name/prompt + `PlayerCosmetics.Preview` (only you; visible in the mirror).
  Looking away, walking off or a blocked state cancels it.
- E wears the item (synced by `PlayerCosmetics`); E on the worn item takes it off. Worn = green "WORN" plate.
- Page, marks and preview are local, so several players can use it at once.

## Files
| File | Purpose |
|---|---|
| `Runtime/Wardrobe` | Pages, content from the catalogue at runtime, preview, wear / take off |
| `Runtime/WardrobeCell` | Item model scaled into the cell (colliders removed; hand items sit on a stand-in hand), worn mark |
| `Runtime/WardrobeDoor` | Page button with a swing |
| `Runtime/WardrobeInteractable` | `IInteractable` on a plain MonoBehaviour: `InteractableBase` would send hover/press commands |
| `Runtime/WardrobePages` | Pure paging rules (tests in `Tests/Editor`) |
| `Editor/WardrobeBuilder` | Builds the cabinet (3 x 2 cells) from primitives; sizes are constants at the top |

## Extend
New item = new entry in `CosmeticCatalog` (no code, no scene rebuild). More cells = change `Columns` / `RowY` and rebuild.

## Placement (FPSTest)
`FPSTestSceneBuilder`: `WardrobePosition`, `WardrobeYaw`. The mirror shows you straight along its normal, so the wardrobe
is turned about 57 degrees away from it: standing 1.3-2 m in front you see the cabinet and yourself. Keep that if moved.

## Remove
Delete the folder, the `WardrobeBuilder.Build` call + asmdef ref in the FPS test builder, rebuild.
