# ProximityVoice

Voice chat theo khoảng cách cho game Unity dùng **Mirror** (mạng) và **FMOD** (âm thanh): đứng gần nghe to, đi xa nhỏ dần rồi tắt. Có khử ồn, khử tiếng vọng, tự cân âm lượng, hiệu ứng giọng và icon micro. Giọng được giữ sạch: tự chỉnh âm lượng nhẹ nhàng về khoảng -16 LUFS (chỉnh ở `VoiceCaptureChain.TargetLoudness`), không nén, không làm méo đỉnh; hết câu thì gửi vài khung im lặng rồi ngừng gửi.

## Cần có

| Thứ | Ghi chú |
|---|---|
| Unity 6000.3 | bản đã dùng để làm module |
| Mirror 96 | tự cài từ Asset Store (không nằm trong gói) |
| FMOD for Unity 2.02 | tự cài từ Asset Store (không nằm trong gói) |
| UniVoice 4.12.0 | cài bằng nút trong cửa sổ Setup |
| TextMeshPro | có sẵn trong Unity; cần "TMP Essential Resources" cho chữ trên icon |

## Cài đặt

1. Cài **Mirror** và **FMOD for Unity** vào project, làm xong bước thiết lập của FMOD (FMOD Setup Wizard).
2. `Assets > Import Package > Custom Package...`, chọn `ProximityVoice-<phiên bản>.unitypackage`. Chưa có UniVoice hay FMOD thì phần code của module chưa được biên dịch, nên không có lỗi đỏ.
3. Mở `Tools > Proximity Voice > Setup`.

## Thiết lập trong 5 bước

1. Trong cửa sổ Setup: bấm **Add UniVoice** rồi chờ Unity tải xong.
2. Bấm **Enable module** (thêm ký hiệu `PROXIMITYVOICE_FMOD` vào Player Settings, để Unity biết project đã có FMOD). Mọi dòng phải báo `OK`.
3. Thêm một object trống vào scene đầu tiên, gắn `VoiceChatManager`. Scene đó (hoặc scene sau) phải có `NetworkManager` của Mirror.
4. Gắn `VoicePlayer` vào **prefab người chơi** (cạnh `NetworkIdentity`). Muốn có icon micro trên đầu thì gắn thêm `VoiceSpeakingIcon`; icon micro của chính mình: gắn `VoiceHudIcon` vào một object bất kỳ.
5. Gắn `FMOD Studio Listener` vào camera.

Thử nhanh: `Tools > Proximity Voice > Create Demo Scene`, chạy hai bản game (hoặc editor + một bản build), một bên bấm **Host**, bên kia bấm **Join**, giữ **V** để nói. Bạn không nghe được giọng của chính mình.

Nếu Setup không thêm được UniVoice, sửa tay `Packages/manifest.json`:

```json
"scopedRegistries": [ { "name": "npmjs", "url": "https://registry.npmjs.org", "scopes": [ "com.adrenak" ] } ],
"dependencies": { "com.adrenak.univoice": "4.12.0" }
```

## Nhấn để nói: một dòng

```csharp
VoiceChatManager.Instance.PushToTalkHeld = Input.GetKey(KeyCode.V); // gọi mỗi frame trong Update()
```

(Dùng Input System mới thì thay vế phải bằng trạng thái phím của bạn.) Kiểu nói chọn ở `Settings.inputMode`: `PushToTalk` (giữ để nói), `Toggle` (bấm bật/tắt), `VoiceActivation` (mic mở, tự gửi khi có tiếng nói; mặc định). Đổi kiểu xong gọi `ApplyInputSettings()`.

Hiện tên phím trên icon: `ProximityVoice.Icons.VoiceHudIcon.KeyLabel = () => "V";`

## API chính (`namespace ProximityVoice`)

**`VoiceChatManager.Instance`** (`Current` = bản đang có hoặc null, không tự tạo):

| Thành viên | Dùng để |
|---|---|
| `Settings` | kiểu nói, mic, âm lượng, khử ồn, khử vọng, tắt mic (`muteSelf`) |
| `PushToTalkHeld`, `IsMicOpen`, `MicLevel` | phím nói, mic có đang gửi không, độ to 0..1 |
| `GetMicrophoneDevices()`, `SetMicrophoneDevice(tên)` | chọn micro |
| `SetPeerVolume(id, v)`, `SetPeerMuted(id, bool)` | chỉnh riêng từng người (chỉ ở máy mình) |
| `SpeakingChanged`, `IsPeerSpeaking(id)`, `GetPeerLevel(id)` | ai đang nói |
| `HearSelf` | nghe lại giọng mình để thử mic |

**`VoicePlayer`** (trên prefab người chơi): `IsSpeaking`, `VoiceLevel`; chỉ server: `SetFx(số, giây)`, `SetGlobalVoice(true)` (nghe như bộ đàm, không theo khoảng cách), `SetVoiceGain(dB)`; chủ nhân: `RequestFx(số)`.

## Đổi khoảng cách

Trên component `VoicePlayer` của prefab người chơi:

- **Full Volume Distance** (mặc định 2 m): trong khoảng này nghe to hết cỡ.
- **Silent Distance** (mặc định 18 m): từ đây trở đi im lặng.
- **Falloff**: để trống = nhỏ dần như ngoài đời (xa gấp đôi thì giảm 6 dB); vẽ đường cong nếu muốn thay.

## Hiệu ứng giọng

Danh sách `presets` trên `VoiceChatManager` để trống thì dùng sẵn: 0 Default, 1 Chipmunk, 2 Deep, 3 Radio, 4 Wobble, 5 Robot, 6 Drunk. Tự làm: `Create > Proximity Voice > Voice FX Preset`, kéo vào danh sách (vị trí 0 nên là "không hiệu ứng"). **Mọi máy phải cùng thứ tự**, vì mạng chỉ gửi số thứ tự. Bật trên server: `player.GetComponent<VoicePlayer>().SetFx(6, 8f);` (8 giây rồi tự tắt).

## Cập nhật lên bản mới

1. Đọc `CHANGELOG.md` của bản mới.
2. Import `.unitypackage` mới đè lên. Liên kết trong scene và prefab được giữ (mã định danh file không đổi). Đừng sửa trực tiếp file trong `Assets/ProximityVoice`, import sẽ ghi đè.
3. Mở Setup: nếu có danh sách "file thừa của bản cũ", xem rồi **tự xoá**. Module không tự xoá gì.

## Xuất bản mới (người phát triển module)

1. Tăng `Version` trong `Editor/ModuleInfo.cs` và ghi vào `CHANGELOG.md`.
2. `Tools > Proximity Voice > Export Package` (hoặc batch mode: `-batchmode -quit -executeMethod ProximityVoice.EditorTools.PackageExporter.Export`).
3. File nằm ở `Builds/ProximityVoice-<phiên bản>.unitypackage`. Đã có file cùng phiên bản thì lệnh từ chối ghi đè.
4. Commit `Editor/FileList.txt` (danh sách file, dùng để tìm file thừa).

Code trong module không được tham chiếu tới code của game; lệnh Export sẽ báo lỗi nếu có.

## Giới hạn

- DLL gốc (RNNoise, libopus, WebRTC) chỉ có cho **Windows x64**. Nền tảng khác tự dùng code C# dự phòng (chất lượng kém hơn) và **chưa được thử**.
- Máy không có `VCRUNTIME140.dll` (Visual C++ 2015-2022): cũng chuyển sang dự phòng, có một dòng cảnh báo.
- Server chuyển tiếp giọng nói **tin vào id người gửi** do client ghi; client bị sửa đổi có thể giả làm người khác.
- Khử vọng chỉ loại giọng người chơi khác, không loại âm thanh game phát ra loa.

## Giấy phép

- UniVoice, BRW, UniMic: MIT. Concentus: BSD.
- RNNoise: BSD-3. libopus: BSD. WebRTC APM và wrapper: xem `Plugins/Licenses` và `Plugins/THIRD-PARTY-NOTICES.txt`. Phát hành game thì kèm các file này.
- Mirror và FMOD có giấy phép riêng, bạn tự chịu trách nhiệm (FMOD cần đăng ký khi phát hành).
