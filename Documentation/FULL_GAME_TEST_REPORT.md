# NEXT SPEED — FULL GAME VERIFICATION & TEST REPORT

> **Mã tài liệu**: `FULL_GAME_TEST_REPORT`  
> **Cập nhật lần cuối**: 2026-11-29  
> **Nguyên tắc ghi nhận**: Chỉ đánh dấu **`DONE AND VERIFIED`** cho những gì đã thực sự chạy và quan sát trực tiếp kết quả. Tuyệt đối không suy diễn hoặc đánh dấu PASS cho code/test/build chưa chạy trong Unity Editor.

---

## 1. Tóm Tắt Trạng Thái Kiểm Chứng Tổng Thể

| Hạng mục | Trạng thái | Kết quả quan sát thực tế |
|---|---|---|
| Cấu trúc `.asmdef` & kiểm tra vòng lặp | **`DONE AND VERIFIED`** | `19/19` file `.asmdef` hợp lệ cú pháp JSON; `0` thiếu tham chiếu nội bộ; `Cycle detected: False`. |
| Kiểm tra tĩnh mã nguồn C# (Script count / Editor leak) | **`DONE AND VERIFIED`** | Tổng `61` file `.cs` dưới `Assets/_Project/Scripts` + `5` file `.cs` dưới `Assets/_Project/Tests`. Không phát hiện `using UnityEditor;` rò rỉ trong runtime scripts ngoài khối bảo vệ. |
| Baseline trước đây (`PLAN 01–02`) | **`DONE AND VERIFIED`** | Đã hoàn thành ở các chặng trước (`PLAN 01` docs, `PLAN 02` build trước đó và `Plan02CoreTests`). |
| Biên dịch Unity Editor cho Full Game modules | **`IMPLEMENTED — PENDING UNITY EDITOR EXECUTION`** | Unity Editor (`PID 11604`) đang mở giữ `Temp/UnityLockfile` nên không chạy `-batchmode`; `Library/ScriptAssemblies/` hiện mới có 7 DLL từ lần build `3:04–3:37 PM` (`Core`, `Input`, `Vehicle`, `UI`, `Editor`, `Tests.EditMode`, `Tests.PlayMode`). 12 module mới (`Save`, `Nitro`, `Drift`, `Airborne`, `Camera`, `Audio`, `VFX`, `Track`, `AI`, `Progression`, `Race`, `Garage`) chưa được Unity Editor focus/compile. |
| Editor Setup Tool (`CompleteGameSetupTool`) | **`IMPLEMENTED — PENDING UNITY EDITOR EXECUTION`** | Đã có code trong [CompleteGameSetupTool.cs](file:///d:/Games/game-unity/Racing-Car/Assets/_Project/Scripts/Editor/CompleteGameSetupTool.cs), chờ người dùng bấm menu `NEXT SPEED → FULL GAME → 1. Build All Assets, Cars, Tracks & Scenes`. Hiện mới có `00_Bootstrap`, `01_MainMenu`, `02_Garage`, `03_Race_City`, `99_Test_Vehicle`; chưa sinh `04_Race_Coastal`, `05_Race_Mountain` và bộ 4 `VehicleData` / `GameCatalog`. |
| EditMode & PlayMode Full Game Tests | **`IMPLEMENTED — PENDING UNITY EDITOR EXECUTION`** | Đã viết [FullGameSystemsEditModeTests.cs](file:///d:/Games/game-unity/Racing-Car/Assets/_Project/Tests/EditMode/FullGameSystemsEditModeTests.cs) (6 test) và [FullGameIntegrationPlayModeTests.cs](file:///d:/Games/game-unity/Racing-Car/Assets/_Project/Tests/PlayMode/FullGameIntegrationPlayModeTests.cs) (2 test), chưa chạy Unity Test Runner sau khi thêm mới. |
| Windows 64-bit Release Build (`Builds/Windows/NEXT SPEED.exe`) | **`NOT BUILT YET — PENDING UNITY EDITOR EXECUTION`** | Thư mục `Builds/Windows` hiện chưa tồn tại trên đĩa. |

---

## 2. Danh Sách Kiểm Thử Đã Viết (Awaiting Unity Test Runner)

### 2.1. EditMode (`Assets/_Project/Tests/EditMode/FullGameSystemsEditModeTests.cs`)

1. `NitroSystem_Tiers_PerfectWindow_Shockwave_And_BrakeCancel`: kiểm tra không bật ở `<15%`, bật `Normal`, mở & kích hoạt `Perfect` window, hủy bằng phanh, kích hoạt `Shockwave` ở `100%` + double-tap (`HasKnockdownAura` / `HasKnockdownImmunity`).
2. `DriftSystem_Entry_NitroCharge_AntiInfiniteGuard_And_NitroCancel`: kiểm tra ngưỡng vào drift `>=80 km/h`, giảm `LateralGripScale`, nạp Nitro, ngắt drift khi bật Nitro, và cơ chế tự ngắt sau `8.0s` chống drift vô hạn.
3. `AirborneSystem_BarrelRoll_Spin360_And_LandingEvaluation`: kiểm tra `RampType.BarrelRoll`, đáp `Clean` / `Hard` / `Wreck`, và hoàn thành `360 Spin`.
4. `SaveManager_AtomicWrite_Reload_And_BackupRecovery`: kiểm tra ghi nguyên tử với đường dẫn tạm, đọc lại JSON, và tự khôi phục từ `.bak` khi file chính bị hỏng.
5. `ProgressionManager_EnforcesOwnership_NonNegativeCredits_MaxUpgradeCap_And_NoDuplicateReward`: kiểm tra không chọn/mua được xe khi thiếu Credits, Credits không âm, trần nâng cấp cấp `5`, và chống cộng trùng phần thưởng cho cùng `raceInstanceGuid`.
6. `RaceParticipant_SequentialCheckpoints_AntiSkip_And_ProgressRanking`: kiểm tra từ chối đi tắt bỏ qua checkpoint, hoàn thành tuần tự 2 vòng và xếp hạng theo `TotalProgressScore`.

*Lưu ý*: bộ test nền tảng trước đây (`Plan02CoreTests.cs`, `Plan03FoundationTests.cs`) vẫn được giữ nguyên.

### 2.2. PlayMode (`Assets/_Project/Tests/PlayMode/FullGameIntegrationPlayModeTests.cs`)

1. `VehicleController_WithNitroAndDrift_BoostsSpeedAndDriftsOnTrack`: kiểm tra tăng tốc `>85 km/h`, vào Drift, bấm Nitro ngắt Drift và tăng tốc vượt baseline.
2. `AIVehicleDriver_SteersAndAcceleratesAlongLoopPath`: kiểm tra AI bám `TrackWaypointPath` chạy vòng kín `>18m` và đạt `>30 km/h`.

*Lưu ý*: `Plan03VehiclePlayModeTests.cs` vẫn được giữ nguyên.

---

## 3. Hướng Dẫn Chạy Kiểm Thử Thực Tế Trong Unity Editor

1. Chuyển cửa sổ sang **Unity Editor** đang mở (Unity sẽ tự động biên dịch 19 `.asmdef` và kiểm tra Console = `0 Errors`).
2. Chạy menu **`NEXT SPEED → FULL GAME → 1. Build All Assets, Cars, Tracks & Scenes`**.
3. Mở **`Window → General → Test Runner`**:
   - Chọn tab **EditMode** → nhấn **Run All**.
   - Chọn tab **PlayMode** → nhấn **Run All**.
4. Playtest trực tiếp chuỗi `00_Bootstrap` → `01_MainMenu` → `02_Garage` → `03_Race_City` / `04_Race_Coastal` / `05_Race_Mountain` → `Pause` / `Results`.
