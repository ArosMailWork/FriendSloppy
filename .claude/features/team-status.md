# Team status HUD (money, day)

`Assets/FriendSloppy/Features/TeamStatus/` (`Runtime`, `Editor`), asmdefs `FriendSloppy.Features.TeamStatus[.Editor]`.

## Behaviour
- Top left: team money in a yellow outlined box with a banknote icon. Top right: "DAY n". Shown in the waiting room and in maps, for host, clients and late joiners.
- Under the money box: an empty, hidden layout row `Upgrades`, reserved for upgrade icons (the game has no upgrades yet).

## How it works
- `TeamStatus` (scene `NetworkBehaviour`, canvas as child, so it appears once spawned): the server fills two SyncVars every frame from `TeamShop.ServerWallet` and `ExpeditionRules.Day(ExpeditionSession.QuotaLevel)` (the day is read only when the object spawns, so it changes on return to the waiting room, not during the result); clients rewrite a text only when its value changes.
- Built by `TeamStatusBuilder.Build()`, one line in `FPSTestSceneBuilder.FinishScene` (covers every scene made by `BuildPlayableScene`, the mansion too). Rebuild the scenes after changing the builder.
- Depends on Shop and Expedition; nothing depends on it. Remove: delete the folder, the builder line and the asmdef reference.

## Notes
- A map played directly (no shop yet in the session) shows only what was earned there; the start money is added by the first shop.
