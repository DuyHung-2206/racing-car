# NEXT SPEED — KẾ HOẠCH TỔNG THỂ PHÁT TRIỂN (PROJECT MASTER PLAN)

> **Mã tài liệu**: `PROJECT_MASTER_PLAN`  
> **Trạng thái**: Baseline Locked (PLAN 01)  
> **Phạm vi**: Lộ trình chi tiết gồm 15 PLAN (`PLAN 01` → `PLAN 15`), cổng kiểm soát Milestone và sơ đồ phụ thuộc.

---

## 1. Sơ Đồ Phụ Thuộc & Cổng Milestone (Roadmap Dependency Graph)

```mermaid
flowchart LR
    P01["PLAN 01\nTổng quan & Kiến trúc"] --> P02["PLAN 02\nKhởi tạo Unity Project"]
    P02 --> P03["PLAN 03\nVehicle Controller"]
    P03 --> P04["PLAN 04\nChase Camera"]
    P03 --> P05["PLAN 05\nNitro & Drift"]
    P04 --> P06["PLAN 06\nAirborne System"]
    P05 --> P06

    P02 --> P07["PLAN 07\nTrack Design"]
    P06 --> G1{{"GATE 1:\nPROTOTYPE"}}
    P07 --> P08["PLAN 08\nAI Opponents"]
    G1 --> P08
    P07 --> P09["PLAN 09\nRace Management"]
    P08 --> P09
    P09 --> P10["PLAN 10\nUI/UX"]
    P10 --> G2{{"GATE 2:\nVERTICAL SLICE"}}

    G2 --> P11["PLAN 11\nGarage"]
    P11 --> P12["PLAN 12\nProgression & Save"]
    G2 --> P13["PLAN 13\nAudio & VFX"]
    P12 --> P14["PLAN 14\nOptimization & Testing"]
    P13 --> P14
    P14 --> P15["PLAN 15\nBuild Windows"]
    P15 --> G3{{"GATE 3:\nFULL GAME"}}
```

---

## 2. Chi Tiết 15 Giai Đoạn Phát Triển (PLAN 01 – PLAN 15)

### PLAN 01: Tổng quan và kiến trúc
- **Mục tiêu**: Khóa toàn bộ thiết kế gameplay, kiến trúc 18 module, cấu trúc thư mục, UI/UX, quy tắc Git/Asset và lộ trình phát triển.
- **Công việc**: Thiết lập bộ 18 tài liệu chuẩn trong `Documentation/`; kiểm tra chéo tính nhất quán và loại bỏ phụ thuộc vòng tròn.
- **Input**: Yêu cầu sản phẩm NEXT SPEED và trạng thái ban đầu của workspace Unity `6000.6.5f1`.
- **Output**: 18 file tài liệu `.md` hoàn chỉnh, không mâu thuẫn.
- **File dự kiến tạo/sửa**: `Documentation/PLAN_01_*.md` (16 file), `Documentation/PROJECT_MASTER_PLAN.md`, `Documentation/DEVELOPMENT_STATUS.md`.
- **Dependency**: Không có (Giai đoạn khởi điểm).
- **Tiêu chí nghiệm thu**: Đủ 18 tài liệu có nội dung thực tế, trả lời đạt 11/11 câu kiểm tra xác thực, chưa tạo code/scene/asset gameplay.
- **Cách kiểm thử**: Kiểm tra tự động số lượng/dung lượng file trong `Documentation/`, kiểm tra biên giới không có `Assets/_Project/` hoặc script mới, rà soát chéo các thông số chuẩn.
- **Điều kiện chuyển sang PLAN tiếp theo**: `PLAN_01_Final_Review.md` xác nhận PASS và `DEVELOPMENT_STATUS.md` đánh dấu `PLAN 01: COMPLETE`.

---

### PLAN 02: Khởi tạo Unity Project
- **Mục tiêu**: Thiết lập khung dự án Unity sạch, cài đặt package (`Cinemachine`, `Input System`, `TextMeshPro`, `URP`), cấu hình Git, Windows 64-bit, Core Systems, Input Actions, 5 scene nền và Windows Build.
- **Công việc**:
  - Khởi tạo Git + `.gitignore` (theo `PLAN_01_Git_Rules.md`) và `README.md`.
  - Cài `com.unity.cinemachine` (Unity `6000.6.5f1` phân giải `6.6.0` builtin, kéo kèm `com.unity.splines 2.8.4`) vào `Packages/manifest.json`.
  - Tạo cây thư mục `Assets/_Project/` & `Assets/External/`, giữ nguyên tài nguyên có sẵn của người dùng.
  - Cấu hình `Product Name = NEXT SPEED`, Windows 64-bit, `Fixed Timestep = 0.01s`, `Force Text`, `Visible Meta Files`, Tags & Layers (`TrackGround`, `TrackWall`, `VehicleBody`, `VehicleGhost`, `TriggerZone`, `CameraBlocker`).
  - Triển khai Core Systems (`GameManager`, `GameBootstrapper`, `SceneLoader`, `ApplicationManager`, `AudioManager`, `InputManager`, `GameSettings`, `DebugLogger`), `Assets/_Project/Settings/Input/NextSpeed_InputActions.inputactions`, 5 scene (`00_Bootstrap.unity`, `01_MainMenu.unity`, `02_Garage.unity`, `03_Race_City.unity`, `99_Test_Vehicle.unity`), Main Menu + Settings UI và Windows 64-bit Build.
- **Input**: Tài liệu `PLAN_01_Architecture.md`, `PLAN_01_Folder_Structure.md`, `PLAN_01_Naming_Conventions.md`, `PLAN_01_Git_Rules.md`.
- **Output**: Project Unity biên dịch sạch 0 lỗi, Core/Input/UI/Scenes hoạt động và file build Windows 64-bit khởi động từ `00_Bootstrap`.
- **File dự kiến tạo/sửa**: `.gitignore`, `README.md`, `Packages/manifest.json`, `ProjectSettings/*`, `Assets/_Project/Scripts/Core/*.cs`, `Assets/_Project/Scripts/Input/*.cs`, `Assets/_Project/Scripts/UI/*.cs`, `Assets/_Project/Scripts/Editor/Plan02SetupTool.cs`, `Assets/_Project/Settings/Input/NextSpeed_InputActions.inputactions`, `Assets/_Project/Scenes/00_Bootstrap.unity` → `99_Test_Vehicle.unity`, `Assets/_Project/Tests/EditMode/Plan02CoreTests.cs`.
- **Dependency**: PLAN 01.
- **Tiêu chí nghiệm thu**: Unity Editor compile 0 errors; `.asmdef` không có vòng lặp; `Fixed Timestep == 0.01`; Settings lưu/tải JSON; Input Actions cô lập Player/UI; Build Windows 64-bit thành công.
- **Cách kiểm thử**: Chạy `Plan02SetupTool.RunFullPlan02Setup`, chạy `Plan02CoreTests` (EditMode), Playtest từ `00_Bootstrap.unity` qua Main Menu / Settings / Garage / Race_City và chạy `Builds/Windows64/NEXT SPEED.exe`.
- **Điều kiện chuyển sang PLAN tiếp theo**: `PLAN_02_Final_Review.md` xác nhận `COMPLETE` (bao gồm Windows Build thành công) và `DEVELOPMENT_STATUS.md` đánh dấu `PLAN 02: COMPLETE`.

---

### PLAN 03: Vehicle Controller
- **Mục tiêu**: Xây dựng bộ điều khiển xe Arcade cốt lõi (`NS-01 Apex GT`) trên `99_Test_Vehicle.unity` gồm 4-Wheel Raycast Suspension, tăng tốc, phanh/lùi, đánh lái theo tốc độ, độ bám đường, hình ảnh bánh xe/thân xe tách biệt khỏi Physics và `VehicleDebugHUD`.
- **Công việc**: Tạo `VehicleData` (`DefaultVehicleData.asset`), `VehicleStats`, `VehicleInputHandler`, `WheelGroundCheck`, `VehiclePhysics`, `VehicleVisuals`, `VehicleController`, `VehicleDebugHUD`, `PlayerVehicle.prefab` và đường thử vòng kín trong `99_Test_Vehicle.unity`.
- **Input**: `PLAN_01_Gameplay_Specification.md` (Phần A), `PLAN_01_Control_Scheme.md`, `NextSpeed_InputActions.inputactions`.
- **Output**: Xe chạy mượt trong `99_Test_Vehicle.unity`, đứng ổn định trên Raycast Suspension, tăng tốc/phanh/lùi/rẽ chuẩn Arcade.
- **File dự kiến tạo/sửa**: `Scripts/Vehicle/{Core,Data,Input,Physics,Visuals}/*.cs`, `Scripts/UI/VehicleDebugHUD.cs`, `ScriptableObjects/Cars/DefaultVehicleData.asset`, `Prefabs/Vehicles/Player/PlayerVehicle.prefab`, `Scenes/99_Test_Vehicle.unity`, `Tests/PlayMode/Plan03VehiclePlayModeTests.cs`.
- **Dependency**: PLAN 02.
- **Tiêu chí nghiệm thu**: Top Speed `240 km/h`, phanh & lùi `<= 55 km/h`, đánh lái ổn định trái/phải không lật trên đường phẳng & dốc cầu, bánh xe đồng bộ, `0 Errors` compile, PlayMode tests PASS.
- **Cách kiểm thử**: Chạy `Plan03FoundationTests` (EditMode), `Plan03VehiclePlayModeTests` (PlayMode) và lái thử trực tiếp trong `99_Test_Vehicle.unity`.
- **Điều kiện chuyển sang PLAN tiếp theo**: Toàn bộ PlayMode test Vehicle Physics & trải nghiệm lái trong `99_Test_Vehicle.unity` đạt PASS.

---

### PLAN 04: Chase Camera
- **Mục tiêu**: Triển khai Third-person Chase Camera mượt bằng Cinemachine 3.x có Dynamic FOV, nghiêng khi cua, chống xuyên tường và Impulse shake.
- **Công việc**: Tạo `ChaseCameraController`, `CameraImpulseBridge`, thiết lập `CinemachineCamera` + `CinemachineDeoccluder`/`Collider` bám `Socket_CameraTarget` của xe trong `Test_Vehicle.unity`.
- **Input**: `PLAN_01_Game_Feedback.md`, `PLAN_01_Module_Responsibilities.md` (Module 9).
- **Output**: Hệ thống camera bám xe ổn định ở 60–120 FPS không giật (jitter) và không xuyên tường.
- **File dự kiến tạo/sửa**: `Scripts/Camera/ChaseCameraController.cs`, `Scripts/Camera/CameraFeedbackHandler.cs`, `Prefabs/Effects/PF_ChaseCameraRig.prefab`, cập nhật `Test_Vehicle.unity`.
- **Dependency**: PLAN 03.
- **Tiêu chí nghiệm thu**: Không jitter khi chạy ở 60/120 FPS; FOV mở rộng mượt theo tốc độ (`62° → 74°+`); camera tự thu vào khi lùi sát tường mà không xuyên qua mesh tường.
- **Cách kiểm thử**: Lái xe lùi sát tường, chạy tốc độ tối đa và va chạm góc trong `Test_Vehicle.unity`; quay kiểm tra frame pacing.
- **Điều kiện chuyển sang PLAN tiếp theo**: Camera bám mượt, không clip xuyên collider `TrackWall`.

---

### PLAN 05: Nitro và Drift
- **Mục tiêu**: Triển khai hoàn chỉnh hệ thống **Nitro 3 tầng** (Normal, Perfect Window, Shockwave) và **Drift Arcade** (góc trượt `15°–45°`, giữ tốc độ `85%–92%`, Drift-Cancel Boost, nạp Nitro).
- **Công việc**: Tạo `NitroSystem` (`INitroSystem`), `DriftSystem` (`IDriftSystem`), tích hợp vào `VehicleCoordinator`, thêm debug HUD tối thiểu trên `Test_Vehicle` để quan sát thanh Nitro và Perfect Window, thêm VFX tạm thời (khói/vệt/lửa 3 màu).
- **Input**: `PLAN_01_Gameplay_Specification.md` (Phần B, C), `PLAN_01_Control_Scheme.md`.
- **Output**: Nitro 3 tầng và Drift hoạt động đúng toàn bộ ngưỡng số đã khóa.
- **File dự kiến tạo/sửa**: `Scripts/Nitro/*.cs`, `Scripts/Drift/*.cs`, cập nhật `Scripts/Vehicle/VehicleCoordinator.cs` & `Scripts/Vehicle/Physics/*.cs`.
- **Dependency**: PLAN 03.
- **Tiêu chí nghiệm thu**: Normal (`>=15%`, `+18%`, `16/s`), Perfect (`18-unit` window, `+26%`, `20/s`), Shockwave (`100%` + double-tap `<=0.35s`, `+35%`, `32/s`, Knockdown Aura); Drift giữ góc `15°–45°` và tốc độ `85%–92%`, nạp `+14..+20/s`.
- **Cách kiểm thử**: EditMode unit tests cho state machine Nitro & công thức Drift; PlayMode test kiểm chứng tốc độ tối đa từng tầng Nitro và hành vi Drift-Cancel.
- **Điều kiện chuyển sang PLAN tiếp theo**: Unit tests và PlayMode tests Nitro/Drift PASS 100%.

---

### PLAN 06: Airborne System (Hoàn thành Gate 1 — Prototype)
- **Mục tiêu**: Triển khai nhảy dốc phẳng (`Ramp Jump`), dốc xoắn (`Barrel Roll`), `360 Spin`, điều khiển tư thế trên không, `Predictive Auto-Leveling`, đánh giá `Landing` (`Clean`/`Hard`/`Wreck`), hoàn tất cơ chế `Knockdown` & `Respawn` trên `Test_Vehicle.unity`.
- **Công việc**: Tạo `AirborneSystem` (`IAirborneSystem`), `RampTrigger` sơ bộ, `CollisionKnockdownHandler`, bố trí các dốc thử nghiệm trong `Test_Vehicle.unity`.
- **Input**: `PLAN_01_Gameplay_Specification.md` (Phần D, E.2, E.3).
- **Output**: Bản **Prototype** hoàn chỉnh toàn bộ cơ chế lái cốt lõi của xe người chơi.
- **File dự kiến tạo/sửa**: `Scripts/Airborne/*.cs`, `Scripts/Track/RampTrigger.cs`, `Scripts/Vehicle/CollisionKnockdownHandler.cs`, cập nhật `Test_Vehicle.unity`.
- **Dependency**: PLAN 04, PLAN 05.
- **Tiêu chí nghiệm thu**: Barrel Roll `>= 90%` Clean Landing trên 10 lần chạy thử ở `180 km/h`; 360 Spin hoàn thành trong `0.67s ± 0.05s`; Wreck hồi sinh trong `1.5s` kèm `2.0s` ghost invulnerability.
- **Cách kiểm thử**: PlayMode test cho 3 góc tiếp đất (`10°`, `40°`, `75°`) và chuỗi stunt thực tế trong `Test_Vehicle.unity`.
- **Điều kiện chuyển sang PLAN tiếp theo**: Đạt **Gate 1 (Prototype)** — toàn bộ cảm giác lái, Nitro, Drift, Airborne trên `Test_Vehicle` được phê duyệt.

---

### PLAN 07: Track Design
- **Mục tiêu**: Xây dựng Module `NextSpeed.Track` (`Unity.Splines`), hệ thống Checkpoint, Start Grid, Surface zones và hoàn thiện đường đua đầu tiên `Race_City.unity` (*Neo Harbor Circuit*).
- **Công việc**: Cài đặt `SplineTrackProvider` (`ITrackQuery`), `CheckpointTrigger`, `StartGridSlot`, `SurfaceZone`, dựng đường đua `Race_City` dài `~2.85 km` (chiều rộng `16–22m`, tường collider không ma sát liên tục, dốc Flat & Barrel Roll, lối tắt rủi ro cao) và `SO_Track_City01_NeoHarbor`.
- **Input**: `PLAN_01_Asset_Pipeline.md` (Phần 2), `PLAN_01_Architecture.md` (`TrackConfig`).
- **Output**: Đường đua `Race_City.unity` có thể chạy khép kín nhiều vòng mượt mà, truy vấn spline chính xác.
- **File dự kiến tạo/sửa**: `Scripts/Track/*.cs`, `Prefabs/Environment/*.prefab`, `ScriptableObjects/Tracks/SO_Track_City01_NeoHarbor.asset`, `Scenes/Race_City.unity`.
- **Dependency**: PLAN 02 (khuyên hoàn thành cùng Gate 1 trước khi đưa AI vào).
- **Tiêu chí nghiệm thu**: Chạy thử 3 vòng liên tục ở tốc độ Shockwave không bị kẹt mép tường, không lọt collider, tất cả Checkpoint bắt chính xác thứ tự, `GetRespawnPose` trả xe an toàn 100% dọc đường.
- **Cách kiểm thử**: Lái thử toàn bộ chiều dài đường đua kể cả cạ sát 2 bên tường và đi ngược chiều kiểm tra Checkpoint.
- **Điều kiện chuyển sang PLAN tiếp theo**: `Race_City.unity` vượt qua kiểm tra va chạm biên và độ chính xác Spline/Checkpoint.

---

### PLAN 08: AI Opponents
- **Mục tiêu**: Xây dựng hệ thống đối thủ AI (`NextSpeed.AI`) chạy hoàn toàn qua `IVehicleInput`, hỗ trợ 3 mức độ khó và vượt qua kiểm thử 3–7 AI trên `Race_City`.
- **Công việc**: Tạo `AIConfig` (`Easy`, `Medium`, `Hard`), `AIVehicleBrain`, hệ thống 3 tia quét né xe, Pure Pursuit theo Spline, logic dùng Nitro/Drift, xử lý kẹt (`< 10 km/h > 2.5s`) và rubber-banding ngoài tầm mắt (`> 80m`).
- **Input**: `PLAN_01_Gameplay_Specification.md` (Phần F), `PLAN_01_Architecture.md` (`AIConfig`).
- **Output**: 3–7 xe AI đua cạnh tranh tự nhiên trên `Race_City.unity`, biết vượt xe chậm và chịu Knockdown bình thường.
- **File dự kiến tạo/sửa**: `Scripts/AI/*.cs`, `ScriptableObjects/AI/SO_AI_Difficulty_*.asset`, `Prefabs/AI/PF_AI_Driver.prefab`.
- **Dependency**: PLAN 06, PLAN 07.
- **Tiêu chí nghiệm thu**: 7 xe AI tự chạy hết 3 vòng không xe nào kẹt vĩnh viễn; `Easy` thắng được bởi người chơi mới; AI chủ động chuyển làn khi gặp xe chặn phía trước `18m`.
- **Cách kiểm thử**: Automated soak test (time-scale tăng tốc hoặc 10 lượt đua) với 7 AI trên `Race_City.unity`.
- **Điều kiện chuyển sang PLAN tiếp theo**: Tỷ lệ hoàn thành đường đua của AI đạt `100%` trong soak test.

---

### PLAN 09: Race Management
- **Mục tiêu**: Xây dựng `RaceManager` điều khiển vòng đời 5 pha (`Initialization → Countdown → Racing → Finished → Results` + `Paused`), tính thứ hạng real-time và hỗ trợ mẫu luật `IRaceModeRule`.
- **Công việc**: Tạo `RaceManager`, `RaceProgressTracker`, `QuickRaceRule`, `TimeTrialRule`, khung mở rộng `CareerRule`/`EliminationRule`, tích hợp spawn xe từ `RaceLaunchRequest` vào `StartGrid`.
- **Input**: `PLAN_01_Architecture.md` (Phần 3), `PLAN_01_Data_Flow.md`.
- **Output**: Cuộc đua khép kín tự động từ lúc vào scene, đếm ngược 3-2-1-GO, đếm vòng, tính hạng đến lúc trả về `RaceResultData`.
- **File dự kiến tạo/sửa**: `Scripts/Race/*.cs`, cập nhật `Scenes/Race_City.unity`.
- **Dependency**: PLAN 07, PLAN 08.
- **Tiêu chí nghiệm thu**: Chuyển đủ 5 trạng thái chính xác; thứ hạng cập nhật đúng ngay cả khi vượt nhau giữa các khúc cua; `Paused` dừng vật lý và khóa input lái; `TimeTrial` chạy solo 0 AI.
- **Cách kiểm thử**: PlayMode tests xác nhận chuyển trạng thái State Machine, thứ tự Checkpoint chống đi tắt và tính đúng `BestLap`/`TotalTime`.
- **Điều kiện chuyển sang PLAN tiếp theo**: Vòng đời cuộc đua chạy trơn tru từ đầu đến cuối không lỗi NullRef.

---

### PLAN 10: UI/UX (Hoàn thành Gate 2 — Vertical Slice / Bản Đầu Tiên)
- **Mục tiêu**: Xây dựng giao diện Futuristic Racing cho `Main Menu`, `Race HUD`, `Pause`, `Settings` cơ bản và `Race Results`; hoàn thành **Bản Đầu Tiên (Vertical Slice)**.
- **Công việc**: Thiết lập Canvas Scaler (`1920×1080`), Font Tabular Numerals, bảng màu Neon Cyan / Amber / Magenta, `MainMenuUI`, `RaceHUDPresenter` (Speedometer, Nitro Meter + cửa sổ Perfect, Position, Timer, Checkpoint, Drift Feedback, Callout Priority Queue), `PauseUI`, `ResultsUI`.
- **Input**: `PLAN_01_UI_UX_Specification.md`, `PLAN_01_Game_Feedback.md`.
- **Output**: **Vertical Slice hoàn chỉnh**: 1 xe người chơi + 3 AI trên `Race_City`, đầy đủ Nitro, Drift, Ramp, Barrel Roll, HUD, Results.
- **File dự kiến tạo/sửa**: `Scripts/UI/*.cs`, `Prefabs/UI/*.prefab`, `Scenes/MainMenu.unity`, `Art/UI/*`.
- **Dependency**: PLAN 09.
- **Tiêu chí nghiệm thu**: Không lỗi co giãn ở `1280×720`, `1920×1080` và `21:9`; `<= 3` clicks từ Main Menu vào đua; `UI` không tham chiếu `Rigidbody`; `0 B GC Alloc` khi cập nhật số HUD mỗi frame.
- **Cách kiểm thử**: Chơi trọn vẹn 1 ván từ `Bootstrap → MainMenu → Race_City (vs 3 AI) → Results → Replay`; kiểm tra Unity Profiler và các độ phân giải màn hình khác nhau.
- **Điều kiện chuyển sang PLAN tiếp theo**: Đạt **Gate 2 (Vertical Slice)** — có bản chơi thử hoàn chỉnh đạt mục tiêu Bản Đầu Tiên.

---

### PLAN 11: Garage
- **Mục tiêu**: Xây dựng không gian `Garage.unity` trưng bày xe 3D, xoay camera 360°, chọn xe, so sánh chỉ số, xem màu sơn và giao diện nâng cấp xe.
- **Công việc**: Tạo `GarageController`, `GarageOrbitCamera`, bệ trưng bày ánh sáng Futuristic trong `Garage.unity`, UI Garage (`CarCarousel`, `StatBars` có preview phần tăng thêm, `PaintSelector`, `UpgradeButtons`).
- **Input**: `PLAN_01_UI_UX_Specification.md` (Mục 2.3), `PLAN_01_Module_Responsibilities.md` (Module 13).
- **Output**: Người chơi vào Garage xem/xoay xe, chọn xe và đổi màu sơn mượt mà.
- **File dự kiến tạo/sửa**: `Scripts/Garage/*.cs`, `Scripts/Camera/GarageOrbitCamera.cs`, `Scripts/UI/Garage/*.cs`, `Scenes/Garage.unity`, `Prefabs/UI/UI_Garage_*.prefab`.
- **Dependency**: PLAN 10 (Vertical Slice).
- **Tiêu chí nghiệm thu**: Xoay camera quanh xe mượt bằng cả chuột và Gamepad; chỉ nạp `VisualPrefab` (không chạy physics thừa trong Garage); chọn xe phản ánh đúng vào lần đua tiếp theo.
- **Cách kiểm thử**: Mở `Garage.unity` kiểm tra xoay 360°, đổi xe, đổi màu sơn và nhấn Play vào đua ngay với xe đã chọn.
- **Điều kiện chuyển sang PLAN tiếp theo**: Luồng `MainMenu ↔ Garage ↔ Race` hoạt động đồng bộ.

---

### PLAN 12: Progression
- **Mục tiêu**: Triển khai `NextSpeed.Progression`, `NextSpeed.Save` (JSON Atomic + `.bak`), chế độ `Career` & `Time Trial`, và mở rộng nội dung lên **8–12 xe, 3–5 đường đua, 5–7 AI** cho Full Game.
- **Công việc**: Cài đặt `JsonSaveService` (`save.json.tmp` → `.bak` → `save.json` + checksum), `ProgressionService` (Credits, EXP/Level, mở khóa xe, nâng cấp 4 chỉ số cấp 1–5), `CareerEventConfig`, `CareerUI`, bổ sung `CarConfig`/`TrackConfig`/`AIConfig` cho bộ xe và đường đua đầy đủ.
- **Input**: `PLAN_01_Architecture.md` (`PlayerSaveData`), `PLAN_01_Data_Flow.md` (Luồng 5), `PLAN_01_Feature_Scope.md` (Full Game Target).
- **Output**: Hệ thống tiến trình chơi dài hạn, lưu/nạp dữ liệu an toàn qua các lần tắt mở game, đủ chế độ Career / Quick Race / Time Trial.
- **File dự kiến tạo/sửa**: `Scripts/Save/*.cs`, `Scripts/Progression/*.cs`, `Scripts/Race/Rules/CareerRule.cs`, `ScriptableObjects/Cars/*.asset`, `ScriptableObjects/Tracks/*.asset`, thêm `Scenes/Race_*.unity`.
- **Dependency**: PLAN 11.
- **Tiêu chí nghiệm thu**: Tắt game giữa chừng hoặc giả lập hỏng `save.json` vẫn khôi phục thành công từ `save.json.bak`; nâng cấp trong Garage làm thay đổi thật tốc độ/gia tốc xe khi vào đua; hoàn thành đủ 8–12 xe & 3–5 đường đua.
- **Cách kiểm thử**: Unit test `SaveService` (atomic write, corruption fallback), Unit test `ProgressionService` (mua xe, nâng cấp max level 5, tính EXP); Playtest luồng Career → Garage → Nâng cấp → Đua lại.
- **Điều kiện chuyển sang PLAN tiếp theo**: Toàn bộ tính năng Meta, Progression, Save và các chế độ chơi Full Game hoạt động ổn định.

---

### PLAN 13: Audio và VFX
- **Mục tiêu**: Hoàn thiện trải nghiệm nghe nhìn đa lớp (`NextSpeed.Audio`, `NextSpeed.VFX`) với AudioMixer, âm thanh động cơ biến thiên RPM, SFX pooling, VFX 3 tầng Nitro, Shockwave và Shader Graph tốc độ.
- **Công việc**: Tạo `AudioManager`, `EngineAudioSynthesizer`, `AudioMixer` (`Master`, `Music`, `SFX`, `Engine`), `VfxPoolManager`, Shader Graph `SH_SpeedLines_Fullscreen` & `SH_NitroFlame`, tích hợp đầy đủ bảng phản hồi trong `PLAN_01_Game_Feedback.md`.
- **Input**: `PLAN_01_Game_Feedback.md`, `PLAN_01_Asset_Pipeline.md` (Mục 3, 4).
- **Output**: Âm thanh & hiệu ứng hình ảnh hoàn chỉnh, có Callout Priority Queue và Voice Limiting chống nhiễu.
- **File dự kiến tạo/sửa**: `Scripts/Audio/*.cs`, `Scripts/VFX/*.cs`, `Shaders/*.shadergraph`, `Prefabs/Effects/VFX_*.prefab`, `Settings/AudioMixer.mixer`.
- **Dependency**: PLAN 10 (có thể làm song song một phần với PLAN 11–12).
- **Tiêu chí nghiệm thu**: Đạt đủ phản hồi cho 11 sự kiện trong `PLAN_01_Game_Feedback.md`; không quá 12 SFX đồng thời; `0` lệnh `Instantiate/Destroy` particle khi đua; âm thanh động cơ mượt không tách nhịp.
- **Cách kiểm thử**: Chạy đường đua 8 xe cùng bật Nitro/Drift/Knockdown, kiểm tra Unity Profiler Audio & Rendering + nghe kiểm tra thực tế.
- **Điều kiện chuyển sang PLAN tiếp theo**: Mọi sự kiện Gameplay phát đúng Audio/VFX và không vượt ngân sách hiệu năng.

---

### PLAN 14: Optimization và Testing
- **Mục tiêu**: Tối ưu hiệu năng đạt chuẩn `60 FPS` (GTX 1060) / `120 FPS` (RTX 3060) ở `1080p`, xóa sạch GC Allocation trong vòng đua, kiểm thử hồi quy toàn diện và cân bằng độ khó.
- **Công việc**: Chạy Unity Profiler (CPU, GPU, Memory, Rendering) trên toàn bộ 3–5 đường đua với 8 xe; tinh chỉnh LOD xe, occlusion culling, SRP Batcher, VFX distance culling; hoàn thiện màn hình Settings đồ họa/âm lượng/Gamepad; chạy full test suite + soak tests.
- **Input**: Toàn bộ code & scene từ PLAN 02–13.
- **Output**: Báo cáo tối ưu & kiểm thử sạch lỗi nghiêm trọng (0 Critical/High bugs).
- **File dự kiến tạo/sửa**: Tinh chỉnh `Settings/URP_*.asset`, scene lighting/occlusion, `Tests/**/*.cs`, sửa lỗi tối ưu ở các module liên quan.
- **Dependency**: PLAN 12, PLAN 13.
- **Tiêu chí nghiệm thu**: `0 B GC Alloc` mỗi frame trong `FixedUpdate`/`Update` pha `Racing`; frame time `< 16.6ms` (1080p Medium trên cấu hình tối thiểu); 100% EditMode/PlayMode tests PASS; không memory leak sau 10 trận đua liên tiếp.
- **Cách kiểm thử**: Unity Profiler Deep Profile, Memory Profiler snapshot trước/sau 10 trận, Test Runner `Run All`, playtest bàn phím & tay cầm.
- **Điều kiện chuyển sang PLAN tiếp theo**: Đạt toàn bộ KPI hiệu năng và chất lượng.

---

### PLAN 15: Build Windows (Hoàn thành Gate 3 — Full Game Release)
- **Mục tiêu**: Đóng gói bản cài đặt/chạy độc lập **PC Windows (x64)** chuẩn thương mại, kiểm tra chạy thực tế trên máy Windows sạch ngoài Unity Editor.
- **Công việc**: Kiểm tra Build Settings (loại bỏ `Test_Vehicle.unity` khỏi luồng phát hành, `Bootstrap.unity` ở Index 0), cấu hình Player Settings (Tên `NEXT SPEED`, Icon, Resolution/Fullscreen, IL2CPP hoặc Mono x64 tối ưu), build Windows x64, kiểm tra chạy `.exe`, ghi nhận release checklist & cập nhật `DEVELOPMENT_STATUS.md`.
- **Input**: Project đã đạt chuẩn PLAN 14.
- **Output**: Thư mục Build `NEXT SPEED.exe` (Windows x64) chạy độc lập hoàn chỉnh.
- **File dự kiến tạo/sửa**: `ProjectSettings/EditorBuildSettings.asset`, `ProjectSettings/ProjectSettings.asset`, `Documentation/DEVELOPMENT_STATUS.md` (cập nhật hoàn tất).
- **Dependency**: PLAN 14.
- **Tiêu chí nghiệm thu**: File `.exe` khởi chạy mượt từ `Bootstrap → MainMenu → Garage → Career/QuickRace/TimeTrial → Results`, lưu/đọc `save.json` thành công tại `%USERPROFILE%\AppData\LocalLow\...`, thoát game sạch không crash log.
- **Cách kiểm thử**: Smoke test toàn bộ vòng lặp game trên file `.exe` đã đóng gói ở các độ phân giải `1280×720`, `1920×1080`, `2560×1440`; kiểm tra `Player.log` không có Exception.
- **Điều kiện chuyển sang PLAN tiếp theo**: Hoàn tất dự án v1.0 (**Gate 3 — Full Game**).
