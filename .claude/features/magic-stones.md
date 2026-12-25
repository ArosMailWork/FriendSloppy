# Magic stones (swap, hypnosis, scanner gate)

Module `Assets/FriendSloppy/Features/MagicStones/` (Runtime, Editor, Tests/Editor), namespace `FriendSloppy.Features.MagicStones`.
Status 2026-12-25: in the mansion, tested with two players (host + client on one PC).

## Rules
- Stones are hand items (`MagicStone : Item`), used with left mouse. Every successful use costs team mana (`manaCost` 5) through
  `RitualManager.ServerTrySpendMana`; no round or not enough mana = nothing happens, only the user sees a message. All checks come before paying.
- Server checks: sender is the holder, stone in the hand, user not staggered, `useInterval`, target, range (+`rangeSlack`), line of sight.
- **Swap stone** (durability 3): aim at a player = choose them (free, 15 m, line of sight). Then left mouse = swap positions from anywhere.
  Aiming at another player chooses them instead. Refused while either is staggered, locked, carried or carrying a body. Dragged props are let go.
  Each takes the other's spot and crouch stance. At 0 the stone is destroyed. Choice + durability are synced on the stone; cleared when the
  target leaves or picks the stone up. HUD: the target's face by the box, "3/3" in its corner.
- **Hypnosis stone**: aim at any `IStaggerable` within 10 m = staggered 10 s. Cooldown 40 s per stone (server time, synced). Unlimited.
- **Scanner gate**: a player carrying a stone (hand or pocket) who reaches the frame is staggered and thrown along the gate's forward
  (outward), from either side. A knocked-out held stone is moved outside. Position sweep per physics step (no trigger collider).
  Already staggered players are ignored; cooldown 1.5 s per player. Line turns red, `GameSfx.ShopDeny`.

## Files
| File | Purpose |
|---|---|
| `Runtime/MagicStone` | base: cast command, checks, `ServerPay`, message |
| `Runtime/SwapStone`, `HypnosisStone`, `ScannerGate` | the three objects |
| `Runtime/MagicRules` / `MagicAim` / `MagicMessage` / `MagicSettings` | pure rules (tested) / aim + line of sight / user message / all numbers |
| `Editor/MagicStonesBuilder` | `AddSwapStone(pos, network)`, `AddHypnosisStone(pos, network)`, `AddScannerGate(pos, rotation, width, height, parent)` |
| `Samples/Mansion/Editor/MansionMagic` | mansion placement; `Build(network)` |

Outside the module: `PlayerController.IsCrouched` / `LocalForceCrouch`, `IItemHudExtra` ([inventory-hud.md](inventory-hud.md)).

## Extend
New stone: derive `MagicStone`, set `AimRange`, implement `ServerCast` (end the checks with `ServerPay`), add an `AddX` to the builder.
It is detected by the gate automatically. New gated room: add its name to `MansionMagic.GatedRooms`.

## Remove
Delete the folder, `MansionMagic.cs`, its call and the asmdef reference.

## Known limits
- Stones are hand items, so the main ritual circle never burns them (nor chalk or candles).
- A swap can put a stone carrier inside a gated room (gates only watch movement through the doorway).
- A staggered player carried through a gate by a friend is not stopped.
