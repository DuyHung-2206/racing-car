# NEXT SPEED — WINDOWS 64-BIT RELEASE BUILD REPORT

> **Mã tài liệu**: `WINDOWS_BUILD_REPORT`  
> **Cập nhật lần cuối**: 2026-11-29  
> **Trạng thái hiện tại**: **`NOT BUILT YET — Pending Unity Editor Execution`**

---

## 1. Trạng Thái Hiện Tại Trên Đĩa

- Kiểm tra thực tế tại workspace `d:\Games\game-unity\Racing-Car`:
  - `Temp/UnityLockfile` **đang tồn tại** (tiến trình `Unity.exe PID 11604` đang mở project, được giữ nguyên theo quy tắc không tắt Unity Editor của người dùng).
  - Vì vậy công cụ dòng lệnh `-batchmode` chưa thể chạy, và thư mục **`Builds/Windows/`** chứa **`NEXT SPEED.exe`** **chưa được tạo** trên đĩa.

---

## 2. Cấu Hình Build Đã Cài Đặt Sẵn Trong Code (`CompleteGameSetupTool.cs`)

Phương thức `CompleteGameSetupTool.BuildWindows64Release()` (`Assets/_Project/Scripts/Editor/CompleteGameSetupTool.cs`) đã chuẩn bị sẵn cấu hình xuất bản Windows 64-bit:

- **Đường dẫn xuất**: `Builds/Windows/NEXT SPEED.exe`
- **Target**: `BuildTarget.StandaloneWindows64` (`BuildOptions.None` — Release)
- **Thứ tự Scene phát hành** (chỉ định trong `BuildReleaseScenes()`):
  0. `Assets/_Project/Scenes/00_Bootstrap.unity`
  1. `Assets/_Project/Scenes/01_MainMenu.unity`
  2. `Assets/_Project/Scenes/02_Garage.unity`
  3. `Assets/_Project/Scenes/03_Race_City.unity`
  4. `Assets/_Project/Scenes/04_Race_Coastal.unity`
  5. `Assets/_Project/Scenes/05_Race_Mountain.unity`
- *(Scene thử nghiệm `99_Test_Vehicle.unity` được giữ lại cho Editor nhưng không đưa vào `BuildWindows64Release`.)*

---

## 3. Các Bước Tạo Bản Build Windows 64-bit Trong Unity Editor

Trong cửa sổ **Unity Editor** đang mở:

1. Chờ Unity refresh/compile xong toàn bộ script mới (đảm bảo Console không có lỗi đỏ).
2. Chọn menu **`NEXT SPEED → FULL GAME → 1. Build All Assets, Cars, Tracks & Scenes`** để tạo đầy đủ asset (`GameCatalog`, 4 xe, 3 đường đua, 6 Career events) và cả 6 scene phát hành.
3. Chọn menu **`NEXT SPEED → FULL GAME → 2. Build Windows 64-bit Release (Builds/Windows/NEXT SPEED.exe)`**.
4. Sau khi build xong, kiểm tra:
   - File `Builds/Windows/NEXT SPEED.exe` và thư mục `Builds/Windows/NEXT SPEED_Data/` tồn tại.
   - Chạy thử `NEXT SPEED.exe`, đi qua `Main Menu → Garage (chọn/sơn/nâng cấp) → Race (Quick Race / Career / Time Trial / Elimination) → Results` và kiểm tra file lưu tại `%USERPROFILE%\AppData\LocalLow\<Company>\NEXT SPEED\nextspeed_save.json`.
