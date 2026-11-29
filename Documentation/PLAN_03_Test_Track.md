# NEXT SPEED — MÔI TRƯỜNG THỬ NGHIỆM TEST TRACK (PLAN 03)

> **Mã tài liệu**: `PLAN_03_Test_Track`  
> **Scene**: `Assets/_Project/Scenes/99_Test_Vehicle.unity`  
> **Trình tạo tự động**: `Plan03Phase01SetupTool.BuildCompleteVehicleAndTestTrack()` (`NEXT SPEED → PLAN 03 → Build Complete Vehicle & Test Track (All Phases)`)

---

## 1. Bố Cục Đường Thử Khép Kín (`TestTrack`)

Đường thử được thiết kế dạng vòng khép kín trên mặt phẳng `GroundApron` (`600m × 700m`, Layer `TrackGround`), bao quanh bởi tường chắn ma sát `0` (`PMAT_Wall_Frictionless.physicsMaterial`, Layer `TrackWall`):

| Khu vực | Tọa độ gần đúng | Mục đích kiểm thử |
|---|---|---|
| **Start Line & Gate** | `(0, 0, 0)` | Điểm xuất phát; kiểm tra xe đứng/hạ phuộc ổn định khi nhấn Play. |
| **Đường thẳng & Khu tăng tốc** | `X = 0`, `Z = 0 → 240m` | Cột mốc `50m, 100m, 150m, 200m`; kiểm tra gia tốc và giới hạn `240 km/h`. |
| **Khu vực Phanh (Braking Zone)** | `X = 0`, `Z = 240 → 330m` | Cổng cam + vạch ngang mỗi `25m` để kiểm tra quãng đường phanh & lùi (`S`). |
| **Cua Phải (Turn Right North)** | Tâm `(70, 0, 330)`, `R = 70m` | Đường cong 12 đoạn rộng `28m` kiểm tra đánh lái phải, bám đường & body roll. |
| **Cầu Dốc Lên & Dốc Xuống** | `X = 140`, `Z = 230 → 135m` | Dốc lên `~6.1°` (`30m` lên cao `3.2m`) → mặt cầu `34m` → dốc xuống `~6.1°` kiểm tra Raycast Suspension và chuyển trạng thái `Airborne` nếu phóng nhanh. |
| **Cọc Slalom** | `X = 140`, `Z = 95 → -10m` | 5 cọc đặt so le `±4.5m` kiểm tra đảo lái trái/phải nhanh và độ ổn định ngang. |
| **Cua Trái (Turn Left South)** | Tâm `(70, 0, -40)`, `R = 70m` | Đường cong rộng `28m` đưa xe vòng về lại điểm xuất phát `Z = 0`. |

---

## 2. Camera Tạm & Bảng Debug (`VehicleDebugHUD`)

- **`VehicleTestCamera.cs`**: Camera theo đuôi mượt tạm thời gắn trên `TestCamera` (sẽ thay bằng Cinemachine 3.x ở PLAN 04).
- **`VehicleDebugHUD.cs`** (`VehicleDebug_Canvas`, góc trên trái):
  - Hiển thị thời gian thực: **Speed (`KM/H`)**, **Motion State** (`Idle`/`Accelerating`/`Coasting`/`Braking`/`Reversing`/`Airborne`), **Grounded State (`x/4` bánh)**, **Steering Input + góc lái (`deg`)**, **Accel Input**, **Brake Input**, **Vehicle Velocity (`m/s`)**.
  - Bật/tắt nhanh bằng phím **`F3`** hoặc nút **`HIDE/SHOW DEBUG (F3)`** mà không tác động tới `Rigidbody`.
