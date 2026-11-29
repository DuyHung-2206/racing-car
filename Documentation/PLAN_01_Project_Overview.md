# NEXT SPEED — TỔNG QUAN DỰ ÁN (PLAN 01)

> **Mã tài liệu**: `PLAN_01_Project_Overview`  
> **Trạng thái**: Baseline Locked (PLAN 01)  
> **Phạm vi**: Thiết kế nền tảng sản phẩm, trải nghiệm cốt lõi, chế độ chơi và phân chia giai đoạn phát triển.

---

## 1. Thông Tin Định Danh Dự Án

| Thuộc tính | Giá trị chuẩn hóa (Single Source of Truth) |
|---|---|
| **Tên dự án** | **NEXT SPEED** |
| **Thể loại** | 3D Arcade Racing |
| **Game Engine** | Unity 3D LTS (`6000.6.5f1`) |
| **Render Pipeline** | Universal Render Pipeline — URP (`17.6.0`) |
| **Ngôn ngữ lập trình** | C# (.NET Standard 2.1) |
| **Nền tảng mục tiêu** | PC Windows (x64, DirectX 11 / DirectX 12) |
| **Độ phân giải chuẩn** | `1920×1080` (16:9 baseline), hỗ trợ `1280×720` đến `3840×2160` và màn hình `21:9` |
| **Góc nhìn Camera** | Third-person Chase Camera (Cinemachine 3.x) |
| **Điều khiển** | Keyboard mặc định + hỗ trợ mở rộng Gamepad (Unity Input System `1.20.0`) |
| **Chế độ ban đầu** | Offline Single-Player đối đầu với AI |
| **Multiplayer Online** | **Ngoài phạm vi** (Out of Scope trong giai đoạn phát triển ban đầu) |

---

## 2. Tầm Nhìn Sản Phẩm & Nguồn Cảm Hứng

**NEXT SPEED** là dự án game đua xe 3D phong cách **Arcade tốc độ cao**, được xây dựng hoàn toàn mới và độc lập. Trò chơi tập trung vào cảm giác tốc độ bùng nổ, điều khiển nhạy bén, cơ chế **Nitro 3 tầng**, **Drift** kiểm soát dễ tiếp cận nhưng giàu tính kỹ năng, cùng các pha **nhảy dốc (Ramp Jump)**, **nhào lộn trên không (Barrel Roll / 360 Spin)** và **húc hạ đối thủ (Knockdown)** trên những cung đường hiện đại.

### 2.1. Quy tắc Độc lập & Bản quyền
- **Không kế thừa** bất kỳ gameplay, mã nguồn, cấu trúc thư mục, scene, prefab hay tài nguyên nào từ dự án cũ.
- **Asphalt 9: Legends** chỉ đóng vai trò nguồn cảm hứng về nhịp độ Arcade Racing (tính kịch tính, Nitro Shockwave, các pha stunt và cảm giác vượt đối thủ), **tuyệt đối không sao chép** tài nguyên 3D, giao diện UI, layout đường đua, tên xe hay nội dung có bản quyền. Toàn bộ thương hiệu, mã xe (ví dụ dòng `NS-01 Apex GT`), đường đua (`Neo Harbor Circuit`) và hệ thống hình ảnh Futuristic Racing đều được thiết kế nguyên bản.

### 2.2. Bốn Trụ Cột Trải Nghiệm Cốt Lõi (Experience Pillars)

1. **Speed & Momentum First (Tốc độ là ưu tiên số 1)**
   - Xe phản hồi ngay lập tức với thao tác phím, giữ đà tốt khi vào cua hoặc tiếp đất, hạn chế tối đa tình trạng khựng hoặc mất lái vô lý như game mô phỏng thuần túy.
   - Mọi tương tác thành công (Drift mượt, Perfect Nitro, Shockwave, tiếp đất sạch) đều trả lại tốc độ và cảm giác bứt phá rõ rệt qua FOV camera, âm thanh và VFX.
2. **Risk–Reward Stunt Loop (Vòng lặp mạo hiểm – Phần thưởng)**
   - Drift không chỉ để ôm cua mà còn là nguồn nạp Nitro chính.
   - Lên dốc thực hiện **Barrel Roll** hoặc chủ động **360 Spin** đòi hỏi canh góc tiếp đất hợp lý; nếu tiếp đất sạch (`Clean Landing`) sẽ nhận lượng lớn Nitro để nối chuỗi tăng tốc.
3. **Aggressive Arcade Combat (Cạnh tranh quyết liệt trên đường đua)**
   - Đường đua không phải chạy một mình: người chơi va chạm chiến thuật với AI, dùng **Shockwave Nitro** hoặc **360 Spin** để **Knockdown** đối thủ, dọn đường và hồi đầy năng lượng.
4. **Clean Futuristic Readability (Rõ ràng ở tốc độ 300+ km/h)**
   - Ngôn ngữ thị giác tương phản cao giúp người chơi nhận biết rõ đỉnh cua, mép dốc nhảy, thanh Nitro (Amber / Cyan / Magenta) và vị trí đối thủ chỉ trong tích tắc.

---

## 3. Core Gameplay Loop (11 Bước Chuẩn)

Chu trình trải nghiệm của người chơi đi từ Garage ra đường đua và quay lại nâng cấp theo đúng 11 bước khép kín:

1. **Garage**: Người chơi xem xe 3D, xoay góc nhìn, kiểm tra chỉ số, tùy chỉnh màu sơn và nâng cấp hiệu năng.
2. **Chọn xe**: Lựa chọn mẫu xe phù hợp với đường đua và phân hạng yêu cầu (ví dụ starter `NS-01 Apex GT` — Class C).
3. **Chọn giải đấu**: Chọn chế độ chơi và sự kiện cụ thể (Career Event, Quick Race, Time Trial).
4. **Bắt đầu cuộc đua**: Tải đường đua (`Initialization`), đếm ngược 3-2-1-GO (`Countdown`) và xuất phát.
5. **Điều khiển xe**: Tăng tốc, phanh, đánh lái và bám làn tối ưu qua các đoạn đường thẳng và khúc cua.
6. **Sử dụng Nitro**: Kích hoạt **Normal Nitro**, canh **Perfect Nitro** hoặc bung **Shockwave Nitro** khi đầy bình để bứt tốc.
7. **Drift**: Nhấn giữ phím Drift khi vào cua ở tốc độ cao để giữ quỹ đạo và tích lũy nhanh thanh Nitro.
8. **Nhảy dốc và nhào lộn**: Phi lên dốc phẳng (`Ramp Jump`) hoặc dốc xoắn (`Barrel Roll`), chủ động xoay `360 Spin` trên không và giữ thăng bằng để tiếp đất sạch nhận thưởng Nitro.
9. **Vượt đối thủ**: Dùng Nitro, góc cua nội tuyến hoặc **Knockdown** để vượt qua các xe AI trên bảng xếp hạng.
10. **Hoàn thành cuộc đua**: Cán đích đủ số vòng quy định (hoặc hết chặng), chuyển sang trạng thái `Finished → Results`.
11. **Nhận thưởng và mở khóa nội dung**: Nhận Credits và EXP theo thứ hạng, hoàn thành mục tiêu sự kiện để mở khóa xe mới, giải đấu mới và quay lại Garage nâng cấp.

```mermaid
flowchart TD
    S1["1. Garage (Xem xe, Nâng cấp, Sơn)"] --> S2["2. Chọn xe"]
    S2 --> S3["3. Chọn giải đấu / Chế độ chơi"]
    S3 --> S4["4. Bắt đầu cuộc đua (Countdown)"]
    S4 --> S5["5. Điều khiển xe"]
    S5 --> S6["6. Sử dụng Nitro (Normal / Perfect / Shockwave)"]
    S5 --> S7["7. Drift vào cua & tích Nitro"]
    S5 --> S8["8. Nhảy dốc & Nhào lộn (Barrel Roll / 360)"]
    S6 --> S9["9. Vượt đối thủ / Knockdown AI"]
    S7 --> S6
    S8 --> S6
    S9 --> S10["10. Hoàn thành cuộc đua (Results)"]
    S10 --> S11["11. Nhận Credits, EXP & Mở khóa nội dung"]
    S11 --> S1
```

---

## 4. Thiết Kế Các Chế Độ Chơi

| Chế độ | Mô tả & Luật chơi | Đối thủ | Điều kiện thắng / hoàn thành | Mục tiêu sản phẩm |
|---|---|---|---|---|
| **Career** | Chuỗi sự kiện/giải đấu phân theo chương và hạng xe (Class C → S). Mỗi sự kiện có bảng xếp hạng và mục tiêu phụ (ví dụ: thực hiện 2 Barrel Roll, đạt Top 3). | 3–7 xe AI (bản đầu tiên: 3 AI) | Về đích đạt thứ hạng yêu cầu (thường Top 3 để mở khóa chặng kế tiếp). | Mở rộng ở Full Game (nền tảng `IRaceModeRule` có sẵn từ sớm). |
| **Quick Race** | Đua đơn nhanh: người chơi tự chọn đường đua, số vòng (1–3 vòng), xe và độ khó AI (`Easy`, `Medium`, `Hard`). | 3–7 xe AI | Cán đích ở vị trí #1 (hoặc hoàn thành đủ số vòng). | Chế độ cốt lõi có mặt ngay từ Vertical Slice. |
| **Time Trial** | Đua tính giờ solo không có xe AI cản đường (có thể hiển thị Ghost/Best Time mục tiêu về sau). Tập trung tối ưu đường chạy, Nitro và stunt. | 0 AI (Solo) | Hoàn thành số vòng quy định với tổng thời gian thấp hơn mốc Vàng / Bạc / Đồng. | Must-have cho Full Game; dùng lại toàn bộ Vehicle/Track/HUD. |
| **Elimination** *(Mở rộng)* | Đua sinh tồn: sau mỗi khoảng thời gian đếm ngược (ví dụ mỗi 30 giây sau 30 giây đầu), xe đứng cuối bảng xếp hạng sẽ bị loại cho đến khi còn 1 xe sống sót. | 5–7 xe AI | Là xe cuối cùng còn trụ lại trên đường đua hoặc cán đích khi đối thủ bị loại hết. | Kiến trúc `IRaceModeRule` hỗ trợ cắm thêm trong giai đoạn mở rộng mà không sửa `RaceManager`. |
| **Multiplayer Online** | Đua mạng thời gian thực / PvP qua server. | Người chơi khác | **Nằm ngoài phạm vi (Out of Scope)** | Không triển khai trong dự án v1.0. |

---

## 5. Phân Biệt Prototype, Vertical Slice và Full Game

| Tiêu chí | Prototype (PLAN 02–06) | Vertical Slice / Bản Đầu Tiên (PLAN 07–10) | Full Game / Bản Hoàn Thiện (PLAN 11–15) |
|---|---|---|---|
| **Mục tiêu chứng minh** | Chứng minh cảm giác lái Arcade, Nitro, Drift, Airborne trên `Test_Vehicle.unity`. | Chứng minh vòng lặp đua hoàn chỉnh vs AI trên 1 đường đua thật có HUD và Results. | Sản phẩm hoàn chỉnh đóng gói Windows PC với tiến trình chơi dài hạn và audio/VFX đầy đủ. |
| **Số lượng xe** | 1 xe người chơi (greybox/test model). | 1 xe người chơi (`NS-01 Apex GT`) + 3 xe AI. | 8–12 xe phân hạng rõ ràng, nâng cấp & đổi màu sơn. |
| **Đường đua** | 1 scene thử nghiệm (`Test_Vehicle.unity`) có cua, dốc phẳng, dốc xoắn. | 1 đường đua hoàn chỉnh (`Race_City.unity` — *Neo Harbor Circuit*). | 3–5 đường đua đa dạng chủ đề & độ khó. |
| **Hệ thống AI** | Chưa có AI. | 3 xe AI chạy Spline, vượt cơ bản, chịu Knockdown. | 5–7 xe AI, phân tầng Easy/Medium/Hard, né vật cản và cạnh tranh thông minh. |
| **Chế độ chơi** | Free-drive test trong Sandbox. | Quick Race (vòng đời Race đầy đủ). | Career, Quick Race, Time Trial (+ Elimination mở rộng). |
| **Meta & Lưu trữ** | Không lưu dữ liệu. | Results hiển thị thứ hạng/thời gian/thưởng giả lập. | Garage 3D hoàn chỉnh, Nâng cấp, Credits/EXP, Save JSON có backup. |
| **Audio & VFX** | VFX/Audio placeholder tối thiểu để debug trạng thái. | VFX Drift/Nitro/Knockdown & SFX cốt lõi cho playable. | Hệ thống Audio đa lớp (Engine/SFX/BGM) & VFX Shader Graph hoàn chỉnh, tối ưu 60–120 FPS. |

---

## 6. Giả Định & Ranh Giới Phạm Vi (PLAN 01 Assumptions)

Để giữ tài liệu thống nhất và không phát sinh tranh chấp khi triển khai các PLAN sau, các giả định kỹ thuật sau được chốt trong PLAN 01:

1. **Giả định phần cứng mục tiêu PC Windows**:
   - Cấu hình tối thiểu (GTX 1060 / i5-8400 / 8 GB RAM): đạt ổn định **60 FPS** ở `1920×1080` thiết lập Medium.
   - Cấu hình đề nghị (RTX 3060 / i5-12400 / 16 GB RAM): đạt **120 FPS** ở `1920×1080` thiết lập High.
2. **Giả định hệ thống vật lý**: Không dùng `WheelCollider` mặc định của Unity cho gameplay chính; sử dụng `Rigidbody` kết hợp **Custom Arcade Vehicle Physics + 4-Wheel Raycast Suspension** ở `Fixed Timestep = 0.01s` (100 Hz) để kiểm soát hoàn toàn độ bám, góc drift và xử lý trên không.
3. **Giả định gói mở rộng Unity**: `Cinemachine 3.x` và `Unity Splines 2.x` chưa có sẵn trong template hiện tại (`Packages/manifest.json`) và sẽ được cài đặt chính thức ở **PLAN 02**.
4. **Giả định nội dung Garage & Nâng cấp**: Mỗi xe có 4 chỉ số nâng cấp chính (`Top Speed`, `Acceleration`, `Handling`, `Nitro`) và tối đa 5 cấp mỗi chỉ số; sử dụng dữ liệu cấu hình `ScriptableObject` kết hợp lưu tiến trình bằng `JsonUtility`.
5. **Ranh giới tuyệt đối của PLAN 01**: Chỉ tạo bộ tài liệu kiến trúc và thiết kế trong `Documentation/`. Không tạo code C#, không tạo `Assets/_Project/`, không tạo scene/prefab gameplay và không bắt đầu PLAN 02.
