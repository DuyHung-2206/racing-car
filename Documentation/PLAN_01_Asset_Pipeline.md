# NEXT SPEED — QUY TRÌNH TÀI NGUYÊN & ĐÓNG GÓI ASSET (PLAN 01)

> **Mã tài liệu**: `PLAN_01_Asset_Pipeline`  
> **Trạng thái**: Baseline Locked (PLAN 01)  
> **Mục tiêu**: Chuẩn hóa thông số kỹ thuật cho mô hình 3D xe, đường đua, dốc nhảy, texture, material, âm thanh, Prefab và nạp Scene.

---

## 1. Quy Chuẩn Tài Nguyên 3D Xe (Vehicles)

### 1.1. Tỷ lệ, Trục Tọa Độ & Pivot
- **Tỷ lệ**: `1 Unity Unit = 1.0 mét`. Chiều dài xe tiêu chuẩn (như `NS-01 Apex GT`) nằm trong khoảng `4.3m – 4.7m`, rộng `1.95m – 2.05m`, cao `1.15m – 1.30m`.
- **Hướng chuẩn (Forward Axis)**: Đầu xe hướng về **`+Z`**, nóc xe hướng **`+Y`**, bên phải hướng **`+X`**.
- **Pivot (Gốc tọa độ)**:
  - **Root Thân xe (`SM_Car_*_Body`)**: Nằm tại tâm đáy gầm xe `(0, 0, 0)` (chiều cao mặt đất `Y = 0` khi hệ thống treo ở trạng thái nghỉ).
  - **4 Bánh xe tách rời (`Wheel_FL`, `Wheel_FR`, `Wheel_RL`, `Wheel_RR`)**: Mỗi bánh là mesh con riêng biệt, pivot đặt chính xác tại **tâm hình học của bánh xe** để xoay quanh trục `X` cục bộ và đánh lái quanh trục `Y` cục bộ.
  - **Khoảng hở hốc bánh (Wheel Well Clearance)**: Tối thiểu `0.15m` theo trục Y để phuộc nhún không làm bánh xuyên vè xe.

### 1.2. Ngân sách Đa giác (Triangle Budget) & LOD
| Mức LOD | Khoảng cách chuyển | Ngân sách Tam giác (1 xe gồm 4 bánh) | Ghi chú |
|---|---|---|---|
| **LOD0** | `0m – 25m` (Xe Player & Garage) | `35,000 – 55,000 tris` | Chi tiết đầy đủ cho Garage và camera bám sát. |
| **LOD1** | `25m – 70m` | `15,000 – 25,000 tris` | Giảm chi tiết nội thất, hốc gió, phanh đĩa. |
| **LOD2** | `> 70m` | `5,000 – 10,000 tris` | Hình khối cơ bản cho xe AI ở xa. |

### 1.3. Điểm Gắn Kết (Attachment Sockets trên `PF_Car_*_Visual`)
Mỗi prefab hình ảnh xe bắt buộc có sẵn các Empty Transform chuẩn hóa:
- `Socket_Exhaust_L`, `Socket_Exhaust_R` (điểm phát ngọn lửa Nitro).
- `Socket_Wheel_FL/FR/RL/RR` (vị trí gắn bánh xe & điểm phát khói/vệt bánh Drift).
- `Socket_CameraTarget` (điểm nhìn chuẩn cho Chase Camera).
- `Socket_RoofPivot` (tâm xoay thẩm mỹ cho Barrel Roll & 360 Spin).

---

## 2. Quy Chuẩn Đường Đua, Dốc Nhảy & Collider (Tracks & Ramps)

### 2.1. Tách Biệt Visual Mesh và Physics Collider
- **Cấm dùng trực tiếp Mesh đường đua chi tiết có gờ lồi lõm làm `MeshCollider`**.
- **Mặt đường (`TrackGround`)**: Dùng `MeshCollider` trơn phẳng hoặc dải `BoxCollider` nối tiếp mượt, không có bậc nhảy nhỏ ở mối nối segment.
- **Tường biên (`TrackWall`)**: Dùng chuỗi `BoxCollider` phẳng liên tục cao tối thiểu `2.5m`, gắn `PMAT_Wall_Frictionless` (`dynamicFriction = 0`, `staticFriction = 0`, `frictionCombine = Minimum`) để xe trượt mượt dọc tường thay vì kẹt.

### 2.2. Chuẩn Dốc Nhảy (Ramps)
| Loại dốc | `RampType` | Góc nghiêng lên | Chiều rộng tối thiểu | Độ cao thoát dốc | Trigger yêu cầu |
|---|---|---|---|---|---|
| **Dốc phẳng** | `Flat` | `15° – 22°` | `6.0m` | `2.0m – 3.5m` | `RampTrigger` phủ suốt chiều dài mặt dốc + mép thoát. |
| **Dốc xoắn** | `BarrelRoll` | `20° – 28°` (nghiêng ngang `25°–35°`) | `5.5m` | `2.5m – 4.0m` | `RampTrigger` gắn thẻ `BarrelRoll` + `rollDirection` (`+1` phải / `-1` trái). |

### 2.3. Tối ưu URP cho Môi trường
- Sử dụng **Modular Track Pieces** tái sử dụng material chung để tận dụng **SRP Batcher**.
- Đánh dấu `Static` (`Contribute GI`, `Batching Static`) cho kiến trúc nền ngoài đường đua; tạo Lightmap UV sạch không chồng chéo cho các khối tĩnh.
- Độ rộng đường đua tối thiểu ở đoạn thẳng/cua chính: `16m – 22m` (đủ cho 4–8 xe vượt nhau và thực hiện Drift/360 Spin).

---

## 3. Texture, Material & Shader Graph

| Loại Map | Định dạng nguồn | Kích thước tối đa (PC) | Compression (Import Settings) | Ghi chú |
|---|---|---|---|---|
| **Car Albedo / Normal / MaskMap** | `.png` / `.tga` | `2048×2048` | `BC7` (Albedo) / `BC5` (Normal) | Dùng URP Lit / Clear Coat nhẹ cho sơn xe bóng. |
| **Track Environment Maps** | `.png` / `.tga` | `2048×2048` (Trim sheets) | `DXT1` / `DXT5` hoặc `BC7` | Ưu tiên Trim Sheet để giảm số lượng Material. |
| **UI Icons / Sprites** | `.png` (sRGB) | `512×512` đến `1024×1024` | Uncompressed / `BC7` (Sprite Atlas) | Gom vào Sprite Atlas theo màn hình (`HUD`, `Menu`, `Garage`). |
| **VFX Flipbooks / Trails** | `.png` | `512×512` | `DXT5` | Tối ưu số kênh alpha, dùng Shader Graph additive/alpha-blended nhẹ. |

---

## 4. Quy Chuẩn Âm Thanh (Audio Pipeline)

| Nhóm Audio | Định dạng nguồn | Load Type trong Unity | Compression Format | Mixer Group |
|---|---|---|---|---|
| **Music (`MUS_`)** | `.ogg` / `.wav` | `Streaming` | `Vorbis` (Quality 70%) | `Music` |
| **Engine Loops (`ENG_`)** | `.wav` (Seamless loop) | `Decompress On Load` | `ADPCM` / `Vorbis` | `Engine` |
| **Short SFX (`SFX_`)** | `.wav` (Mono cho 3D, Stereo cho UI) | `Decompress On Load` | `ADPCM` | `SFX` |
| **Long Ambience** | `.ogg` | `Compressed In Memory` | `Vorbis` | `SFX` |

---

## 5. Quy Tắc Prefab, Scene & Bảo Toàn GUID

1. **Prefab Variant Workflow**:
   - Tạo `PF_Car_Base_Physics` làm gốc chuẩn cho thành phần `Rigidbody`, `VehicleCoordinator`, `ArcadeVehiclePhysics`. Các xe cụ thể (`NS-01`, `NS-02`...) chỉ kế thừa qua **Prefab Variant** và trỏ tới `CarConfig` riêng.
   - Tương tự cho `PF_Ramp_Base` và `PF_Checkpoint_Base`.
2. **Bảo toàn GUID (`.meta`)**:
   - Mọi thao tác di chuyển, đổi tên tài nguyên **bắt buộc thực hiện bên trong cửa sổ Project của Unity Editor** (không kéo thả bằng Windows Explorer) để file `.meta` đi kèm luôn giữ nguyên GUID.
   - Tuyệt đối không xóa file `.meta` bằng tay hoặc ghi đè 2 asset khác nhau dùng cùng tên mà không kiểm tra tham chiếu.
3. **Quy tắc nạp Scene (Scene Loading Flow)**:
   - `Bootstrap.unity` là **Scene Index 0** trong Build Settings; khởi tạo `ServiceRegistry`, `SaveService`, `AudioService`, rồi nạp `MainMenu.unity` ở chế độ `LoadSceneMode.Single`.
   - Chuyển đổi giữa `MainMenu`, `Garage`, và `Race_*` sử dụng `SceneLoader` với màn hình chuyển cảnh mờ (`LoadingScreen`) và giải phóng asset thừa (`Resources.UnloadUnusedAssets` khi rời Race).
   - `Test_Vehicle.unity` giữ riêng cho mục đích kiểm thử kỹ thuật và **không đưa vào luồng điều hướng người chơi cuối** khi build phát hành ở PLAN 15 (chỉ đưa vào Build Settings khi cần test).
