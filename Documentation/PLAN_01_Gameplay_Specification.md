# NEXT SPEED — ĐẶC TẢ GAMEPLAY CHI TIẾT (PLAN 01)

> **Mã tài liệu**: `PLAN_01_Gameplay_Specification`  
> **Trạng thái**: Baseline Locked (PLAN 01)  
> **Xe chuẩn tham chiếu (Starter Baseline)**: `NS-01 Apex GT` (Class C) — Khối lượng `1,350 kg`, Trọng tâm `(0, -0.35, 0.15) m`, Base Top Speed `240 km/h` (`66.67 m/s`).  
> **Lưu ý cấu trúc**: Mỗi cơ chế đều quy định đủ 6 mục bắt buộc: *Mục đích, Điều kiện kích hoạt, Luồng xử lý, Điều kiện kết thúc, Phản hồi hình ảnh & âm thanh, Tiêu chí kiểm thử*.

---

## A. VEHICLE CONTROL (HỆ THỐNG ĐIỀU KHIỂN & VẬT LÝ XE)

### A.1. Tăng tốc & Giới hạn tốc độ (Acceleration & Top Speed Limit)
1. **Mục đích**: Tạo cảm giác bứt tốc Arcade nhạy bén ngay khi nhấn ga và kiểm soát trần tốc độ chính xác theo `CarConfig` + tầng Nitro.
2. **Điều kiện kích hoạt**: Xe đang ở trạng thái `Racing`, không bị `Wrecked`, có tối thiểu 1 bánh chạm đất (`groundedWheels >= 1`), và người chơi/AI giữ phím ga (`Throttle > 0`).
3. **Luồng xử lý**:
   - Tính tốc độ tối đa mục tiêu: `targetMaxSpeed = baseTopSpeed * nitroSpeedMultiplier * surfaceModifier * upgradeMultiplier`.
   - Đọc `accelerationCurve.Evaluate(currentSpeed / targetMaxSpeed)` để tính lực đẩy dọc theo hướng tiến chiếu lên mặt phẳng đường (`projectedForward`).
   - Áp dụng lực lên `Rigidbody` trong `FixedUpdate` (`100 Hz`); với xe chuẩn `NS-01 Apex GT`, đường cong gia tốc cho phép đạt `0 → 100 km/h` trong `3.4s`.
   - Nếu `currentForwardSpeed > targetMaxSpeed`: ngừng cộng lực đẩy và áp dụng lực hãm khí động học êm (`smoothSpeedCapDrag`) để tốc độ giảm dần về `targetMaxSpeed` mà không giật khựng.
4. **Điều kiện kết thúc**: Người chơi nhả ga (`Throttle == 0`), nhấn phanh, xe mất toàn bộ tiếp xúc mặt đất (`Airborne`) hoặc chuyển sang trạng thái `Finished`/`Wrecked`.
5. **Phản hồi hình ảnh và âm thanh**:
   - *Hình ảnh*: Thân xe ngửa nhẹ ra sau (`pitch -1.5°` khi tăng tốc gắt), vệt ánh sáng đuôi xe mở rộng, FOV Chase Camera tăng tuyến tính theo tốc độ.
   - *Âm thanh*: Layer động cơ (`ENG_`) tăng pitch và âm lượng từ `Idle` lên `HighRPM`; tiếng gió rít tăng dần trên `180 km/h`.
6. **Tiêu chí kiểm thử**:
   - Trên đường thẳng phẳng không Nitro, `NS-01 Apex GT` đạt `100 km/h` trong `3.4s ± 0.15s` và giữ ổn định `240 km/h ± 1 km/h`.
   - Khi hết Nitro từ `300+ km/h`, tốc độ giảm mượt về `240 km/h` trong `1.5s–2.5s`, không giật frame.

### A.2. Phanh & Số Lùi (Braking & Reverse)
1. **Mục đích**: Cho phép giảm tốc nhanh trước cua quá gắt hoặc lùi xe khi lỡ đâm trực diện vào chướng ngại vật.
2. **Điều kiện kích hoạt**: Giữ `S / Arrow Down` (hoặc `LT` trên Gamepad) khi xe đang chạm đất.
3. **Luồng xử lý**:
   - Nếu `forwardSpeed > 2.0 m/s`: Áp dụng lực hãm `28 m/s²` ngược hướng chuyển động; đồng thời **tự động hủy Nitro** nếu Nitro đang kích hoạt.
   - Nếu `forwardSpeed <= 2.0 m/s` và giữ phanh liên tục `>= 0.25s`: chuyển sang trạng thái lùi (`Reverse`), tăng tốc lùi tới tối đa `55 km/h`.
4. **Điều kiện kết thúc**: Nhả phím `S / Arrow Down`, hoặc nhấn phím ga `W` (ngắt lùi ngay lập tức nếu đang lùi).
5. **Phản hồi hình ảnh và âm thanh**:
   - *Hình ảnh*: Đèn phanh LED đỏ phát sáng cường độ cao (`Emissive`), thân xe chúi nhẹ về trước (`pitch +2.0°`); khi lùi đèn lùi trắng bật sáng.
   - *Âm thanh*: Tiếng rít phanh nhẹ ở tốc độ cao, tiếng động cơ hạ tua nhanh.
6. **Tiêu chí kiểm thử**:
   - Phanh khẩn cấp từ `240 km/h` về `0 km/h` đạt quãng đường dừng nhất quán (`~80m ± 3m`).
   - Nhấn phanh khi đang chạy Normal/Perfect Nitro phải hủy Nitro ngay trong vòng 1 frame vật lý (`0.01s`).

### A.3. Đánh lái, Độ bám đường & Xử lý vào cua (Steering, Grip & Cornering)
1. **Mục đích**: Mang lại tay lái chuẩn xác ở tốc độ cao mà không bị lật xe hay văng đuôi mất kiểm soát.
2. **Điều kiện kích hoạt**: Có tín hiệu `|steer| > 0.05` và tối thiểu 2 bánh chạm đất.
3. **Luồng xử lý**:
   - Tính góc đánh lái hiệu dụng theo tốc độ: nội suy từ `32°` (khi `< 60 km/h`) giảm dần về `11°` (khi `>= 240 km/h`) để chống quăng đuôi ở tốc độ cao.
   - Áp dụng **4-Wheel Raycast Suspension** (`restLength 0.45m`, lò xo + giảm chấn) giữ gầm xe bám sát mặt đường dốc/nghiêng.
   - Tính vận tốc ngang (`lateralVelocity`): khi **không Drift**, áp dụng lực bám ngang cao (`lateralGripFactor = 0.85–0.95`) để triệt tiêu trượt ngang, giúp xe bám quỹ đạo cua sạch. Khi **vào cua gắt không Drift**, tự động giảm tối đa `5%–8%` tốc độ thay vì mất lái.
4. **Điều kiện kết thúc**: Thả phím lái về `0`, xe bay lên không (`Airborne`) hoặc chuyển sang `Drift`.
5. **Phản hồi hình ảnh và âm thanh**:
   - *Hình ảnh*: Hai bánh trước xoay góc lái trực quan, thân xe nghiêng sang phía ngoài cua (`body roll` tối đa `4°`).
   - *Âm thanh*: Tiếng lốp miết nhẹ (`SFX_Tire_Grip`) chỉ phát khi lực ngang vượt ngưỡng `70%` giới hạn bám.
6. **Tiêu chí kiểm thử**:
   - Chạy `240 km/h` đánh lái đổi làn liên tục (slalom) trên đường thẳng: xe không lật, không nảy raycast và dao động thân xe tự ổn định sau `< 0.4s`.

### A.4. Điều khiển trên không (Airborne Attitude Control)
1. **Mục đích**: Cho phép người chơi chỉnh nhẹ hướng mũi xe và độ chúi khi đang bay để canh tiếp đất an toàn vào làn mục tiêu.
2. **Điều kiện kích hoạt**: Trạng thái `Airborne` (0/4 bánh chạm đất `>= 0.08s`) và không bị khóa bởi pha `Wrecked`.
3. **Luồng xử lý**:
   - Nhận input `Steer (A/D)` để xoay hướng Yaw trên không với tốc độ tối đa `±25°/s`.
   - Nhận input `W/S` để điều chỉnh Pitch trên không ở mức `±15°/s` (giới hạn kẹp `±25°` so với phương ngang).
   - Không cộng lực đẩy tiến khi đang trên không (giữ nguyên quán tính vận tốc ngang rời dốc).
4. **Điều kiện kết thúc**: Có ít nhất 1 bánh xe chạm mặt đường (`TrackGround`) hoặc kết thúc pha nhảy.
5. **Phản hồi hình ảnh và âm thanh**:
   - *Hình ảnh*: Thân xe xoay phản hồi trực tiếp theo phím, gió lướt quanh mép xe.
   - *Âm thanh*: Tiếng động cơ chuyển sang tải nhẹ (free-rev), tiếng gió rít trên cao tăng nhẹ.
6. **Tiêu chí kiểm thử**:
   - Giữ `A` hoặc `D` trong 1 giây bay trên không tạo góc đổi hướng `25° ± 2°`, Pitch không bao giờ vượt quá `±25°` khi chỉ dùng input người chơi.

---

## B. NITRO SYSTEM (HỆ THỐNG NITRO 3 TẦNG)

### B.1. Nitro Meter & Nạp Năng Lượng (Nitro Charge)
1. **Mục đích**: Khuyến khích lối chơi kỹ năng (Drift, nhảy dốc, nhào lộn, húc đối thủ) thông qua tài nguyên tăng tốc thống nhất (`0–100`).
2. **Điều kiện kích hoạt**: Xe đang trong trạng thái `Racing` và thực hiện hành động tạo năng lượng hợp lệ (khi thanh Nitro `< 100`).
3. **Luồng xử lý**: Cộng dồn điểm vào `currentNitro` (kẹp trong `[0, 100]`):
   - **Drift**: `+14` đến `+20 / giây` (tỷ lệ thuận với góc trượt `15°–45°`).
   - **Air Time**: `+12 / giây` khi đang bay trên không.
   - **Clean Ramp Landing**: `+10` ngay khi tiếp đất sạch.
   - **Barrel Roll**: `+22 / mỗi vòng xoay 360°` hợp lệ khi tiếp đất sạch.
   - **360 Spin**: `+18 / mỗi vòng xoay` khi hoàn tất sạch.
   - **Near Miss**: `+8` khi lướt qua xe đối thủ trong khoảng `<= 2.5m` ở tốc độ `>= 150 km/h` (cooldown `1.0s` mỗi mục tiêu).
   - **Knockdown**: `+30` khi hạ gục một xe AI.
   - **Track Nitro Bottles** *(Could-have)*: Bình Vàng `+25`, Bình Xanh `+50`.
4. **Điều kiện kết thúc**: `currentNitro == 100` (bình đầy, phát sáng sẵn sàng cho Shockwave) hoặc cuộc đua kết thúc.
5. **Phản hồi hình ảnh và âm thanh**:
   - *Hình ảnh*: Thanh Nitro trên HUD dâng mượt kèm hiệu ứng quét sáng tại điểm nạp; khi đạt `100%`, viền thanh Nitro nhấp nháy tím/trắng (`#D500F9`).
   - *Âm thanh*: Tiếng nạp năng lượng tinh tế (`SFX_Nitro_Charge_Tick`) cho stunt/Near Miss; tiếng "Ping" rõ nét (`SFX_Nitro_Full`) khi chạm `100%`.
6. **Tiêu chí kiểm thử**:
   - Một pha Drift góc `30°` kéo dài `2.0s` nạp từ `~32` đến `36` đơn vị Nitro; giá trị không vượt quá `100`.

### B.2. Normal Nitro
1. **Mục đích**: Cung cấp lực đẩy tăng tốc cơ bản, dễ kích hoạt bất cứ lúc nào để vượt cua hoặc giữ đà.
2. **Điều kiện kích hoạt**: Nhấn `Left Shift` (hoặc `A/RB`) khi Nitro đang tắt, `currentNitro >= 15%`, và xe không bị `Wrecked`.
3. **Luồng xử lý**:
   - Đặt trạng thái `NitroState.Normal`: Top Speed **`+18%`** (`283.2 km/h` với `NS-01`), Gia tốc **`1.35×`**, Tiêu hao **`16 / giây`**.
   - Nếu lúc kích hoạt `currentNitro >= 30%`: sinh ra **Perfect Window** có độ rộng **`18` đơn vị** nằm cách điểm kích hoạt **`12` đơn vị** bên dưới (ví dụ: kích hoạt ở `60` → cửa sổ Perfect nằm từ `48` xuống `30`).
   - Nếu đang Drift mà nhấn Nitro: **Drift-Cancel** tức thì (thoát Drift mượt và bung lực đẩy hướng thẳng mũi xe).
4. **Điều kiện kết thúc**: `currentNitro <= 0`, người chơi nhấn Phanh (`S`), nâng cấp lên `Perfect Nitro`, hoặc xe bị `Wrecked`.
5. **Phản hồi hình ảnh và âm thanh**:
   - *Hình ảnh*: Lửa ống xả màu **Electric Amber (`#FF9E00`)**, camera FOV mở rộng thêm `+6°`, Speed Lines mức 1.
   - *Âm thanh*: Tiếng kích hoạt `SFX_Nitro_Normal_Ignite` + tiếng gầm tăng lực liên tục.
6. **Tiêu chí kiểm thử**:
   - Không thể bật khi Nitro `< 15%`. Khi bật từ `100%` không bấm thêm gì, xe giữ tốc độ `~283 km/h` và cạn bình sau `6.25s`.

### B.3. Perfect Nitro
1. **Mục đích**: Tạo chiều sâu thao tác "nhấn đúng nhịp" để đổi lấy tốc độ vượt trội hơn Normal Nitro.
2. **Điều kiện kích hoạt**: Đang ở `Normal Nitro` và người chơi **nhấn lại `Left Shift`** đúng lúc con trỏ thanh Nitro đi qua vùng **Perfect Window** màu xanh (`18` đơn vị).
3. **Luồng xử lý**:
   - Chuyển trạng thái sang `NitroState.Perfect`: Top Speed **`+26%`** (`302.4 km/h` với `NS-01`), Gia tốc **`1.65×`**, Tiêu hao **`20 / giây`**.
   - Khóa cửa sổ Perfect cho lần kích hoạt này (không lặp lại trong cùng một lượt đốt Nitro).
4. **Điều kiện kết thúc**: `currentNitro <= 0`, nhấn Phanh (`S`), hoặc xe bị `Wrecked`.
5. **Phản hồi hình ảnh và âm thanh**:
   - *Hình ảnh*: Lửa ống xả & vệt sáng chuyển **Neon Cyan (`#00E5FF`)**, FOV mở rộng thêm `+10°`, xuất hiện callout `"PERFECT NITRO!"` trên HUD.
   - *Âm thanh*: Âm thanh cộng hưởng điện tử sắc nét `SFX_Nitro_Perfect_Trigger`.
6. **Tiêu chí kiểm thử**:
   - Bấm đúng trong khoảng `18` đơn vị cửa sổ chuyển sang Cyan và tốc độ tối đa đạt `302.4 km/h ± 1 km/h`; bấm lại `Left Shift` ngoài cửa sổ Perfect (sau khoảng trễ `0.35s` chống double-tap) sẽ chủ động hủy Normal Nitro để tiết kiệm phần năng lượng còn lại.

### B.4. Shockwave Nitro
1. **Mục đích**: Đòn bứt tốc tối thượng và công cụ húc hạ đối thủ (`Knockdown`) mang lại cao trào lớn nhất của game.
2. **Điều kiện kích hoạt**: `currentNitro == 100%` và người chơi thực hiện **Double-Tap `Left Shift` trong `<= 0.35s`** (chỉ có hiệu lực khi đang `100%`).
3. **Luồng xử lý**:
   - Chuyển sang `NitroState.Shockwave`: Top Speed **`+35%`** (`324.0 km/h` với `NS-01`), Gia tốc **`2.20×`**, Tiêu hao **`32 / giây`** (kéo dài `3.125s`).
   - Kích hoạt **Knockdown Aura** (bất kỳ xe AI nào chạm vào thân xe đều bị Knockdown) và **Knockdown Immunity** (miễn nhiễm bị húc văng).
   - Bắn xung lực nhẹ đẩy lùi các xe trong bán kính `4m` ngay khoảnh khắc kích hoạt.
4. **Điều kiện kết thúc**: `currentNitro <= 0`, nhấn Phanh (`S`), hoặc bị `Wrecked` do đâm tường trực diện tốc độ cực đại.
5. **Phản hồi hình ảnh và âm thanh**:
   - *Hình ảnh*: Lửa ống xả & sóng xung kích **Hyper Magenta (`#D500F9`)**, nháy Chromatic Aberration + Radial Blur nhẹ `0.25s`, FOV đạt mức tối đa (`+15°`), banner `"SHOCKWAVE!"`.
   - *Âm thanh*: Tiếng nổ Bass Wave trầm lực `SFX_Nitro_Shockwave_Boom`, nhạc nền ducking `0.3s` để nhường âm thanh bùng nổ.
6. **Tiêu chí kiểm thử**:
   - Double-tap `< 0.35s` khi thanh Nitro `100%` đạt `324 km/h` và hạ gục xe AI ngay khi va chạm trong `3.125s` hiệu lực.

---

## C. DRIFT SYSTEM (HỆ THỐNG DRIFT ARCADE)

### C.1. Điều kiện vào, duy trì & kết thúc Drift
1. **Mục đích**: Giúp xe ôm cua gắt ở tốc độ cao mà giữ được `85%–92%` đà chạy đồng thời nạp nhanh thanh Nitro.
2. **Điều kiện kích hoạt (Drift Entry)**:
   - Xe chạm đất (`groundedWheels >= 2`).
   - Tốc độ hiện tại **`>= 80 km/h`**.
   - Input đánh lái **`|steer| >= 0.25`** và người chơi nhấn/giữ **`Space`** (hoặc `B`/`LB`).
3. **Luồng xử lý (Duy trì & Điều khiển Drift)**:
   - Khóa hướng trượt ban đầu theo phía đánh lái (`driftDirection = sign(steer)`).
   - Duy trì góc trượt có kiểm soát (Controlled Slip Angle) trong khoảng **`15° – 45°`** giữa mũi xe (`transform.forward`) và vector vận tốc thực tế (`rb.velocity`). Người chơi có thể bẻ lái cùng chiều để ép cua gắt hơn (tăng lên `45°`) hoặc bẻ ngược nhẹ để mở rộng quỹ đạo (`15°`).
   - Áp dụng hệ số giữ tốc độ **`85% – 92%`** (tùy góc trượt và chỉ số Handling của xe) thay vì bị ghì chết tốc độ.
   - Truyền sản lượng nạp Nitro **`+14` đến `+20 / giây`** lên `VehicleCoordinator` (góc trượt càng sâu trong dải hợp lệ, nạp càng nhanh).
   - **Điều kiện duy trì**: Xe còn chạm đất, tốc độ **`>= 60 km/h`**, và (`Space` còn giữ HOẶC góc trượt vẫn `>= 12°` kèm đánh lái chủ động).
4. **Điều kiện kết thúc (Drift Exit)**:
   - Thả `Space` và góc trượt thu về `< 8°` liên tục `0.2s` (hồi thẳng xe mượt).
   - Tốc độ tụt dưới **`55 km/h`**.
   - Người chơi kích hoạt **Nitro** → Thoát Drift ngay lập tức (*Drift-Cancel Boost*) và hướng vận tốc bắt nhanh về mũi xe.
   - Xe bay lên không (`Airborne`) hoặc đâm tường mạnh (`relativeSpeed > 18 m/s`).
5. **Phản hồi hình ảnh và âm thanh**:
   - *Hình ảnh*: Khói lốp dày từ hai bánh sau (`VFX_Drift_TireSmoke`), 2 vệt lốp đen (`TrailRenderer` skidmarks) in xuống mặt đường, thân xe chúi & nghiêng rõ, Chase Camera lệch nhẹ theo chiều cua và hiện chỉ số Drift Feed trên HUD.
   - *Âm thanh*: Tiếng rít lốp liên tục (`SFX_Drift_TireScreech`) biến thiên pitch theo góc trượt và tốc độ.
6. **Tiêu chí kiểm thử**:
   - Nhấn `Space` + `A/D` ở `150 km/h`: góc trượt ổn định trong `[15°, 45°]`, không xoay vòng `180°`, giữ được `>= 85%` tốc độ đầu cua và bật Nitro thoát cua lập tức không bị trượt ngang tiếp.

---

## D. AIRBORNE SYSTEM (NHẢY DỐC, NHÀO LỘN & TIẾP ĐẤT)

### D.1. Ramp Jump (Nhảy dốc phẳng)
1. **Mục đích**: Tạo các pha bay qua chướng ngại hoặc chuyển tầng đường đua đầy phấn khích và thưởng Nitro.
2. **Điều kiện kích hoạt**: Xe đi qua `RampTrigger` loại `Flat` với tốc độ `>= 90 km/h` và rời mặt dốc (`0/4` bánh chạm đất `>= 0.08s`).
3. **Luồng xử lý**:
   - Áp dụng **Pitch Assist** tự động nâng mũi xe `+8°` đến `+18°` tùy độ dốc và tốc độ rời mép dốc.
   - Nhân vận tốc ngang thoát dốc thêm **`1.08×`** để đảm bảo quỹ đạo bay vươn xa qua khoảng trống.
   - Tích lũy Nitro Air Time **`+12 / giây`** suốt thời gian bay.
4. **Điều kiện kết thúc**: Tiếp xúc mặt đất trở lại (chuyển sang bước Đánh giá Landing D.4).
5. **Phản hồi hình ảnh và âm thanh**:
   - *Hình ảnh*: Tia lửa nhẹ quẹt mép dốc, camera hơi tụt xuống để tôn độ cao của xe, vệt gió ở đuôi cánh gió.
   - *Âm thanh*: Tiếng "Whoosh" khi cất cánh (`SFX_Ramp_Launch`), âm gió trên không.
6. **Tiêu chí kiểm thử**:
   - Lên dốc `Flat` ở `180 km/h`: xe bay mượt không lật chúi đầu xuống đất, tích đủ Air Time Nitro và chạm đất an toàn.

### D.2. Barrel Roll (Lộn ngang trên không)
1. **Mục đích**: Phần thưởng kỹ năng cao khi chọn đi qua dốc xoắn (`BarrelRoll` Ramp).
2. **Điều kiện kích hoạt**: Xe đi vào `RampTrigger` loại `BarrelRoll` với tốc độ **`>= 120 km/h`**.
3. **Luồng xử lý**:
   - Gán vận tốc góc xoay quanh trục Z cục bộ của thân xe (Visual/Attitude Roll) từ **`360°/s` đến `540°/s`** theo hướng `rollDirection` của dốc.
   - Bắn tia Raycast dự đoán chiều cao xuống mặt đường bên dưới: trong **`0.25s` cuối trước khi tiếp đất**, kích hoạt *Predictive Auto-Leveling* đưa góc Roll về bội số của `360°` gần nhất để hỗ trợ người chơi tiếp đất bằng 4 bánh.
   - Đếm số vòng hoàn thành (`completedRolls = floor((accumulatedRoll + tolerance) / 360°)`).
4. **Điều kiện kết thúc**: Xe chạm đất (`groundedWheels >= 1`).
5. **Phản hồi hình ảnh và âm thanh**:
   - *Hình ảnh*: Camera giữ ổn định chân trời (không xoay lộn theo xe gây chóng mặt!), vệt sáng chạy dọc hai bên thân xe; khi hoàn thành mỗi vòng hiện chữ `"BARREL ROLL x1 / x2"`.
   - *Âm thanh*: Tiếng rít gió xoay vòng (`SFX_Air_BarrelRoll_Spin`) + chuông xác nhận mỗi vòng (`SFX_Stunt_Complete`).
6. **Tiêu chí kiểm thử**:
   - Chạy qua dốc xoắn `BarrelRoll` ở `180 km/h`: xe quay tối thiểu `1` vòng trọn vẹn (`>= 330°` trước khi auto-level) và đạt tỷ lệ `Clean Landing >= 90%` trong 10 lần thử.

### D.3. 360 Spin (Xoay 360 độ ngang)
1. **Mục đích**: Thực hiện xoay ngang chủ động trên mặt đường hoặc trên không để hạ gục đối thủ xung quanh và nạp Nitro.
2. **Điều kiện kích hoạt**: Thực hiện **Double-Tap `Space` trong `<= 0.30s`** khi tốc độ **`>= 90 km/h`** (hoặc đang `Airborne`).
3. **Luồng xử lý**:
   - Kích hoạt pha `360 Spin` kéo dài **`~0.67s`** với tốc độ xoay Yaw **`540°/s`** (đạt trọn `360°`).
   - Trong lúc xoay: kích hoạt **Knockdown Offense** (va chạm xe đối thủ sẽ Knockdown đối thủ), giảm nhẹ tốc độ tối đa `5%` nếu xoay dưới đất, đồng thời giữ hướng chuyển động tịnh tiến theo quỹ đạo trước khi xoay (không làm xe lao ngang vào tường).
4. **Điều kiện kết thúc**: Hoàn thành đủ `360°`, hoặc xe bị va chạm tường nặng (`> 25 m/s`), hoặc bị Knockdown bởi Shockwave đối phương.
5. **Phản hồi hình ảnh và âm thanh**:
   - *Hình ảnh*: Vệt khói/sáng vòng tròn quanh xe dưới đất, thông báo HUD `"360° SPIN!"`.
   - *Âm thanh*: Tiếng trượt xoay gió `SFX_Stunt_360Spin`.
6. **Tiêu chí kiểm thử**:
   - Double-tap `Space` ở `150 km/h`: xe xoay trọn 1 vòng hướng mũi xe về lại đúng phương tiến sau `0.67s ± 0.05s` và cộng `+18` Nitro.

### D.4. Đánh giá Tiếp Đất & Thưởng Nitro (Landing Evaluation)
1. **Mục đích**: Tạo ranh giới rõ ràng giữa tiếp đất đẹp, tiếp đất nặng và tai nạn lật xe.
2. **Điều kiện kích hoạt**: Khoảnh khắc chuyển từ `Airborne` sang chạm đất (`groundedWheels >= 1`).
3. **Luồng xử lý**: Đo góc `|pitch|` và `|roll|` so với pháp tuyến mặt đường:
   - **Clean Landing** (`|pitch| <= 25°` và `|roll| <= 30°`): Giữ `100%` tốc độ + thưởng **`+5%` Landing Speed Retention**, cộng toàn bộ Nitro stunt (`Clean Ramp +10`, `Barrel Roll +22/roll`, `360 Spin +18/spin`).
   - **Hard Landing** (`25° < |pitch| <= 50°` hoặc `30° < |roll| <= 60°`): Mất **`20%`** tốc độ hiện tại, không cộng thưởng Nitro stunt (vẫn giữ phần Air Time đã cộng).
   - **Wreck** (`|roll| > 60°` hoặc `|pitch| > 55°` hoặc chạm nóc xe xuống đất): Kích hoạt tai nạn `Wrecked` (`1.2s` trượt lật + hồi sinh về spline với `2.0s` bất tử).
4. **Điều kiện kết thúc**: Hệ thống treo hấp thụ xong xung lực (`~0.2s`) hoặc kết thúc pha hồi sinh.
5. **Phản hồi hình ảnh và âm thanh**:
   - *Hình ảnh*: Phuộc xe nén sâu rồi nảy lại; `Clean` bật tia sáng xanh ở 4 bánh; `Hard` tóe tia lửa gầm xe + rung camera; `Wreck` hiệu ứng vỡ tia lửa & mờ màn hình nhẹ.
   - *Âm thanh*: Tiếng "Thump" trầm chắc (`Clean`), tiếng cạ gầm kim loại (`Hard`), tiếng va đập lớn (`Wreck`).
6. **Tiêu chí kiểm thử**:
   - Kiểm chứng 3 góc tiếp đất giả lập (`10°`, `40°`, `75°` roll): phân loại đúng `Clean`, `Hard`, `Wreck` 100% trường hợp.

---

## E. COLLISION SYSTEM (VA CHẠM, KNOCKDOWN & PHỤC HỒI)

### E.1. Va chạm Môi trường (Wall & Barrier Collision)
1. **Mục đích**: Cho phép xe cạ tường mượt mà theo chất Arcade ở góc nhỏ và chỉ phạt nặng khi đâm trực diện tốc độ cao.
2. **Điều kiện kích hoạt**: `OnCollisionEnter` / `OnCollisionStay` với layer `TrackWall`.
3. **Luồng xử lý**: Tính góc va chạm `impactAngle` giữa hướng vận tốc xe và tiếp tuyến tường, cùng vận tốc pháp tuyến `normalSpeed`:
   - **Cạ nhẹ (Wall Graze — `< 25°`)**: Dùng vật liệu không ma sát (`PMAT_Wall_Frictionless`), hướng vận tốc trượt dọc theo tiếp tuyến tường, chỉ giảm **`8% – 15%`** tốc độ.
   - **Va chạm vừa (`25° – 55°` và tốc độ `> 15 m/s`)**: Nảy nhẹ khỏi tường, giảm **`30% – 50%`** tốc độ.
   - **Va chạm chí mạng (`> 55°` và tốc độ `> 42 m/s` / `~151 km/h`)**: Kích hoạt trạng thái **`Wrecked`** và hồi sinh.
4. **Điều kiện kết thúc**: Xe tách khỏi collider tường hoặc hoàn tất hồi sinh.
5. **Phản hồi hình ảnh và âm thanh**:
   - *Hình ảnh*: Tia lửa bắn dọc điểm tiếp xúc (`VFX_Collision_Sparks`), camera rung tương ứng cường độ.
   - *Âm thanh*: Tiếng cạ kim loại kéo dài (graze) hoặc tiếng va đập mạnh (`SFX_Collision_Heavy`).
6. **Tiêu chí kiểm thử**:
   - Cố ý ép xe chạy `200 km/h` cạ vào tường ở góc `15°`: xe trượt dọc tường ra ngoài và giữ `>= 170 km/h`, không bao giờ kẹt đứng.

### E.2. Va chạm Đối thủ & Knockdown
1. **Mục đích**: Tạo yếu tố tranh chấp quyết liệt giữa xe người chơi và các xe AI.
2. **Điều kiện kích hoạt**: Hai xe trên layer `VehicleBody` va chạm nhau (`OnCollisionEnter`).
3. **Luồng xử lý**: Kiểm tra 5 điều kiện **Knockdown** (nếu nạn nhân **không** có `Shockwave Immunity`):
   1. Kẻ tấn công đang bật **Shockwave Nitro** (Knockdown Aura).
   2. Kẻ tấn công đang thực hiện **360 Spin**.
   3. **Wall-Sandwich**: Nạn nhân bị ép kẹp giữa xe tấn công và tường biên ở tốc độ tương đối `>= 12 m/s`.
   4. **Vertical Takedown**: Xe tấn công rơi từ trên không đè xuống nóc xe nạn nhân.
   5. **High-Speed Ram**: Xe tấn công đâm hông/đuôi với chênh lệch tốc độ **`>= 45 km/h`** (và nạn nhân không trong trạng thái 360 Spin).
   - Nếu đạt 1 trong 5 điều kiện: Nạn nhân chuyển sang `Wrecked` (`1.5s`), kẻ tấn công nhận **`+30 Nitro`** và không bị mất tốc độ đáng kể. Nếu không đạt: hai xe đẩy nhẹ đàn hồi ngang, mất `< 10%` tốc độ.
4. **Điều kiện kết thúc**: Kết thúc khung va chạm hoặc nạn nhân hoàn tất hồi sinh.
5. **Phản hồi hình ảnh và âm thanh**:
   - *Hình ảnh*: Sóng nổ cam/tím tại điểm hạ gục, slow-motion nhẹ `0.15s` (chỉ áp dụng micro time-scale `0.7×` nếu không gây khựng, hoặc zoom impulse camera), banner `"KNOCKDOWN!"` trên HUD.
   - *Âm thanh*: Tiếng nổ va đập trầm uy lực `SFX_Knockdown_Impact` + âm báo thưởng.
6. **Tiêu chí kiểm thử**:
   - Khi bật Shockwave chạm vào AI, 100% xe AI bị Knockdown và xe người chơi nhận đúng `+30` Nitro; va chạm thông thường không gây lật văng vô lý.

### E.3. Phục hồi & Hồi sinh (Recovery & Respawn)
1. **Mục đích**: Đưa xe trở lại đường đua nhanh chóng sau Wreck hoặc khi đi sai/rơi khỏi đường đua.
2. **Điều kiện kích hoạt**: Xe vào trạng thái `Wrecked`, rơi xuống dưới cao độ mặt đường (`killFloorY`), hoặc bị kẹt (`< 10 km/h` khi đang nhấn ga liên tục trong vùng kẹt / AI stuck `> 2.5s`).
3. **Luồng xử lý**:
   - Tổng thời gian sự cố & hồi sinh là **`1.5s`** (`1.2s` hiệu ứng wreck + `0.3s` chuyển cảnh/đặt lại).
   - Truy vấn `ITrackQuery.GetRespawnPose(currentSplineT)` để đặt xe vào tâm làn an toàn hướng thẳng về phía trước.
   - Khởi tạo lại vận tốc ban đầu bằng **`40%` Base Top Speed** (`~96 km/h` với `NS-01`) để người chơi bắt nhịp ngay.
   - Chuyển xe sang layer **`VehicleGhost`** trong **`2.0s`** (bất tử và đi xuyên xe khác để tránh tai nạn dây chuyền).
4. **Điều kiện kết thúc**: Hết `2.0s` Invulnerability, xe trở về layer `VehicleBody`.
5. **Phản hồi hình ảnh và âm thanh**:
   - *Hình ảnh*: Thân xe nhấp nháy trong suốt / hiệu ứng hologram trong `2.0s` ghosted.
   - *Âm thanh*: Tiếng khởi động lại điện tử `SFX_Vehicle_Respawn`.
6. **Tiêu chí kiểm thử**:
   - Sau mọi lần `Wreck`, xe luôn xuất hiện đúng hướng đường đua trong `<= 1.5s` và không va chạm xe khác trong `2.0s` đầu.

---

## F. AI OPPONENT (HỆ THỐNG ĐỐI THỦ AI)

### F.1. Bám đường Spline, Giữ tốc độ & Đánh lái (Spline Navigation)
1. **Mục đích**: Giúp các xe AI chạy tự nhiên như tay đua thật bằng cách dùng **chung hệ thống vật lý xe** thông qua `IVehicleInput`.
2. **Điều kiện kích hoạt**: Trạng thái `RaceState.Racing` cho mọi xe có `AIVehicleBrain`.
3. **Luồng xử lý**:
   - **Pure Pursuit Steering**: Lấy điểm mục tiêu phía trước trên Spline ở khoảng cách `lookAhead = clamp(speed * 0.45, 12m, 45m)` cộng thêm `laneOffset` hiện tại của AI. Tính góc lệch giữa mũi xe và điểm mục tiêu để xuất `Steer (-1..1)`.
   - **Speed Preview & Cornering**: Đọc độ cong Spline phía trước `35m–60m`. Nếu cua gắt (`angle > 35°`), AI giảm ga hoặc giữ `Space` để Drift vào cua và nạp Nitro.
   - **Nitro Decision**: Trên đoạn thẳng (`angle < 12°`) khi Nitro `>= 40%` (hoặc `100%` cho Shockwave ở mức `Hard`), AI chủ động kích hoạt Nitro theo tham số `nitroUsageAggression`.
4. **Điều kiện kết thúc**: Cuộc đua chuyển sang `Finished` (AI giảm tốc dần sau vạch đích) hoặc xe AI bị `Wrecked`.
5. **Phản hồi hình ảnh và âm thanh**:
   - *Hình ảnh*: Xe AI phát đầy đủ khói Drift, lửa Nitro 3 màu và hoạt ảnh bánh xe tương tự xe người chơi (LOD VFX theo khoảng cách).
   - *Âm thanh*: Phát SFX động cơ/Nitro 3D spatialized theo khoảng cách tới camera người chơi.
6. **Tiêu chí kiểm thử**:
   - Cho 7 xe AI tự chạy hết 3 vòng `Race_City` mà không có người chơi: 100% xe hoàn thành đủ số vòng, không xe nào kẹt vĩnh viễn.

### F.2. Vượt xe, Né vật cản & Phản ứng Va chạm (Overtaking & Collision Reaction)
1. **Mục đích**: Tránh cảnh xe AI đâm nối đuôi nhau thành hàng một hoặc mắc kẹt ở chướng ngại vật.
2. **Điều kiện kích hoạt**: Luôn chạy ở tần suất cập nhật AI (`10–20 Hz` hoặc mỗi `FixedUpdate` nhẹ).
3. **Luồng xử lý**:
   - Bắn **3 tia cảm biến phía trước** (Trái, Giữa, Phải — dài `18m`). Nếu tia giữa phát hiện xe chậm hơn trong `12m`, AI dịch chuyển `targetLaneOffset` sang làn trống có độ rộng an toàn lớn hơn để vượt.
   - Nếu bị va chạm mạnh từ ngang hông, AI tạm giữ làn ổn định `0.5s` để chống xoay vòng.
   - **Stuck Recovery**: Nếu tốc độ AI `< 10 km/h` liên tục `> 2.5s` (không phải đang đếm ngược), AI tự kích hoạt Respawn về Spline.
4. **Điều kiện kết thúc**: Vượt qua mục tiêu an toàn và quay về làn tối ưu.
5. **Phản hồi hình ảnh và âm thanh**: Như xe thường (bật xi-nhan/đổi làn mượt, không đánh lái giật cục).
6. **Tiêu chí kiểm thử**:
   - Đặt 1 xe đứng yên chắn giữa làn: xe AI chạy `180 km/h` phát hiện từ `18m` và chuyển làn vượt qua trơn tru.

### F.3. Điều chỉnh Độ khó & Cân bằng Bám Đuổi (Difficulty & Rubber-banding)
1. **Mục đích**: Đảm bảo cuộc đua luôn kịch tính ở cả 3 mức `Easy`, `Medium`, `Hard` mà không tạo cảm giác AI gian lận lộ liễu.
2. **Điều kiện kích hoạt**: Áp dụng liên tục dựa trên `AIConfig` và khoảng cách so với người chơi.
3. **Luồng xử lý**:
   - **Pace cơ bản**: `Easy = 82%` năng lực xe, `Medium = 95%`, `Hard = 103%` (tận dụng tốt Perfect Nitro & Drift).
   - **Rubber-banding có kiểm soát**: Chỉ kích hoạt khi khoảng cách tới người chơi **`> 80m` (ngoài tầm nhìn trực tiếp)** với biên độ tối đa `Easy ±5%`, `Medium ±8%`, `Hard ±10%`. Không bao giờ đẩy tốc độ AI vượt trần vật lý tối đa (`Shockwave Top Speed`) của mẫu xe đó.
4. **Điều kiện kết thúc**: Khi AI tiến vào bán kính `< 80m` quanh người chơi, trả hệ số tốc độ về đúng pace chuẩn của độ khó.
5. **Phản hồi hình ảnh và âm thanh**: Không có hiệu ứng nhân tạo; AI tăng tốc bằng Nitro hợp lệ trên màn hình.
6. **Tiêu chí kiểm thử**:
   - Với `NS-01` chạy đều tay không lỗi lớn: người chơi mới thắng được `Easy` (`> 85%` lần thử), cạnh tranh sát nút ở `Medium` và phải dùng tốt Perfect/Shockwave/Shortcut để thắng `Hard`.
