# NEXT SPEED — BÁO CÁO THIẾT LẬP DỰ ÁN UNITY (PLAN 02)

> **Mã tài liệu**: `PLAN_02_Project_Setup`  
> **Trạng thái**: `IMPLEMENTED — AWAITING UNITY EDITOR EXECUTION` (Unity Editor đang mở giữ lockfile nên các bước cần chạy trong Editor chưa thực thi tự động)

---

## 1. Thông Tin Môi Trường & Workspace Đã Kiểm Chứng

- **Workspace thực tế**: `d:\Games\game-unity\Racing-Car` (đường dẫn `D:\UnityProjects\NextSpeed` chưa tồn tại; tuân thủ Rule II.15 mọi thay đổi nằm trong workspace hiện tại).
- **Unity Editor**: `6000.6.5f1` (Unity 6 LTS — `D:\Unity Hub\6000.6.5f1\Editor\Unity.exe`).
- **Template**: Universal 3D (`com.unity.template.urp-blank-17.2.1.tgz`, URP `17.6.0`).
- **Platform Support**: Đã xác minh có `windowsstandalonesupport` (`D:\Unity Hub\6000.6.5f1\Editor\Data\PlaybackEngines\windowsstandalonesupport`).
- **Git**: Đã khởi tạo `.git` (`git version 2.52.0.windows.1`) và tạo `.gitignore` chuẩn Unity tại gốc workspace.

---

## 2. Packages Đã Kiểm Tra & Cài Đặt (`Packages/manifest.json`)

| Package | Khai báo `manifest.json` | Phiên bản phân giải thực tế (`packages-lock.json`) | Trạng thái |
|---|---|---|---|
| `com.unity.inputsystem` | `1.20.0` | `1.20.0` (registry) | Đã có sẵn, hoạt động |
| `com.unity.render-pipelines.universal` | `17.6.0` | `17.6.0` (builtin) | Đã có sẵn, hoạt động |
| `com.unity.ugui` (gồm TextMeshPro) | `2.6.0` | `2.6.0` (builtin) | Đã có sẵn (`Unity.TextMeshPro.asmdef`) |
| `com.unity.test-framework` | `1.8.0` | `1.8.0` | Đã có sẵn |
| `com.unity.cinemachine` | `3.1.8` | `6.6.0` (builtin Unity 6.6 — thuộc nhánh API Cinemachine 3) | Đã thêm vào `manifest.json` & Unity đã import |
| `com.unity.splines` | *(Dependency của Cinemachine)* | `2.8.4` | Tự động giải quyết kèm Cinemachine |

> **Lưu ý**: Không cài đặt trùng hoặc thừa package ngoài phạm vi PLAN 02.

---

## 3. Cấu Trúc Thư Mục Đã Tạo (Phase 02.2)

- Đã tạo đầy đủ cây thư mục `Assets/_Project/` (`Art`, `Audio`, `Materials`, `Models`, `Prefabs`, `Scenes`, `Scripts/*` cho 14 module + `Editor`, `ScriptableObjects`, `Settings/Input`, `Shaders`, `Tests/EditMode`, `UI`, `VFX`) và `Assets/External/`.
- Tuân thủ nghiêm quy tắc **không tạo file C# rỗng** ở các thư mục chưa triển khai (`Vehicle`, `Nitro`, `Drift`, `Airborne`, `Camera`, `AI`, `Track`, `Race`, `Garage`, `Progression`, `Save`).

---

## 4. Cấu Hình Dự Án Windows 64-bit & Unity Settings (`Plan02SetupTool.cs`)

Vì Unity Editor đang mở giữ `Temp/UnityLockfile`, toàn bộ cấu hình `ProjectSettings` và nhập tài nguyên TMP được đóng gói an toàn trong `Assets/_Project/Scripts/Editor/Plan02SetupTool.cs` (`NEXT SPEED → PLAN 02 → 1. Run Full Setup`):

1. **Player Settings**:
   - `productName`: `"NEXT SPEED"`
   - `companyName`: `"NextSpeed Studio"`
   - Target: `StandaloneWindows64`, Architecture: `x86_64`
   - Default Screen: `1920 × 1080`, `FullScreenWindow`, cho phép `resizableWindow` và `allowFullscreenSwitch`.
2. **Serialization & Version Control**:
   - `EditorSettings.serializationMode = SerializationMode.ForceText` (đã xác nhận `m_SerializationMode: 2` sẵn có).
   - `VersionControlSettings`: `Visible Meta Files`.
3. **Physics / Time (`TimeManager.asset`)**:
   - `Fixed Timestep = 0.01f` (100 Hz), `Maximum Allowed Timestep = 0.05f`.
4. **Tags & Layers (`TagManager.asset`)**:
   - Tags: `Player`, `AIOpponent`, `RespawnAnchor`.
   - Layers: `6: TrackGround`, `7: TrackWall`, `8: VehicleBody`, `9: VehicleGhost`, `10: TriggerZone`, `11: CameraBlocker`.
5. **TMP Essential Resources**:
   - Tự động kiểm tra `Assets/TextMesh Pro/Resources/TMP Settings.asset`; nếu thiếu sẽ import từ `TMP Essential Resources.unitypackage` đi kèm Unity 6.
