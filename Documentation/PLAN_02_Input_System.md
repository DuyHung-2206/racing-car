# NEXT SPEED — HỆ THỐNG INPUT SYSTEM (PLAN 02)

> **Mã tài liệu**: `PLAN_02_Input_System`  
> **Asset cấu hình**: `Assets/_Project/Settings/Input/NextSpeed_InputActions.inputactions`  
> **Script chính**: `Assets/_Project/Scripts/Input/InputManager.cs`  
> **Công cụ test tạm**: `Assets/_Project/Scripts/Input/InputDebugTester.cs`

---

## 1. Cấu Hình Action Maps Trong `NextSpeed_InputActions`

### 1.1. Action Map: `Player`
| Action | Action Type | Expected Control Type | Bindings Keyboard | Bindings Gamepad (Mở rộng) |
|---|---|---|---|---|
| `Accelerate` | `Value` | `Axis` | `W`, `Up Arrow` | `<Gamepad>/rightTrigger` |
| `Brake` | `Value` | `Axis` | `S`, `Down Arrow` | `<Gamepad>/leftTrigger` |
| `Steering` | `Value` | `Axis` | `1DAxis (A / D)`, `1DAxis (Left / Right)` | `<Gamepad>/leftStick/x` (Deadzone `0.12–0.95`) |
| `Drift` | `Button` | `Button` | `Space` | `<Gamepad>/buttonEast`, `<Gamepad>/leftShoulder` |
| `Nitro` | `Button` | `Button` | `Left Shift` | `<Gamepad>/buttonSouth`, `<Gamepad>/rightShoulder` |
| `Pause` | `Button` | `Button` | `Escape` | `<Gamepad>/start` |

### 1.2. Action Map: `UI`
| Action | Action Type | Expected Control Type | Bindings |
|---|---|---|---|
| `Navigate` | `PassThrough` | `Vector2` | `WASD`, `Arrow Keys`, `<Gamepad>/dpad`, `<Gamepad>/leftStick` |
| `Submit` | `Button` | `Button` | `Enter`, `NumpadEnter`, `Space`, `<Gamepad>/buttonSouth` |
| `Cancel` | `Button` | `Button` | `Escape`, `Backspace`, `<Gamepad>/buttonEast` |
| `Point` / `Click` / `ScrollWheel` / `MiddleClick` / `RightClick` | `PassThrough` | `Vector2` / `Button` | `<Mouse>/*` chuẩn cho `InputSystemUIInputModule` |

---

## 2. Cơ Chế Cô Lập Input Player vs. UI (`InputManager.cs`)

- `InputManager` cài đặt `ICoreSystem` và lắng nghe `GameManager.OnGameStateChanged`:
  - Khi trạng thái là `Countdown` hoặc `Racing`: gọi `EnablePlayerInput()` (bật `Player`, tắt `UI`).
  - Khi trạng thái là `Initializing`, `MainMenu`, `Loading`, `Garage`, `Paused`, `Results`: gọi `EnableUIInput()` (tắt `Player`, bật `UI`).
- Ngoài ra, các getter `AccelerateValue`, `BrakeValue`, `SteeringValue`, `IsDriftPressed`, `IsNitroPressed` kiểm tra trực tiếp `_playerMap.enabled` trước khi đọc giá trị, bảo đảm **input gameplay trả về `0`/`false` tuyệt đối khi đang thao tác UI**.
- `Pause` trong `Player` map và `Cancel` trong `UI` map được kết nối an toàn với `ApplicationManager.Instance?.HandleEscapeRequest()`.

---

## 3. Công Cụ Kiểm Thử Tạm Thời (`InputDebugTester.cs`)

- Được gắn trong `03_Race_City.unity` và `99_Test_Vehicle.unity` (khi chạy `Plan02SetupTool`).
- Phím `F1`: Ẩn/hiện bảng theo dõi input trên màn hình.
- Phím `F2` (hoặc nút trên overlay): Chuyển đổi trực tiếp giữa `Player` và `UI` ActionMap để kiểm chứng việc chặn input gameplay khi `UI` active.
- Không kết nối bất kỳ logic lái xe nào trong PLAN 02.
