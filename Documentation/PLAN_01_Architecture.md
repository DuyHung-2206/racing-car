# NEXT SPEED — KIẾN TRÚC KỸ THUẬT TỔNG THỂ (PLAN 01)

> **Mã tài liệu**: `PLAN_01_Architecture`  
> **Trạng thái**: Baseline Locked (PLAN 01)  
> **Mục tiêu**: Định nghĩa kiến trúc phân tầng 18 module không phụ thuộc vòng tròn (DAG), máy trạng thái vòng đời cuộc đua và schema cấu hình dữ liệu chuẩn.

---

## 1. Nguyên Tắc Kiến Trúc Cốt Lõi

1. **Đơn trách nhiệm (Single Responsibility)**: Mỗi module giải quyết đúng một miền nghiệp vụ và biên dịch trong một Assembly Definition (`.asmdef`) độc lập.
2. **Không tạo God Object**: Không có `GameManager` hay `VehicleController` ôm toàn bộ logic. `Bootstrap` chỉ làm *Composition Root* (khởi tạo, gắn kết interface vào `ServiceRegistry` và nạp scene đầu tiên).
3. **Không hardcode thông số xe/đường đua/AI**: Mọi thông số nằm trong `ScriptableObject` (`CarConfig`, `TrackConfig`, `AIConfig`), chỉ kết hợp với cấp nâng cấp runtime qua struct tính toán.
4. **Tách biệt Vật lý và Hình ảnh (Physics / Visuals Split)**: `ArcadeVehiclePhysics` chạy trên `Rigidbody` ở `FixedUpdate` (`100 Hz`); `VehicleVisualController` chỉ đọc `IVehicleState` (qua `VehicleTelemetry`) để xoay bánh, nghiêng thân xe, phát hiệu ứng ở `Update`/`LateUpdate` và **tuyệt đối không chạm vào `Rigidbody`**.
5. **Tách biệt Input và Vật lý**: `InputSystemReader` (cho người chơi) và `AIVehicleBrain` (cho AI) cùng xuất ra struct `VehicleInputFrame` thông qua interface `IVehicleInput`. Vật lý xe không biết đối tượng lái là người hay AI.
6. **UI không trực tiếp điều khiển `Rigidbody`**: Tầng `NextSpeed.UI` chỉ đọc dữ liệu hiển thị (telemetry/events) và phát lệnh ý định người dùng (ví dụ: chọn xe, nâng cấp, tạm dừng, chơi lại).
7. **Giao tiếp qua Interface & Event Bus**: Sử dụng interface nhỏ gọn và Event Bus định kiểu (`struct` events để 0 B GC alloc) nhằm cắt phụ thuộc ngược từ tầng thấp lên tầng cao.
8. **Không phụ thuộc vòng tròn (Zero Circular Dependencies)**: Biểu đồ phụ thuộc `.asmdef` là một đồ thị có hướng không chu trình (**DAG**).
9. **Offline-First & Sẵn sàng mở rộng**: Không triển khai Multiplayer Online trong v1.0, nhưng giao diện `IVehicleInput`, `IRaceParticipant` và `IRaceModeRule` cho phép mở rộng thêm chế độ chơi mới (như `Elimination`) mà không sửa nhân cốt lõi.

---

## 2. Kiến Trúc Phân Tầng 18 Module & DAG Phụ Thuộc

Toàn bộ 18 module được tổ chức thành **5 tầng (Layer 0 → Layer 4)**. Quy tắc bất biến: **Tầng trên chỉ được phép phụ thuộc vào tầng dưới (hoặc interface ở `Core`), tuyệt đối không phụ thuộc ngang hàng gây vòng lặp hoặc gọi ngược lên tầng trên.**

| Tầng | Module (STT & Tên) | Assembly (`.asmdef`) | Vai trò kiến trúc |
|---|---|---|---|
| **Layer 0** | `1. Core` | `NextSpeed.Core` | Interfaces, value structs, Event Bus, `ServiceRegistry`, `GameStateMachine`, `SceneLoader`, `ScriptableObject` schemas. |
| **Layer 1** | `2. Input` | `NextSpeed.Input` | Bọc Unity Input System `1.20.0`, xuất `VehicleInputFrame` & UI/Garage input events. |
| **Layer 1** | `11. Track` | `NextSpeed.Track` | `Unity.Splines`, Checkpoint, Start Grid, Ramp triggers, Surface zones, tính tiến độ đường đua. |
| **Layer 1** | `15. Save` | `NextSpeed.Save` | Lưu/nạp `PlayerSaveData` JSON, ghi atomic + backup `.bak` + kiểm tra toàn vẹn. |
| **Layer 1** | `16. Audio` | `NextSpeed.Audio` | Pool SFX, âm thanh động cơ đa lớp, nhạc nền thích ứng; phản ứng qua Event Bus & Telemetry. |
| **Layer 1** | `17. VFX` | `NextSpeed.VFX` | Pool particle, skidmark `TrailRenderer`, Nitro trail, Shader Graph hiệu ứng tốc độ. |
| **Layer 2** | `6. Nitro` | `NextSpeed.Nitro` | Máy trạng thái Nitro (Meter, Normal, Perfect Window, Shockwave), trả về `NitroModifiers`. |
| **Layer 2** | `7. Drift` | `NextSpeed.Drift` | Logic vào/duy trì/thoát Drift, tính góc trượt & lượng Nitro nạp, trả về `DriftModifiers`. |
| **Layer 2** | `8. Airborne` | `NextSpeed.Airborne` | Ramp Jump, Barrel Roll, 360 Spin, auto-leveling, đánh giá Landing (`Clean`/`Hard`/`Wreck`). |
| **Layer 2** | `3. Vehicle` (`4. Physics` + `5. Visuals`) | `NextSpeed.Vehicle` | `VehicleCoordinator` điều phối `Physics` + `Nitro`/`Drift`/`Airborne` + `Collision`; `VehicleVisuals` đọc `IVehicleState`. |
| **Layer 3** | `9. Camera` | `NextSpeed.Camera` | Cinemachine 3.x Chase Camera & Garage Orbit Camera; chỉ đọc `IVehicleState` và Event Bus. |
| **Layer 3** | `10. AI` | `NextSpeed.AI` | `AIVehicleBrain` cài đặt `IVehicleInput`, bám spline, vượt xe, xử lý va chạm/kẹt, 3 mức độ khó. |
| **Layer 3** | `12. Race` | `NextSpeed.Race` | `RaceManager`, vòng đời Race 5 pha, xếp hạng, `IRaceModeRule` (`Career`/`QuickRace`/`TimeTrial`/`Elimination`). |
| **Layer 3** | `14. Progression` | `NextSpeed.Progression` | Credits, EXP/Level, mở khóa xe, nâng cấp 4 chỉ số, lưu qua `ISaveService`. |
| **Layer 3** | `13. Garage` | `NextSpeed.Garage` | Trưng bày xe 3D, xoay camera, so sánh chỉ số, chọn màu sơn, mua nâng cấp. |
| **Layer 4** | `18. UI` | `NextSpeed.UI` | Main Menu, Race HUD, Results, Pause, Settings, Garage UI (MVP/MVVM, chỉ giao tiếp qua interface/events). |

> **Ghi chú về `3. Vehicle`, `4. Vehicle Physics`, `5. Vehicle Visuals`**: Về mặt thiết kế module logic, `Vehicle`, `Vehicle Physics` và `Vehicle Visuals` là 3 đơn vị trách nhiệm tách biệt (`Scripts/Vehicle/`, `Scripts/Vehicle/Physics/`, `Scripts/Vehicle/Visuals/`). Khi đóng gói assembly, có thể giữ chung trong `NextSpeed.Vehicle` (hoặc tách `NextSpeed.Vehicle.Visuals` nếu cần kiểm soát biên dịch chặt hơn) miễn `Visuals` chỉ đọc `IVehicleState` và không tham chiếu `Rigidbody`.

```mermaid
flowchart BT
    Core["Layer 0: NextSpeed.Core"]

    Input["Layer 1: NextSpeed.Input"] --> Core
    Track["Layer 1: NextSpeed.Track"] --> Core
    Save["Layer 1: NextSpeed.Save"] --> Core
    Audio["Layer 1: NextSpeed.Audio"] --> Core
    VFX["Layer 1: NextSpeed.VFX"] --> Core

    Nitro["Layer 2: NextSpeed.Nitro"] --> Core
    Drift["Layer 2: NextSpeed.Drift"] --> Core
    Airborne["Layer 2: NextSpeed.Airborne"] --> Core

    Vehicle["Layer 2: NextSpeed.Vehicle\n(Coordinator + Physics + Visuals)"] --> Core
    Vehicle --> Track
    Vehicle --> Nitro
    Vehicle --> Drift
    Vehicle --> Airborne

    Camera["Layer 3: NextSpeed.Camera"] --> Core
    AI["Layer 3: NextSpeed.AI"] --> Core
    AI --> Track
    Race["Layer 3: NextSpeed.Race"] --> Core
    Race --> Track
    Race --> Vehicle
    Race --> AI
    Progression["Layer 3: NextSpeed.Progression"] --> Core
    Garage["Layer 3: NextSpeed.Garage"] --> Core
    Garage --> Progression
    Garage --> Vehicle
    Garage --> Camera

    UI["Layer 4: NextSpeed.UI"] --> Core
    UI --> Race
    UI --> Garage
    UI --> Progression
```

*Chú ý: Không có mũi tên nào quay ngược từ Layer thấp lên Layer cao, cũng không có cạnh nối ngang giữa `Nitro`, `Drift`, `Airborne` hay giữa `Audio`, `VFX`, `Save`, `Input` — bảo đảm 100% không tồn tại dependency vòng tròn.*

---

## 3. Vòng Đời Cuộc Đua (Race Lifecycle State Machine)

`RaceManager` điều khiển vòng đời một cuộc đua theo đúng 5 trạng thái chính (`Initialization → Countdown → Racing → Finished → Results`) kèm trạng thái phụ `Paused` có thể chuyển đổi trong pha `Racing`:

```mermaid
stateDiagram-v2
    [*] --> Initialization : Load Race Scene & TrackConfig
    Initialization --> Countdown : Tất cả xe spawn tại Start Grid & Ready
    Countdown --> Racing : Đếm ngược 3-2-1-GO kết thúc (Unlock Input)
    Racing --> Paused : Nhấn Esc / Start
    Paused --> Racing : Resume
    Paused --> Initialization : Restart Race
    Paused --> [*] : Quit to MainMenu / Garage
    Racing --> Finished : Xe người chơi cán đích đủ số vòng (hoặc hết điều kiện Mode)
    Finished --> Results : Hoàn tất AI finish / Ghi nhận thứ hạng & thưởng (1.5s-2.0s)
    Results --> Initialization : Play Again (Restart)
    Results --> [*] : Return to Garage / Main Menu
```

### Quy định chi tiết từng trạng thái
1. **Initialization**:
   - Đọc `RaceLaunchRequest` (chế độ chơi, `TrackConfig`, `CarConfig` người chơi, danh sách AI & độ khó).
   - Khóa `IVehicleInput` của cả người chơi và AI (`inputLocked = true`).
   - Đặt xe lên `StartGridSlots` theo thứ tự xuất phát; khởi tạo `RaceProgressTracker`, Audio/VFX pools và HUD.
   - Chuyển sang `Countdown` ngay khi mọi hệ thống báo `Ready`.
2. **Countdown**:
   - Đếm ngược `3 → 2 → 1 → GO!` (`3.0s` chuẩn).
   - Người chơi có thể nhấn ga để nghe tiếng nẹt pô/vòng tua (visual & audio feedback), nhưng phanh giữ tại vạch xuất phát vẫn khóa cho đến khoảnh khắc `GO!`.
   - Tại `GO!`: mở khóa `IVehicleInput`, bật đồng hồ cuộc đua (`raceTimer = 0`), phát sự kiện `RaceStartedEvent`.
3. **Racing**:
   - Cập nhật thứ hạng theo thời gian thực dựa trên `(currentLap, checkpointIndex, normalizedSplineDistance)`.
   - Áp dụng luật của `IRaceModeRule` (`Career`, `QuickRace`, `TimeTrial`, `Elimination`).
   - Khi nhấn `Esc`: kích hoạt `Paused` (`Time.timeScale = 0f`, mở `UI_PauseOverlay`, khóa input lái, chuyển Action Map sang `UI`).
4. **Finished**:
   - Khi xe người chơi hoàn thành điều kiện kết thúc (cán đích vòng cuối hoặc đạt mục tiêu chế độ), khóa điều khiển thủ công và chuyển xe người chơi sang chế độ *AI Auto-Drive Post-Finish* trong khoảng `1.5s–2.0s` để camera quay cảnh ăn mừng mượt mà.
   - Tính toán thời gian hoàn thành cuối (những AI chưa về đích được nội suy/chốt vị trí theo quãng đường còn lại).
5. **Results**:
   - Tính Credits, EXP, mục tiêu Career (nếu có) qua `ProgressionSystem`, kích hoạt lưu dữ liệu qua `ISaveService`.
   - Hiển thị màn hình `Results` với thứ hạng, tổng thời gian, phần thưởng, EXP và 2 hành động chính: **Chơi lại (Replay)** hoặc **Trở về Garage**.

---

## 4. Schema Cấu Hình Dữ Liệu Chuẩn

### 4.1. `CarConfig` (ScriptableObject)
Định nghĩa toàn bộ thông số gốc của một mẫu xe. Tuyệt đối không hardcode trong code C#.

| Nhóm | Tên trường | Kiểu | Giá trị mẫu (`NS-01 Apex GT`) | Mô tả |
|---|---|---|---|---|
| Identity | `carId` | `string` | `"ns01_apex_gt"` | Định danh duy nhất không dấu dùng để lưu save. |
| Identity | `displayName` | `string` | `"NS-01 Apex GT"` | Tên hiển thị trên UI/Garage. |
| Identity | `vehicleClass` | `VehicleClass` | `ClassC` | Phân hạng xe (`ClassC`, `ClassB`, `ClassA`, `ClassS`). |
| Identity | `unlockCost` | `int` | `0` | Giá Credits mở khóa (0 = xe khởi đầu). |
| Prefabs | `physicsPrefab` | `GameObject` | `PF_Car_NS01_Physics` | Prefab chứa `Rigidbody`, collider, 4 điểm raycast. |
| Prefabs | `visualPrefab` | `GameObject` | `PF_Car_NS01_Visual` | Prefab model 3D, bánh xe tách rời, điểm VFX. |
| Physics | `massKg` | `float` | `1350f` | Khối lượng xe (kg). |
| Physics | `centerOfMassOffset` | `Vector3` | `(0f, -0.35f, 0.15f)` | Độ lệch trọng tâm giúp ổn định khi vào cua. |
| Physics | `baseTopSpeedKmh` | `float` | `240f` | Tốc độ tối đa cơ bản khi chưa bật Nitro (`66.67 m/s`). |
| Physics | `accelerationCurve` | `AnimationCurve` | `(0→100 km/h in 3.4s)` | Hệ số gia tốc theo tỉ lệ tốc độ hiện tại. |
| Physics | `brakeDeceleration` | `float` | `28f` | Lực giảm tốc khi phanh (`m/s²`). |
| Physics | `reverseTopSpeedKmh` | `float` | `55f` | Tốc độ lùi tối đa. |
| Steering | `lowSpeedSteerAngle` | `float` | `32f` | Góc lái tối đa ở tốc độ thấp (`< 60 km/h`). |
| Steering | `highSpeedSteerAngle` | `float` | `11f` | Góc lái tối đa ở tốc độ cao (`>= 240 km/h`). |
| Suspension | `restLength` / `springStiffness` / `damping` | `float` | `0.45f` / `38000f` / `4200f` | Thông số hệ thống treo 4 bánh raycast. |
| Drift | `driftSlipAngleRange` | `Vector2` | `(15f, 45f)` | Dải góc trượt lý tưởng khi Drift (độ). |
| Drift | `driftSpeedRetention` | `float` | `0.88f` | Tỷ lệ giữ tốc độ khi Drift (`0.85–0.92`). |
| Nitro | `nitroCapacity` | `float` | `100f` | Dung lượng bình Nitro chuẩn. |
| Nitro | `nitroEfficiency` | `float` | `1.0f` | Hệ số hiệu quả tiêu hao/nạp riêng của từng xe. |
| Visuals | `paintPresets` | `PaintPreset[]` | `[ElectricBlue,Crimson,...]` | Danh sách màu sơn hợp lệ trong Garage. |
| Upgrades | `maxUpgradeLevel` | `int` | `5` | Cấp tối đa cho mỗi trong 4 chỉ số nâng cấp. |

### 4.2. `TrackConfig` (ScriptableObject)

| Tên trường | Kiểu | Giá trị mẫu (`Neo Harbor Circuit`) | Mô tả |
|---|---|---|---|
| `trackId` | `string` | `"track_city_01"` | ID duy nhất của đường đua. |
| `displayName` | `string` | `"Neo Harbor Circuit"` | Tên hiển thị trên UI chọn chặng. |
| `sceneName` | `string` | `"Race_City"` | Tên scene hợp lệ trong Build Settings. |
| `defaultLaps` | `int` | `2` | Số vòng mặc định cho Quick Race. |
| `trackLengthMeters` | `float` | `2850f` | Tổng chiều dài đường đua theo Spline. |
| `recommendedClass` | `VehicleClass` | `ClassC` | Hạng xe đề xuất. |
| `timeTrialGoldSec` | `float` | `105.0f` | Mốc thời gian huy chương Vàng (2 vòng). |
| `timeTrialSilverSec` | `float` | `118.0f` | Mốc thời gian huy chương Bạc. |
| `timeTrialBronzeSec` | `float` | `132.0f` | Mốc thời gian huy chương Đồng. |
| `baseRewardCredits` | `int` | `1200` | Thưởng cơ bản khi về #1. |
| `previewSprite` | `Sprite` | `T_UI_Track_City01` | Ảnh thumbnail đường đua trên menu. |

### 4.3. `AIConfig` (ScriptableObject)

| Tên trường | Kiểu | Giá trị mẫu (`Medium`) | Mô tả |
|---|---|---|---|
| `difficulty` | `AIDifficulty` | `Medium` | `Easy`, `Medium`, `Hard`. |
| `paceMultiplier` | `float` | `0.95f` | Tỷ lệ tốc độ mục tiêu (`Easy: 0.82`, `Medium: 0.95`, `Hard: 1.03`). |
| `rubberBandRange` | `float` | `0.08f` | Biên độ bù tốc độ (`Easy: 0.05`, `Medium: 0.08`, `Hard: 0.10`). |
| `rubberBandActivationDist` | `float` | `80f` | Khoảng cách tối thiểu ngoài tầm mắt mới áp dụng rubber-band (m). |
| `lookAheadMinMax` | `Vector2` | `(12f, 45f)` | Khoảng nhìn trước cho thuật toán Pure Pursuit (`clamp(speed * 0.45, 12, 45)`). |
| `nitroUsageAggression` | `float` | `0.65f` | Mức độ chủ động bật Nitro trên đoạn thẳng. |
| `avoidanceRayLength` | `float` | `18f` | Chiều dài 3 tia cảm biến né xe/vật cản phía trước. |
| `stuckSpeedThresholdKmh` | `float` | `10f` | Ngưỡng tốc độ bị coi là kẹt (`< 10 km/h` trong `> 2.5s`). |

### 4.4. `PlayerSaveData` (JSON DTO)

```json
{
  "saveVersion": 1,
  "checksum": "a9f4c21e",
  "credits": 2500,
  "playerLevel": 3,
  "totalExp": 1450,
  "selectedCarId": "ns01_apex_gt",
  "ownedCars": [
    {
      "carId": "ns01_apex_gt",
      "paintIndex": 0,
      "topSpeedLevel": 2,
      "accelerationLevel": 1,
      "handlingLevel": 1,
      "nitroLevel": 1
    }
  ],
  "completedCareerEvents": ["career_c_01"],
  "trackBestTimes": [
    {
      "trackId": "track_city_01",
      "bestTotalTimeSec": 112.48,
      "bestLapTimeSec": 54.91
    }
  ],
  "settings": {
    "masterVolume": 0.85,
    "musicVolume": 0.70,
    "sfxVolume": 0.90,
    "qualityPreset": 1,
    "steeringSensitivity": 1.0,
    "fullscreen": true,
    "resolutionWidth": 1920,
    "resolutionHeight": 1080
  }
}
```
