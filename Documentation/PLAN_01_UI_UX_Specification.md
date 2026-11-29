# NEXT SPEED — ĐẶC TẢ GIAO DIỆN & TRẢI NGHIỆM NGƯỜI DÙNG / UI-UX (PLAN 01)

> **Mã tài liệu**: `PLAN_01_UI_UX_Specification`  
> **Trạng thái**: Baseline Locked (PLAN 01)  
> **Phong cách**: Futuristic Racing — Sắc nét, góc cạnh (chamfered/skewed panels), tương phản cao, tối giản chi tiết thừa để đọc nhanh ở tốc độ cao.

---

## 1. Ngôn Ngữ Thị Giác, Màu Sắc & Typography

### 1.1. Bảng Màu Chuẩn (High-Contrast Futuristic Palette)

| Vai trò | Tên màu | Mã Hex | Mục đích sử dụng |
|---|---|---|---|
| **Nền chính (Dark Surface)** | `Obsidian Navy` | `#0A0E17` (Opacity `85%–95%`) | Nền Panel Menu, Garage, Results đảm bảo độ tương phản > 10:1 với chữ trắng. |
| **Nền phụ / Thẻ** | `Carbon Slate` | `#161E2E` | Nền nút bấm, thẻ xe, hàng bảng xếp hạng. |
| **Màu nhấn thương hiệu** | `Neon Cyan` | `#00E5FF` | Viền active, điểm nhấn HUD, trạng thái **Perfect Nitro**. |
| **Nitro Thường** | `Electric Amber` | `#FF9E00` | Thanh tiến trình & glow khi kích hoạt **Normal Nitro**. |
| **Nitro Cực Đại** | `Hyper Magenta` | `#D500F9` | Trạng thái `100%` & **Shockwave Nitro**. |
| **Cảnh báo / Lỗi / Knockdown** | `Crimson Pulse` | `#FF2A55` | Cảnh báo va chạm, Knockdown, nút Exit/Hủy, chỉ số giảm. |
| **Thành công / Vượt / Hoàn thành** | `Volt Lime` | `#39FF14` | Tăng chỉ số nâng cấp, huy chương đạt chuẩn, `GO!`. |
| **Chữ chính / Số HUD** | `Pure Frost` | `#F4F7FA` | Tốc độ, đồng hồ, tiêu đề chính. |
| **Chữ phụ / Nhãn** | `Cool Steel` | `#8E9BB0` | Đơn vị `KM/H`, nhãn phụ, thông số mô tả. |

### 1.2. Typography (TextMeshPro)
- **Font Tiêu đề & Số tốc độ (Display / Tech)**: Kiểu chữ nghiêng hiện đại không chân, góc cạnh (ví dụ: *Orbitron* / *Rajdhani* / *Exo 2 Bold Italic* miễn phí bản quyền thương mại, kiểm tra license khi nạp asset ở PLAN 10).
- **Font Nội dung & Mô tả (Body / UI)**: Dễ đọc ở kích thước nhỏ (`Rajdhani Medium` / `Inter`).
- **Quy tắc Bắt buộc cho Số HUD**: Đồng hồ tốc độ (`248`) và Race Timer (`01:42.58`) **phải dùng Monospace / Tabular Numerals** (`<mspace=...>` hoặc font tabular) để các con số không bị rung ngang khi nhảy từng mili-giây.

### 1.3. Responsive Canvas & Safe Area
- **Canvas Scaler**: `Scale With Screen Size`, Reference Resolution **`1920 × 1080`**, `Screen Match Mode = Match Width or Height` (`0.5`).
- **Hỗ trợ tỷ lệ màn hình**: Thiết kế neo góc (Anchors) chuẩn cho `16:9` (`1280×720`, `1920×1080`, `2560×1440`, `3840×2160`) và giữ khoảng lề an toàn `Safe Margin >= 48px` cho màn hình siêu rộng `21:9` để HUD không trôi ra sát mép mắt người chơi.

---

## 2. Thiết Kế Chi Tiết Từng Màn Hình

### 2.1. Main Menu (`MainMenu.unity`)
- **Bố cục**: Nền là cảnh 3D showroom/đường đua tối nhẹ có chiếc xe hiện tại đang đỗ dưới ánh đèn neon; cụm điều hướng đặt gọn bên trái để nhường 65% không gian bên phải tôn vinh chiếc xe.
```text
+-----------------------------------------------------------------------+
|  [LOGO: NEXT SPEED]                             [LVL 3]  [CR: 2,500]  |
|                                                                       |
|  > [ PLAY ]         (Nổi bật nhất - Quick Race / Time Trial)          |
|    [ CAREER ]       (Chuỗi giải đấu theo chương)                      |
|    [ GARAGE ]       (Xem xe, sơn, nâng cấp - Hiển thị xe đang chọn)   |
|    [ SETTINGS ]     (Audio, Graphics, Controls)                       |
|    [ EXIT ]         (Thoát ứng dụng)                                  |
|                                                                       |
|                                       [3D Showcase Xe Hiện Tại]       |
|                                       NS-01 Apex GT  |  CLASS C       |
+-----------------------------------------------------------------------+
```
- **Quy tắc UX**: Từ lúc mở game tới khi bấm bắt đầu đua Quick Race tối đa **`<= 3` cú nhấp chuột** (`Play → Chọn Track/Xác nhận → Race`).

### 2.2. Race HUD (`Race_City.unity` & mọi Race Scene)
- **Nguyên tắc phân vùng thị giác (Peripheral Zoning)**: Khu vực trung tâm màn hình (`60%` diện tích giữa) luôn thông thoáng để nhìn đường đua; mọi thông số cố định bám 4 góc/mép; các Callout Stunt xuất hiện thoáng qua ở 1/3 trên màn hình và tự mờ sau `1.2s–1.5s`.

```text
+-----------------------------------------------------------------------+
| [POS: 1 / 4]    [LAP 2 / 2]                  [TIME: 01:14.82]         |
| [CHECKPOINT 5/12]                            [BEST: 00:36.10]         |
|                                                                       |
|                  (Vùng Callout Động: Priority Queue)                  |
|            << PERFECT NITRO! / SHOCKWAVE! / BARREL ROLL x1 >>         |
|            << KNOCKDOWN! +30 NITRO  |  DRIFTING: +185m (+24) >>       |
|                                                                       |
|                                                                       |
| [NITRO METER] (Thanh ngang/vòng cung: Amber / Cyan Window / Magenta)  |
|  [======|===BLUE===|====] 84%                [  268  ] KM/H           |
|                                              [GEAR/RPM BAR]           |
+-----------------------------------------------------------------------+
```

- **Danh sách đầy đủ thành phần bắt buộc của Race HUD**:
  1. **Speedometer**: Số lớn (`KM/H`) + vạch vòng tua/tốc độ phản ứng theo tầng Nitro.
  2. **Nitro Meter**: Thanh năng lượng `0–100%` hiển thị trực quan **vùng cửa sổ xanh Perfect Window** (`18` đơn vị) khi đang đốt Normal Nitro, và đổi rực tím (`#D500F9`) khi đạt `100%` sẵn sàng Shockwave.
  3. **Position**: Thứ hạng nổi bật (`1 / 4` hoặc `2 / 8`).
  4. **Race Timer**: Tổng thời gian đua + thời gian vòng hiện tại (`MM:SS.ms`).
  5. **Checkpoint**: Tiến độ chặng (`CP 5/12`) và nháy báo nhẹ khi qua mỗi cổng Checkpoint (hoặc cảnh báo `"WRONG WAY!"` nếu đi ngược hướng Spline quá `1.5s`).
  6. **Drift Feedback**: Khi đang Drift, hiện góc/quãng đường trượt + lượng Nitro đang nạp cộng dồn.
  7. **Perfect Nitro / Shockwave / Barrel Roll / Knockdown**: Các banner/callout động có màu đặc trưng (`#00E5FF`, `#D500F9`, `#39FF14`, `#FF2A55`), xếp hàng theo độ ưu tiên để không đè chữ lên nhau.

### 2.3. Garage (`Garage.unity`)
- **Bố cục**: Chiếc xe 3D nằm giữa sân khấu xoay được 360°; thanh chọn xe nằm dưới cùng; bảng chỉ số & nâng cấp nằm bên phải.
```text
+-----------------------------------------------------------------------+
| [< BACK]   GARAGE                           [LVL 3]  [CR: 2,500]      |
|                                                                       |
|  [Xoay Xe 360° bằng Chuột/Stick]         +-------------------------+  |
|                                          | NS-01 APEX GT [CLASS C] |  |
|                                          | Top Speed   [=====-] 240|  |
|                                          | Accel       [====--] 3.4|  |
|          (3D CAR SHOWCASE)               | Handling    [====--] 78 |  |
|                                          | Nitro       [===---] 65 |  |
|                                          +-------------------------+  |
|                                          | MÀU SƠN: [●][●][●][●]   |  |
|                                          | NÂNG CẤP (1..5):        |  |
|                                          | [+ Top Speed]   500 CR  |  |
|                                          | [+ Accel]       500 CR  |  |
|                                          | [+ Handling]    500 CR  |  |
|                                          | [+ Nitro]       500 CR  |  |
|                                          +-------------------------+  |
| [CAR 1: UNLOCKED] [CAR 2: UNLOCKED] [CAR 3: LOCKED 4,000 CR]  [SELECT]|
+-----------------------------------------------------------------------+
```
- **Chức năng đầy đủ**: Xem xe 3D, Xoay xe tự do, Chọn xe (hoặc Mua mở khóa nếu đủ Credits), Chỉ số xe (hiển thị cả phần tăng thêm màu xanh lá khi di chuột vào nút nâng cấp), Đổi màu sơn từ `PaintPresets`, Nâng cấp 4 chỉ số, Hiển thị tiền (Credits) & trạng thái xe đã mở khóa/chưa mở khóa.

### 2.4. Race Results (Màn hình Kết quả sau cuộc đua)
```text
+-----------------------------------------------------------------------+
|                       RACE COMPLETE — 1ST PLACE                       |
|                                                                       |
|  BẢNG XẾP HẠNG                  |  PHẦN THƯỞNG & THÀNH TÍCH           |
|  1. YOU (NS-01)    01:54.12     |  Base Reward:      +1,200 CR        |
|  2. AI_Viper       01:56.80     |  Stunt/KD Bonus:     +320 CR        |
|  3. AI_Nova        01:59.05     |  TOTAL CREDITS:    +1,520 CR        |
|  4. AI_Kestrel     02:03.41     |  EXP EARNED:       +450 EXP        |
|                                 |  [====EXP BAR====] LVL 3 -> LVL 4   |
|                                                                       |
|             [ CHƠI LẠI (REPLAY) ]      [ TRỞ VỀ GARAGE ]              |
+-----------------------------------------------------------------------+
```

### 2.5. Pause Overlay & Settings Overlay
- **Pause (`Esc`)**: Lớp phủ làm mờ nền (`Background Blur / Dim 75%`), 3 nút lớn: `Resume`, `Restart Race`, `Settings`, `Exit to Menu/Garage`.
- **Settings**: 3 tab gọn (`Audio`: Master/Music/SFX sliders; `Graphics`: Resolution, Fullscreen, Quality Low/Med/High, VSync; `Controls`: Steering Sensitivity + sơ đồ phím trực quan).

---

## 3. Quy Tắc Chuyển Động UI (UI Animation & Polish)

| Thành phần | Thời lượng | Easing | Hành vi |
|---|---|---|---|
| **Mở/Đóng Panel Menu** | `0.22s` | `OutCubic` | Trượt ngang `40px` + Fade Alpha `0 → 1`. |
| **Hover / Focus Nút** | `0.10s` | `OutQuad` | Phóng nhẹ `1.04×`, viền sáng chuyển `#00E5FF`. |
| **Stunt / Knockdown Callout** | `0.15s` vào / `0.25s` ra | `OutBack` | Pop-in `0.8 → 1.0`, giữ `1.0s`, mờ dần lên trên. |
| **Cộng số Credits / EXP (Results)** | `0.80s` | `OutCubic` | Số chạy đếm tăng dần (Count-up) kèm thanh EXP trượt mượt. |

*Lưu ý hiệu năng*: Toàn bộ animation UI dùng Tween nhẹ không tạo rác bộ nhớ (hoặc coroutine tái sử dụng biến, không `new WaitForSeconds` trong vòng lặp).
