# NEXT SPEED — FULL GAME ARCHITECTURE & PLAYBOOK

> **Mã tài liệu**: `FULL_GAME_ARCHITECTURE_AND_GUIDE`  
> **Cập nhật lần cuối**: 2026-11-29  
> **Phạm vi**: Kiến trúc 19 module `.asmdef`, hệ thống gameplay đầy đủ (PLAN 01–15), thông số xe/đường đua/Career và hướng dẫn vận hành trong Unity Editor.

---

## 1. Kiến trúc Assembly Definition (19 Modules — 0 Circular Dependencies)

Toàn bộ mã nguồn được chia thành các `.asmdef` tách biệt, kiểm chứng không có vòng lặp phụ thuộc (`Cycle detected: False`):

| Assembly | Phụ thuộc nội bộ (`NextSpeed.*`) | Vai trò |
|---|---|---|
| `NextSpeed.Core` | `[]` | Contracts (`ICoreSystem`, `IVehicleInputSource`, `IRampLaunchable`), `GameEnums`, `GameEvents`, `RaceLaunchContext`, `GameSettings`, `GameManager`, `SceneLoader` |
| `NextSpeed.Input` | `Core` | `InputManager` + cách ly Action Map `Player` / `UI` |
| `NextSpeed.Save` | `Core` | `SaveManager`, `PlayerSaveData` (ghi nguyên tử `.tmp` → `.bak` → `nextspeed_save.json` + tự khôi phục `.bak`) |
| `NextSpeed.Nitro` | `Core` | `NitroSystem` (3 tầng: `Normal`, `Perfect`, `Shockwave`) |
| `NextSpeed.Drift` | `Core` | `DriftSystem` (slip angle `16°–42°`, giữ tốc độ `0.88`, chống drift vô hạn `8.0s`, nạp Nitro `+14..20/s`) |
| `NextSpeed.Airborne` | `Core` | `AirborneSystem` (`RampJump`, `BarrelRoll` auto-level `0.25s`, `360 Spin`, đánh giá đáp `Clean`/`Hard`/`Wreck`) |
| `NextSpeed.Vehicle` | `Core`, `Input`, `Nitro`, `Drift`, `Airborne` | `VehicleController`, `VehiclePhysics`, `VehicleVisuals`, `VehicleInputHandler`, `VehicleData`, `VehicleStats` |
| `NextSpeed.Camera` | `Core`, `Vehicle` | `ChaseCameraController` (Cinemachine 3 `CinemachineCamera`, `CinemachineFollow`, `CinemachineDeoccluder`, Dynamic FOV) |
| `NextSpeed.Audio` | `Core` | `ProceduralAudioBank`, `VehicleAudioController`, `RaceMusicController` (tổng hợp PCM thời gian thực) |
| `NextSpeed.VFX` | `Core` | `VfxPool`, `VehicleVfxController` (lửa Nitro 3 màu, khói Drift, vệt lốp `TrailRenderer`, hiệu ứng va chạm/stunt) |
| `NextSpeed.Track` | `Core` | `TrackData`, `TrackWaypointPath`, `CheckpointTrigger`, `RampTrigger`, `TrackManager` |
| `NextSpeed.AI` | `Core`, `Track`, `Vehicle` | `AIDifficultyConfig` (`Easy` / `Normal` / `Hard`), `AIVehicleDriver` |
| `NextSpeed.Progression` | `Core`, `Save`, `Vehicle`, `Track` | `GameCatalog`, `CareerEventData`, `ProgressionManager` (Credits, EXP/Level, mua xe, nâng cấp cấp tối đa `5`, màu sơn) |
| `NextSpeed.Garage` | `Core`, `Vehicle`, `Progression` | `GarageManager`, `GarageOrbitCamera` |
| `NextSpeed.Race` | `Core`, `Track`, `Vehicle`, `AI`, `Camera`, `Progression`, `Audio`, `VFX` | `RaceManager`, `RaceParticipant` |
| `NextSpeed.UI` | `Core`, `Input`, `Vehicle`, `Nitro`, `Drift`, `Airborne`, `Track`, `Progression`, `Race`, `Garage` | `MainMenuController`, `GarageUIController`, `RaceHUDController`, `RacePauseController`, `RaceResultsController`, `SettingsPanelController`, `LoadingOverlayController`, `VehicleDebugHUD` |
| `NextSpeed.Editor` | Toàn bộ runtime `.asmdef` + `Unity.Cinemachine` | `Plan02SetupTool`, `Plan03Phase01SetupTool`, `CompleteGameSetupTool` |
| `NextSpeed.Tests.EditMode` | `Core`, `Input`, `Vehicle`, `Save`, `Nitro`, `Drift`, `Airborne`, `Track`, `Progression`, `Race` | `Plan02CoreTests`, `Plan03FoundationTests`, `FullGameSystemsEditModeTests` |
| `NextSpeed.Tests.PlayMode` | `Core`, `Input`, `Vehicle`, `Nitro`, `Drift`, `Airborne`, `Track`, `AI`, `Race` | `Plan03VehiclePlayModeTests`, `FullGameIntegrationPlayModeTests` |

---

## 2. Danh Sách Xe, Đường Đua, Chế Độ Chơi & Màu Sơn

### 2.1. 4 Mẫu Xe Theo Phân Hạng (Class C / B / A / S)

| Asset | ID | Tên hiển thị | Hạng | Giá mở khóa | Top Speed | Acceleration | Handling | Drift | Nitro Eff. |
|---|---|---|---|---:|---:|---:|---:|---:|---:|
| `01_NS01_ApexGT.asset` | `ns01_apex_gt` | **NS-01 Apex GT** | Class C | `0` (Mặc định) | `240 km/h` | `22.0` | `1.00` | `1.00` | `1.00` |
| `02_NS02_ViperRS.asset` | `ns02_viper_rs` | **NS-02 Viper RS** | Class B | `2,500 CR` | `275 km/h` | `25.5` | `1.08` | `1.10` | `1.08` |
| `03_NS03_PhantomX.asset` | `ns03_phantom_x` | **NS-03 Phantom X** | Class A | `6,000 CR` | `310 km/h` | `29.0` | `1.16` | `1.18` | `1.16` |
| `04_NS04_HyperionS.asset` | `ns04_hyperion_s` | **NS-04 Hyperion S** | Class S | `12,000 CR` | `345 km/h` | `33.0` | `1.24` | `1.25` | `1.25` |

- Mỗi xe hỗ trợ **6 màu sơn** (`Electric Blue`, `Crimson Pulse`, `Solar Amber`, `Volt Lime`, `Hyper Violet`, `Obsidian White`) và **4 chỉ số nâng cấp** (`TopSpeed`, `Acceleration`, `Handling`, `Nitro`) tối đa **Level 5**.

### 2.2. 3 Đường Đua Khép Kín & 4 Chế Độ Chơi

| Asset | Track ID | Tên đường đua | Scene | Hạng khuyến nghị | Vòng mặc định |
|---|---|---|---|---|---:|
| `Track_City.asset` | `track_city` | **Neo Harbor City** | `03_Race_City` | Class C | 2 |
| `Track_Coastal.asset` | `track_coastal` | **Azure Coast Highway** | `04_Race_Coastal` | Class B | 2 |
| `Track_Mountain.asset` | `track_mountain` | **Apex Ridge Pass** | `05_Race_Mountain` | Class A | 2 |

- **Quick Race**: Chọn đường đua, độ khó AI (`Easy` / `Normal` / `Hard`) và số đối thủ.
- **Career Mode**: 6 sự kiện liên hoàn qua 3 Chapter (`career_01` → `career_06`), mở khóa tuần tự theo tiến trình lưu JSON.
- **Time Trial**: Đua solo (`0 AI`) phá kỷ lục `Best Total Time` & `Best Lap Time`.
- **Elimination**: Đua sinh tồn loại xe đứng cuối mỗi chặng.

---

## 3. Điều Khiển Mặc Định (`NextSpeed_InputActions`)

| Phím (PC) | Hành động | Mô tả |
|---|---|---|
| `W` / `↑` | Accelerate | Tăng tốc |
| `S` / `↓` | Brake / Reverse | Phanh (ưu tiên cao) / lùi xe / hủy Nitro đang chạy |
| `A` / `D` hoặc `←` / `→` | Steering | Đánh lái (giảm góc lái ở tốc độ cao, tùy chỉnh được Steering Sensitivity) |
| Giữ `Space` + Lái | Drift | Trượt ngang ở `>= 80 km/h`, nạp `+14..20/s` Nitro, tự ngắt sau `8.0s` hoặc khi bật Nitro |
| Nhấn đúp `Space` (`<= 0.30s`) | 360 Spin | Xoay 360° tốc độ `540°/s`, tạo lực Knockdown khi va chạm |
| `Left Shift` | Normal / Perfect Nitro | Kích hoạt ở `>= 15%`; bấm lại trong vùng xanh (`18` đơn vị) để nâng lên Perfect Nitro |
| Nhấn đúp `Left Shift` (`<= 0.35s`) | Shockwave Nitro | Khi đầy bình (`>= 99.5%`), kích hoạt Shockwave + Knockdown Aura & Immunity |
| `Esc` | Pause | Tạm dừng đua / mở Settings / Restart / Quit |
| `F3` | Vehicle Debug HUD | Bật/tắt bảng thông số vật lý xe |

---

## 4. Quy Trình Tạo Scene & Build Bằng 2 Cú Nhấp Trong Unity Editor

Khi mở project trong **Unity 6 (`6000.6.5f1`)**:

1. Chờ Unity biên dịch lại toàn bộ 19 `.asmdef` mới thêm.
2. Chạy menu **`NEXT SPEED → FULL GAME → 1. Build All Assets, Cars, Tracks & Scenes`** (`CompleteGameSetupTool.BuildAllAssetsAndScenes()`):
   - Tạo 4 `VehicleData`, 3 `AIDifficultyConfig`, 3 `TrackData`, 6 `CareerEventData`, `GameCatalog.asset`.
   - Nâng cấp `PlayerVehicle.prefab` với đầy đủ module `NitroSystem`, `DriftSystem`, `AirborneSystem`, `VehicleAudioController`, `VehicleVfxController`.
   - Tạo và lưu toàn bộ 6 scene phát hành (`00_Bootstrap`, `01_MainMenu`, `02_Garage`, `03_Race_City`, `04_Race_Coastal`, `05_Race_Mountain`) cùng `99_Test_Vehicle`, đồng thời đăng ký `EditorBuildSettings.scenes`.
3. Chạy kiểm thử trong **`Window → General → Test Runner`** (cả tab **EditMode** và **PlayMode**).
4. Chạy menu **`NEXT SPEED → FULL GAME → 2. Build Windows 64-bit Release (Builds/Windows/NEXT SPEED.exe)`** để xuất bản phát hành tại `Builds/Windows/NEXT SPEED.exe`.
