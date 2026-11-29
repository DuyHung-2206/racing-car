# NEXT SPEED — ĐẶC TẢ VẬT LÝ XE ARCADE (PLAN 03)

> **Mã tài liệu**: `PLAN_03_Vehicle_Physics`  
> **File chính**: `Assets/_Project/Scripts/Vehicle/Physics/WheelGroundCheck.cs`, `Assets/_Project/Scripts/Vehicle/Physics/VehiclePhysics.cs`

---

## 1. Hệ Thống Treo 4 Bánh (4-Wheel Raycast Suspension)

- **Bước thời gian cố định**: `Fixed Timestep = 0.01s` (`100 Hz`), `Rigidbody.interpolation = Interpolate`, `collisionDetectionMode = ContinuousDynamic`.
- **Chiếu tia Raycast**: Tại mỗi bánh (`FL`, `FR`, `RL`, `RR`), bắn tia từ `anchorPos + up * 0.05m` xuống theo `-transform.up` với chiều dài `suspensionDistance + wheelRadius + 0.05m` (`0.45 + 0.36 + 0.05 = 0.86m`), bỏ qua Trigger và layer `VehicleBody`.
- **Công thức lực nâng & giảm chấn**:
  - `compression = clamp((suspensionDistance + wheelRadius) - hitDistance, 0, suspensionDistance)`
  - `springForce = compression * suspensionSpring` (`38,000 N/m`)
  - `verticalVel = dot(rb.GetPointVelocity(anchorPos), transform.up)`
  - `damperForce = -verticalVel * suspensionDamper` (`4,200–4,600 N·s/m`)
  - `totalWheelForce = max(0, springForce + damperForce)` → áp dụng `rb.AddForceAtPosition(up * totalWheelForce, anchorPos, ForceMode.Force)`.
- **Cân bằng chống lật (Anti-Roll Bar & Upright Stabilization)**:
  - Cặp bánh trước `(0, 1)` và cặp sau `(2, 3)` chia sẻ lực chống nghiêng `antiRollForce = (normCompL - normCompR) * antiRollStiffness` (`14,000 N`).
  - Khi góc nghiêng thân xe vượt `uprightThresholdDeg` (`16°`), áp dụng mô-men hồi thẳng nhẹ quanh trục `transform.forward` để ngăn lật xe khi vào cua gắt hoặc qua dốc.

---

## 2. Tăng Tốc, Phanh, Lùi & Giới Hạn Tốc Độ

- **Hình chiếu mặt đường**: Vectơ tiến/ngang được chiếu lên pháp tuyến mặt đường trung bình (`Vector3.ProjectOnPlane(..., AverageGroundNormal)`) để leo dốc lên/xuống tự nhiên.
- **Tăng tốc (`Accelerate`)**: Dùng đường cong gia tốc Arcade `curveFactor = Lerp(1.35, 0.55, speedRatio)` nhân với `stats.Acceleration` (`22 m/s²`), giúp vọt nhanh từ 0–100 km/h và mượt dần khi tiệm cận `MaxSpeedMs` (`240 km/h = 66.67 m/s`).
- **Giới hạn tốc độ**: Khi `ForwardSpeedMs > MaxSpeedMs`, áp dụng lực hãm khí động học êm `-(ForwardSpeedMs - MaxSpeedMs) * 5f` (`ForceMode.Acceleration`) thay vì cắt vận tốc đột ngột.
- **Phanh & Lùi (`Brake` & `Reverse`)**:
  - Khi đang tiến (`ForwardSpeedMs > 1.0 m/s`), phanh luôn được ưu tiên hơn ga, giảm tốc ở mức `stats.Braking` (`28 m/s²`) có kẹp chống giật ngược trong 1 tick.
  - Khi xe dừng hoặc chạy chậm (`<= 1.0 m/s`) và giữ `S` (`> 0.12s`), chuyển sang trạng thái `Reversing` tối đa `ReverseSpeedKmh` (`55 km/h`).
- **Thả ga (`Coasting`)**: Giảm tốc tự nhiên theo `stats.Deceleration` (`8 m/s²`).

---

## 3. Đánh Lái Theo Tốc Độ & Độ Bám Đường (Steering & Lateral Grip)

- **Góc lái biến thiên theo tốc độ**: Nội suy tuyến tính từ `MaxSteeringAngle` (`32°`) ở tốc độ thấp xuống `HighSpeedSteeringAngle` (`11°`) ở tốc độ tối đa để tránh quay ngoắt ở `200+ km/h`.
- **Kiểm soát Yaw Arcade**: Tính tốc độ quay mục tiêu `targetYawRate = clamp((absSpeed / wheelbase) * sin(steerRad) * handling * dirSign, -maxYaw, maxYaw) * clamp01(absSpeed / 2.5f)`, rồi điều chỉnh `rb.angularVelocity` theo `transform.up` bằng `AddTorque(..., ForceMode.Acceleration)`. Khi thả `A/D`, `targetYawRate = 0` nên xe tự dập tắt xoay dư ngay lập tức.
- **Độ bám ngang (Lateral Grip)**: Triệt tiêu vận tốc trượt ngang (`lateralSpeed = dot(velocity, rightOnSlope)`) bằng lực `-rightOnSlope * lateralSpeed * LateralStability * Grip`, giữ xe ôm cua sắc bén theo đúng phong cách Arcade Racing.
- **Lực ép xuống (Downforce)**: Cộng thêm lực ép `downforceAcceleration * speedRatio²` giúp 4 bánh bám chắc khi lao qua đỉnh dốc.
