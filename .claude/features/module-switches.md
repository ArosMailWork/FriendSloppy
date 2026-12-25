# Module switches (test scene)

`Samples/FPSTest/Editor/ModuleSwitches.cs`: one ScriptableObject, a bool + tooltip per module, all on by default.
Menu `Tools/FriendSloppy/Modules` selects `Samples/FPSTest/ModuleSwitches.asset` (created only when missing, so ticks survive rebuilds).
Ticks apply on the next build: inspector button **Rebuild test scene**, or `Tools/FriendSloppy/Build FPS Test`. The report lists what is off.

| Switch | Off means |
|---|---|
| barAndDrunk, fallRespawn | not built, and no component on the player |
| piano, harp, basketball, baseball, roomReset, radio, shop | not built |
| wardrobeAndPaint | wardrobe, mirror, paint tub and colour panel not built |
| heavyPropSlowdown / carryWithE | `PlayerGrabber.slowByLoad` / `carryWithInteract` = false |
| tooHeavyStaysPut / calmHeldBody | `Grabbable.pinWhenTooHeavy` / `calmHeldBody` = false on the player and every prop |
| inventoryHud | the inventory bar is not built |
| emotes, ping | component on the player disabled |

Add a module: a bool in `ModuleSwitches`, then skip or flag it in `FPSTestSceneBuilder`.
