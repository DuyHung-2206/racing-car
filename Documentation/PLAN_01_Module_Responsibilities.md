# NEXT SPEED — TRÁCH NHIỆM 18 MODULE HỆ THỐNG (PLAN 01)

> **Mã tài liệu**: `PLAN_01_Module_Responsibilities`  
> **Trạng thái**: Baseline Locked (PLAN 01)  
> **Mục tiêu**: Quy định ranh giới trách nhiệm, namespace, giao diện công khai và quy tắc cấm phụ thuộc cho từng module trong 18 module kiến trúc.

---

## Danh Sách Phân Bổ 18 Module

---

### Module 1: Core System (`NextSpeed.Core`)
- **Tầng**: Layer 0 (Nền tảng dùng chung, không phụ thuộc bất kỳ module gameplay nào).
- **Trách nhiệm chính**:
  - Định nghĩa các interface hợp đồng (`IVehicleInput`, `IVehicleState`, `INitroSystem`, `IDriftSystem`, `IAirborneSystem`, `ITrackQuery`, `IRaceParticipant`, `IRaceModeRule`, `ISaveService`, `IAudioService`, `IVfxService`).
  - Định nghĩa value structs truyền dữ liệu không sinh rác bộ nhớ (`VehicleInputFrame`, `VehicleTelemetry`, `VehiclePhysicsModifiers`, `RaceResultData`, `CollisionImpactInfo`).
  - Cung cấp Event Bus định kiểu (`GameEventBus`), `ServiceRegistry` (được điền tại `Bootstrap` — Composition Root), `GameStateMachine` (`Boot`, `MainMenu`, `Garage`, `Racing`), `SceneLoader` và schema gốc của các `ScriptableObject` (`CarConfig`, `TrackConfig`, `AIConfig`, `CareerEventConfig`).
- **Phụ thuộc cho phép**: Chỉ Unity Engine core (`UnityEngine`, `System`).
- **Nghiêm cấm**: Tham chiếu bất kỳ tầng Layer 1–4 nào (`NextSpeed.Vehicle`, `NextSpeed.Race`, `NextSpeed.UI`, v.v.).
- **Bất biến (Invariants)**: Không chứa logic điều khiển xe, không chứa God Object quản lý toàn game.

---

### Module 2: Input System (`NextSpeed.Input`)
- **Tầng**: Layer 1.
- **Trách nhiệm chính**:
  - Đọc thiết bị phần cứng thông qua gói `com.unity.inputsystem` (`1.20.0`).
  - Quản lý 3 Action Maps: `Driving`, `UI`, `Garage`.
  - Xử lý logic nhận diện **Double-Tap** (`Space <= 0.30s` cho 360 Spin, `Left Shift <= 0.35s` cho Shockwave), input buffering (`0.12s`), deadzone analog cho Gamepad và xuất struct `VehicleInputFrame`.
- **Interface & Events**: Cài đặt `IVehicleInput` (`PlayerInputProvider`); phát sự kiện `PauseRequestedEvent`, `GarageOrbitInputEvent`.
- **Phụ thuộc cho phép**: `NextSpeed.Core`, `Unity.InputSystem`.
- **Nghiêm cấm**: Truy cập `Rigidbody`, `ArcadeVehiclePhysics`, `Nitro`, `Drift`, `UI` hoặc tự quyết định luật gameplay.

---

### Module 3: Vehicle System (`NextSpeed.Vehicle`)
- **Tầng**: Layer 2.
- **Trách nhiệm chính**:
  - Chứa `VehicleCoordinator` làm bộ điều phối vòng lặp vật lý cố định (`FixedUpdate`) cho một chiếc xe (cả xe người chơi lẫn xe AI).
  - Liên kết `IVehicleInput`, `ITrackQuery`, `INitroSystem`, `IDriftSystem`, `IAirborneSystem`, `VehiclePhysics`, `CollisionHandler` và xuất bản `VehicleTelemetry` qua `IVehicleState`.
  - Quản lý trạng thái sống/hỏng của xe (`Active`, `Wrecked`, `Respawning`, `Invulnerable`).
- **Interface & Events**: Cài đặt `IVehicleState`, `IRaceParticipant`; phát `VehicleCollisionEvent`, `VehicleKnockdownEvent`, `VehicleRespawnEvent`.
- **Phụ thuộc cho phép**: `NextSpeed.Core`, `NextSpeed.Track` (qua query), `NextSpeed.Nitro`, `NextSpeed.Drift`, `NextSpeed.Airborne`.
- **Nghiêm cấm**: Đọc trực tiếp Input System hay viết logic AI; không thao tác UI.

---

### Module 4: Vehicle Physics (`NextSpeed.Vehicle.Physics`)
- **Tầng**: Layer 2 (Thư mục `Scripts/Vehicle/Physics/`).
- **Trách nhiệm chính**:
  - Chạy mô phỏng Arcade trên `Rigidbody` (`Interpolation = Interpolate`, `ContinuousDynamic`) với 4-Wheel Raycast Suspension (`100 Hz`).
  - Tính lực đẩy tiến/lùi dựa trên `CarConfig` + `VehiclePhysicsModifiers` (nhận từ Nitro/Drift/Surface), lực đánh lái tắt dần theo tốc độ, lực bám ngang chống trượt ngoài ý muốn và lực quay trên không.
  - Xử lý va chạm tường mượt (wall-scrape `< 25°`) và phản hồi va chạm cứng.
- **Phụ thuộc cho phép**: `NextSpeed.Core`.
- **Nghiêm cấm**: Gọi `ParticleSystem`, `AudioSource`, `Camera`, `UI` hay tự đọc `CarConfig` từ đĩa (chỉ nhận thông số đã tổng hợp từ `VehicleCoordinator`).

---

### Module 5: Vehicle Visuals (`NextSpeed.Vehicle.Visuals`)
- **Tầng**: Layer 2 (Thư mục `Scripts/Vehicle/Visuals/`).
- **Trách nhiệm chính**:
  - Đọc `IVehicleState` / `VehicleTelemetry` ở `Update`/`LateUpdate` để cập nhật hình ảnh chiếc xe: xoay 4 bánh theo tốc độ, bẻ góc bánh trước theo góc lái, nhún thân xe theo độ nén phuộc raycast, nghiêng thân xe (`body roll` khi cua/drift, `pitch` khi tăng tốc/phanh) và áp dụng màu sơn `PaintPreset`.
- **Phụ thuộc cho phép**: `NextSpeed.Core`.
- **Nghiêm cấm**: **Tuyệt đối không** đọc/ghi `Rigidbody.velocity`, `AddForce` hoặc thay đổi collider vật lý.

---

### Module 6: Nitro System (`NextSpeed.Nitro`)
- **Tầng**: Layer 2.
- **Trách nhiệm chính**:
  - Quản lý thanh năng lượng Nitro (`0–100`), trạng thái (`Inactive`, `Normal`, `Perfect`, `Shockwave`), ngưỡng kích hoạt (`>= 15%` Normal, `>= 30%` tạo cửa sổ Perfect 18 đơn vị, `100%` + double-tap Shockwave).
  - Tính tốc độ tiêu hao (`16/s`, `20/s`, `32/s`) và nhận điểm nạp từ Drift, Stunt, Near Miss, Knockdown, bình Nitro.
  - Xuất `NitroModifiers` (`speedMultiplier`, `accelMultiplier`, `grantsKnockdownImmunity`, `grantsKnockdownAura`).
- **Interface & Events**: Cài đặt `INitroSystem`; phát `NitroStateChangedEvent`, `PerfectNitroTriggeredEvent`, `ShockwaveTriggeredEvent`.
- **Phụ thuộc cho phép**: `NextSpeed.Core`.
- **Nghiêm cấm**: Phụ thuộc `Drift`, `Airborne`, `VehiclePhysics`, `Audio`, `VFX` hoặc `UI`.

---

### Module 7: Drift System (`NextSpeed.Drift`)
- **Tầng**: Layer 2.
- **Trách nhiệm chính**:
  - Đánh giá điều kiện vào Drift (chạm đất, tốc độ `>= 80 km/h`, `|steer| >= 0.25`, nhấn `Space`), duy trì Drift (`>= 60 km/h`), và thoát Drift (thả phím, tốc độ `< 55 km/h`, bật Nitro drift-cancel, bay lên không, va chạm mạnh).
  - Tính góc trượt mục tiêu (`15°–45°`), tỷ lệ giữ tốc độ (`85%–92%`) và tốc độ nạp Nitro (`+14` đến `+20/s`) tỷ lệ thuận với góc trượt.
- **Interface & Events**: Cài đặt `IDriftSystem`; phát `DriftStartedEvent`, `DriftEndedEvent`.
- **Phụ thuộc cho phép**: `NextSpeed.Core`.
- **Nghiêm cấm**: Tự cộng lực vào `Rigidbody`, tự phát khói/âm thanh, hay gọi trực tiếp `NitroSystem`.

---

### Module 8: Airborne System (`NextSpeed.Airborne`)
- **Tầng**: Layer 2.
- **Trách nhiệm chính**:
  - Phát hiện rời mặt đất (`0/4` bánh chạm đất `>= 0.08s`), kích hoạt hành vi **Ramp Jump**, **Barrel Roll** (xoay quanh trục Z `360°–540°/s`), **360 Spin** (xoay quanh trục Y `540°/s`).
  - Thực hiện *Predictive Landing Auto-Leveling* trong `0.25s` cuối trước khi tiếp đất.
  - Đánh giá chất lượng tiếp đất (`Clean`, `Hard`, `Wreck`) và tính điểm thưởng Nitro (`Clean Ramp +10`, `Barrel Roll +22/roll`, `360 Spin +18/spin`).
- **Interface & Events**: Cài đặt `IAirborneSystem`; phát `AirborneEnteredEvent`, `StuntCompletedEvent`, `LandingEvaluatedEvent`.
- **Phụ thuộc cho phép**: `NextSpeed.Core`.
- **Nghiêm cấm**: Phụ thuộc `Nitro`, `Drift`, `VehiclePhysics`, `Camera` hoặc `UI`.

---

### Module 9: Camera System (`NextSpeed.Camera`)
- **Tầng**: Layer 3.
- **Trách nhiệm chính**:
  - Vận hành Third-person Chase Camera bằng **Cinemachine 3.x** bám theo `CameraTarget` đã nội suy của xe người chơi.
  - Biến thiên FOV theo tốc độ và tầng Nitro (`62° → 84°`), tạo độ nghiêng camera nhẹ khi Drift, giật góc nhìn/shake có kiểm soát khi Shockwave, va chạm mạnh hoặc Knockdown.
  - Cung cấp Camera Orbit mượt mà trong scene `Garage`.
- **Phụ thuộc cho phép**: `NextSpeed.Core`, `Unity.Cinemachine`.
- **Nghiêm cấm**: Thay đổi physics của xe, can thiệp `RaceManager` hay đọc trực tiếp file save.

---

### Module 10: AI System (`NextSpeed.AI`)
- **Tầng**: Layer 3.
- **Trách nhiệm chính**:
  - `AIVehicleBrain` cài đặt `IVehicleInput` để điều khiển cùng mẫu xe vật lý như người chơi (không "ăn gian" physics).
  - Tính góc đánh lái bằng thuật toán **Pure Pursuit** dọc theo Spline của `Track` (`lookAhead = clamp(speed * 0.45, 12m, 45m)`), dự đoán độ cong khúc cua để phanh/drift hợp lý.
  - Bắn 3 tia quét phía trước để đổi làn vượt xe, phản ứng khi bị va chạm và tự gọi respawn nếu kẹt (`< 10 km/h` quá `2.5s`).
  - Áp dụng 3 cấu hình `AIConfig` (`Easy`, `Medium`, `Hard`) và rubber-banding ngoài tầm mắt (`> 80m`).
- **Phụ thuộc cho phép**: `NextSpeed.Core`, `NextSpeed.Track`.
- **Nghiêm cấm**: Tự cộng vận tốc trực tiếp lên `Transform`/`Rigidbody` của xe (phải đi qua `VehicleInputFrame`), không truy cập UI.

---

### Module 11: Track System (`NextSpeed.Track`)
- **Tầng**: Layer 1.
- **Trách nhiệm chính**:
  - Quản lý đường đua trung tâm bằng **Unity Splines** (`SplineContainer`), ánh xạ vị trí 3D bất kỳ sang `(normalizedT, lateralOffset, tangent, surfaceNormal)`.
  - Quản lý hệ thống **Checkpoint** theo thứ tự chống đi tắt, **Start Grid** cho tối đa 8 xe, vùng **Ramp Trigger** (`Flat`, `BarrelRoll`), vùng **Surface** (`Asphalt`, `Offroad`, `BoostPad`) và điểm hồi sinh (Respawn anchors).
- **Interface & Events**: Cài đặt `ITrackQuery`; phát `CheckpointPassedEvent`.
- **Phụ thuộc cho phép**: `NextSpeed.Core`, `Unity.Splines`.
- **Nghiêm cấm**: Quản lý vòng đời cuộc đua (`RaceManager`), tính điểm thưởng hay điều khiển AI.

---

### Module 12: Race Management (`NextSpeed.Race`)
- **Tầng**: Layer 3.
- **Trách nhiệm chính**:
  - `RaceManager` quản lý máy trạng thái cuộc đua: `Initialization → Countdown → Racing → Finished → Results` (+ `Paused`).
  - Khởi tạo xe người chơi và AI lên Start Grid, cập nhật bảng xếp hạng theo thời gian thực (`Lap`, `Checkpoint`, `SplineProgress`), tính thời gian từng vòng (`BestLap`, `TotalTime`).
  - Áp dụng luật chơi thông qua Strategy `IRaceModeRule` (`QuickRaceRule`, `TimeTrialRule`, `CareerRule`, `EliminationRule`).
- **Interface & Events**: Phát `RaceStateChangedEvent`, `RaceCountdownTickEvent`, `RaceStandingsUpdatedEvent`, `RaceCompletedEvent`.
- **Phụ thuộc cho phép**: `NextSpeed.Core`, `NextSpeed.Track`, `NextSpeed.Vehicle`, `NextSpeed.AI`.
- **Nghiêm cấm**: Vẽ UI trực tiếp, lưu file JSON trực tiếp hoặc tính công thức kinh tế Meta (nhường cho `Progression` và `UI`).

---

### Module 13: Garage System (`NextSpeed.Garage`)
- **Tầng**: Layer 3.
- **Trách nhiệm chính**:
  - Điều phối logic trong scene `Garage`: spawn model trưng bày (hoặc `VisualPrefab`) trên bệ xoay 3D, xoay camera quanh xe bằng chuột/gamepad.
  - Xử lý xem trước và chọn xe, xem so sánh chỉ số (`Top Speed`, `Acceleration`, `Handling`, `Nitro`), đổi màu sơn và gửi yêu cầu mua xe / mua nâng cấp sang `Progression`.
- **Phụ thuộc cho phép**: `NextSpeed.Core`, `NextSpeed.Progression`, `NextSpeed.Vehicle` (chỉ phần visual showcase), `NextSpeed.Camera`.
- **Nghiêm cấm**: Tự chỉnh sửa trực tiếp `PlayerSaveData` bỏ qua `Progression`, không chứa logic vật lý lái xe.

---

### Module 14: Progression System (`NextSpeed.Progression`)
- **Tầng**: Layer 3.
- **Trách nhiệm chính**:
  - Tính phần thưởng Credits và EXP sau mỗi cuộc đua dựa trên `RaceResultData`, thứ hạng và mục tiêu phụ Career.
  - Quản lý lên cấp người chơi (`PlayerLevel`), mở khóa xe mới, nâng cấp 4 chỉ số xe (tối đa cấp 5), cập nhật `TrackBestTime` và giao tiếp với `ISaveService` để lưu xuống đĩa.
- **Phụ thuộc cho phép**: `NextSpeed.Core` (gọi `ISaveService` qua Registry).
- **Nghiêm cấm**: Phụ thuộc vào `UI`, `Race` hay `VehiclePhysics`.

---

### Module 15: Save System (`NextSpeed.Save`)
- **Tầng**: Layer 1.
- **Trách nhiệm chính**:
  - Cài đặt `ISaveService`: đọc/ghi `PlayerSaveData` dưới dạng JSON (`Application.persistentDataPath/save.json`).
  - Thực thi cơ chế **Atomic Write** (`save.json.tmp` → sao lưu `save.json.bak` → ghi đè `save.json`), kiểm tra checksum và tự động migrate khi `saveVersion` tăng.
- **Phụ thuộc cho phép**: `NextSpeed.Core`.
- **Nghiêm cấm**: Chứa logic kinh tế game hay phụ thuộc `Garage`/`Progression`/`UI`.

---

### Module 16: Audio System (`NextSpeed.Audio`)
- **Tầng**: Layer 1 (Thư mục `Scripts/Audio/`).
- **Trách nhiệm chính**:
  - Quản lý `AudioMixer` với 4 nhóm (`Master`, `Music`, `SFX`, `Engine`).
  - Tổng hợp âm thanh động cơ đa lớp thay đổi pitch/âm lượng theo tốc độ và trạng thái Nitro; phát SFX từ Object Pool cho Drift, Va chạm, Knockdown, Ramp, Đếm ngược, UI click.
  - Tự động giảm âm lượng nhạc nền nhẹ (audio ducking) khi kích hoạt Shockwave hoặc Knockdown.
- **Phụ thuộc cho phép**: `NextSpeed.Core` (lắng nghe `GameEventBus` và đọc `IVehicleState` của xe người chơi).
- **Nghiêm cấm**: Điều khiển gameplay hoặc phụ thuộc ngược vào `Race`, `Vehicle`, `UI`.

---

### Module 17: VFX System (`NextSpeed.VFX`)
- **Tầng**: Layer 1 (Thư mục `Scripts/VFX/`).
- **Trách nhiệm chính**:
  - Quản lý Object Pool cho Particle System & `TrailRenderer`: ngọn lửa Nitro theo 3 màu (`#FF9E00`, `#00E5FF`, `#D500F9`), khói lốp và vệt bánh xe Drift, tia lửa va chạm, sóng xung kích Shockwave và hiệu ứng Screen Speed Lines (Shader Graph).
  - Tối ưu theo khoảng cách camera (LOD VFX cho xe AI ở xa).
- **Phụ thuộc cho phép**: `NextSpeed.Core` (lắng nghe `GameEventBus` và đọc `IVehicleState`).
- **Nghiêm cấm**: Tham chiếu `VehiclePhysics`, `RaceManager`, `UI`.

---

### Module 18: UI System (`NextSpeed.UI`)
- **Tầng**: Layer 4 (Tầng trình bày trên cùng).
- **Trách nhiệm chính**:
  - Vận hành toàn bộ giao diện Futuristic Racing bằng uGUI + TextMeshPro: `Main Menu`, `Race HUD`, `Pause Overlay`, `Race Results`, `Garage UI`, `Settings Overlay`.
  - Áp dụng mô hình MVP/MVVM nhẹ: Presenter đọc `VehicleTelemetry` / `RaceStandings` / `ProgressionSnapshot` và cập nhật View; chỉ cập nhật text khi giá trị thay đổi để giữ `0 B GC Alloc`.
- **Phụ thuộc cho phép**: `NextSpeed.Core`, `NextSpeed.Race` (read-only state), `NextSpeed.Garage` (commands/read-only), `NextSpeed.Progression` (read-only).
- **Nghiêm cấm**: **Tuyệt đối không** tham chiếu `Rigidbody`, `NextSpeed.Vehicle.Physics`, `Unity.Splines`, hay tự tính công thức vật lý/thưởng.
