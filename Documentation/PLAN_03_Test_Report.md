# NEXT SPEED — BÁO CÁO KIỂM THỬ PLAN 03 (TEST REPORT)

> **Mã tài liệu**: `PLAN_03_Test_Report`  
> **Cập nhật**: 2026-11-29  
> **Trạng thái kiểm thử**: `PHASE 03.1 PASS | PHASES 03.2–03.7 CODE & TESTS READY — AWAITING UNITY EDITOR EXECUTION`  
> **Giới hạn hiện tại**: Unity Editor (`PID 11604`) đang mở giữ `Temp/UnityLockfile`, nên trợ lý chưa thể chạy `-batchmode` để biên dịch lại các file mới tạo lúc 15:33–15:35, sinh Test Track mới và chạy tự động Test Runner cho PlayMode tests.

---

## 1. Các Hạng Mục Đã Kiểm Chứng Thực Tế

| STT | Hạng mục | Phương pháp | Kết quả |
|---|---|---|---|
| 1 | Phase 03.1 (`NextSpeed.Vehicle.dll`, `DefaultVehicleData.asset`, `PlayerVehicle.prefab`, `FixedTimestep=0.010s`) | Kiểm tra `Library/ScriptAssemblies/`, file `.asset`/`.prefab` & `Logs/Editor.log` | **PASS** |
| 2 | Cấu trúc Assembly `.asmdef` (7 assemblies không phụ thuộc vòng tròn) | PowerShell `ConvertFrom-Json` & kiểm tra DAG | **PASS** |
| 3 | Kiểm tra tồn tại đầy đủ script Phase 03.2–03.7 & PlayMode tests | Kiểm tra tệp thực tế trên đĩa | **PASS** |

---

## 2. Các Hạng Mục Chờ Thực Thi Trong Unity Editor (Phases 03.2–03.7)

| STT | Hạng mục kiểm thử (Theo Section 12) | Bộ kiểm thử / Cách kiểm tra | Trạng thái |
|---|---|---|---|
| 1 | Biên dịch sạch `VehicleInputHandler`, `WheelGroundCheck`, `VehiclePhysics`, `VehicleVisuals`, `VehicleTestCamera`, `VehicleDebugHUD`, `Plan03VehiclePlayModeTests` | Focus cửa sổ Unity Editor → Console 0 Errors | **PENDING** |
| 2 | Sinh Prefab nâng cấp (gỡ `TemporaryStaticSupportCollider`) & Test Track hoàn chỉnh trong `99_Test_Vehicle.unity` | Menu `NEXT SPEED → PLAN 03 → Build Complete Vehicle & Test Track (All Phases)` | **PENDING** |
| 3 | Xe xuất hiện đúng vị trí, đứng ổn định trên Raycast Suspension | PlayMode Test `Vehicle_StaysStableOnFlatGround_WithRaycastSuspension` + Play Mode | **PENDING** |
| 4 | Tăng tốc `W`, đạt giới hạn `240 km/h`, không vọt quá mức | PlayMode Test `Vehicle_AcceleratesAndRespectsMaxSpeed` + Play Mode | **PENDING** |
| 5 | Phanh `S`, dừng và chuyển sang lùi `<= 55 km/h` | PlayMode Test `Vehicle_BrakesToStop_AndEntersReverse` + Play Mode | **PENDING** |
| 6 | Đánh lái trái/phải, bám đường, không trượt/lật bất thường | PlayMode Test `Vehicle_SteersLeftAndRight_AndMaintainsLateralStability` + Cua Phải/Trái/Slalom | **PENDING** |
| 7 | 4 bánh xe quay, 2 bánh trước xoay hướng lái, nhún phuộc, đèn phanh sáng | PlayMode Test `VehicleVisuals_SpinsWheelsAndSteersFrontWheels` + quan sát Scene/Game | **PENDING** |
| 8 | Input System (`W/S/A/D`, `Arrows`) & `VehicleDebugHUD` bật/tắt bằng `F3` | Play trực tiếp `99_Test_Vehicle.unity` & chạy thử từ `00_Bootstrap.unity` | **PENDING** |
| 9 | Chạy lại scene nhiều lần không lỗi Console / `NullReferenceException` | Stop & Play lại 3 lần liên tiếp trong `99_Test_Vehicle.unity` | **PENDING** |

---

## 3. Hướng Dẫn Chạy & Kiểm Thử Từng Bước Trong Unity Editor

1. **Refresh & Biên dịch**: Nhấp vào cửa sổ **Unity Editor** để Unity biên dịch các script mới tạo. Kiểm tra **Console** bảo đảm **0 Errors**.
2. **Sinh Xe Hoàn Chỉnh & Đường Thử**: Chọn menu:
   **`NEXT SPEED → PLAN 03 → Build Complete Vehicle & Test Track (All Phases)`**
3. **Chạy Test Tự Động (`Test Runner`)**:
   - Mở **`Window → General → Test Runner`**.
   - Tab **EditMode** → **Run All** (`Plan02CoreTests`, `Plan03FoundationTests`).
   - Tab **PlayMode** → **Run All** (5 bài test trong `Plan03VehiclePlayModeTests`).
4. **Kiểm Tra Trực Tiếp Trên Đường Thử (`99_Test_Vehicle.unity`)**:
   - Mở `Assets/_Project/Scenes/99_Test_Vehicle.unity` và nhấn **Play**:
   - Nhấn `W`: xe vọt mượt lên tối đa `240 km/h`, 4 bánh quay, thân xe hơi ngửa nhẹ.
   - Nhấn `S` tại vùng phanh cam: đèn phanh sáng rực, xe giảm tốc dừng lại và giữ `S` để lùi tới `~55 km/h`.
   - Ôm cua Phải, qua Cầu Dốc Lên/Xuống (xem bánh nhún theo phuộc), đánh lái qua Cọc Slalom và cua Trái về lại vạch xuất phát.
   - Nhấn `F3` hoặc nút **`HIDE/SHOW DEBUG (F3)`** kiểm tra bảng telemetry bật/tắt mượt mà.
