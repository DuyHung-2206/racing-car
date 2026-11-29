# NEXT SPEED — CẤU HÌNH THÔNG SỐ XE BẰNG SCRIPTABLEOBJECT (PLAN 03)

> **Mã tài liệu**: `PLAN_03_Vehicle_Configuration`  
> **Asset mặc định**: `Assets/_Project/ScriptableObjects/Cars/DefaultVehicleData.asset`  
> **Script**: `Assets/_Project/Scripts/Vehicle/Data/VehicleData.cs`, `Assets/_Project/Scripts/Vehicle/Data/VehicleStats.cs`

---

## 1. Bảng Thông Số Mặc Định (`DefaultVehicleData` — `NS-01 Apex GT`)

| Nhóm | Thông số (`VehicleData`) | Giá trị mặc định | Đơn vị | Ý nghĩa thiết kế |
|---|---|---|---|---|
| Identity | `vehicleId` / `displayName` | `"ns01_apex_gt"` / `"NS-01 Apex GT"` | — | Định danh xe khởi đầu (Class C). |
| Speed | `maxSpeedKmh` | `240` | `km/h` | Tốc độ tối đa không Nitro (`66.67 m/s`). |
| Speed | `acceleration` | `22` | `m/s²` | Lực tăng tốc nền (đạt 0–100 km/h nhanh, phản hồi Arcade). |
| Speed | `braking` | `28` | `m/s²` | Lực phanh dừng khẩn cấp. |
| Speed | `reverseSpeedKmh` | `55` | `km/h` | Tốc độ lùi tối đa. |
| Speed | `deceleration` | `8` | `m/s²` | Giảm tốc tự nhiên khi thả ga. |
| Speed | `throttleResponse` | `8` | `1/s` | Tốc độ đáp ứng chân ga. |
| Handling | `handling` | `1.0` | hệ số | Độ linh hoạt quay đầu khi vào cua. |
| Handling | `steeringSensitivity` | `6.5` | `1/s` | Tốc độ bẻ góc vô-lăng. |
| Handling | `maxSteeringAngle` | `32` | `độ` | Góc lái tối đa ở tốc độ thấp. |
| Handling | `highSpeedSteeringAngle` | `11` | `độ` | Góc lái tối đa ở tốc độ tối đa. |
| Handling | `grip` | `1.0` | hệ số | Độ bám mặt đường. |
| Handling | `lateralStability` | `12` | `1/s` | Lực triệt tiêu trượt ngang mất kiểm soát. |
| Body | `mass` | `1350` | `kg` | Khối lượng `Rigidbody`. |
| Body | `linearDamping` / `angularDamping` | `0.08` / `2.5` | — | Cản khí động & giảm rung xoay. |
| Body | `centerOfMassOffset` | `(0, -0.35, 0.15)` | `m` | Hạ thấp trọng tâm chống lật khi cua. |
| Suspension | `suspensionDistance` / `wheelRadius` | `0.45` / `0.36` | `m` | Hành trình phuộc và bán kính bánh xe. |
| Suspension | `suspensionSpring` / `suspensionDamper` | `38000` / `4200` | `N/m`, `N·s/m` | Độ cứng lò xo và giảm chấn raycast. |

---

## 2. Khả Năng Mở Rộng Cho Class C / Class B / Class A

Để tạo thêm xe mới (Class B hoặc Class A):
1. Trong Project window: **`Create → NEXT SPEED → Vehicle → Vehicle Data`**.
2. Điều chỉnh thông số (ví dụ Class A tăng `maxSpeedKmh = 310`, `acceleration = 28`, `grip = 1.25`).
3. Nhân bản hoặc tạo Prefab Variant từ `PlayerVehicle.prefab` và kéo `VehicleData` mới vào trường `Vehicle Data` trên `VehicleController` mà **không cần viết lại dòng code điều khiển nào**.
4. `VehicleStats` đã chuẩn bị sẵn `SpeedMultiplier`, `AccelerationMultiplier`, `HandlingMultiplier`, `GripMultiplier` cho hệ thống Nitro và Garage Upgrade ở các PLAN sau.
