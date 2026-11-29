# NEXT SPEED — CÁC QUYẾT ĐỊNH KỸ THUẬT TRỌNG YẾU / ADR (PLAN 01)

> **Mã tài liệu**: `PLAN_01_Technical_Decisions`  
> **Trạng thái**: Baseline Locked (PLAN 01)  
> **Mục tiêu**: Ghi nhận lý do, phương án loại bỏ và điều kiện xem xét lại cho 12 quyết định kiến trúc (Architecture Decision Records) của NEXT SPEED.

---

## Danh Mục Quyết Định (ADRs)

### ADR-001: Chọn Unity 3D LTS (`6000.6.5f1`) và Universal Render Pipeline (URP `17.6.0`)
- **Bối cảnh**: Cần engine đa năng cho PC Windows với tốc độ dựng hình cao, hỗ trợ Shader Graph, Particle/Post-processing hiện đại cho phong cách Futuristic Racing.
- **Quyết định**: Sử dụng đúng phiên bản hiện có của workspace là Unity `6000.6.5f1` cùng URP `17.6.0`.
- **Phương án bị loại**: Built-in Render Pipeline (cũ, thiếu Shader Graph hiện đại), HDRP (quá nặng cho mục tiêu 60 FPS trên GTX 1060 và không cần thiết cho phong cách Arcade).
- **Hệ quả**: Đạt cân bằng tốt giữa ánh sáng Bloom/Emissive Futuristic và hiệu năng 60–120 FPS; cần quản lý chặt overdraw của VFX trong URP.
- **Điều kiện xem xét lại**: Không đổi trừ khi nâng patch LTS chính thức trong cùng nhánh 6000.x để vá lỗi engine nghiêm trọng.

### ADR-002: Custom Arcade Vehicle Physics + 4-Wheel Raycast Suspension thay vì `WheelCollider`
- **Bối cảnh**: `WheelCollider` của Unity PhysX thiết kế theo hướng mô phỏng lốp thực tế (Pacejka), dễ bị lật xe, nảy bất thường ở tốc độ > 250 km/h và khó tinh chỉnh cảm giác Drift Arcade.
- **Quyết định**: Dùng `Rigidbody` kết hợp **Custom Arcade Vehicle Physics** và **4 tia Raycast Suspension** ở 4 góc gầm xe.
- **Phương án bị loại**: `WheelCollider` chuẩn của Unity (khó kiểm soát góc drift ổn định ở tốc độ cao), vật lý Kinematic không dùng `Rigidbody` (xử lý va chạm tường/xe và dốc nhảy thiếu tự nhiên).
- **Hệ quả**: Kiểm soát hoàn toàn đường cong tăng tốc, góc trượt Drift (`15°–45°`), bám đường và tư thế bay trên không; phải tự viết bài toán lò xo giảm chấn raycast (~100–150 dòng code gọn).
- **Điều kiện xem xét lại**: Nếu trong `PLAN 03` thử nghiệm trên dốc nghiêng `30°` cho thấy raycast gây nảy bánh không khắc phục được sau 2 vòng chỉnh thông số.

### ADR-003: Cố định `Fixed Timestep = 0.01s` (100 Hz) và `RigidbodyInterpolation.Interpolate`
- **Bối cảnh**: Xe đạt tới 320+ km/h (`~90 m/s`). Ở mức mặc định `0.02s` (50 Hz), mỗi bước vật lý xe đi tới `1.8m`, dễ gây sai số raycast suspension, kẹt tường và thiếu mượt ở màn hình 120 Hz.
- **Quyết định**: Đặt `Time.fixedDeltaTime = 0.01f` (100 Hz), `maxAllowedTimestep = 0.05f`, bật `Interpolate` và `ContinuousDynamic` cho mọi `Rigidbody` xe.
- **Phương án bị loại**: Giữ mặc định `0.02s` (rủi ro tunneling cao ở tốc độ Shockwave).
- **Hệ quả**: Độ chính xác va chạm và độ nhạy tay lái tăng gấp đôi; chi phí CPU vật lý tăng nhưng vẫn rất nhẹ với tối đa 8 xe trên PC.
- **Điều kiện xem xét lại**: Nếu profiling trên CPU tối thiểu (i5-8400) ở PLAN 14 cho thấy Physics chiếm > `3.5ms/frame`.

### ADR-004: Sử dụng Unity Input System (`1.20.0`) theo hướng Data-Driven
- **Bối cảnh**: Dự án cần Keyboard mượt cho PC Windows và hỗ trợ mở rộng Gamepad, đồng thời tách biệt hoàn toàn Input khỏi Physics để AI và Player dùng chung bộ máy xe.
- **Quyết định**: Sử dụng `com.unity.inputsystem` (`1.20.0`) bọc sau interface `IVehicleInput` xuất `VehicleInputFrame`.
- **Phương án bị loại**: Legacy Input Manager (`Input.GetAxis` — khó quản lý Action Maps và thiết bị Gamepad hiện đại).
- **Hệ quả**: Dễ dàng chuyển Action Map (`Driving` / `UI` / `Garage`), xử lý double-tap chính xác và mở rộng rebind phím về sau.
- **Điều kiện xem xét lại**: Không đổi.

### ADR-005: Sử dụng Cinemachine 3.x cho Chase Camera & Garage Camera
- **Bối cảnh**: Camera đua xe Arcade cần bám mượt, chuyển tiếp FOV, chống xuyên tường và rung động khi va chạm/Nitro mà không viết lại toàn bộ hệ thống damping thủ công.
- **Quyết định**: Cài đặt `com.unity.cinemachine` (3.x) ở PLAN 02 và đóng gói hoàn toàn trong module `NextSpeed.Camera`.
- **Phương án bị loại**: Tự code script `CameraFollow` thuần `Vector3.Lerp` (thiếu hệ thống blend camera mượt giữa Countdown / Racing / Finished / Garage và dễ jitter).
- **Hệ quả**: Tận dụng được Cinemachine Impulse cho va chạm/Shockwave và Camera Collider chống xuyên tường; cần tuân thủ API mới của Cinemachine 3.x (`CinemachineCamera`).
- **Điều kiện xem xét lại**: Nếu Cinemachine 3.x phát sinh xung đột update không giải quyết được với `Interpolate` ở 120 FPS (luôn có thể giữ interface và thay implementation bên trong `NextSpeed.Camera`).

### ADR-006: Sử dụng `Unity.Splines` (2.x) làm trục đường đua & dẫn đường AI
- **Bối cảnh**: Cả hệ thống xếp hạng (`RaceProgress`), hồi sinh xe (`Respawn`), đường chạy AI và tạo dải đường đua đều cần một hệ tọa độ dọc tuyến đường chính xác.
- **Quyết định**: Cài đặt `com.unity.splines` (2.x) ở PLAN 02 và bọc sau `ITrackQuery` trong module `NextSpeed.Track`.
- **Phương án bị loại**: Mảng Transform Waypoint rời rạc (tính khoảng cách tiến độ cuộc đua bị giật bậc ở khúc cua gắt và khó tính tiếp tuyến mượt cho AI Pure Pursuit).
- **Hệ quả**: Tính chính xác quãng đường đến mét, hướng tiếp tuyến và độ cong khúc cua cho AI lẫn hệ thống hồi sinh.
- **Điều kiện xem xét lại**: Không đổi; có thể cache bảng lookup mẫu (LUT) theo khoảng cách nếu cần tối ưu CPU ở PLAN 14.

### ADR-007: Cấu hình bằng `ScriptableObject` + Bộ tính chỉ số nâng cấp Runtime
- **Bối cảnh**: Nghiêm cấm hardcode thông số xe/đường đua/AI; cần hỗ trợ 8–12 xe và nâng cấp 4 chỉ số mà không làm hỏng dữ liệu gốc.
- **Quyết định**: Thông số tĩnh đặt trong `CarConfig`, `TrackConfig`, `AIConfig` (`ScriptableObject` chỉ đọc lúc chạy). Khi xe spawn, một struct `ResolvedCarStats` tính kết quả từ `CarConfig` + cấp nâng cấp trong `PlayerSaveData`.
- **Phương án bị loại**: Sửa trực tiếp trường của `ScriptableObject` khi nâng cấp (gây rò rỉ dữ liệu giữa các lần chơi trong Editor) hoặc lưu JSON toàn bộ thông số vật lý xe.
- **Hệ quả**: An toàn dữ liệu tuyệt đối, designer cân bằng thông số trực quan trong Inspector.
- **Điều kiện xem xét lại**: Không đổi.

### ADR-008: Lưu trữ JSON cục bộ (`JsonUtility`) với cơ chế Atomic Write + Backup
- **Bối cảnh**: Dự án offline không cần database phức tạp, nhưng phải chống mất save khi crash hoặc tắt nóng ứng dụng.
- **Quyết định**: Dùng `UnityEngine.JsonUtility` (0 dependency ngoài, siêu nhanh) lưu `PlayerSaveData` theo quy trình: ghi `save.json.tmp` + checksum → sao lưu `save.json.bak` → thay thế `save.json`.
- **Phương án bị loại**: `PlayerPrefs` (giới hạn dung lượng, khó backup/migrate cấu trúc), `BinaryFormatter` (bị cảnh báo bảo mật và lỗi tương thích phiên bản .NET), SQLite (dư thừa cho dữ liệu nhỏ).
- **Hệ quả**: Dễ đọc/debug khi phát triển, dễ nâng cấp qua trường `saveVersion`.
- **Điều kiện xem xét lại**: Nếu mở rộng tính năng cần lưu dữ liệu Ghost Replay nhị phân lớn ở bản sau (tách file replay riêng, giữ `save.json` cho tiến trình).

### ADR-009: Tách Assembly Definition (`.asmdef`), Event Bus Định Kiểu & Composition Root tại `Bootstrap`
- **Bối cảnh**: Dự án gồm 18 module dễ biến thành mã rối (spaghetti code) hoặc phụ thuộc vòng tròn nếu nằm chung `Assembly-CSharp`.
- **Quyết định**: Chia `.asmdef` theo 5 tầng DAG, dùng `GameEventBus` phát sự kiện dạng `struct` và khởi tạo các dịch vụ cốt lõi trong scene `Bootstrap`.
- **Phương án bị loại**: Singleton tĩnh `Instance` rải rác khắp nơi (khó test độc lập, dễ tạo God Object và phụ thuộc ẩn).
- **Hệ quả**: Trình biên dịch cưỡng chế kiến trúc sạch, dễ viết Unit Test (`EditMode`/`PlayMode`) cho Nitro/Drift/Progression/Save.
- **Điều kiện xem xét lại**: Không đổi.

### ADR-010: Object Pooling Bắt Buộc Cho VFX, Skidmarks & SFX
- **Bối cảnh**: Ở tốc độ cao với 4–8 xe cùng Drift, Nitro và va chạm, việc `Instantiate`/`Destroy` liên tục sẽ gây GC spike làm giật khung hình.
- **Quyết định**: Mọi hạt VFX, vệt lốp và `AudioSource` tạm thời phải lấy từ Pool khởi tạo sẵn khi load race.
- **Phương án bị loại**: `Instantiate` và `Destroy` tự do khi có va chạm hoặc stunt.
- **Hệ quả**: Giữ `0 B GC Alloc` trong pha `Racing`.
- **Điều kiện xem xét lại**: Không đổi.

### ADR-011: Tách Prefab Vật Lý và Prefab Hình Ảnh (Physics / Visual Prefab Separation)
- **Bối cảnh**: Cần đảm bảo UI/Visuals không chạm vào `Rigidbody` và giúp hoán đổi model xe hoặc dùng model trưng bày trong Garage dễ dàng.
- **Quyết định**: Mỗi mẫu xe gồm `PF_Car_<ID>_Physics` (root có `Rigidbody`, collider, raycast points) và `PF_Car_<ID>_Visual` (mesh, bánh xe, điểm gắn VFX, gắn làm con hoặc đồng bộ theo `VisualRoot`). Trong Garage chỉ nạp `Visual` để trưng bày.
- **Phương án bị loại**: Gộp tất cả mesh chi tiết, collider, audio, script vật lý vào chung 1 prefab đơn khối.
- **Hệ quả**: Garage nhẹ, không chạy physics thừa; dễ bảo trì LOD và collider riêng.
- **Điều kiện xem xét lại**: Không đổi.

### ADR-012: Offline-First Architecture (Không Triển Khai Multiplayer Nhưng Giữ Giao Diện Mở)
- **Bối cảnh**: Đề bài quy định rõ Multiplayer Online nằm ngoài phạm vi ban đầu, chế độ ban đầu là Offline với AI.
- **Quyết định**: Toàn bộ vòng đời đua và `RaceManager` vận hành cục bộ 100%, không tích hợp Netcode/Photon/Server. Mọi tay đua tham gia dưới dạng `IRaceParticipant` nhận input từ `IVehicleInput`.
- **Phương án bị loại**: Tích hợp sẵn thư viện Networking (tăng độ phức tạp gấp nhiều lần và vi phạm phạm vi PLAN 01).
- **Hệ quả**: Tập trung tối đa chất lượng cảm giác lái, AI và hoàn thiện sản phẩm đúng tiến độ 15 PLAN.
- **Điều kiện xem xét lại**: Chỉ xem xét ở dự án v2.0 sau khi hoàn tất PLAN 15.
