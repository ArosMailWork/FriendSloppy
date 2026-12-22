# W2b: network bootstrap, spawn, GameManager

Sếp ơi, em làm xong và commit trên branch `task/w2b-gamemanager-spawn-network-bootstrap-71b1b636`. Em không chạy được Unity nên chưa compile; em chỉ kiểm bằng đọc code và grep.

## Đã làm
- **PlayerSpawnManager**: viết lại `SpawnRoutine`, `InitialSpawnSequenceRoutine`, `SpawnTimeoutRoutine`. API public giữ nguyên (chỉ thêm field `spawnTimeout`, mặc định 20 giây). Spawn khi client ready, late join, timeout; `_spawning` luôn được xóa (try/finally); `OnAllPlayersSpawned` chỉ bắn 1 lần mỗi lần đổi scene (kể cả khi timeout); người vào sau bắn `OnPlayerLateJoined`. Còn sửa nhỏ: `OnClientSceneReady` tự đăng ký connection (host), bỏ spawn point đã bị hủy.
- **PlayerSpawnPoint** (mới): đăng ký vào `NetworkManager.startPositions`.
- **FriendSloppyNetworkManager** (mới, Networking): chọn transport KCP/Steam (`SelectTransport`), ép `autoCreatePlayer=false` (server tự spawn, bỏ qua AddPlayer từ client), chuyển các sự kiện scene/ready/connect/disconnect vào PlayerSpawnManager, phát `SceneChangeStarted`, `ClientDisconnected`, `ClientErrored`, và `HoldSceneActivation`.
- **SteamLobbyService** (mới, Lobby): tạo lobby friends-only, join theo id, nhận lời mời từ Steam overlay (`GameLobbyJoinRequested` tự join), lưu SteamID host vào lobby data `host_steam_id`, cập nhật `LobbySettings`, tất cả guard bằng `SteamManager.Initialized`.
- **Module Game** (mới): `GameManager` (SyncVar `GameState`, `OnStateChanged`, `ServerSetState`, tự chuyển Lobby -> Playing khi mọi người đã spawn), `NetworkBootstrap` (HostLan/JoinLan/HostSteam/JoinSteam/Leave/InviteFriends), `MainMenuController` (cầu nối cho nút uGUI), `NetworkLoadingBridge` (hiện màn hình loading của SceneFlow khi Mirror đổi scene).
- Docs: `.claude/features/game-flow.md` (sơ đồ, API, cách ghép scene, cách test), dòng mới trong `README.md`, cập nhật `core-modules.md`.

## Asmdef (đã đối chiếu tên với file asmdef thật)
| Asmdef | Tham chiếu |
|---|---|
| FriendSloppy.Networking | FriendSloppy.Core, FriendSloppy.Input, Mirror (không đổi) |
| FriendSloppy.Lobby | com.rlabrecque.steamworks.net (không đổi) |
| FriendSloppy.Game (mới) | FriendSloppy.Networking, FriendSloppy.Lobby, FriendSloppy.SceneFlow, Mirror, UniTask |

Không có vòng lặp. Game không tham chiếu FizzySteamworks/KCP (chỉ dùng lớp `Transport` của Mirror), nên không dính giới hạn nền tảng của FizzySteamworks. Bằng chứng không phản chiếu ngược Assembly-CSharp: lấy 64 tên class/enum/struct/interface trong `Assets/Script`, grep trong mọi `.cs` dưới `Assets/FriendSloppy` (bỏ comment/chuỗi, bỏ file tự khai báo): 0 hit. Không đụng `Assets/Script`, không tạo Interaction/Player/UI/App.

## Lựa chọn thiết kế (ưu/nhược)
1. **Chọn transport bằng cách đổi `Transport.active` trước khi start.** Ưu: đơn giản, không phụ thuộc thêm. Nhược: mỗi phiên chỉ 1 transport (host Steam không nhận được client LAN). Multiplex cho phép cả hai nhưng phức tạp hơn và không cần lúc này.
2. **Màn hình loading: không dùng `SceneTransitionPlan`.** Mirror nạp scene online ở chế độ Single nên sẽ xóa luôn "loading scene" nạp additive. Em dùng một `LoadingUIController` nằm dưới object NetworkManager (sống qua đổi scene) và điều khiển trực tiếp (`ShowAsync` -> thả scene -> chờ local player -> `HideAsync`), cùng `SceneDirector.CurrentProgress`. Ưu: giữ cả client lẫn host che màn hình đúng lúc. Nhược: phải đặt một bản copy UI loading trong Menu; scene loading riêng của SceneFlow không dùng cho luồng mạng.
3. **Giữ scene cũ ở 90% đến khi màn che xong** (`HoldSceneActivation` -> `allowSceneActivation=false`). Ưu: không bị giật hình cũ. Nhược: dựa vào hành vi Unity chưa test (xem mục chưa kiểm chứng); nếu lỗi chỉ là giật hình, không treo (có timeout 30 giây).
4. **Server tự spawn, tắt autoCreatePlayer.** Ưu: server quyết định, an toàn, một nơi duy nhất để spawn. Nhược: client không tự AddPlayer; muốn spawn thủ công thì phải qua PlayerSpawnManager.
5. **Network object phải nằm trong MenuScene, không phải Bootstrap.** Mirror 96 khi quay về offline scene sẽ kéo NetworkManager ra khỏi DontDestroyOnLoad và hủy nó, rồi dùng NetworkManager mới của scene Menu. Nên mọi component đi kèm (bootstrap, lobby service, loading UI) cũng ở đó.

## Chưa kiểm chứng được
1. Không compile được Unity. API Steamworks (`LobbyEnter_t.m_EChatRoomEnterResponse` kiểu uint, `GameLobbyJoinRequested_t.m_steamIDLobby`, `LobbyChatUpdate_t`...) em đã grep khớp với source trong repo.
2. `allowSceneActivation=false` đè lên `NetworkManager.loadingSceneAsync`: Mirror chỉ gọi `FinishLoadScene` khi `isDone`, nên em tin là ổn, nhưng chưa chạy. Nếu thấy treo ở 90%, tắt bằng cách bỏ `NetworkLoadingBridge` (cảnh vẫn nạp, chỉ không có màn che).
3. Hook SyncVar của `GameManager` trên host: em không dựa vào nó (server tự bắn event, client chỉ bắn khi `!isServer`), nên đúng dù Mirror gọi hay không gọi hook trên host.
4. Địa chỉ FizzySteamworks = SteamID64 dạng chuỗi (theo cách `NextClient` dùng), em chưa chạy thực tế.
5. Race nhỏ: client Steam có thể connect trước khi host kịp `StartHost` (lobby tạo xong host mới start). Nếu gặp, join lại sau vài giây.
6. `PlayerSpawnManager.TargetLockPlayerInputs` (InputLayer.SpawnBox) vẫn không được gọi (yagni; giữ nguyên).
7. Nếu `SceneDirector.Instance` chưa tồn tại (Bootstrap chưa chạy, ví dụ bấm Play thẳng MenuScene), scene vẫn nạp bình thường nhưng không có màn loading (log cảnh báo).

## Việc Sếp cần làm trong Unity Editor
1. Mở project, chờ compile; báo lỗi nếu có (đặc biệt asmdef và Steamworks).
2. Tạo scene theo `.claude/features/game-flow.md` mục "Scene wiring": Bootstrap (BootstrapLoader + SceneDirector asset + SteamManager), Menu (object `Network` gồm FriendSloppyNetworkManager + KcpTransport + FizzySteamworks + NetworkBootstrap + NetworkLoadingBridge + SteamLobbyService, con `LoadingUI`; object `MainMenu` + nút), Online (các `PlayerSpawnPoint`, object có NetworkIdentity + PlayerSpawnManager + GameManager).
3. Trên NetworkManager: Offline Scene = MenuScene, Online Scene = scene online, Player Prefab = prefab người chơi có NetworkIdentity, gán `Kcp Transport` và `Steam Transport`, trường Transport = KCP.
4. Build Settings: Bootstrap(0), Menu(1), Online(2), LoadingScene(3 nếu dùng).
5. Test KCP bằng ParrelSync (Host / nhập 127.0.0.1 rồi Join); test Steam cần 2 máy với 2 tài khoản (xem game-flow.md).
