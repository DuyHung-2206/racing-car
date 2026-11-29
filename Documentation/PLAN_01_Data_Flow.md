# NEXT SPEED — LUỒNG DỮ LIỆU & THỨ TỰ THỰC THI (PLAN 01)

> **Mã tài liệu**: `PLAN_01_Data_Flow`  
> **Trạng thái**: Baseline Locked (PLAN 01)  
> **Mục tiêu**: Minh họa chính xác thứ tự cập nhật trong mỗi khung hình và luồng dữ liệu qua lại giữa các module không vi phạm tính phân tầng.

---

## 1. Thứ Tự Thực Thi Theo Chu Kỳ Frame (Execution Pipeline)

Để loại bỏ hiện tượng giật hình (jitter), sai lệch va chạm và độ trễ điều khiển, toàn bộ hệ thống tuân theo nhịp chạy 3 pha chuẩn của Unity:

| Pha Unity | Tần suất | Module hoạt động | Trách nhiệm chính |
|---|---|---|---|
| **`Update`** | Variable FPS (60–120+ Hz) | `Input`, `UI`, `Audio`, `VFX` | Đọc phím/gamepad (`InputSystemReader`), nhận diện double-tap/buffer, cập nhật HUD, render hạt/vệt bánh, phát SFX/BGM. |
| **`FixedUpdate`** | Cố định **100 Hz** (`0.01s`) | `AI`, `Track`, `Airborne`, `Drift`, `Nitro`, `VehiclePhysics`, `RaceManager` | Đọc `VehicleInputFrame`, truy vấn spline/mặt đường, tính toán vật lý & lực đẩy lên `Rigidbody`, cập nhật đồng hồ & checkpoint. |
| **`LateUpdate`** | Sau mọi `Update` | `VehicleVisuals`, `Camera` | Đọc tư thế đã nội suy (`RigidbodyInterpolation.Interpolate`), xoay bánh/nghiêng thân xe, cập nhật Cinemachine 3.x Chase Camera & Dynamic FOV. |

---

## 2. Luồng 1: Vòng Lặp Điều Khiển Xe Trong `FixedUpdate` (Vehicle Tick)

Mỗi xe (Người chơi hoặc AI) sở hữu một `VehicleCoordinator`. Trong mỗi tick `0.01s`, `VehicleCoordinator` gọi các module theo đúng thứ tự xác định (Deterministic Order):

```mermaid
sequenceDiagram
    participant Input as IVehicleInput (Player / AI)
    participant Coord as VehicleCoordinator
    participant Track as ITrackQuery
    participant Air as AirborneSystem
    participant Drift as DriftSystem
    participant Nitro as NitroSystem
    participant Phys as ArcadeVehiclePhysics
    participant Vis as VehicleVisuals (LateUpdate)

    Input->>Coord: Read VehicleInputFrame (Throttle, Brake, Steer, Drift, Nitro, Spin360)
    Coord->>Track: Query Surface & RampTrigger at Position
    Track-->>Coord: SurfaceType, RampType, SplineTangent
    Coord->>Phys: Perform 4-Wheel Raycast Suspension
    Phys-->>Coord: GroundedWheels (0..4), Normal, Compression[]
    Coord->>Air: Tick(input, groundedCount, rampInfo, dt)
    Air-->>Coord: AirborneModifiers (Spin/Roll/Pitch, StuntEvent)
    Coord->>Drift: Tick(input, speed, grounded, dt)
    Drift-->>Coord: DriftModifiers (SlipAngle, SpeedRetention, NitroGain)
    Coord->>Nitro: Tick(input, driftNitroGain, stuntNitroGain, dt)
    Nitro-->>Coord: NitroModifiers (SpeedMult, AccelMult, ShockwaveAura)
    Coord->>Phys: ApplyForces(input, AirborneMod, DriftMod, NitroMod, SurfaceMod)
    Phys-->>Coord: Updated Rigidbody Velocity & Pose
    Coord->>Coord: Publish VehicleTelemetry (IVehicleState)
    Vis->>Coord: LateUpdate reads VehicleTelemetry (Wheels, Roll, Pitch, NitroColor)
```

> **Điểm then chốt**: `Nitro`, `Drift` và `Airborne` không hề gọi chéo nhau. Chỉ có `VehicleCoordinator` nhận kết quả từ `Airborne` và `Drift` (ví dụ `stuntNitroGain`, `driftNitroGain`, `nitroActivated`) rồi truyền xuống `Nitro` và `ArcadeVehiclePhysics`.

---

## 3. Luồng 2: Vòng Đời Cuộc Đua & Dữ Liệu HUD

```mermaid
flowchart LR
    RM["RaceManager\n(State Machine)"] -->|RaceStateChangedEvent| UI["RaceHUDPresenter\n(NextSpeed.UI)"]
    RM -->|RaceCountdownTickEvent| UI
    RM -->|RaceStandingsUpdatedEvent| UI
    RM -->|RaceStateChangedEvent| AUD["AudioSystem"]
    RM -->|RaceCompletedEvent| PROG["ProgressionSystem"]

    VEH["Player Vehicle\n(IVehicleState)"] -->|Telemetry: Speed, Nitro, Drift, Gear| UI
    BUS["GameEventBus\n(Core)"] -->|PerfectNitro / Shockwave / Stunt / Knockdown| UI
    BUS -->|PerfectNitro / Shockwave / Stunt / Knockdown| VFX["VFXSystem"]
    BUS -->|PerfectNitro / Shockwave / Stunt / Knockdown| AUD

    UI -->|PauseCommand / RestartCommand| RM
```

- **Quy tắc 0 B GC Alloc**: `RaceHUDPresenter` chỉ đọc giá trị từ struct `VehicleTelemetry` và `RaceStandingsSnapshot` đã cấp phát sẵn; các con số `km/h` và `Timer` chỉ gọi `SetText` khi giá trị hiển thị thay đổi.

---

## 4. Luồng 3: Va Chạm, Knockdown & Hồi Sinh

```mermaid
sequenceDiagram
    participant Phys as VehiclePhysics (OnCollisionEnter)
    participant CoordA as VehicleCoordinator (Attacker)
    participant CoordB as VehicleCoordinator (Victim)
    participant Bus as GameEventBus
    participant Cam as CameraSystem
    participant VFX as VFXSystem
    participant Aud as AudioSystem
    participant Track as ITrackQuery

    Phys->>CoordA: Report Collision(otherCollider, relativeVelocity, normal)
    alt Va chạm Tường / Môi trường
        CoordA->>CoordA: Tính góc va chạm (<25° Scrape | 25-55° Hard | >55° & >42m/s Wreck)
        CoordA->>Bus: Emit VehicleCollisionEvent(severity)
    else Va chạm Xe đối thủ (CoordB)
        CoordA->>CoordB: Kiểm tra điều kiện Knockdown (Shockwave / 360 / Sandwich / Vertical / Ram >=45 km/h)
        alt Đủ điều kiện Knockdown & Victim không có Shockwave Immunity
            CoordB->>CoordB: Chuyển trạng thái Wrecked (1.5s)
            CoordA->>CoordA: Thưởng +30 Nitro cho Attacker
            CoordA->>Bus: Emit VehicleKnockdownEvent(attackerId, victimId)
        else Va chạm thường
            CoordA->>Bus: Emit VehicleCollisionEvent(moderate)
        end
    end
    Bus-->>Cam: Trigger Camera Shake / Impact Impulse
    Bus-->>VFX: Spawn Sparks / Knockdown Explosion from Pool
    Bus-->>Aud: Play Metal Impact / Knockdown Boom SFX
    Note over CoordB: Sau 1.5s Wrecked
    CoordB->>Track: GetRespawnPose(currentSplineT)
    Track-->>CoordB: Safe Position + Forward Rotation
    CoordB->>CoordB: Respawn at 40% TopSpeed + 2.0s Ghost Invulnerability
```

---

## 5. Luồng 4: AI Opponent Pipeline (`IVehicleInput`)

```mermaid
flowchart TD
    T["Track Spline & TrackConfig"] -->|"Spline pos, curvature, lane width"| AI["AIVehicleBrain\n(NextSpeed.AI)"]
    R["3 Forward Raycasts"] -->|"Obstacle / Rival distance"| AI
    RACE["RaceStandings"] -->|"Distance to Player"| AI
    CFG["AIConfig (Easy/Med/Hard)"] --> AI

    AI -->|"1. Pure Pursuit Look-Ahead (12m..45m)"| STEER["Tính Steer (-1..1)"]
    AI -->|"2. Curvature Speed Preview + Rubber-Band (>80m)"| THROT["Tính Throttle / Brake / Drift"]
    AI -->|"3. Straightaway + Aggression Check"| NITRO["Tính Nitro / Shockwave"]
    AI -->|"4. Stuck Timer (<10 km/h >2.5s)"| STUCK["Yêu cầu ForceRespawn"]

    STEER --> FRAME["VehicleInputFrame"]
    THROT --> FRAME
    NITRO --> FRAME
    FRAME -->|"IVehicleInput"| COORD["VehicleCoordinator (Chung Physics với Player)"]
```

---

## 6. Luồng 5: Garage, Nâng Cấp & Lưu Trữ Dữ Liệu JSON

```mermaid
sequenceDiagram
    participant User as Người chơi
    participant UI as GarageUI (Layer 4)
    participant Gar as GarageController (Layer 3)
    participant Prog as ProgressionSystem (Layer 3)
    participant Save as JsonSaveService (Layer 1)
    participant Disk as File System (save.json)

    User->>UI: Nhấn nút "Nâng cấp Top Speed"
    UI->>Gar: RequestUpgrade(carId, UpgradeStat.TopSpeed)
    Gar->>Prog: TryPurchaseUpgrade(carId, TopSpeed)
    Prog->>Prog: Kiểm tra Credits >= Cost & Level < 5
    alt Hợp lệ
        Prog->>Prog: Trừ Credits, tăng TopSpeedLevel += 1
        Prog->>Save: SaveAsync / Save(PlayerSaveData)
        Save->>Disk: Ghi save.json.tmp + Checksum -> Backup .bak -> Atomic Replace save.json
        Disk-->>Save: OK
        Prog-->>Gar: Emit CarUpgradedEvent(newStats)
        Gar-->>UI: Cập nhật thanh chỉ số, số Credits & hiệu ứng âm thanh
    else Không đủ Credits hoặc Đạt Max Level
        Prog-->>UI: Trả về UpgradeDeniedReason
    end
```
