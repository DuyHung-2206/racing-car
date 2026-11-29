# NEXT SPEED — HỆ THỐNG PHẢN HỒI GAMEPLAY / GAME FEEDBACK MATRIX (PLAN 01)

> **Mã tài liệu**: `PLAN_01_Game_Feedback`  
> **Trạng thái**: Baseline Locked (PLAN 01)  
> **Mục tiêu**: Đồng bộ hóa trải nghiệm giác quan (Camera, VFX, Audio, HUD, Haptics) cho mọi sự kiện trên đường đua mà không gây nhiễu thị giác.

---

## 1. Ma Trận Phản Hồi 5 Kênh (Feedback Matrix)

| Sự kiện Gameplay | Camera (Cinemachine) | VFX (Particles & Shader) | Audio (SFX & Mixer) | HUD (UI) | Gamepad Haptics *(Tùy chọn)* |
|---|---|---|---|---|---|
| **Tăng tốc cao (`> 200 km/h`)** | FOV tăng dần `62° → 74°`; rung vi mô (micro-noise `0.08`) tạo cảm giác mặt đường. | Luồng gió nhẹ ở rìa khung hình (`SpeedLines` độ mờ `20%`). | Layer động cơ chuyển sang `HighRPM`, tiếng gió rít tăng âm lượng. | Số `KM/H` đổi sắc trắng sáng; vạch tua gần vạch đỏ. | Rung nhẹ liên tục `0.05` theo mặt đường. |
| **Normal Nitro** | FOV mở rộng thêm `+6°` (`0.25s`); camera lùi nhẹ `0.4m`. | Lửa ống xả **Amber (`#FF9E00`)**, Speed Lines mức `45%`. | `SFX_Nitro_Normal_Ignite` + luồng lửa gầm đều. | Thanh Nitro phát glow cam; đồng hồ tốc độ ánh cam nhẹ. | Xung ngắn `0.35` trong `0.15s` rồi rung nền `0.12`. |
| **Perfect Nitro** | FOV mở rộng thêm `+10°`; giật đẩy camera sắc nét khi kích hoạt. | Lửa & vệt sáng chuyển **Neon Cyan (`#00E5FF`)**, tia sáng xung quanh đuôi xe. | `SFX_Nitro_Perfect_Trigger` (âm cộng hưởng cao tần) + tiếng động cơ vút lên. | Callout `"PERFECT NITRO!"` màu Cyan; thanh Nitro chuyển Cyan. | Xung kép `0.55` trong `0.20s`. |
| **Shockwave Nitro** | FOV đạt tối đa (`+15°`), Impulse push tức thì (`0.35` trong `0.25s`). | Vòng sóng xung kích **Hyper Magenta (`#D500F9`)** tỏa ra từ xe, lửa tím dày đặc, Chromatic Aberration nhẹ `0.25s`. | `SFX_Nitro_Shockwave_Boom` + giảm âm lượng BGM (`-6 dB` trong `0.3s`). | Banner `"SHOCKWAVE!"` rực tím; viền thanh Nitro nhấp nháy tím. | Rung mạnh `0.85` trong `0.28s` rồi giảm dần. |
| **Drift** | Camera xoay trễ theo hướng cua (`Dutch tilt 2.5°`), dịch ngang nhẹ nhìn sâu vào đỉnh cua. | Khói lốp (`VFX_Drift_TireSmoke`) + 2 vệt bánh đen (`TrailRenderer`) bám mặt đường. | `SFX_Drift_TireScreech` biến thiên pitch theo góc trượt (`15°–45°`). | Hiện widget `"DRIFTING: +XX NITRO"` ở góc dưới/trên trái. | Rung tần số cao `0.20–0.40` tỷ lệ với góc trượt. |
| **Ramp Jump & Barrel Roll** | Camera hơi hạ góc nhìn tôn độ cao của xe; **giữ chân trời ổn định** khi xe lộn Barrel Roll. | Tia lửa khi thoát mép dốc; vệt sáng xoắn khi thực hiện Barrel Roll. | `SFX_Ramp_Launch` + gió rít trên không; `SFX_Stunt_Complete` mỗi vòng quay. | Banner `"BARREL ROLL x1"` hoặc `"360° SPIN!"` màu Volt Lime / Cyan. | Xung nhẹ `0.25` khi cất cánh & mỗi vòng quay xong. |
| **Clean Landing** | Nén nhẹ trục Y camera `0.12m` rồi đàn hồi êm. | Vòng sáng xanh nhỏ tóe ra tại 4 bánh xe khi chạm đất. | Tiếng đáp chắc gọn `SFX_Landing_Clean` + tiếng nạp Nitro. | Hiện `"+10 NITRO"` / `"+22 NITRO"` bay vào thanh Nitro. | Một nhịp nảy `0.30` trong `0.10s`. |
| **Hard Landing** | Rung dọc mạnh (`0.45`, `0.2s`), lệch góc camera nhẹ. | Tia lửa kim loại cạ dưới gầm xe. | Tiếng va chạm gầm `SFX_Landing_Hard` + giảm nhẹ âm động cơ. | Mũi tên tốc độ chớp đỏ ngắn báo hụt đà (`-20%`). | Rung nặng `0.65` trong `0.20s`. |
| **Wall Graze (`< 25°`)** | Rung nhẹ theo phía tường chạm. | Dải tia lửa bắn ra từ điểm cạ tường. | `SFX_Wall_Scrape` liên tục trong thời gian cạ. | Không hiện banner tránh gây rối mắt. | Rung một bên (Trái/Phải) `0.30` theo bên cạ. |
| **Knockdown Đối thủ** | Impulse zoom/shake ngắn (`0.50`, `0.25s`) hướng về điểm va chạm. | Bùng nổ tia lửa & mảnh sáng tại xe AI bị hạ gục. | `SFX_Knockdown_Impact` trầm lực + âm báo thưởng `+30` Nitro. | Banner `"KNOCKDOWN! +30 NITRO"` màu Crimson/Magenta. | Rung nổ `0.90` trong `0.25s`. |
| **Wreck & Respawn** | Camera khựng tại vị trí tai nạn `0.8s` rồi lướt nhanh tới điểm Respawn. | Nổ tia lửa xe Wreck; thân xe nhấp nháy hologram `2.0s` khi hồi sinh. | `SFX_Wreck_Crash` + hiệu ứng lọc âm (low-pass) `1.0s` → `SFX_Vehicle_Respawn`. | Lớp phủ viền đỏ nhạt `0.5s`; thông báo `"RESPAWNING..."`. | Rung `1.0` trong `0.35s` khi Wreck. |

---

## 2. Quy Tắc Chống Nhiễu & Ưu Tiên Phản Hồi (Anti-Clutter Rules)

Ở tốc độ cao khi người chơi vừa nhảy dốc Barrel Roll, vừa đáp xuống bật Shockwave và húc Knockdown AI cùng lúc, nếu phát toàn bộ hiệu ứng chồng chéo sẽ gây mù đường đua và chói tai. Áp dụng 4 quy tắc kiểm soát sau:

1. **Hàng đợi Callout HUD theo độ ưu tiên (Callout Priority Queue)**:
   - Độ ưu tiên từ cao xuống thấp: `Wrong Way (Critical)` > `Knockdown` > `Shockwave` > `Perfect Nitro` > `Barrel Roll / 360 Spin` > `Near Miss`.
   - Tại một thời điểm chỉ hiển thị tối đa **1 banner chính** ở vùng trung tâm-trên và **1 widget Drift** cố định bên cạnh; thông báo mới có độ ưu tiên cao hơn sẽ thay thế mượt thông báo cũ thay vì xếp chồng 3–4 chữ lên nhau.
2. **Giới hạn Cộng hưởng Camera Shake**:
   - Dùng bộ kẹp biên độ tổng (`MaxCameraShakeAmplitude = 0.65`) trong Cinemachine Impulse Listener. Nếu đang rung do Shockwave mà chạm tường nhẹ, không cộng dồn rung gây chóng mặt.
3. **Bảo vệ tầm nhìn trung tâm (Center-Screen Readability)**:
   - Mọi hiệu ứng Shader Graph (Speed Lines, Radial Blur, Chromatic Aberration) chỉ tác động vào **vùng rìa ngoài `30%` màn hình**; vùng `40%–60%` trung tâm giữ trong suốt tuyệt đối để nhìn rõ khúc cua và xe AI phía trước.
4. **Giới hạn Audio Đồng thời (Voice Limiting)**:
   - Pool SFX giới hạn tối đa **12 kênh SFX đồng thời**; các tiếng lặp nhanh (như `Near Miss` hoặc tia lửa) có cooldown tối thiểu `0.15s–0.30s` để tránh méo tiếng (audio clipping).
