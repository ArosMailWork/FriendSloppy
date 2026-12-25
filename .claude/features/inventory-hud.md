# Inventory HUD (2 slot boxes)

Module `Assets/FriendSloppy/Features/InventoryHud/Runtime/`, asmdef `FriendSloppy.Features.InventoryHud`. Display only: it never changes the inventory
(see [hand-items.md](hand-items.md)).

## What it shows
- Bottom right of `InteractHUD`: two 120 px boxes (keys 1/2) with picture and name; an empty slot is dimmed.
- The SELECTED box (the item in the hand, or the empty hand) has a bright frame that is not dimmed. No local player = whole bar hidden.
- A box whose content changes pops and flashes for 0.25 s. Name = `Item.InteractableName` (same as the target label).

## Extra picture and text (`IItemHudExtra`)
An `Item` implementing it gets a white-framed 84 px photo (`HudPicture`) directly above its box (never over the other box) and a short
corner text (`HudText`); both are read every frame, so cache them. Widgets are created from code (`InventoryHudExtra`).
`ItemPictures.Portrait` renders a character's face, `ItemPictures.Snapshot` any object's meshes. Used by [magic-stones.md](magic-stones.md).

## Files
| File | Purpose |
|---|---|
| `InventoryHud` | finds the local `PlayerInventory` (`PlayerFeatureHost.LocalPlayerReady`), compares both slots every `LateUpdate` (no events, no allocations; also covers destroyed items and late references) |
| `InventoryHudSlot` | one box: picture or initials tile, name, pop, selected frame |
| `ItemPictures` | one 128 px picture per item kind (`spawnableSo`, else name): meshes under `Model` copied to y = -5000, URP single-camera render request, cached until the HUD is destroyed; failed or empty render = initials tile |
| `InventorySlots` | pure logic: change detection, initials |
| `Samples/FPSTest/Editor/InventoryHudBuilder` | builds the widgets; sizes, margin and colours are the constants at its top |

## Change / remove
- Slot count: `SlotRules.Count` (HandItems).
- Switch off: disable the `InventoryHud` component.
- Remove: delete the module folder, `InventoryHudBuilder.cs`, its call in `FPSTestSceneBuilder.BuildInteractHud` and the asmdef reference.
