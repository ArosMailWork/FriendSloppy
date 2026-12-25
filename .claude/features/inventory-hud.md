# Inventory HUD (3 pocket boxes + in-hand name tag)

Module `Assets/FriendSloppy/Features/InventoryHud/Runtime/`, asmdef `FriendSloppy.Features.InventoryHud`. Display only: it never changes the inventory
(see [hand-items.md](hand-items.md)).

## What it shows
- Bottom right of `InteractHUD`: two 120 px boxes (keys 1/2) with picture and name; an empty slot is dimmed.
- Above them: name tag of the item in the hand, hidden with an empty hand. No local player = whole bar hidden.
- A box whose content changes pops and flashes for 0.25 s. Name = `Item.InteractableName` (same as the target label).

## Extra picture and text (`IItemHudExtra`)
An `Item` implementing it gets a white-framed 84 px photo (`HudPicture`) and a short corner text (`HudText`); both are read every frame, so cache them.
Pocket: photo directly above its box (the hand tag moves up to make room). Hand: photo left of the tag. Widgets are created from code
(`InventoryHudExtra`), no builder or scene change. `ItemPictures.Portrait` renders a character's face. Used by [magic-stones.md](magic-stones.md).

## Files
| File | Purpose |
|---|---|
| `InventoryHud` | finds the local `PlayerInventory` (`PlayerFeatureHost.LocalPlayerReady`), compares hand + pockets every `LateUpdate` (no events, no allocations; also covers destroyed items and late references) |
| `InventoryHudSlot` | one box / the tag: picture or initials tile, name, pop |
| `ItemPictures` | one 128 px picture per item kind (`spawnableSo`, else name): meshes under `Model` copied to y = -5000, URP single-camera render request, cached until the HUD is destroyed; failed or empty render = initials tile |
| `InventorySlots` | pure logic: safe slot read, change detection, initials |
| `Samples/FPSTest/Editor/InventoryHudBuilder` | builds the widgets; sizes, margin and colours are the constants at its top |

## Change / remove
- More slots: `SlotCount` in the builder (keys are bound in `PlayerInventory`/Input).
- Switch off: disable the `InventoryHud` component.
- Remove: delete the module folder, `InventoryHudBuilder.cs`, its call in `FPSTestSceneBuilder.BuildInteractHud` and the asmdef reference.
