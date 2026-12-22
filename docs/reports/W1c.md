Sếp ơi, em đã tách xong hai module Audio và VFX, gộp trong một commit `dd3948c`. Em chưa compile được vì không chạy được Unity, nên chỉ kiểm tra bằng cách đọc code.

**File di chuyển (`git mv`, giữ nguyên .meta):**
- `SFXManager`, `SFXParams`, `SFXPhysicsObject`, `SFXLoopComponent` đã sang `Assets/FriendSloppy/Audio/Runtime/`, thêm namespace `FriendSloppy.Audio`.
- `Outline.cs` đã sang `Assets/FriendSloppy/VFX/Runtime/`, namespace `FriendSloppy.VFX`.

**File mới:**
- **Audio:** `FriendSloppy.Audio.asmdef` (chỉ tham chiếu Mirror và FMODUnity), `FmodSoundManager`, `FmodSoundEntry`, `FmodParameterSetter`, `FmodParameterOverrides`, `DynamicAudioManager`, `SoundLibrary`, `NetworkAudio`.
- **VFX:** `FriendSloppy.VFX.asmdef` (Mirror và UniTask), `Pool`, `PoolManager`, `GameUnit`, `ParticleLibSO`, `ParticleManager`, `ParticlePlayer`, `NetworkVfx`.
- **Docs:** `.claude/features/audio.md` và `vfx.md`.
- Meta cho mọi file và thư mục mới có guid riêng. `Assets/FriendSloppy.meta` không được commit.

**File sửa trong `Assets/Script`** (mỗi file chỉ thêm một dòng `using`):
- `Interact/InteractableBase.cs`: `using FriendSloppy.VFX;`
- `Interact/Item.cs`: `using FriendSloppy.Audio;`
- `Interact/PlayerInventory.cs`: `using FriendSloppy.Audio;`
- `PlayerController.cs` không cần sửa, vì grep không thấy nó dùng các class đã chuyển.

**Quyết định cho risk #5:** em chọn cách chỉ server phát hiện va chạm.
- Smooth Sync đang để `transformSource = Server`, nên vật thể trong thế giới do server mô phỏng. Client chỉ nhận vị trí nội suy, nên va chạm phát hiện ở client không đáng tin và dễ phát âm thanh trùng.
- `[Command(requiresAuthority=false)]` cho phép client gửi cường độ giả hoặc spam âm thanh lên server.
- Em đổi tên `CmdPlayHit/CmdPlayPlayerHit` thành `ServerPlayHit/ServerPlayPlayerHit`. Các hàm `OnCollision*` thoát sớm khi `!isServer`, và hai ClientRpc chuyển sang kênh unreliable.
- Hệ quả là khi chơi offline, không có server, vật thể sẽ không phát tiếng va chạm.

**Các lỗi đã sửa:**
- **Audio:** `StopOnDestroy` giờ có tác dụng. Hai hàm `PlayDefinedSound` và `PlayWithParameters` dùng chung một hàm `Play`. Mute bus giờ cập nhật `busConfigurations`.
- **Pool:**
  - `Pool` là class thường, và `despawnTime` có hiệu lực (≤ 0 nghĩa là tự gọi `Despawn`). Em dùng UniTask, có hủy khi despawn sớm hoặc spawn lại.
  - Marker `GameUnit` gắn vào instance, không gắn vào prefab.
  - Em bỏ hẳn field `GameUnit.transform` thay vì đổi tên, vì nó không được dùng.
  - `PoolEffect` được thay bằng `SpawnParticle`, tự despawn theo `lifetime` của từng entry trong library.
- **Outline (risk #12):** không sửa mesh gốc nữa. Mỗi mesh nguồn được copy một lần, lưu trong cache static và gán vào `sharedMesh` của renderer. Đường dẫn `Resources.Load` giữ nguyên.
- **NetworkAudio / NetworkVfx:** RPC chỉ gửi một số `int` (hash FNV-1a của tên) trong `SoundLibrary` / `ParticleLibSO`, không gửi chuỗi đường dẫn.
- **Bỏ Odin:** em không dùng Odin ở cả hai module, nên không cần tham chiếu asmdef của Odin.

**Chưa kiểm chứng:**
- Chưa compile, nên các chỗ dễ lỗi nhất là overload của `PlayAt`/`PlayOn` với attribute `[Server]`, và RPC nhận tham số `NetworkIdentity`.
- Trong repo không có thư mục `Resources/Materials/OutlineMask` và `OutlineFill`. Outline sẽ báo lỗi lúc chạy nếu hai material này nằm ở nơi khác (lỗi có từ trước).
- Mesh được outline vẫn phải bật Read/Write, như trước đây.
- `NetworkAudio` và `NetworkVfx` phải đặt làm scene object có `NetworkIdentity`, mỗi scene một cái.
- Em chưa port các drawer Odin và `SpellTechFmodUtils`, và đã bỏ `FmodEventTrigger`, `Spawner`, `TestObj`.
- `SFXLoopComponent.CmdLoopSFX` vẫn là `requiresAuthority=false` và không có nơi gọi. Em chưa sửa vì ngoài phạm vi.
- File `agents/fullstack-developer.md` không tồn tại, nên em làm theo nội dung task.

**Dòng cho bảng `.claude/features/README.md`:**

| Tính năng | File |
|---|---|
| Audio: FMOD one-shot/loop, SoundLibrary, `NetworkAudio` (server → client RPC), bus volume | `.claude/features/audio.md` |
| VFX: Outline, Pool/PoolManager, ParticleLibSO/ParticleManager, `NetworkVfx` (server → client RPC) | `.claude/features/vfx.md` |
