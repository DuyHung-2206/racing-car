# NEXT SPEED — KIẾN TRÚC CORE SYSTEMS (PLAN 02)

> **Mã tài liệu**: `PLAN_02_Core_Architecture`  
> **Phạm vi**: Mô tả chi tiết các module Core, Input và UI đã triển khai trong Phase 02.4 – 02.6, không phụ thuộc vòng tròn.

---

## 1. Sơ Đồ Assembly Definition Thực Tế Trong PLAN 02

| Assembly (`.asmdef`) | Vị trí | References | Trạng thái biên dịch |
|---|---|---|---|
| `NextSpeed.Core` | `Assets/_Project/Scripts/Core/` | Không (`[]`) | Đã compile thành `NextSpeed.Core.dll` |
| `NextSpeed.Input` | `Assets/_Project/Scripts/Input/` | `NextSpeed.Core`, `Unity.InputSystem` | Đã compile thành `NextSpeed.Input.dll` |
| `NextSpeed.UI` | `Assets/_Project/Scripts/UI/` | `NextSpeed.Core`, `NextSpeed.Input`, `Unity.TextMeshPro`, `UnityEngine.UI`, `Unity.InputSystem` | Đã compile thành `NextSpeed.UI.dll` |
| `NextSpeed.Editor` | `Assets/_Project/Scripts/Editor/` | `NextSpeed.Core`, `NextSpeed.Input`, `NextSpeed.UI`, `Unity.InputSystem`, `Unity.TextMeshPro`, `UnityEngine.UI` (`Editor` only) | Chờ Unity Editor refresh để compile |
| `NextSpeed.Tests.EditMode` | `Assets/_Project/Tests/EditMode/` | `NextSpeed.Core`, `NextSpeed.Input`, `Unity.InputSystem`, `TestRunner` (`Editor` only) | Chờ Unity Editor refresh để compile |

---

## 2. Danh Sách & Trách Nhiệm Các Script Core (`NextSpeed.Core`)

1. **`GameState.cs`**: Enum 8 trạng thái chuẩn: `Initializing`, `MainMenu`, `Loading`, `Garage`, `Countdown`, `Racing`, `Paused`, `Results`.
2. **`SceneNames.cs`**: Hằng số tên scene: `00_Bootstrap`, `01_MainMenu`, `02_Garage`, `03_Race_City`, `99_Test_Vehicle`.
3. **`ICoreSystem.cs`**: Interface chung `bool IsInitialized { get; }` + `void Initialize();` cho phép `GameBootstrapper` khởi tạo có thứ tự mà không phụ thuộc ngược vào các lớp ngoài `Core`.
4. **`DebugLogger.cs`**: Bộ ghi log chuẩn hóa `[NEXT SPEED][Category]`; tự động ẩn `Log`/`LogVerbose` khỏi bản Release (`#if UNITY_EDITOR || DEVELOPMENT_BUILD`), giữ `LogWarning`/`LogError`.
5. **`GameSettings.cs`**:
   - Quản lý `GameSettingsData` (âm lượng Master/Music/SFX, Quality Level, Resolution, Fullscreen, VSync).
   - Lưu/nạp JSON atomic (`nextspeed_settings.json.tmp` → sao lưu `.bak` → thay thế file chính) tại `Application.persistentDataPath`.
   - Kiểm tra biên hợp lệ qua `Sanitize()` và phát `OnSettingsChanged`.
6. **`AudioManager.cs`**:
   - Quản lý `MasterVolume`, `MusicVolume`, `SfxVolume`, tính `EffectiveMusicVolume` / `EffectiveSfxVolume`, cập nhật `AudioListener.volume` và optional `AudioSource`.
   - Đồng bộ tự động với `GameSettings.OnSettingsChanged`. Không chứa audio xe.
7. **`GameManager.cs`**:
   - Theo dõi `CurrentState` / `PreviousState` và phát sự kiện `OnGameStateChanged(previous, current)` khi trạng thái thực sự thay đổi. Không chứa logic gameplay.
8. **`SceneLoader.cs`**:
   - Kiểm tra scene tồn tại qua `Application.CanStreamedLevelBeLoaded(sceneName)`.
   - Chống gọi load trùng (`IsLoading`), chuyển trạng thái `GameState.Loading`, tải bất đồng bộ bằng `SceneManager.LoadSceneAsync`, phát tiến độ và xử lý lỗi (`OnSceneLoadFailed`).
   - Tự đặt lại `Time.timeScale = 1f` trước khi chuyển scene mới.
9. **`ApplicationManager.cs`**:
   - Xử lý `Pause()`, `Resume()`, `TogglePause()`, `HandleEscapeRequest()` và `QuitApplication()`.
   - Lưu `GameSettings` khi thoát ứng dụng (`OnApplicationQuit`).
10. **`GameBootstrapper.cs`**:
    - Đảm bảo **chỉ tồn tại một `DontDestroyOnLoad` root duy nhất** trong toàn bộ vòng đời ứng dụng (`_hasBootstrapped` guard + `Destroy(gameObject)` nếu trùng).
    - Hỗ trợ Unity 6 `EnterPlayModeOptions = 3` (tắt Domain Reload) bằng `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` để reset các biến `static`.
    - Thứ tự khởi tạo cố định: `GameSettings` → `AudioManager` → `GameManager` → `SceneLoader` → `ApplicationManager` → các `ICoreSystem` gắn thêm (như `InputManager`) → chuyển sang `01_MainMenu` nếu đang chạy từ `00_Bootstrap`.
