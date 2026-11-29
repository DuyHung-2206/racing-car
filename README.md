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

## 5. Cách chạy (Run in Unity Editor)

1. Nếu chưa chạy công cụ khởi tạo Scene của PLAN 02, mở menu trên thanh công cụ Unity:
   - **`NEXT SPEED → PLAN 02 → 1. Run Full Setup (Settings + TMP + 5 Scenes)`**
   (Thao tác này cấu hình PlayerSettings, Tags/Layers, import TMP Essential Resources nếu thiếu, tạo 5 scene chuẩn và đăng ký thứ tự Build Settings).
2. Mở scene **`Assets/_Project/Scenes/00_Bootstrap.unity`**.
3. Nhấn **Play** — `GameBootstrapper` sẽ khởi tạo các Core Systems một lần duy nhất (`DontDestroyOnLoad`) và tự động chuyển sang `01_MainMenu.unity`.

### Thử nghiệm Vehicle Controller (PLAN 03)
1. Chọn menu **`NEXT SPEED → PLAN 03 → Build Complete Vehicle & Test Track (All Phases)`**.
2. Mở **`Assets/_Project/Scenes/99_Test_Vehicle.unity`** và nhấn **Play** (`▶`).
3. Nhấn **`F3`** (hoặc nút trên góc trên trái) để bật/tắt bảng `VehicleDebugHUD`.

### Điều khiển mặc định (Action Map `Player`)
- `W` / `Arrow Up`: Tăng tốc (`Accelerate`)
- `S` / `Arrow Down`: Phanh & Lùi (`Brake`)
- `A` / `D` hoặc `Arrow Left` / `Arrow Right`: Đánh lái (`Steering`)
- `Space`: `Drift` *(triển khai ở PLAN 05)*
- `Left Shift`: `Nitro` *(triển khai ở PLAN 05)*
- `Esc`: `Pause`

---

## 6. Cách Build Windows (64-bit)

### Cách 1 — Dùng Menu công cụ có sẵn (Khuyên dùng)
1. Trong Unity Editor, chọn **`NEXT SPEED → PLAN 02 → 2. Build Windows 64-bit`**.
2. File thực thi được xuất ra tại: `Builds/Windows64/NEXT SPEED.exe`.

### Cách 2 — Dùng Unity Build Profiles
1. Mở **`File → Build Profiles`** (hoặc `Ctrl+Shift+B`).
2. Chọn nền tảng **Windows** (Architecture: **x86_64**).
3. Đảm bảo danh sách Scene theo đúng thứ tự:
   - `0`: `Assets/_Project/Scenes/00_Bootstrap.unity`
   - `1`: `Assets/_Project/Scenes/01_MainMenu.unity`
   - `2`: `Assets/_Project/Scenes/02_Garage.unity`
   - `3`: `Assets/_Project/Scenes/03_Race_City.unity`
   - `4`: `Assets/_Project/Scenes/99_Test_Vehicle.unity`
4. Nhấn **Build** và chọn thư mục `Builds/Windows64/`.

---

## 7. Tài liệu kỹ thuật

Toàn bộ tài liệu kiến trúc, đặc tả gameplay, quy chuẩn và báo cáo kiểm thử nằm trong thư mục `Documentation/`.
