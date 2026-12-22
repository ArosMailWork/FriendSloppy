# W2a - Interaction / Player / UI / App modules

Sếp ơi, em đã tách xong 4 module và commit trên branch `task/w2a-interaction-player-ui-modules-424f16f1`. Em không chạy được Unity nên **chưa compile**. Em chỉ kiểm bằng cách đọc code và grep. Docs: `.claude/features/gameplay-modules.md` (kèm 1 dòng trong `README.md`).

## Đã chuyển (git mv + .meta, GUID giữ nguyên)

| Module | File |
|---|---|
| **Interaction** | IInteractable, InteractableBase, Item, ItemAction, PlayerInteract, PlayerInventory, SpawnableSO, ItemInteractLocalization (Item cần nó nên không sang UI được) |
| **Player** | PlayerController, PlayerHead, PlayerCarry, PlayerProfile, PlayerReferences, PlayerBuff, PlayerHandButtonAnimation, PlayerSettings |
| **UI** | InteractionUIPanel, HeldItemActionPanel, KeyButtonManager, UIColorManager, UIColorPalette, ItemInfo/{Tooltip, ItemDescriptionDisplayManager, ItemPriceDisplayManager, ItemDescriptionLocalization, ItemDescriptionSettings}, Cursor/{CursorManager, BaseCursor, BaseCursorManager, CursorData, UICursorSimple} |
| **App** | LocalManager, LocalPlayerBinder (mới) |

`Assets/Script` giờ chỉ còn `Ults/Scene Switcher v2`. Em xóa `ScriptableGameEvents.cs` (stub rỗng; GUID `d5e21bfc...` không xuất hiện trong bất kỳ .unity/.prefab/.asset/.meta nào khác). Không class nào kế thừa Odin `Serialized*`, nên tất cả đều có namespace `FriendSloppy.<Module>`.

## Tham chiếu asmdef (đồ thị không có vòng)

| asmdef | References |
|---|---|
| FriendSloppy.Interaction | Core, Input, Networking, Audio, VFX, Mirror, Mirror.Components, Unity.Localization, Unity.ResourceManagement |
| FriendSloppy.Player | Core, Input, Lobby, Interaction, Mirror, Mirror.Components, com.rlabrecque.steamworks.net, Unity.TextMeshPro |
| FriendSloppy.UI | Core, Input, Lobby, Interaction, Mirror, com.rlabrecque.steamworks.net, Unity.TextMeshPro, UnityEngine.UI, Unity.Localization, Unity.ResourceManagement |
| FriendSloppy.App | Core, Input, Interaction, Player, UI, Mirror |

- Đã xác minh trong repo: `Mirror`, `Mirror.Components`, `com.rlabrecque.steamworks.net`, mọi `FriendSloppy.*`.
- **Chưa xác minh (tên chuẩn Unity, repo không có asmdef/manifest)**: `Unity.TextMeshPro`, `UnityEngine.UI`, `Unity.Localization`, `Unity.ResourceManagement`. `Packages/manifest.json` trong repo không liệt kê package nào.
- Em bỏ `Audio` và `Networking` khỏi Player (không dùng). Player không cần Audio.
- DOTween là dll biên dịch sẵn (auto-referenced), em không thêm tham chiếu.

**Bằng chứng grep**
- Interaction: 0 hit tới `FriendSloppy.Player|UI|App` và các class `PlayerController/PlayerProfile/PlayerCarry/PlayerSettings/LocalManager/CursorManager/...` (chỉ còn chuỗi `"PlayerSettings"` của `Resources.Load`).
- Player: 0 hit tới UI/App. UI: 0 hit tới Player/App.
- Các module cũ (Core, Input, Networking, Lobby, Audio, VFX, Voice, SceneFlow): 0 hit tới 4 module mới.
- `Assets/Script` không còn code gameplay nào, nên không file nào trong `Assets/FriendSloppy` có thể trỏ về Assembly-CSharp. Các `using` ngoài module đã liệt kê hết (DOTween, Mirror, Steamworks, TMPro, UnityEngine.UI, Localization, ResourceManagement, EventSystems).

## Seam / interface / event mới

- `IInteractionBlocker` (Interaction), `PlayerController` implement. `PlayerInteract` không còn biết `PlayerController` (#6).
- `IHandTint` (Interaction), `PlayerProfile` implement. `Item` không còn biết LobbySettings/PlayerProfile (#11).
- `IItemThrowSettings` (Interaction), `PlayerSettings` implement. `PlayerInventory` đọc `Resources/PlayerSettings` qua interface (giữ nguyên đường dẫn). Thêm field `maxThrowInheritedVelocity = 50` trong PlayerSettings (asset cũ tự lấy giá trị mặc định 50).
- `InteractionCursorType` (Interaction), cùng thứ tự với `CursorManager.CursorType` cũ nên prefab đã serialize vẫn đúng. `LocalPlayerBinder` ánh xạ sang `CursorManager.CursorType` (#18).
- `Item.ShowModelOnPickUp` (virtual, false ở `PlayerCarry`) thay `is not PlayerCarry` (#8).
- `PlayerInteract`: `OnTargetInteractableChanged`, `OnHoldProgressChanged(float)`, `OnItemHoverStarted/Ended(Item)`, `OnWorldObjectInteracted(Transform)`, thuộc tính `ViewCamera`. Cursor, prompt, price, description do App nối (#7). `PlayerHandButtonAnimation` tự subscribe `OnWorldObjectInteracted`.
- `PlayerInventory.ServerThrowItemRandomly(Vector3 holderVelocity)`: không còn cần `PlayerController` (#1, #2).
- `PlayerProfile.ClientStarted/ClientStopped` (static) thay `MonoSingleton<LocalManager>` (#23).
- `TooltipKeyParser.BindingNameResolver` (`Func<string,int,string>`), App gán trong `LocalManager.OnAwake` (#20).
- `LocalManager`: tên scene thành 2 mảng serialize `destroyOnScenes`, `hideCursorOnScenes` (mặc định đúng như cũ) (#22).
- `ItemDescriptionDisplayManager.SetCamera(Camera)`.

**Quyết định cần Sếp biết**
- Em **giữ `PlayerInteract`** làm kiểu tham số (không dùng `IInteractor`, #19): các hàm này được gọi từ `[Command]`, mà Mirror chỉ gửi được `NetworkBehaviour`, không gửi được interface.
- #3 (PlayerController bật/tắt `SFXPhysicsObject`) và #4 (PlayerInventory giữ `SFXLoopComponent`) em **để nguyên**: Interaction/Player đã được phép tham chiếu Audio hoặc dùng field `Behaviour`, nên không cần để biên dịch. #5, #21 cũng không đụng. #24 bỏ qua theo yêu cầu.
- `UIColorManager` bỏ nhánh dự phòng `PlayerProfile` (UI không được tham chiếu Player). Prefab player có `SteamIdComponent` nên nhánh đó không bao giờ chạy (và nhánh `OnSync` còn gọi thẳng `SteamIdComponent`). Em cũng bỏ đoạn gọi `GetPlayerBySteamId` đã bị vứt kết quả.

## Lỗi đã sửa

| # | Nội dung | Vị trí |
|---|---|---|
| 2 | Mọi `[Command(requiresAuthority=false)]` nhận `NetworkConnectionToClient sender = null` và kiểm `playerInteract.connectionToClient == sender` | `Interaction/Runtime/InteractableBase.cs:93,124,149,174,192` (hàm `IsSenderValid` dòng 221) |
| 2 | `CmdUseItem` chỉ chấp nhận connection của `Holder` | `Item.cs:721` |
| 3 | `CmdSelectSlot` kiểm `slot` trong `[0, Pockets.Count)` | `PlayerInventory.cs:191` |
| 4 | `CmdThrowItem` từ chối NaN/Infinity, kẹp velocity/force/torque theo settings, chuẩn hóa direction. `CmdOnItemThrown` kẹp force | `PlayerInventory.cs:318` |
| 6 | Owner không còn ghi SyncVar: `serverVelocity` gửi qua `CmdSendVelocity`, `_state` báo qua `CmdSetState` (owner giữ `_localState`), `isGrounded` thành field thường (chỉ owner dùng), `hasBody` ghi chú server-only | `PlayerController.cs:26-34, 78, 88, 487-491` |
| 7 | `Random.Range(-5f,-5f)` thành `(-5f,5f)` (2 chỗ) | `PlayerController.cs:721, 730` |
| 17 | `Pockets.Callback -=` trong `OnStopClient` | `PlayerInventory.cs:71-74` |
| 8 | Guard null `NetworkSingleton<PlayerSpawnManager>.Instance` | `Item.cs:274, 281` |
| 8 | `GetComponent<PlayerProfile>()` trong `PlayerCarry` được cache và kiểm null; `SteamIdComponent` trong `PlayerProfile.OnSync` dùng `TryGetComponent`; `keyButtonManager` null trong `InteractionUIPanel.SetTooltip` | `PlayerCarry.cs:15,24,100`, `PlayerProfile.cs`, `InteractionUIPanel.cs` |

Ghi chú khác: `[CanBeNull]`/`[ItemCanBeNull]` (JetBrains) đã bỏ vì asmdef không chắc có assembly đó. `[ReadOnly]` của `State` là của Mirror nên giữ.

## Chưa kiểm chứng / Sếp cần làm tay trong Unity Editor

1. **Compile**: chưa chạy được. Chỗ dễ lỗi nhất là tên asmdef của TMP/UI/Localization/ResourceManagement (xem trên) và `Command` có tham số mặc định `sender` (đúng mẫu Mirror 96, nhưng chưa chạy weaver).
2. **Smooth Sync không có asmdef** (nằm trong Assembly-CSharp, asmdef không tham chiếu ngược được). Em không thêm asmdef vào thư mục bên thứ ba (sẽ kéo cả code Editor vào). Thay vào đó `Item` tìm component theo **tên kiểu** `"SmoothSyncMirror"` lúc `Awake` và chỉ bật/tắt `Behaviour`. Hành vi giống cũ nếu tên không đổi.
3. **DOTween physics module** (`DORotate` cho Rigidbody) nằm trong Assembly-CSharp. Em thay bằng `DOTween.To` + `MoveRotation` trong `PlayerController.SetPlayerState`. Cùng hiệu ứng nhưng chưa thử.
4. **Inspector ref không mất** (GUID không đổi). Chỉ cần mở scene/prefab xem còn đỏ không. Hai việc **nên kiểm**:
   - Prefab player: `PlayerInteract` không còn field/phụ thuộc `LocalManager`; camera và panel được `LocalPlayerBinder` gán lúc `PlayerProfile.OnStartClient`. Nếu player prefab **không có** `PlayerProfile` thì UI sẽ không được nối.
   - Scene HUD: `ItemPriceDisplayManager` / `ItemDescriptionDisplayManager` được tìm bằng `FindFirstObjectByType` lúc local player bind (giống cách cũ, nhưng giờ chậm đến lúc bind thay vì lúc `Awake`).
5. `PlayerController.hasBody` hiện **không có code nào ghi** (đã vậy từ trước), nên `MoveFree` không bao giờ chạy. Em giữ nguyên hành vi, chỉ ghi chú. `W2b`/spawn sẽ phải ghi nó trên server.
6. `LocalManager` giờ nghe `PlayerProfile.ClientStarted` trong `OnEnable`. Nếu `LocalManager` bị tắt/hủy ở scene menu thì không đăng ký player (trước đây sẽ NRE).
7. `PlayerSpawnManager` em không đụng, chỉ thêm null-guard ở chỗ gọi trong `Item`.
8. Tên localization table trong hai file `ItemInteractLocalization`/`ItemDescriptionLocalization` vẫn khác nhau (`GWYF_` vs `SFS_`), lỗi cũ mục §6 #13, em chưa sửa.
9. `Hotspot #14-#17`: W1a đã làm; em chỉ giữ nguyên và bỏ phần phụ thuộc `PlayerProfile` trong `UIColorManager`.
