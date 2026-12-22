Sếp ơi, em làm xong và đã commit một lần: `e6741bb refactor(core): extract core, input, networking, lobby, sceneflow modules`. Em không chạy được Unity nên chưa compile. Em chỉ kiểm bằng cách đọc code và grep.

## Đã làm

Các file đã chuyển bằng `git mv` cùng `.meta`, nên GUID giữ nguyên. Nhưng một số `.cs` đã bị sửa nhiều (thêm namespace, thụt lề) nên git hiện chúng là xóa + thêm thay vì rename; `.meta` thì vẫn là rename, GUID không đổi.

| Module (asmdef) | Tham chiếu | File |
|---|---|---|
| **Core** (`FriendSloppy.Core`) | không có | MonoSingleton, 7 file SO event/listener, FloatVariable, IntVariable, UniqueIDAttribute, SpringPositionFollower, GameUlts (`FathF`), **IRandomSource** (mới) |
| **Core.Editor** (chỉ Editor) | Core | UniqueIDManager |
| **Input** | Unity.InputSystem | InputEvent, InputReader, CursorPointerInput; đường dẫn `Resources.Load` giữ nguyên |
| **Networking** | Core, Input, Mirror | NetworkSingleton, SeededRandomManager, PlayerSpawnManager |
| **Lobby** | com.rlabrecque.steamworks.net | LobbySettings, PlayerInfo, SteamIdComponent, SteamManager, **IPlayerIdentity** (mới) |
| **SceneFlow** | UniTask, Odin (Attributes, Serialization, Utilities dll), UnityEngine.UI, URP Runtime | 6 file trong `Runtime/`, thư mục `Samples/` |
| **SceneFlow.Samples.Editor** (chỉ Editor) | SceneFlow, Input System, UI, URP | SceneSystemSampleBuilder |

Em cũng tạo `Assets/FriendSloppy.meta` với GUID mới và đã kiểm tra mọi `.meta` mới đều có GUID duy nhất.

**Interface và event mới:**
- `IRandomSource` (Core) với `Range(int,int)` và `Range(float,float)`. `FathF.RandomSource` có fallback sang `UnityEngine.Random`, và `SeededRandomManager` tự đăng ký/hủy đăng ký.
- `IPlayerIdentity` (SteamId, DisplayName, Color), `PlayerInfo` đã implement.
- `LobbySettings.SettingsChanged` (đã có sẵn) và `LobbySettings.PlayerRemoved(ulong)` (mới). Em thêm sự kiện thứ hai vì code cũ reset màu palette khi người chơi local rời lobby.
- `SteamIdComponent.SteamIdChanged(SteamIdComponent)`.
- `UIColorPalette` và `UIColorManager` giờ subscribe vào các event này trong `OnEnable`/`OnDisable`.

**Sửa lỗi:**
- `NetworkSingleton` reset cache khi bị destroy, `Instance` không còn trả null vĩnh viễn, không tìm kiếm khi đang thoát game.
- `SteamUser.GetSteamID()` giờ chỉ gọi sau `SteamManager.Initialized`. Chỗ còn lại là `UIColorPalette`, vì `LobbySettings` không còn gọi Steam.
- `PlayerSpawnManager` bỏ field `LobbySettings`, thêm `// TODO(W2b)` ở 3 routine stub.
- `Progress` đổi thành `SceneProgress`; mọi chỗ dùng đều nằm trong SceneFlow.
- Đường dẫn của builder mẫu đổi thành `Assets/FriendSloppy/SceneFlow/Samples`.
- Em xóa `[CanBeNull]` và `using JetBrains.Annotations` trong `LoadingUIController`, vì không chắc assembly nào cung cấp nó cho asmdef mới.

**Namespace đổi:** `Extensions` thành `FriendSloppy.Core` hoặc `FriendSloppy.Networking`. `SkyBrave_Toolkit.*` thành `FriendSloppy.Core`. Các class global (InputEvents, FathF, LobbySettings, SceneDirector…) giờ nằm trong namespace.

## Bằng chứng không còn tham chiếu ngược Assembly-CSharp
Em lấy toàn bộ tên class, enum, struct và interface trong `Assets/Script` (51 tên). Rồi em grep từng tên trong mọi `.cs` dưới `Assets/FriendSloppy` (bỏ comment và chuỗi, bỏ chỗ chính file đó khai báo). Kết quả: 0 hit. Thêm một lần grep toàn bộ `Assets` cho `using Extensions` / `SkyBrave_Toolkit`: không còn sót.

## File sửa trong `Assets/Script` (chỉ đổi `using`, trừ 2 file có logic)
Cursor: BaseCursorManager, CursorManager, UICursorSimple. Event Data: SpawnableSO. Interact: InteractionUIPanel, Item, PlayerInteract, PlayerInventory. ItemInfo: ItemDescriptionDisplayManager, ItemPriceDisplayManager (chỉ bỏ `using Extensions`), Tooltip. Player: PlayerCarry, PlayerController, PlayerHead, PlayerProfile. Khác: LocalManager.
Hai file có logic mới: `UIColorManager` (subscribe `SteamIdChanged`) và `UIColorPalette` (subscribe `SettingsChanged` / `PlayerRemoved`, thêm `TryGetLocalSteamId` có guard).

## Chưa kiểm chứng được và cần Sếp biết
1. **`Packages/manifest.json` trong repo không có `com.unity.inputsystem`, URP, TMP**, dù code đang dùng. Em không rõ máy Sếp có đủ không. Nếu thiếu thì asmdef Input và SceneFlow sẽ lỗi (tên `Unity.InputSystem` và `Unity.RenderPipelines.*` em lấy theo chuẩn và theo asmdef FMOD).
2. File `.dll` của Odin không có trong repo, chỉ có `.meta`. Tên `Sirenix.OdinInspector.Attributes.dll`, `Sirenix.Serialization.dll`, `Sirenix.Utilities.dll` em lấy từ tên file `.meta`.
3. Tên `UnityEngine.UI` và `Unity.RenderPipelines.Core.Runtime` là tên chuẩn của Unity nhưng chưa có asmdef nào trong repo dùng. Mọi tên asmdef khác em đã xác minh.
4. Trong code namespace `FriendSloppy.*`, chữ `Input` sẽ trỏ vào namespace `FriendSloppy.Input` chứ không phải `UnityEngine.Input`. Hiện chưa có chỗ nào bị ảnh hưởng, em đã ghi chú trong docs.
5. `Item.cs` vẫn dùng `NetworkSingleton<PlayerSpawnManager>.Instance` không kiểm null. Em để cho wave W2a.
6. `SteamManager.Initialized` vẫn tạo GameObject nếu chưa có (đúng template gốc, em không đổi).

Docs ở `.claude/features/README.md` và `.claude/features/core-modules.md`. File sau có sơ đồ mermaid, API từng module và cách ghép vào dự án khác.
