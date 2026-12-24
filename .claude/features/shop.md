# Team shop (buy outfits)

Module `Assets/FriendSloppy/Features/Shop`. Server authoritative.

## Behaviour
- One team wallet. Everything is locked except `ShopSettings.freeItems` (3). Worn outfit is still saved per player.
- Shelf of 6 boxes, each a random locked item. Grab a box (RMB), throw it into the basket, press BUY: all boxes in the
  basket are paid and unlocked for the whole team. Not enough money or empty basket = `shop_deny`. Carried boxes do not count.
- REFRESH (costs `refreshCost`) puts boxes back on the shelf with new random locked items.
- The wardrobe shows locked items with a LOCKED plate: try-on works, wearing does not.
- Host saves wallet + unlocks in PlayerPrefs `shop.team` (`saveProgress`); delete the key to reset.

## Files
`Runtime/TeamShop` (wallet, unlocks, buy, refresh) - `ShopGood` (box) - `ShopButton` - `ShopSettings` (all numbers) -
`ShopLedger` (pure rules, tests) - `Editor/ShopBuilder`.

## Seams
- `PlayerCosmetics.UnlockRule` / `UnlocksChanged`: the only link to cosmetics and wardrobe. No shop in the scene = all free.
- Minigames pay with `TeamShop.Instance.AddMoney(amount)` (server).
- Placeholder sounds (`GameSfx`, `StreamingAssets/Sfx`): `shop_buy`, `shop_deny`, `shop_roll`, `wd_tab`, `wd_close`,
  `wd_open`, `wd_wear`, `wd_off`. Replace a sound by overwriting its wav.

## Remove
Delete the folder and the `ShopBuilder.Build` call + asmdef ref in the FPS test builder, rebuild.
