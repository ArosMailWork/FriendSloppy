Em đã viết xong module voice chat và commit trên nhánh `task/w1b-voice-chat-module-78b940ef` (`48acfb4`, `feat(voice): add FMOD-based voice chat module over Mirror`). Em chưa chạy Unity và chưa biên dịch lần nào. Em chỉ kiểm bằng cách đọc source, nên Sếp compile giúp em.

Em không tìm thấy file `agents/fullstack-developer.md` nên làm theo đúng đề bài.

## Hướng codec
Em tải được Concentus 2.2.3 từ nuget (Opus thuần C#). DLL bản netstandard2.0 nằm ở `Assets/FriendSloppy/Voice/Plugins/Concentus/`, kèm `LICENSE.txt`. Nên em không viết `PcmMuLawCodec` hay dùng `#if FS_CONCENTUS`. Asmdef dùng `precompiledReferences: Concentus.dll`.

## File đã thêm
- `Assets/FriendSloppy/Voice/Runtime/`, asmdef `FriendSloppy.Voice` (chỉ tham chiếu `Mirror`, `FMODUnity` và Concentus), 15 file `.cs`:
  - `VoiceSettings`: định dạng 48 kHz, frame 960 mẫu (20 ms), các tùy chọn.
  - `VoicePacketMessage` (kèm reader/writer riêng).
  - `IVoiceTransport` (cùng `LoopbackVoiceTransport`) và `MirrorVoiceTransport`.
  - `IMicrophoneSource` và `UnityMicrophoneSource`.
  - `VoiceCapture`: gain, ngưỡng RMS có hangover, hoặc push-to-talk.
  - `IVoiceCodec` và `OpusCodec`.
  - `JitterBuffer` và `PcmRingBuffer`.
  - `FmodVoicePlayback`, `VoiceFxPreset` và `VoiceFxChain`.
  - `VoicePlayer` và `VoiceChatManager`.
- Các file `.meta` cho `Voice` và mọi thứ bên dưới (guid 32 hex riêng), không có `Assets/FriendSloppy.meta`.
- `.claude/features/voice-chat.md` có sơ đồ mermaid, các bước setup, API và giới hạn.
- Em không sửa file nào có sẵn.
- `Concentus.dll` bị gitignore toàn cục của Sếp (`*.dll`) chặn, nên em phải `git add -f`.

## API đã đối chiếu với source
**Mirror** (`Assets/Mirror/Core/`):
- `NetworkClient.ReplaceHandler<T>(Action<T>, bool)`, `UnregisterHandler<T>()`, `Send<T>(msg, channelId)`, `active`, `isConnected`, `connection`: `NetworkClient.cs`.
- `NetworkServer.ReplaceHandler<T>(Action<NetworkConnectionToClient,T>)`, `UnregisterHandler<T>()`, `connections`, `active`: `NetworkServer.cs`.
- `NetworkConnection.Send<T>`, `identity`, `isReady`: `NetworkConnection.cs`.
- `Channels.Unreliable`: `Tools/Utils.cs`.
- `WriteArraySegmentAndSize` và `ReadArraySegmentAndSize`: `NetworkWriterExtensions.cs` và `NetworkReaderExtensions.cs`. Hàm đọc trả về đoạn trỏ thẳng vào buffer của reader, nên jitter buffer phải copy ngay trong handler.
- `[SyncVar(hook)]`, `[Command]`, và hai hàm `OnStartClient`/`OnStartLocalPlayer` của `NetworkBehaviour`: `Attributes.cs`, `NetworkBehaviour.cs`.
- Mirror xóa bảng handler khi shutdown (`NetworkClient.cs` dòng 1818, `NetworkServer.cs` dòng 260). Vì vậy transport đăng ký lại mỗi frame khi `NetworkClient.connection` đổi hoặc server vừa bật.

**FMOD** (`Assets/Plugins/FMOD/src/`):
- Trong `fmod.cs`:
  - `CREATESOUNDEXINFO` (có `pcmreadcallback`, `userdata`, `decodebuffersize`).
  - `SOUND_PCMREAD_CALLBACK(IntPtr, IntPtr, uint)`, `SOUND_FORMAT.PCMFLOAT`.
  - `MODE.OPENUSER | LOOP_NORMAL | CREATESTREAM | _3D | _2D`.
  - `System.createSound(IntPtr, MODE, ref exinfo, out Sound)`, `createChannelGroup`, `playSound`, `createDSPByType`.
  - `Sound(IntPtr)` và `Sound.getUserData`.
  - `Channel.set3DAttributes`, `set3DMinMaxDistance`, `setMode`, `setVolume`, `setPaused`, `addDSP`, `removeDSP`, `stop`.
  - `ChannelGroup.setVolume`, `release`.
  - `DSP.setParameterFloat`, `release`.
  - `CHANNELCONTROL_DSP_INDEX.HEAD`, `VECTOR`.
- Trong `fmod_dsp.cs`: `DSP_TYPE` và các enum tham số (`DSP_PITCHSHIFT`, `DSP_DISTORTION`, `DSP_ECHO`, `DSP_LOWPASS`, `DSP_HIGHPASS`, `DSP_TREMOLO`, `DSP_FLANGE`).
- `RuntimeManager.CoreSystem` và `IsInitialized`: `RuntimeManager.cs`.
- `RuntimeUtils.ToFMODVector`: `RuntimeUtils.cs`.
- `[AOT.MonoPInvokeCallback]` cùng cách dùng như `RuntimeManager.cs`.

**Concentus**: `OpusCodecFactory.CreateEncoder/CreateDecoder`, `IOpusEncoder.Encode` và `IOpusDecoder.Decode` bản Span, `OpusApplication`. Đối chiếu với `Concentus.xml` trong gói. Xml không cho biết tham số `TextWriter` cuối có mặc định hay không (em nhớ là có), và `Bitrate`/`Complexity`/`UseVBR` em cũng chưa kiểm.

## Rủi ro còn mở
1. **Concentus và System.Memory.** DLL cần `System.Memory`/Span. Unity 6 thường có sẵn, nhưng nếu báo thiếu thì phải thêm `System.Memory.dll` nữa. Nếu `CreateEncoder` không có tham số mặc định thì phải thêm `null` vào cuối.
2. **Vị trí DSP.** Em chèn DSP ở `HEAD` của channel, tức sau bộ pan 3D, nên pitch/echo tác động lên tín hiệu đã định vị. Em suy ra hướng của chuỗi DSP từ tài liệu FMOD chứ chưa chạy thử. Nếu nghe sai thứ tự thì đổi sang `TAIL` trong `VoiceFxChain.cs`.
3. **Độ trễ stream.** `decodebuffersize = 960` mẫu và ring khoảng 2 frame cộng jitter 60 ms. Độ trễ thực tế cần nghe thử, chưa chắc FMOD chấp nhận giá trị này.
4. **Thứ tự init Mirror.** Em không chắc `isLocalPlayer` đã đúng ở thời điểm `OnStartClient` hay chưa, nên `Init` gọi cả ở `OnStartClient` lẫn `OnStartLocalPlayer`. Trường hợp local player xử lý theo kiểu nâng cấp: tạo capture và hủy playback thừa.
5. **Weaver với serializer riêng.** Em tin Weaver tự nhận cặp `WriteVoicePacketMessage`/`ReadVoicePacketMessage` trong assembly này, nhưng chưa xác nhận.
6. **Setup bắt buộc.** Scene phải có `StudioListener`, nếu không giọng 3D không nghe được. Thứ tự danh sách preset phải giống nhau trên mọi client.
7. **Giới hạn thiết kế.** Server relay cho mọi client sẵn sàng, muốn lọc theo khoảng cách phải gắn `MirrorTransport.RelayFilter`. Voice activation không có pre-roll nên đầu từ có thể bị cắt.
8. **Giọng 2D (global).** `SetGlobalVoice` chuyển giọng sang 2D bằng `setMode`, em chưa chạy thử. Tạo/hủy sound của từng speaker và tăng buffer callback có chạm vào GC nhẹ.

## Dòng cho bảng `.claude/features/README.md`
`| voice-chat | Proximity/global voice chat: mic → Opus (Concentus) → Mirror unreliable → jitter buffer → FMOD user stream + DSP FX presets | Assets/FriendSloppy/Voice/Runtime/ | .claude/features/voice-chat.md |`
