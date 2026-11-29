# NEXT SPEED — KIẾN TRÚC VEHICLE CONTROLLER (PLAN 03)

> **Mã tài liệu**: `PLAN_03_Vehicle_Architecture`  
> **Trạng thái**: `IMPLEMENTED — Awaiting Unity Editor Refresh`

---

## 1. Cấu Trúc Assembly & Không Phụ Thuộc Vòng Tròn

| Assembly | Tham chiếu | Trách nhiệm |
|---|---|---|
| `NextSpeed.Core` | `[]` | `DebugLogger`, `ApplicationManager`, `SceneNames`. |
| `NextSpeed.Input` | `NextSpeed.Core`, `Unity.InputSystem` | `InputManager` (dùng chung khi chạy từ `00_Bootstrap`). |
| `NextSpeed.Vehicle` | `NextSpeed.Core`, `NextSpeed.Input`, `Unity.InputSystem` | Toàn bộ điều phối, dữ liệu, đầu vào, vật lý và hình ảnh xe. |
| `NextSpeed.UI` | `NextSpeed.Core`, `NextSpeed.Input`, `NextSpeed.Vehicle`, `TMP`, `UGUI` | `VehicleDebugHUD` (chỉ đọc telemetry, không đụng `Rigidbody`). |
| `NextSpeed.Editor` | `Core`, `Input`, `UI`, `Vehicle` | `Plan03Phase01SetupTool` sinh prefab, vật liệu và đường thử. |
| `NextSpeed.Tests.EditMode` | `Core`, `Input`, `Vehicle`, `TestRunner` | `Plan03FoundationTests`. |
| `NextSpeed.Tests.PlayMode` | `Core`, `Input`, `Vehicle`, `TestRunner` | `Plan03VehiclePlayModeTests`. |

---

## 2. Phân Tách Trách Nhiệm Các Lớp Trong `NextSpeed.Vehicle`

| Thư mục & File | Lớp / Struct | Trách nhiệm duy nhất |
|---|---|---|
| `Data/VehicleData.cs` | `VehicleData` | `ScriptableObject` lưu thông số gốc của từng mẫu xe (`DefaultVehicleData.asset`). |
| `Data/VehicleStats.cs` | `VehicleStats` | Chuyển đổi đơn vị `km/h ↔ m/s`, giữ multiplier hooks cho nâng cấp/Nitro về sau. |
| `Input/VehicleInputHandler.cs` | `VehicleInputHandler`, `VehicleControlInput` | Đọc `Accelerate`, `Brake`, `Steering`, `Pause` từ `InputManager` hoặc fallback `NextSpeed_InputActions`. |
| `Physics/WheelGroundCheck.cs` | `WheelGroundCheck`, `WheelHitState`, `VehicleMotionState` | Bắn 4 tia Raycast từ 4 góc bánh, tính độ nén lò xo & pháp tuyến mặt đường (0 B GC alloc). |
| `Physics/VehiclePhysics.cs` | `VehiclePhysics` | Tính toàn bộ lực vật lý trong `FixedUpdate`: Raycast Suspension, Anti-Roll, Tăng tốc, Phanh/Lùi, Đánh lái & Độ bám ngang. |
| `Visuals/VehicleVisuals.cs` | `VehicleVisuals` | Cập nhật vị trí bánh, xoay bánh, bẻ lái bánh trước, nghiêng thân xe và đèn phanh trong `LateUpdate`. |
| `Visuals/VehicleTestCamera.cs` | `VehicleTestCamera` | Camera bám tạm thời dành riêng cho `99_Test_Vehicle.unity` trước khi thay bằng Cinemachine ở PLAN 04. |
| `Core/VehicleController.cs` | `VehicleController` | Điều phối vòng đời `FixedUpdate` (Physics) và `LateUpdate` (Visuals), cung cấp telemetry chỉ đọc cho HUD. |

---

## 3. Phân Cấp Prefab `PlayerVehicle.prefab` (Tách Physics & Visuals)

```text
PlayerVehicle (Tag: Player | Layer: VehicleBody | Rigidbody + VehicleInputHandler + VehiclePhysics + VehicleVisuals + VehicleController)
├── Physics (Layer: VehicleBody)
│   ├── ChassisCollider (BoxCollider: Center(0, 0.74, 0), Size(1.92, 0.72, 4.40))
│   └── WheelAnchors (4 điểm xuất phát tia Raycast Suspension tại Y = 0.72m)
│       ├── WheelAnchor_FL (-0.86, 0.72,  1.42)
│       ├── WheelAnchor_FR ( 0.86, 0.72,  1.42)
│       ├── WheelAnchor_RL (-0.86, 0.72, -1.38)
│       └── WheelAnchor_RR ( 0.86, 0.72, -1.38)
└── Visuals (0 Collider)
    ├── BodyMesh (LowerChassis, Cabin, FrontSplitter, FrontLightBar, RearWing, RearLightBar)
    └── Wheels (WheelVisual_FL, WheelVisual_FR, WheelVisual_RL, WheelVisual_RR -> Mesh Cylinder)
```

*Lưu ý nâng cấp từ Phase 03.1*: `TemporaryStaticSupportCollider` được gỡ bỏ trong `BuildCompleteVehicleAndTestTrack()` để xe đứng hoàn toàn trên 4 tia **Raycast Suspension**.
