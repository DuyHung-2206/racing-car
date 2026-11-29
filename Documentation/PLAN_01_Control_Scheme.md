# NEXT SPEED — SƠ ĐỒ ĐIỀU KHIỂN & XỬ LÝ INPUT (PLAN 01)

> **Mã tài liệu**: `PLAN_01_Control_Scheme`  
> **Trạng thái**: Baseline Locked (PLAN 01)  
> **Công nghệ**: Unity Input System (`1.20.0`), Asset `NextSpeedControls.inputactions`.

---

## 1. Bảng Ánh Xạ Điều Khiển Mặc Định (PC Keyboard & Gamepad)

### 1.1. Action Map: `Driving` (Trong cuộc đua)

| Hành động (Action) | Keyboard Chính | Keyboard Phụ | Gamepad (Xbox / DualSense) | Loại thao tác | Ghi chú |
|---|---|---|---|---|---|
| **Tăng tốc (Accelerate)** | `W` | `Arrow Up` | `Right Trigger (RT / R2)` | Hold / Analog | Tín hiệu `[0..1]`. |
| **Phanh / Lùi (Brake/Reverse)** | `S` | `Arrow Down` | `Left Trigger (LT / L2)` | Hold / Analog | Phanh khi tiến `> 2 m/s`, giữ để lùi. |
| **Rẽ trái (Steer Left)** | `A` | `Arrow Left` | `Left Stick -X` | Hold / Analog | Tín hiệu `[-1..0]`. |
| **Rẽ phải (Steer Right)** | `D` | `Arrow Right` | `Left Stick +X` | Hold / Analog | Tín hiệu `[0..1]`. |
| **Drift** | `Space` | — | `B / Circle` hoặc `LB / L1` | Hold | Nhấn giữ kèm đánh lái khi `>= 80 km/h`. |
| **360 Spin** | Double-Tap `Space` | — | Double-Tap `B / Circle` | Double-Tap (`<= 0.30s`) | Kích hoạt khi `>= 90 km/h` hoặc đang `Airborne`. |
| **Nitro (Normal / Perfect)** | `Left Shift` | — | `A / Cross` hoặc `RB / R1` | Tap | Nhấn lần 1: Normal; Nhấn lại trong cửa sổ xanh: Perfect. |
| **Shockwave Nitro** | Double-Tap `Left Shift` | — | Double-Tap `A / Cross` | Double-Tap (`<= 0.35s`) | Chỉ kích hoạt khi thanh Nitro đạt `100%`. |
| **Tạm dừng (Pause)** | `Esc` | — | `Start / Options` | Tap | Chuyển sang `Paused` và đổi Action Map sang `UI`. |
| **Đổi góc Camera** *(Could-have)* | `C` | — | `Y / Triangle` | Tap | Chuyển Chase gần / Chase xa / Hood. |
| **Nhìn phía sau** *(Could-have)* | `V` | — | `Right Stick Click (R3)` | Hold | Xoay nhanh camera 180° ra sau. |

### 1.2. Action Map: `UI` (Menu, Pause, Results)
- **Điều hướng**: `Arrow Keys` / `WASD` / `D-Pad` / `Left Stick` / `Mouse Pointer`.
- **Xác nhận (Submit)**: `Enter` / `Space` / `Mouse Left Click` / `A (Cross)`.
- **Quay lại / Hủy (Cancel)**: `Esc` / `Backspace` / `B (Circle)`.

### 1.3. Action Map: `Garage` (Xem xe 3D)
- **Xoay camera quanh xe**: Kéo giữ chuột trái (`Mouse Delta`) hoặc `Right Stick` (`Xbox/PS`).
- **Zoom nhẹ** *(Should-have)*: `Mouse Scroll Wheel` hoặc `LT/RT`.
- **Chuyển xe trước/sau**: `A/D`, `Arrow Left/Right` hoặc `LB/RB`.

---

## 2. Cơ Chế Xử Lý Input Nâng Cao (Precision & Feel)

### 2.1. Ngưỡng Double-Tap & Input Buffering
- **Cửa sổ Double-Tap `360 Spin`**: Hai lần nhấn `Space` cách nhau **`<= 0.30s`**. Trong thời gian chờ tap thứ 2, lần tap đầu vẫn cho phép vào trạng thái chuẩn bị Drift mà không gây trễ cảm giác lái; nếu tap thứ 2 tới trong `0.30s`, `360 Spin` chiếm quyền ưu tiên.
- **Cửa sổ Double-Tap `Shockwave`**: Hai lần nhấn `Left Shift` cách nhau **`<= 0.35s`** khi bình Nitro ở mức `100%`.
  - *Tránh kích hoạt nhầm Perfect Nitro*: Khi bình ở `100%`, Perfect Window sẽ **không xuất hiện** trong `0.35s` đầu tiên ngay sau cú nhấn thứ nhất (hoặc chỉ kích hoạt Shockwave nếu tap thứ 2 xảy ra trong `0.35s`), đảm bảo người chơi double-tap nhanh luôn ra đúng **Shockwave** chứ không bị nhảy sang Normal/hủy Nitro.
- **Input Buffering (`0.12s`)**: Nếu người chơi nhấn `Left Shift` ngay trước khi thanh Nitro vừa chạm `15%` hoặc nhấn `Space` `0.10s` trước khi chạm đất, hệ thống lưu bộ đệm `0.12s` và kích hoạt ngay khi điều kiện hợp lệ.

### 2.2. Xử Lý Xung Đột Input Đồng Thời (Precedence Rules)
1. **Giữ đồng thời `W` (Ga) và `S` (Phanh)**:
   - **Phanh (`S`) luôn thắng Ga (`W`)** khi xe đang chạy tới (`> 2 m/s`) để đảm bảo an toàn vào cua; nếu vừa nhấn phanh vừa bật Nitro, **Phanh hủy Nitro ngay lập tức**.
2. **Giữ đồng thời `A` (Trái) và `D` (Phải)**:
   - Trên Keyboard, xử lý theo **Last Input Wins** hoặc triệt tiêu về `0` (mặc định Unity `1D Axis` trả về `0`; có thể ưu tiên phím bấm sau cùng để đảo hướng cua gắt mượt hơn).
3. **Đang Drift (`Space`) và nhấn Nitro (`Left Shift`)**:
   - **Nitro thắng Drift** (*Drift-Cancel Boost*): thoát Drift tức thì và dồn lực đẩy thẳng theo hướng mũi xe hiện tại.

### 2.3. Chuẩn Hóa Gamepad & Lọc Nhiễu (Deadzones & Sensitivity)
- **Analog Stick Deadzone**: Inner Deadzone `0.12`, Outer Deadzone `0.95` để loại bỏ hiện tượng trôi cần (stick drift).
- **Keyboard Steering Smoothing**: Vì phím `A/D` là tín hiệu số `0` hoặc `1`, `InputSystemReader` áp dụng tốc độ tăng/hồi giá trị lái mượt (`steerRiseRate = 7.5/s`, `steerReturnRate = 10.0/s`) để xe chuyển hướng mượt mà nhưng vẫn phản hồi dưới `~0.13s`.
- **Tùy biến độ nhạy (Settings)**: Người chơi có thể chỉnh thanh `Steering Sensitivity` (`0.6× – 1.4×`) và lưu vào `PlayerSaveData.settings`.

---

## 3. Khả Năng Mở Rộng & Rebinding

- Toàn bộ ánh xạ lưu trong `NextSpeedControls.inputactions`.
- Module `NextSpeed.Input` chỉ xuất `VehicleInputFrame` (gồm `float throttle`, `float brake`, `float steer`, `bool driftHeld`, `bool nitroPressed`, `bool shockwaveDoubleTap`, `bool spin360DoubleTap`).
- Việc hỗ trợ Rebind phím cho người chơi ở màn hình Settings (`CH-05`) chỉ cần gọi API `PerformInteractiveRebinding()` của Unity Input System và lưu chuỗi JSON overrides vào `PlayerSaveData` mà không cần sửa bất kỳ dòng code vật lý nào.
