# NEXT SPEED — HỆ THỐNG ĐIỀU KHIỂN XE (PLAN 03)

> **Mã tài liệu**: `PLAN_03_Vehicle_Controls`  
> **File chính**: `Assets/_Project/Scripts/Vehicle/Input/VehicleInputHandler.cs`, `Assets/_Project/Settings/Input/NextSpeed_InputActions.inputactions`

---

## 1. Sơ Đồ Phím Điều Khiển Trong PLAN 03

| Phím | Action (`Player` Map) | Chức năng trong PLAN 03 |
|---|---|---|
| `W` / `Arrow Up` | `Accelerate` | Tăng tốc tiến tới `MaxSpeedKmh` |
| `S` / `Arrow Down` | `Brake` | Phanh khi đang tiến (`> 1 m/s`); giữ để lùi (`<= 55 km/h`) |
| `A` / `Arrow Left` | `Steering` (`-`) | Rẽ trái |
| `D` / `Arrow Right` | `Steering` (`+`) | Rẽ phải |
| `Esc` | `Pause` | Gọi `ApplicationManager.Instance?.HandleEscapeRequest()` (khi chạy từ `00_Bootstrap`) |
| `F3` | *(Debug HUD)* | Bật/tắt bảng `VehicleDebugHUD` trong `99_Test_Vehicle` |

> *Ghi chú*: `Space` (Drift) và `Left Shift` (Nitro) đã có sẵn trong `NextSpeed_InputActions.inputactions` từ PLAN 02 nhưng **chưa kết nối** vào xe trong PLAN 03 theo đúng giới hạn phạm vi.

---

## 2. Cơ Chế Tái Sử Dụng Input System (Không Tạo Trùng Lặp)

1. Khi game khởi chạy chuẩn từ `00_Bootstrap.unity`, `VehicleInputHandler` đọc trực tiếp từ `InputManager.Instance` (tôn trọng cơ chế cô lập `Player` vs `UI`).
2. Khi người phát triển nhấn **Play trực tiếp tại `99_Test_Vehicle.unity`** (không qua `Bootstrap`), `VehicleInputHandler` tự tạo bản sao runtime (`Instantiate`) của `NextSpeed_InputActions.inputactions` để bật Action Map `Player`, tránh làm bẩn file asset gốc và không tạo thêm file `.inputactions` thứ hai.
3. Cung cấp `SetManualInputOverride(throttle, brake, steer)` phục vụ kiểm thử tự động trong `Plan03VehiclePlayModeTests`.
