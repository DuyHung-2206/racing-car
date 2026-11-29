# NEXT SPEED — TỔNG QUAN VEHICLE CONTROLLER & ARCADE PHYSICS (PLAN 03)

> **Mã tài liệu**: `PLAN_03_Vehicle_Overview`  
> **Cập nhật**: 2026-11-29  
> **Trạng thái**: `IMPLEMENTED (Phases 03.1–03.7) — AWAITING UNITY EDITOR VERIFICATION`

---

## 1. Mục Tiêu Sản Phẩm Của PLAN 03

Xây dựng hoàn chỉnh chiếc xe đua Player đầu tiên của **NEXT SPEED** theo phong cách **3D Arcade Racing**:
- Tăng tốc nhanh, phản hồi nhạy theo đường cong mô-men xoắn Arcade.
- Đánh lái nhạy, tự giảm góc lái tối đa ở tốc độ cao (`32° → 11°`) giúp vào cua ổn định không văng đuôi mất kiểm soát.
- Hệ thống treo **4-Wheel Raycast Suspension** tách biệt hoàn toàn khỏi lưới hình ảnh (`Visuals`).
- Bánh xe xoay theo vận tốc, đánh lái hai bánh trước, nhún theo hệ thống treo, nghiêng/chúi thân xe và đèn phanh phát sáng trực quan.
- Đường thử khép kín `99_Test_Vehicle.unity` gồm đường thẳng tăng tốc, vùng phanh, cua phải, cua trái, cầu dốc lên/xuống và bảng debug `VehicleDebugHUD` bật/tắt bằng phím `F3`.

---

## 2. Trạng Thái 7 Giai Đoạn Của PLAN 03

| Phase | Nội dung | Trạng thái |
|---|---|---|
| **03.1** | Vehicle Foundation (`VehicleData`, `VehicleStats`, `VehicleController`, `PlayerVehicle.prefab`) | **PASS** (Đã kiểm chứng DLL & asset trong Unity Editor) |
| **03.2** | Vehicle Physics (`WheelGroundCheck`, `VehiclePhysics`, 4-Wheel Raycast Suspension, Anti-Roll, Lateral Grip) | `IMPLEMENTED — Awaiting Editor Refresh & PlayTest` |
| **03.3** | Acceleration & Braking (Tăng tốc, phanh ưu tiên, lùi xe, giới hạn tốc độ, coasting) | `IMPLEMENTED — Awaiting Editor Refresh & PlayTest` |
| **03.4** | Steering & Handling (Đánh lái theo tốc độ, yaw damping, ổn định ngang) | `IMPLEMENTED — Awaiting Editor Refresh & PlayTest` |
| **03.5** | Wheel & Vehicle Visuals (`VehicleVisuals` quay bánh, đánh lái, nhún phuộc, body roll/pitch, đèn phanh) | `IMPLEMENTED — Awaiting Editor Refresh & PlayTest` |
| **03.6** | Test Track (`99_Test_Vehicle.unity` hoàn chỉnh + `VehicleTestCamera` + `VehicleDebugHUD`) | `CODE READY — Awaiting 1-Click Menu Run` |
| **03.7** | Integration & Testing (`Plan03FoundationTests` EditMode + `Plan03VehiclePlayModeTests` PlayMode) | `TESTS READY — Awaiting Test Runner Execution` |

---

## 3. Ranh Giới Phạm Vi Tuyệt Đối

Không triển khai trong PLAN 03: Nitro, Perfect Nitro, Shockwave, Drift System, Barrel Roll, 360 Spin, Ramp Jump stunts, Knockdown, AI Opponents, Checkpoint System, Race Manager, Garage, Car Unlock/Upgrade, Multiplayer.
