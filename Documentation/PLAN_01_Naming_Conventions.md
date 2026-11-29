# NEXT SPEED — QUY ƯỚC ĐẶT TÊN & PHÂN LỚP VẬT LÝ (PLAN 01)

> **Mã tài liệu**: `PLAN_01_Naming_Conventions`  
> **Trạng thái**: Baseline Locked (PLAN 01)  
> **Mục tiêu**: Thống nhất cách đặt tên mã nguồn C#, tài nguyên Unity, Scene, Tag, Layer và ma trận va chạm vật lý.

---

## 1. Quy Ước Đặt Tên Mã Nguồn C#

| Đối tượng | Quy ước | Ví dụ chuẩn | Ví dụ sai |
|---|---|---|---|
| **Namespace** | `NextSpeed.<Module>` (PascalCase) | `NextSpeed.Vehicle.Physics` | `nextspeed_physics` |
| **Class / Struct / Enum** | PascalCase, danh từ rõ nghĩa | `ArcadeVehiclePhysics`, `VehicleInputFrame` | `carScript`, `Mgr` |
| **Interface** | Tiền tố `I` + PascalCase | `IVehicleInput`, `INitroSystem` | `VehicleInputInterface` |
| **Method / Property** | PascalCase (động từ cho method) | `ApplySuspensionForces()`, `CurrentSpeedKmh` | `apply_forces()` |
| **Public Constant** | PascalCase hoặc ALL_CAPS cho const toán học | `MaxUpgradeLevel`, `KmhToMs` | `maxlevel` |
| **Private Field** | `_camelCase` (gạch dưới + camelCase) | `_rigidbody`, `_currentNitro` | `m_rb`, `CurrentNitro` |
| **Serialized Field** | `[SerializeField] private Type _camelCase;` | `[SerializeField] private CarConfig _carConfig;` | `public CarConfig carConfig;` |
| **Parameter / Local Var** | `camelCase` | `deltaTime`, `slipAngleDeg` | `DeltaTime`, `d_t` |
| **Event / Action** | `On` + PascalCase (quá khứ/hiện tại rõ) hoặc struct Event | `OnCountdownTick`, `VehicleKnockdownEvent` | `Event1` |
| **Tên file C#** | Trùng 100% tên Class/Interface chính bên trong | `VehicleCoordinator.cs` | `VehicleScripts.cs` |

---

## 2. Quy Ước Đặt Tên Tài Nguyên Unity (Assets)

Sử dụng **tiền tố phân loại (`PREFIX_`)** + PascalCase + hậu tố chi tiết (nếu có), **tuyệt đối không dùng khoảng trắng hoặc tiếng Việt có dấu** trong tên file.

| Loại tài nguyên | Tiền tố / Mẫu tên | Ví dụ chuẩn |
|---|---|---|
| **Prefab chung / Xe** | `PF_` | `PF_Car_NS01_Physics.prefab`, `PF_Car_NS01_Visual.prefab` |
| **Prefab Môi trường / Dốc** | `PF_Env_` / `PF_Ramp_` | `PF_Env_CheckpointGate.prefab`, `PF_Ramp_BarrelRoll_01.prefab` |
| **Prefab VFX** | `VFX_` | `VFX_Nitro_Shockwave.prefab`, `VFX_Drift_TireSmoke.prefab` |
| **Prefab UI** | `UI_` / `HUD_` | `UI_MainMenu_Screen.prefab`, `HUD_NitroMeter.prefab` |
| **3D Static/Car Mesh (FBX)** | `SM_` | `SM_Car_NS01_Body.fbx`, `SM_Car_NS01_Wheel.fbx` |
| **Material** | `MAT_` | `MAT_Car_NS01_Paint.mat`, `MAT_Track_Asphalt_Wet.mat` |
| **Physic Material** | `PMAT_` | `PMAT_Wall_Frictionless.physicMaterial`, `PMAT_Chassis_Slide.physicMaterial` |
| **Texture** | `T_<Nhóm>_<Tên>_<Map>` | `T_Car_NS01_Albedo.png`, `T_Car_NS01_Normal.png`, `T_UI_Logo_NextSpeed.png` |
| **Shader Graph** | `SH_` | `SH_SpeedLines_Fullscreen.shadergraph`, `SH_NitroFlame.shadergraph` |
| **ScriptableObject — Xe** | `SO_Car_` | `SO_Car_NS01_ApexGT.asset` |
| **ScriptableObject — Đường** | `SO_Track_` | `SO_Track_City01_NeoHarbor.asset` |
| **ScriptableObject — AI** | `SO_AI_` | `SO_AI_Difficulty_Medium.asset` |
| **Audio — SFX** | `SFX_` | `SFX_Nitro_Shockwave_Trigger.wav`, `SFX_Collision_Heavy.wav` |
| **Audio — Engine** | `ENG_` | `ENG_V8_Idle.wav`, `ENG_V8_HighRPM.wav` |
| **Audio — Music** | `MUS_` | `MUS_Race_Electro_01.ogg`, `MUS_Menu_Ambient.ogg` |
| **Scene** | PascalCase có dấu `_` phân vùng | `Bootstrap.unity`, `MainMenu.unity`, `Garage.unity`, `Race_City.unity`, `Test_Vehicle.unity` |

---

## 3. Quy Định Unity Tags & Layers

### 3.1. Tags
- `Player`: Chỉ gắn trên root `PF_Car_*_Physics` của xe người chơi.
- `AIOpponent`: Gắn trên root `PF_Car_*_Physics` của các xe AI.
- `RespawnAnchor`: Điểm neo hồi sinh dọc spline (nếu cần debug).

### 3.2. Physics Layers (Định nghĩa tại `TagManager.asset` trong PLAN 02)

| Layer Index | Tên Layer | Đối tượng sử dụng |
|---|---|---|
| `6` | `TrackGround` | Mặt đường nhựa, vỉa hè, mặt dốc nhảy (mục tiêu của 4-Wheel Raycast Suspension). |
| `7` | `TrackWall` | Rào chắn, tường đường hầm, cột chắn biên đường đua. |
| `8` | `VehicleBody` | Thân xe vật lý (Player & AI) ở trạng thái hoạt động bình thường. |
| `9` | `VehicleGhost` | Thân xe khi đang Wrecked hoặc trong `2.0s` Invulnerability sau Respawn (xuyên xe khác, vẫn chạm đất). |
| `10` | `TriggerZone` | Checkpoint, Ramp Trigger, Nitro Bottle, Boost Pad, Finish Line (`isTrigger = true`). |
| `11` | `CameraBlocker` | Vật cản dùng cho Cinemachine Camera Collider (tường + mặt đường). |

### 3.3. Ma Trận Va Chạm Vật Lý (Physics Layer Collision Matrix)

| Layer A \ Layer B | `TrackGround` | `TrackWall` | `VehicleBody` | `VehicleGhost` | `TriggerZone` |
|---|---|---|---|---|---|
| **`TrackGround`** | - | - | **Collide** | **Collide** | - |
| **`TrackWall`** | - | - | **Collide** | **Collide** | - |
| **`VehicleBody`** | **Collide** | **Collide** | **Collide** | **IGNORE** | **Trigger** |
| **`VehicleGhost`** | **Collide** | **Collide** | **IGNORE** | **IGNORE** | **Trigger** |
| **`TriggerZone`** | - | - | **Trigger** | **Trigger** | - |

> *Quy tắc quan trọng*: `4-Wheel Raycast Suspension` chỉ bắn tia vào `LayerMask` gồm `TrackGround` (và mặt dốc thuộc `TrackGround`), **không bao giờ** bắn trúng `VehicleBody` hoặc `TriggerZone` để tránh xe bị nảy lên khi đi qua Checkpoint hoặc cạ thân xe khác.
