# Magic stones (swap, hypnosis, scanner gate)

Module `Assets/FriendSloppy/Features/MagicStones/` (Runtime, Editor, Tests/Editor), namespace `FriendSloppy.Features.MagicStones`.
Status 2026-12-25: hypnosis stone and gate tested with two players. The thrown swap stone, practice mode, starting stone,
scene travel and stone stand are written but NOT compiled or run in Unity yet.

## Rules
- Stones are hand items (`MagicStone : Item`), used with left mouse. A successful use costs team mana (`manaCost` 5) through
  `RitualManager.ServerTrySpendMana`; not enough mana = nothing happens, only the user sees a message. All checks come before paying.
- **Practice:** while no round runs (waiting room) stones cost no mana and no durability. Hypnosis keeps its cooldown.
- Server checks: sender is the holder, stone selected, user not staggered, `useInterval`, look direction is a unit vector.
- **Swap stone** (durability 3): left mouse THROWS it (12 m/s, slight arc). It sticks to the first player, `IStaggerable`
  (dummy/NPC), `ISwapTarget` or `Grabbable` it touches and moves with it. Wall, floor, other solid thing or 3 s in the air =
  back in the slot, free. While out, the slot is reserved, Q calls it back (free), a face / rendered picture of the target shows
  above the box. Left mouse again (slot selected) = swap positions from any distance, then the stone is back in the slot.
  It stays out when the other slot is selected. Target gone (burnt, left, disabled) = free return.
- Swap refused (stone stays out, nothing paid): user or target player staggered, locked, carried or carrying a body; prop fixed or
  hinged; prop does not fit at the user's spot or the user does not fit at the prop's. Held props are released first.
  Players trade exact spot and crouch stance; other things are placed by the bottom of their bounds. At 0 uses the stone is destroyed.
- **Hypnosis stone**: aim at any `IStaggerable` within 10 m = staggered 10 s. Cooldown 40 s per stone (server time, synced). Unlimited.
- **Scanner gate**: a player carrying a stone (either slot, also an owner whose stone is out) who reaches the frame is staggered and
  thrown along the gate's forward (outward), from either side. A knocked-out held stone is moved outside. Position sweep per
  physics step. Already staggered players are ignored; cooldown 1.5 s per player. Line turns red, `GameSfx.ShopDeny`.
- **Starting stone**: the first time a player joins a session the server puts one random stone into slot 1.
- **Travel**: stones (slot, durability, cooldown) are saved when the server leaves a scene and restored into the same slots.
  Keyed by `NetworkConnectionToClient`: leaving loses them, a new host session starts fresh, no second gift. Other items do not travel.
- **Stone stand** (beside the shop, module switch `magicStoneStand`): E buys for TEAM money, swap 150, hypnosis 300
  (`MagicSettings`); into a free slot, else dropped in front of the buyer. Not enough money = shop deny sound + message.

## Files
| File | Purpose |
|---|---|
| `Runtime/MagicStone` | base: cast command, checks, practice, `ServerPay`, `ServerSave/Load`, message |
| `Runtime/SwapStone`, `HypnosisStone`, `ScannerGate`, `StoneDisplay` | the objects |
| `Runtime/SwapPhysics` / `GrabbableSwapTarget` | flight hit + fit checks / `ISwapTarget` for grabbable props |
| `Runtime/StonePersistence` / `StoneStore` (`ItemStore`) / `StoneCatalog` | gift + travel + prefab registration / pure store (tested) / spawnable stones |
| `Runtime/MagicRules` / `MagicAim` / `MagicMessage` / `MagicSettings` | pure rules (tested) / aim + line of sight / user message / all numbers |
| `Editor/MagicStonesBuilder` | `AddSwapStone`, `AddHypnosisStone`, `AddScannerGate`, `BuildCatalog`, `AddStoneStand` |
| `Samples/Mansion/Editor/MansionMagic` | mansion placement; `Build(network)` |

Outside the module: `PlayerController.IsCrouched` / `LocalForceCrouch`, `IItemHudExtra` ([inventory-hud.md](inventory-hud.md)),
`Item.IsOut` / `ServerRecall` / `ServerGiveTo`, `PlayerInventory.ServerStarted` ([hand-items.md](hand-items.md)),
`FriendSloppyNetworkManager.ServerSceneLeaving`, `TeamShop.ServerTrySpend`, `PlayerFeatures/ISwapTarget`.

`Generated/Resources/StoneCatalog.asset` is written by `BuildCatalog()` (the FPS test builder calls it). Without it: no gift, no
travel. `StonePersistence` adds its prefabs to the running `NetworkManager` (also the menu's), so clients can spawn them.

## Extend
New stone: derive `MagicStone`, implement `ServerCast` (end the checks with `ServerPay`), override `ServerSave/Load` if it has
state, add a prefab + `AddX` to the builder and list it in `BuildCatalog`. It is detected by the gate automatically.
NPC as a swap target: implement `ISwapTarget` on a component of its NetworkIdentity object (positions = bottom centre).
New gated room: add its name to `MansionMagic.GatedRooms`.

## Remove
Delete the folder, `MansionMagic.cs`, its call, the two builder calls in `FPSTestSceneBuilder` and the asmdef references.

## Known limits
- Stones are hand items, so the main ritual circle never burns them (nor chalk or candles).
- A swap can put a stone carrier inside a gated room (gates only watch movement through the doorway).
- While the thrown stone's slot is selected the hands stay claimed: select the other (empty) slot to grab props.
- Other clients see the flight from server time, so it can look slightly ahead or behind where it really sticks.
- A staggered player carried through a gate by a friend is not stopped.

## Travelling items
The store carries every `ITravellingItem` (HandItems), not only stones: `SavedItem`, `ItemStore`, `StoneCatalog.items` (stones + rope). The starting gift is still a stone only. A new travelling item: implement the interface and pass its prefab to `MagicStonesBuilder.BuildCatalog(extra)`.
