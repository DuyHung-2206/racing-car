# NEXT SPEED

Game đua xe 3D phong cách **Arcade Racing** tốc độ cao trên **PC Windows (64-bit)**, phát triển độc lập bằng **Unity 6 LTS** và **Universal Render Pipeline (URP)**.

---

## 1. Giới thiệu dự án

- **Tên dự án**: NEXT SPEED
- **Thể loại**: 3D Arcade Racing (Offline Single-Player vs AI)
- **Định hướng**: Cảm giác lái Arcade nhạy bén, Nitro 3 tầng (Normal / Perfect / Shockwave), Drift tích năng lượng, nhảy dốc & nhào lộn trên không (Ramp Jump / Barrel Roll / 360 Spin).
- **Kiến trúc**: Modular Architecture với Assembly Definition (`.asmdef`) phân tầng, không phụ thuộc vòng tròn, tách biệt Core / Input / Vehicle / AI / Track / Race / UI.
- **Namespace gốc**: `NextSpeed`

---

## 2. Phiên bản Unity & Môi trường

- **Unity Engine**: `6000.6.5f1` (Unity 6 LTS)
- **Render Pipeline**: Universal Render Pipeline (`URP 17.6.0`)
- **Nền tảng mục tiêu**: Windows PC 64-bit (`StandaloneWindows64`)
- **Ngôn ngữ**: C# (.NET Standard 2.1)

---

## 3. Cách mở Project

1. Mở **Unity Hub**.
2. Chọn **Add** → **Add project from disk**.
3. Trỏ tới thư mục gốc của workspace (ví dụ: `d:\Games\game-unity\Racing-Car`).
4. Đảm bảo chọn đúng phiên bản Editor **Unity `6000.6.5f1`**.
5. Mở project và chờ Unity giải quyết các package trong `Packages/manifest.json`.

---

## 4. Packages sử dụng

Các package chính được khai báo trong `Packages/manifest.json`:

| Package | Phiên bản | Mục đích |
|---|---|---|
| `com.unity.inputsystem` | `1.20.0` | Hệ thống Input (Keyboard + mở rộng Gamepad) |
| `com.unity.cinemachine` | `3.1.8` (resolved `6.6.0` builtin) | Hệ thống Chase Camera & Orbit Camera (tự kéo kèm `com.unity.splines 2.8.4`) |
| `com.unity.ugui` | `2.6.0` | Unity UI + **TextMeshPro** (tích hợp sẵn trong Unity 6) |
| `com.unity.render-pipelines.universal` | `17.6.0` | Universal Render Pipeline (URP) |
| `com.unity.test-framework` | `1.8.0` | Kiểm thử tự động EditMode / PlayMode |

---

## 5. Nội Dung Game & Cách Chạy (Run in Unity Editor)

### Nội dung Full Game đã triển khai mã nguồn
- **4 mẫu xe (Class C / B / A / S)**: `NS-01 Apex GT` (`240 km/h`, miễn phí), `NS-02 Viper RS` (`275 km/h`, `2,500 CR`), `NS-03 Phantom X` (`310 km/h`, `6,000 CR`), `NS-04 Hyperion S` (`345 km/h`, `12,000 CR`) — hỗ trợ **6 màu sơn** và **nâng cấp 4 chỉ số tối đa Level 5**.
- **3 đường đua khép kín**: **Neo Harbor City** (`03_Race_City`), **Azure Coast Highway** (`04_Race_Coastal`), **Apex Ridge Pass** (`05_Race_Mountain`).
- **4 chế độ chơi**: **Quick Race** (AI Easy/Normal/Hard), **Career Mode** (6 sự kiện qua 3 Chapter), **Time Trial** (solo phá kỷ lục), **Elimination** (loại xe cuối mỗi chặng).
- **Hệ thống Arcade Racing**: Nitro 3 tầng (Normal / Perfect / Shockwave), Drift Arcade (`16°–42°` slip angle, anti-infinite `8.0s`), Airborne Stunts (Ramp Jump, Barrel Roll, 360 Spin, Clean/Hard/Wreck landing), Knockdown/Wreck/Respawn, Audio tổng hợp PCM & Pooled VFX, JSON Save/Load có sao lưu `.bak`.

### Cách khởi tạo toàn bộ Scene/Asset & chạy thử trong Unity Editor
1. Mở project bằng Unity `6000.6.5f1` và đợi Unity biên dịch sạch 19 `.asmdef`.
2. Trên thanh menu Unity, chạy:
   - **`NEXT SPEED → FULL GAME → 1. Build All Assets, Cars, Tracks & Scenes`**
   (Sinh 4 `VehicleData`, 3 `AIDifficultyConfig`, 3 `TrackData`, 6 `CareerEventData`, `GameCatalog.asset`, nâng cấp `PlayerVehicle.prefab`, tạo đủ `00_Bootstrap`, `01_MainMenu`, `02_Garage`, `03_Race_City`, `04_Race_Coastal`, `05_Race_Mountain`, `99_Test_Vehicle` và cấu hình Build Settings.)
3. Mở **`Assets/_Project/Scenes/00_Bootstrap.unity`** và nhấn **Play** (`▶`) để chơi từ **Main Menu → Garage / Career / Quick Race / Time Trial / Elimination → Race HUD → Results**.
4. *(Tùy chọn)* Mở **`Window → General → Test Runner`** để chạy toàn bộ **EditMode** và **PlayMode** tests.

### Điều khiển mặc định (Action Map `Player`)
- `W` / `Arrow Up`: Tăng tốc (`Accelerate`)
- `S` / `Arrow Down`: Phanh & Lùi (`Brake`) / Hủy Nitro đang chạy
- `A` / `D` hoặc `Arrow Left` / `Arrow Right`: Đánh lái (`Steering`)
- Giữ `Space` + Lái: **Drift** (`>= 80 km/h`, nạp Nitro)
- Nhấn đúp `Space` (`<= 0.30s`): **360 Spin**
- `Left Shift`: **Nitro** (Normal `>= 15%`; bấm lại trong vùng xanh để kích hoạt **Perfect Nitro**; nhấn đúp `<= 0.35s` ở `100%` để kích hoạt **Shockwave**)
- `Esc`: **Pause** / Settings / Restart / Quit
- `F3`: Bật/tắt `VehicleDebugHUD`

---

## 6. Cách Build Windows (64-bit Release)

### Cách 1 — Dùng Menu Full Game (Khuyên dùng)
1. Trong Unity Editor, đảm bảo đã chạy bước `1. Build All Assets, Cars, Tracks & Scenes`.
2. Chọn **`NEXT SPEED → FULL GAME → 2. Build Windows 64-bit Release (Builds/Windows/NEXT SPEED.exe)`**.
3. File thực thi phát hành sẽ được xuất ra tại: **`Builds/Windows/NEXT SPEED.exe`**.

### Cách 2 — Dùng Unity Build Profiles
1. Mở **`File → Build Profiles`** (hoặc `Ctrl+Shift+B`).
2. Chọn nền tảng **Windows** (Architecture: **x86_64**).
3. Đảm bảo danh sách 6 scene phát hành theo thứ tự:
   - `0`: `Assets/_Project/Scenes/00_Bootstrap.unity`
   - `1`: `Assets/_Project/Scenes/01_MainMenu.unity`
   - `2`: `Assets/_Project/Scenes/02_Garage.unity`
   - `3`: `Assets/_Project/Scenes/03_Race_City.unity`
   - `4`: `Assets/_Project/Scenes/04_Race_Coastal.unity`
   - `5`: `Assets/_Project/Scenes/05_Race_Mountain.unity`
4. Nhấn **Build** và chọn xuất tới `Builds/Windows/NEXT SPEED.exe`.

---

## 7. Tài liệu kỹ thuật

Toàn bộ tài liệu kiến trúc, đặc tả gameplay, hướng dẫn Full Game (`FULL_GAME_ARCHITECTURE_AND_GUIDE.md`), báo cáo kiểm thử (`FULL_GAME_TEST_REPORT.md`) và báo cáo build (`WINDOWS_BUILD_REPORT.md`) nằm trong thư mục `Documentation/`.
