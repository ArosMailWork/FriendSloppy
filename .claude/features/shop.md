# Team shop (buy outfits)

Module `Assets/FriendSloppy/Features/Shop`. Server authoritative.

## Behaviour
- One team wallet. Everything is locked except `ShopSettings.freeItems` (3). Worn outfit is still saved per player.
- Shelf of 6 goods, each a random locked item on a low round pedestal. Grab one (RMB), drop or throw it into the basket, press BUY: all goods in the
  basket are paid and unlocked for the whole team. Not enough money or empty basket = `shop_deny`. Carried goods do not count.
- A good never rotates (rigidbody rotation frozen), so it cannot roll or tip and its label faces the front. Hit box = disc + item (`ShopBuilder.Pedestal`).
- REFRESH (costs `refreshCost` = 5, written on the button from the setting) puts the goods back with new random locked items; one `shop_refresh` thump.
- The wardrobe shows locked items with a LOCKED plate: try-on works, wearing does not.
- Host saves wallet + unlocks in PlayerPrefs `shop.team` (`saveProgress`); delete the key to reset.
- **Test money:** `GameManager.startMoney` (FPSTest object `Managers`, now 9999; builder constant `TestStartMoney`). Above 0: every host session starts with it, unlocks stay, the saved wallet is left as it was. 0 = off (saved wallet, else `ShopSettings.startMoney`).

## Files
`Runtime/TeamShop` (wallet, unlocks, buy, refresh) - `ShopGood` (good on its pedestal) - `ShopButton` - `ShopSettings` (all numbers) -
`ShopLedger` (pure rules, tests) - `Editor/ShopBuilder`.

## Other counters
`TeamShop.ServerTrySpend(amount)` (server): pays from the team wallet with the buy / deny sound, false = not enough. Used by the
magic stone stand beside the shop ([magic-stones.md](magic-stones.md)).

## Saved outfit with a locked item
The server does not wear it (no error); the player's local save keeps it until the player changes that slot, so it
comes back on a later join once the team owns it.

## In FPSTest (checked 2026-12-24, batch mode, LAN on one PC)
Shop at (-13, 0, -17). Buy, refresh, not enough money, empty basket, carried box, late joiner and host restart behave as
above. The BUY / REFRESH pedestals stand at x = ±1.35 (`ShopBuilder.ButtonX`), so all six goods and their labels show from about 3 m.
With pedestals (batch mode, LAN): grab, drop and tap throw into the basket, buy; goods rest upright and do not move. A tap throw from 2 m often overshoots the basket. Not tried by hand.

## Seams
- `PlayerCosmetics.UnlockRule` / `UnlocksChanged`: the only link to cosmetics and wardrobe. No shop in the scene = all free.
- Rewards pay with `TeamShop.ServerPay(amount)` (server, static): works with or without a shop in the scene. Without one it
  adds to the session wallet and to the save (when saving is on; with test money the saved wallet stays). Paid before any shop
  of the session has started = added by the first shop. `Instance.AddMoney` still works where a shop exists.
- `TeamShop.ServerWallet` (server): money of the running session, also without a shop (`ShopLedger.Wallet`: open shop, else session wallet, else pay pending before the first shop). Shown top left by [team-status.md](team-status.md).
- Sounds: `shop_buy`, `shop_deny`, `shop_refresh` ([audio](audio.md), also how to replace them).
- Depends on `FriendSloppy.Game` (`GameManager.StartMoney`; no GameManager = no test money).

## Remove
Delete the folder and the `ShopBuilder.Build` call + asmdef ref in the FPS test builder, rebuild.

- Scene changes: wallet and unlocks of the running session are kept in statics (also with test money or `saveProgress` off) until the next host start.

## Stand goods
The stone stand also sells the rope (100). It sells any `ITravellingItem` prefab; extra goods are passed to `MagicStonesBuilder.AddStoneStand` (see [rope.md](rope.md)).
