# NEXT SPEED — PHẠM VI TÍNH NĂNG & MỤC TIÊU SẢN PHẨM (PLAN 01)

> **Mã tài liệu**: `PLAN_01_Feature_Scope`  
> **Trạng thái**: Baseline Locked (PLAN 01)  
> **Mục đích**: Phân loại ưu tiên tính năng theo mô hình MoSCoW và tách bạch rõ mục tiêu Bản đầu tiên (Vertical Slice) với Bản hoàn thiện (Full Game).

---

## 1. Phân Loại Tính Năng Theo MoSCoW

### 1.1. Must-Have (Bắt buộc phải có — Không có thì game chưa đạt chuẩn NEXT SPEED)

| Mã | Nhóm | Tính năng | Mô tả ngắn gọn | Giai đoạn |
|---|---|---|---|---|
| `MH-01` | Core | Kiến trúc Modular 18 hệ thống | Tách module bằng `.asmdef`, Service Registry, Event Bus, không God Object. | PLAN 02 |
| `MH-02` | Vehicle | Arcade Vehicle Controller | Tăng tốc, phanh/lùi, đánh lái theo tốc độ, 4-Wheel Raycast Suspension, bám đường. | PLAN 03 |
| `MH-03` | Camera | Third-person Chase Camera | Cinemachine 3.x bám xe mượt, dynamic FOV theo tốc độ/Nitro, rung nhẹ khi va chạm. | PLAN 04 |
| `MH-04` | Nitro | Hệ thống Nitro 3 tầng | Thanh Nitro `0–100`, **Normal**, **Perfect Nitro** (cửa sổ xanh), **Shockwave Nitro** (100% + double-tap). | PLAN 05 |
| `MH-05` | Drift | Hệ thống Drift Arcade | Vào drift bằng `Space` + lái, duy trì góc trượt `15°–45°`, khói lốp, vệt bánh, nạp Nitro. | PLAN 05 |
| `MH-06` | Airborne | Hệ thống Nhảy dốc & Stunt | **Ramp Jump**, **Barrel Roll**, **360 Spin**, chỉnh tư thế trên không, phân loại Landing, thưởng Nitro. | PLAN 06 |
| `MH-07` | Collision | Va chạm & Knockdown | Va chạm tường mượt/mạnh, va chạm xe, cơ chế **Knockdown** và **Respawn** về spline. | PLAN 03–06 |
| `MH-08` | Track | Đường đua & Checkpoint | Đường đua dựa trên `Unity.Splines`, hệ thống Checkpoint thứ tự, dốc nhảy, mặt đường. | PLAN 07 |
| `MH-09` | AI | Đối thủ AI | Xe AI dùng chung physics stack qua `IVehicleInput`, bám spline, giữ tốc độ, vượt xe, xử lý kẹt. | PLAN 08 |
| `MH-10` | Race | Vòng đời cuộc đua | `Initialization → Countdown → Racing → Finished → Results`, đếm vòng, xếp hạng real-time. | PLAN 09 |
| `MH-11` | UI/UX | Main Menu, Race HUD, Results, Pause | Giao diện Futuristic Racing: Speedometer, Nitro, Position, Timer, thông báo stunt, màn hình kết quả. | PLAN 10 |
| `MH-12` | Garage | Garage 3D & Chọn xe | Xem xe 3D, xoay camera quanh xe, chọn xe, xem chỉ số xe. | PLAN 11 |
| `MH-13` | Meta | Progression & Save JSON | Tính Credits/EXP, mở khóa xe, nâng cấp chỉ số, lưu JSON an toàn có file backup. | PLAN 12 |
| `MH-14` | Build | Đóng gói Windows PC | Build x64 ổn định 60 FPS+, hỗ trợ Keyboard đầy đủ và Gamepad cơ bản. | PLAN 15 |

### 1.2. Should-Have (Nên có — Hoàn thiện chất lượng thương mại của Full Game)

| Mã | Nhóm | Tính năng | Mô tả ngắn gọn | Giai đoạn |
|---|---|---|---|---|
| `SH-01` | Mode | Chế độ Career | Chuỗi giải đấu phân hạng, mục tiêu phụ nhận sao/thưởng mở khóa nội dung. | PLAN 12 |
| `SH-02` | Mode | Chế độ Time Trial | Đua tính giờ solo, lưu thành tích cá nhân tốt nhất (Best Lap / Best Total) theo từng đường đua. | PLAN 09–12 |
| `SH-03` | Garage | Sơn xe & Nâng cấp chi tiết | Đổi màu sơn preset, nâng cấp 4 hạng mục (`Top Speed`, `Accel`, `Handling`, `Nitro`). | PLAN 11–12 |
| `SH-04` | Audio | Âm thanh đa lớp hoàn chỉnh | Âm thanh động cơ biến thiên theo RPM/Nitro, SFX Drift/Va chạm/Knockdown, nhạc nền thích ứng. | PLAN 13 |
| `SH-05` | VFX | Hiệu ứng URP & Shader Graph | Speed lines toàn màn hình, sóng xung kích Shockwave, tia lửa va chạm, vật liệu phát sáng Futuristic. | PLAN 13 |
| `SH-06` | Input | Hỗ trợ Gamepad hoàn chỉnh + Settings | Tùy chỉnh âm lượng, đồ họa (Low/Medium/High), độ nhạy lái, hỗ trợ đầy đủ tay cầm Xbox/DualSense. | PLAN 10–14 |
| `SH-07` | Content | Mở rộng lên 8–12 xe & 3–5 đường đua | Đa dạng hóa chỉ số Class C/B/A/S và môi trường đường đua (Thành phố đêm, Cảng công nghiệp, Đèo núi...). | PLAN 07–14 |

### 1.3. Could-Have (Có thể bổ sung nếu tiến độ & hiệu năng cho phép)

| Mã | Nhóm | Tính năng | Mô tả ngắn gọn | Ghi chú |
|---|---|---|---|---|
| `CH-01` | Mode | Chế độ Elimination | Loại xe đứng cuối theo chu kỳ thời gian thông qua `IRaceModeRule`. | Mở rộng sau các mode chính. |
| `CH-02` | Camera | Chuyển góc nhìn Camera (`C`) & Nhìn sau (`V`) | Cho phép chuyển Chase gần/xa/Hood cam và nhìn gương chiếu hậu nhanh. | Không ảnh hưởng core physics. |
| `CH-03` | Track | Bình Nitro trên đường đua | Nhặt bình Nitro vàng (`+25%`) / xanh (`+50%`) đặt trên làn rủi ro cao. | Tăng lựa chọn chiến thuật làn chạy. |
| `CH-04` | HUD | Minimap thu nhỏ & Cảnh báo đối thủ gần | Hiển thị đường spline thu nhỏ hoặc mũi tên báo xe phía sau sắp vượt/húc. | Ưu tiên giữ HUD sạch sẽ. |
| `CH-05` | Input | Rebind phím tùy chọn | Cho phép người chơi đổi phím điều khiển trong màn hình Settings. | Kiến trúc Input System hỗ trợ sẵn. |

### 1.4. Won't-Have (Ngoài phạm vi v1.0 — Không triển khai)

- **Multiplayer Online / PvP / Leaderboard máy chủ từ xa**: Nằm ngoài phạm vi dự án ban đầu.
- **Hệ thống phá hủy khung xe biến dạng mesh thời gian thực (Soft-body damage)**: Chỉ dùng VFX tia lửa, rung camera và trạng thái Wreck/Respawn để đảm bảo cảm giác Arcade và hiệu năng.
- **Tùy chỉnh thông số cơ khí chuyên sâu (Gear ratio, camber, áp suất lốp)**: Đi ngược triết lý Arcade dễ tiếp cận.
- **Hỗ trợ Mobile / Console / VR**: Nền tảng duy nhất là PC Windows.

---

## 2. So Sánh Mục Tiêu Bản Đầu Tiên vs. Bản Hoàn Thiện

| Hạng mục | Bản Đầu Tiên (First Playable / Vertical Slice — hết PLAN 10) | Bản Hoàn Thiện (Full Game — hết PLAN 15) |
|---|---|---|
| **Xe người chơi** | 1 xe chuẩn (`NS-01 Apex GT`, Class C) | 8–12 xe (Class C, B, A, S) với thông số `CarConfig` riêng biệt |
| **Đối thủ AI** | 3 xe AI trên đường đua | 5–7 xe AI mỗi cuộc đua, 3 mức độ khó (`Easy`, `Medium`, `Hard`) |
| **Đường đua** | 1 đường đua hoàn chỉnh (`Race_City.unity` — *Neo Harbor Circuit*) | 3–5 đường đua hoàn chỉnh với địa hình, dốc và nhánh đường khác nhau |
| **Cơ chế lái & Stunt** | Nitro (Normal/Perfect/Shockwave), Drift, Ramp Jump, Barrel Roll, 360 Spin, Knockdown | Toàn bộ cơ chế được tinh chỉnh cân bằng theo từng hạng xe & nâng cấp |
| **Chế độ chơi** | Quick Race (1–3 vòng) | Career, Quick Race, Time Trial (+ kiến trúc sẵn sàng cho Elimination) |
| **Garage & Meta** | Chưa yêu cầu Garage đầy đủ (chọn nhanh vào đua) | Garage 3D xoay xe, chọn xe, đổi màu sơn, nâng cấp 4 chỉ số, Credits & EXP |
| **Lưu dữ liệu** | Chưa lưu dài hạn hoặc lưu tối thiểu | `PlayerSaveData` JSON hoàn chỉnh (xe mở khóa, cấp nâng cấp, Career, Best Time, Settings) |
| **Giao diện (UI)** | Main Menu cơ bản, Race HUD đầy đủ, Race Results, Pause | Full Futuristic UI suite, Garage UI, Career Map/List, Settings chi tiết |
| **Audio & VFX** | Hiệu ứng cốt lõi để chơi rõ ràng | Bộ Audio đa lớp & VFX Shader Graph hoàn chỉnh, tối ưu hóa 60–120 FPS |

---

## 3. Phạm Vi Riêng Của PLAN 01

### 3.1. Trong phạm vi PLAN 01 (Deliverables bắt buộc)
- Hoàn thiện 18 tài liệu thiết kế, kiến trúc, quy chuẩn, đặc tả gameplay, UI/UX, roadmap và rà soát trong thư mục `Documentation/`.
- Thống nhất toàn bộ thông số kỹ thuật chuẩn (Single Source of Truth) cho các PLAN 02–15.

### 3.2. Ngoài phạm vi PLAN 01 (Nghiêm cấm thực hiện lúc này)
- Tạo file mã nguồn `.cs` bất kỳ (kể cả script rỗng).
- Tạo thư mục `Assets/_Project/`, scene `.unity`, prefab `.prefab`, hoặc asset đồ họa/âm thanh.
- Cài đặt package mới (`Cinemachine`, `Splines`), sửa `ProjectSettings` hoặc khởi tạo Git repo (thuộc **PLAN 02**).
- Tự ý chuyển sang triển khai **PLAN 02**.
