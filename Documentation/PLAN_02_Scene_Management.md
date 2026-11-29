# NEXT SPEED — QUẢN LÝ SCENE & MAIN MENU (PLAN 02)

> **Mã tài liệu**: `PLAN_02_Scene_Management`  
> **Lưu ý thực tế**: Các scene `.unity` được sinh đầy đủ cấu trúc bởi `Assets/_Project/Scripts/Editor/Plan02SetupTool.cs` khi chạy trong Unity Editor (`NEXT SPEED → PLAN 02 → 1. Run Full Setup`).

---

## 1. Danh Sách & Thứ Tự Đăng Ký Scene Trong Build Settings

| Build Index | Tên Scene | Đường dẫn | Mục đích |
|---|---|---|---|
| `0` | `00_Bootstrap` | `Assets/_Project/Scenes/00_Bootstrap.unity` | Khởi tạo toàn bộ Core Systems (1 lần duy nhất, `DontDestroyOnLoad`) rồi tự nạp `01_MainMenu`. |
| `1` | `01_MainMenu` | `Assets/_Project/Scenes/01_MainMenu.unity` | Màn hình chính Futuristic Racing: Logo `NEXT SPEED`, `Play`, `Garage`, `Career` (placeholder), `Settings`, `Exit`. |
| `2` | `02_Garage` | `Assets/_Project/Scenes/02_Garage.unity` | Scene placeholder cho Garage với bệ xoay tạm và nút `Back to Main Menu`. |
| `3` | `03_Race_City` | `Assets/_Project/Scenes/03_Race_City.unity` | Scene placeholder với mặt phẳng & ánh sáng tạm, `PauseOverlay`, `InputDebugTester` và nút `Back to Main Menu`. |
| `4` | `99_Test_Vehicle` | `Assets/_Project/Scenes/99_Test_Vehicle.unity` | Scene trống chuẩn bị cho Vehicle Controller ở PLAN 03 (chỉ có Camera, Light, `InputDebugTester`). |

---

## 2. Kiến Trúc UI & Chức Năng Trong `01_MainMenu`

- **Canvas Scaler**: `Scale With Screen Size` (`1920 × 1080`, `matchWidthOrHeight = 0.5`).
- **Bảng màu Futuristic Racing**: Nền `Obsidian Navy (#0A0E17)`, nút `Carbon Slate (#161E2E)`, viền nhấn `Neon Cyan (#00E5FF)`, cảnh báo `Electric Amber (#FF9E00)` / `Crimson Pulse (#FF2A55)`, chữ `Pure Frost (#F4F7FA)`.
- **`MainMenuController.cs`**:
  - `Play` → `SceneLoader.LoadScene("03_Race_City", GameState.Racing)`
  - `Garage` → `SceneLoader.LoadScene("02_Garage", GameState.Garage)`
  - `Career` → Mở bảng `CareerPlaceholderPanel`
  - `Settings` → Mở `SettingsPanelController`
  - `Exit` → `ApplicationManager.QuitApplication()`
- **`SettingsPanelController.cs`**:
  - Đủ 7 thiết lập: `Master Volume`, `Music Volume`, `SFX Volume`, `Graphics Quality`, `Resolution`, `Fullscreen / Windowed`, `VSync`.
  - Hỗ trợ `Apply & Save` (lưu JSON ngay), `Reset Defaults` và `Close`.
- **EventSystem**: Sử dụng `InputSystemUIInputModule` liên kết trực tiếp tới các sub-asset `InputActionReference` trong `NextSpeed_InputActions.inputactions`.
