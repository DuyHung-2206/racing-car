# NEXT SPEED — BÁO CÁO KIỂM THỬ PLAN 02 (TEST REPORT)

> **Mã tài liệu**: `PLAN_02_Test_Report`  
> **Cập nhật thực tế**: 2026-11-29 (Sau khi kiểm tra trực tiếp `Logs/Editor.log` và thư mục dự án)

---

## 1. Các Hạng Mục Đã Xác Minh Thực Tế (Observed PASS)

| STT | Hạng mục kiểm thử | Bằng chứng thực tế quan sát được | Kết quả |
|---|---|---|---|
| 1 | Unity Project & URP hoạt động | Unity `6000.6.5f1` mở sạch; `PC_RPAsset` active trong `QualitySettings`. | **PASS** |
| 2 | Biên dịch toàn bộ 5 Assemblies | `Library/ScriptAssemblies/`: `NextSpeed.Core.dll`, `NextSpeed.Input.dll`, `NextSpeed.UI.dll`, `NextSpeed.Editor.dll`, `NextSpeed.Tests.EditMode.dll` (0 `error CS`). | **PASS** |
| 3 | Package Resolution | `Packages/packages-lock.json`: `InputSystem 1.20.0`, `Cinemachine 6.6.0 (builtin)`, `Splines 2.8.4`, `uGUI/TMP 2.6.0`, `URP 17.6.0` không lỗi. | **PASS** |
| 4 | TMP Essential Resources & InputActions | `Assets/TextMesh Pro/Resources/TMP Settings.asset = True`; `Logs/Editor.log`: `InputActions=True, TMP=True, Cinemachine=True`. | **PASS** |
| 5 | 5 Scenes & Build Settings | Đã tạo đủ `00_Bootstrap.unity` → `99_Test_Vehicle.unity` và đăng ký index `0..4` trong `EditorBuildSettings.asset`. | **PASS** |
| 6 | Tags & Layers | `TagManager.asset` đã có `Player`, `AIOpponent`, `RespawnAnchor` và Layers `6..11`. | **PASS** |
| 7 | Windows 64-bit Build | `Logs/Editor.log`: `Windows Build Result=Succeeded, Errors=0, Warnings=4, Size=108167053 bytes, Output=D:/Games/game-unity/Racing-Car/Builds/Windows64/NEXT SPEED.exe` (`NEXT SPEED.exe` tồn tại trên đĩa). | **PASS** |

---

## 2. Lưu Ý Phát Hiện & Hạng Mục Kiểm Thử Thủ Công Trong Play Mode

| Mục | Tình trạng | Ghi chú |
|---|---|---|
| `TimeManager.asset` `Fixed Timestep` | **ĐÃ PHÁT HIỆN & XỬ LÝ CHUYỂN TIẾP** | Log ghi nhận `FixedDelta=0,020s` vì Unity 6 dùng `RationalTime` trong `TimeManager.asset`. `Plan03Phase01SetupTool.cs` đã bổ sung `Time.fixedDeltaTime = 0.01f` để chốt ở Phase 03.1. |
| NUnit Test Runner (`Plan02CoreTests`) & Playtest tương tác trên UI/Build `.exe` | **CHỜ XÁC NHẬN THỦ CÔNG** | Không có kết quả XML TestRunner hay log PlayMode/exe runtime tự động được ghi lại trên đĩa; cần người dùng bấm Play kiểm tra trực tiếp nếu chưa chạy. |
