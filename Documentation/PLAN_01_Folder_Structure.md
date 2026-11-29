# NEXT SPEED — CẤU TRÚC THƯ MỤC DỰ ÁN UNITY (PLAN 01)

> **Mã tài liệu**: `PLAN_01_Folder_Structure`  
> **Trạng thái**: Baseline Locked (PLAN 01)  
> **Mục tiêu**: Chuẩn hóa cây thư mục `Assets/_Project/`, vị trí đặt `.asmdef`, quy tắc không tạo file rỗng và kế hoạch dọn dẹp tài nguyên template mặc định ở PLAN 02.

---

## 1. Cây Thư Mục Chuẩn Dự Án

Toàn bộ tài nguyên riêng của dự án **NEXT SPEED** nằm gọn trong `Assets/_Project/` nhằm tách biệt hoàn toàn với thư mục mặc định hoặc gói ngoài (`Packages/`). Tài liệu thiết kế nằm ở thư mục gốc `Documentation/`.

```text
Racing-Car/
├── Documentation/                      # Toàn bộ tài liệu kiến trúc, đặc tả & status (tạo từ PLAN 01)
├── Assets/
│   └── _Project/                       # Chỉ khởi tạo từ PLAN 02 trở đi theo nhu cầu thực tế
│       ├── Art/
│       │   ├── Environment/            # Texture, Skybox, Decals môi trường đường đua
│       │   ├── Vehicles/               # Texture thân xe, lốp, đèn, decal xe
│       │   ├── Characters/             # Tay đua / phụ kiện (nếu dùng trong Garage/Showcase)
│       │   └── UI/                     # Sprites, Icons, Fonts, Atlases cho HUD & Menu
│       ├── Audio/
│       │   ├── Music/                  # Nhạc nền Menu, Garage, Race
│       │   ├── SFX/                    # Va chạm, Nitro, Drift, Ramp, Countdown, UI
│       │   └── Engine/                 # Audio clips đa lớp động cơ (Idle, Low, Mid, High RPM)
│       ├── Materials/                  # URP Materials (.mat) & PhysicMaterials
│       ├── Models/
│       │   ├── Cars/                   # File FBX/Blend xe & bánh xe tách rời
│       │   ├── Tracks/                 # Module đoạn đường, vỉa hè, rào chắn, công trình
│       │   ├── Props/                  # Đèn đường, biển báo, bình Nitro, vật trang trí
│       │   └── Ramps/                  # Dốc phẳng (Flat) và dốc xoắn (Barrel Roll)
│       ├── Prefabs/
│       │   ├── Vehicles/               # PF_Car_<ID>_Physics & PF_Car_<ID>_Visual
│       │   ├── AI/                     # Biến thể AI prefab & AI Brain cấu hình sẵn
│       │   ├── Environment/            # Prefab module đường, Checkpoint, Trigger, StartGrid
│       │   ├── Effects/                # Prefab Particle System, Skidmark, Shockwave Pool
│       │   └── UI/                     # Prefab Canvas, HUD Widgets, Popup, Garage Cards
│       ├── Scenes/
│       │   ├── Bootstrap.unity         # Composition Root, nạp Core/Save/Audio & chuyển MainMenu
│       │   ├── MainMenu.unity          # Màn hình chính & chọn chế độ
│       │   ├── Garage.unity            # Không gian 3D trưng bày, chọn, sơn & nâng cấp xe
│       │   ├── Race_City.unity         # Đường đua đầu tiên (Neo Harbor Circuit)
│       │   └── Test_Vehicle.unity      # Sandbox kiểm thử vật lý xe, Drift, Nitro, Ramp
│       ├── Scripts/
│       │   ├── Core/                   # Layer 0: NextSpeed.Core.asmdef
│       │   ├── Input/                  # Layer 1: NextSpeed.Input.asmdef + .inputactions
│       │   ├── Vehicle/                # Layer 2: NextSpeed.Vehicle.asmdef
│       │   │   ├── Physics/            # [Bổ sung] ArcadeVehiclePhysics, RaycastSuspension
│       │   │   └── Visuals/            # [Bổ sung] VehicleVisualController, WheelVisuals
│       │   ├── Nitro/                  # Layer 2: NextSpeed.Nitro.asmdef
│       │   ├── Drift/                  # Layer 2: NextSpeed.Drift.asmdef
│       │   ├── Airborne/               # Layer 2: NextSpeed.Airborne.asmdef
│       │   ├── Camera/                 # Layer 3: NextSpeed.Camera.asmdef
│       │   ├── AI/                     # Layer 3: NextSpeed.AI.asmdef
│       │   ├── Track/                  # Layer 1: NextSpeed.Track.asmdef
│       │   ├── Race/                   # Layer 3: NextSpeed.Race.asmdef
│       │   ├── Garage/                 # Layer 3: NextSpeed.Garage.asmdef
│       │   ├── Progression/            # Layer 3: NextSpeed.Progression.asmdef
│       │   ├── Save/                   # Layer 1: NextSpeed.Save.asmdef
│       │   ├── Audio/                  # [Bổ sung] Layer 1: NextSpeed.Audio.asmdef
│       │   ├── VFX/                    # [Bổ sung] Layer 1: NextSpeed.VFX.asmdef
│       │   └── UI/                     # Layer 4: NextSpeed.UI.asmdef
│       ├── ScriptableObjects/
│       │   ├── Cars/                   # SO_Car_*.asset (CarConfig)
│       │   ├── Tracks/                 # SO_Track_*.asset (TrackConfig)
│       │   └── AI/                     # SO_AI_*.asset (AIConfig)
│       ├── Settings/                   # URP Renderer/Quality, AudioMixer, Tag/Input presets
│       ├── Shaders/                    # Shader Graph (.shadergraph) & SubGraphs
│       ├── UI/                         # UXML/USS (nếu có) hoặc UI Theme/TextMeshPro Presets
│       └── VFX/                        # VFX Assets, Textures khói/tia lửa/vệt bánh
├── Packages/                           # Unity Package Manager (manifest.json)
└── ProjectSettings/                    # Cấu hình Unity Editor (Text serialization)
```

> **Ghi chú đồng bộ 18 module**: Cấu trúc trên giữ nguyên 100% các thư mục gốc được yêu cầu, đồng thời bổ sung có chủ đích 2 thư mục `Scripts/Audio/`, `Scripts/VFX/` và 2 thư mục con `Scripts/Vehicle/Physics/`, `Scripts/Vehicle/Visuals/` để **18 module kiến trúc ánh xạ 1-1** vào thư mục mã nguồn và Assembly Definition.

---

## 2. Bản Đồ Assembly Definition (`.asmdef`)

| File `.asmdef` | Thư mục chứa | References được phép |
|---|---|---|
| `NextSpeed.Core.asmdef` | `Scripts/Core/` | Không (chỉ Unity Engine) |
| `NextSpeed.Input.asmdef` | `Scripts/Input/` | `NextSpeed.Core`, `Unity.InputSystem` |
| `NextSpeed.Track.asmdef` | `Scripts/Track/` | `NextSpeed.Core`, `Unity.Splines`, `Unity.Mathematics` |
| `NextSpeed.Save.asmdef` | `Scripts/Save/` | `NextSpeed.Core` |
| `NextSpeed.Audio.asmdef` | `Scripts/Audio/` | `NextSpeed.Core` |
| `NextSpeed.VFX.asmdef` | `Scripts/VFX/` | `NextSpeed.Core` |
| `NextSpeed.Nitro.asmdef` | `Scripts/Nitro/` | `NextSpeed.Core` |
| `NextSpeed.Drift.asmdef` | `Scripts/Drift/` | `NextSpeed.Core` |
| `NextSpeed.Airborne.asmdef` | `Scripts/Airborne/` | `NextSpeed.Core` |
| `NextSpeed.Vehicle.asmdef` | `Scripts/Vehicle/` | `NextSpeed.Core`, `NextSpeed.Track`, `NextSpeed.Nitro`, `NextSpeed.Drift`, `NextSpeed.Airborne` |
| `NextSpeed.Camera.asmdef` | `Scripts/Camera/` | `NextSpeed.Core`, `Unity.Cinemachine` |
| `NextSpeed.AI.asmdef` | `Scripts/AI/` | `NextSpeed.Core`, `NextSpeed.Track` |
| `NextSpeed.Race.asmdef` | `Scripts/Race/` | `NextSpeed.Core`, `NextSpeed.Track`, `NextSpeed.Vehicle`, `NextSpeed.AI` |
| `NextSpeed.Progression.asmdef` | `Scripts/Progression/` | `NextSpeed.Core` |
| `NextSpeed.Garage.asmdef` | `Scripts/Garage/` | `NextSpeed.Core`, `NextSpeed.Progression`, `NextSpeed.Vehicle`, `NextSpeed.Camera` |
| `NextSpeed.UI.asmdef` | `Scripts/UI/` | `NextSpeed.Core`, `NextSpeed.Race`, `NextSpeed.Garage`, `NextSpeed.Progression`, `Unity.TextMeshPro` |

---

## 3. Quy Tắc Quản Lý Thư Mục & Không Tạo File Rỗng

1. **Nghiêm cấm tạo file rỗng (`.cs`, `.txt`, `.gitkeep` giả) để lấp đầy cấu trúc**: Thư mục nào chưa có script hoặc asset thực tế ở PLAN hiện tại thì không tạo script rỗng bên trong.
2. **Trong PLAN 01**: Tuyệt đối không tạo thư mục `Assets/_Project/`. Toàn bộ cây `Assets/_Project/` được khởi tạo từng bước bắt đầu từ **PLAN 02** trở đi.
3. **Thư mục Test**: Các bài kiểm thử tự động (`EditMode` / `PlayMode`) đặt trong `Assets/_Project/Tests/EditMode/` và `Assets/_Project/Tests/PlayMode/` kèm `.asmdef` kiểm thử riêng khi triển khai từ PLAN 02/03.

---

## 4. Kế Hoạch Dọn Dẹp Template Mặc Định Tại PLAN 02

Hiện tại dự án Unity URP 3D mới tạo sẵn một số tài nguyên mẫu mặc định của Unity. Ở **PLAN 02**, sau khi khởi tạo Git và cấu trúc `Assets/_Project/`, thực hiện dọn dẹp theo bảng sau:

| Tài nguyên hiện có | Hành động ở PLAN 02 | Lý do |
|---|---|---|
| `Assets/TutorialInfo/` & `Assets/Readme.asset` | **Xóa bỏ** | Tài nguyên hướng dẫn mặc định của Unity template, không thuộc NEXT SPEED. |
| `Assets/Scenes/SampleScene.unity` | **Xóa bỏ** sau khi tạo `Bootstrap.unity` & `Test_Vehicle.unity` | Tránh nhầm lẫn với các scene chính thức trong `Assets/_Project/Scenes/`. |
| `Assets/InputSystem_Actions.inputactions` | **Di chuyển / thay thế** bằng `Assets/_Project/Scripts/Input/NextSpeedControls.inputactions` | Toàn bộ Action Maps (`Driving`, `UI`, `Garage`) được thiết kế chuẩn riêng cho NEXT SPEED. |
| `Assets/Settings/` | **Rà soát & chuẩn hóa** vào `Assets/_Project/Settings/` (giữ cấu hình URP PC, loại bỏ preset Mobile không dùng) | Nền tảng mục tiêu duy nhất là PC Windows. |
