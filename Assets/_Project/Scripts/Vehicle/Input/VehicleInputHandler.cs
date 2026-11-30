using NextSpeed.Core;
using NextSpeed.Input;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NextSpeed.Vehicle.Input
{
    /// <summary>
    /// Backward-compatible control snapshot used by PLAN 03 debug HUD & tests.
    /// </summary>
    public struct VehicleControlInput
    {
        public float Throttle;
        public float Brake;
        public float Steer;
    }

    /// <summary>
    /// Reads Player driving inputs (Throttle, Brake, Steering, Drift/360 Double-Tap, Nitro/Shockwave Double-Tap, Pause).
    /// Supports both global InputManager (from 00_Bootstrap) and standalone test scenes.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VehicleInputHandler : MonoBehaviour, IVehicleInputSource
    {
        private const string LogCategory = "VehicleInputHandler";
        private const float NitroDoubleTapWindowSec = 0.35f;
        private const float Spin360DoubleTapWindowSec = 0.30f;

        [Header("Shared Input Asset (Fallback when playing Test Scene directly)")]
        [SerializeField] private InputActionAsset fallbackInputActions;

        private InputActionAsset _runtimeActionsInstance;
        private InputActionMap _fallbackPlayerMap;
        private InputAction _accelerateAction;
        private InputAction _brakeAction;
        private InputAction _steeringAction;
        private InputAction _driftAction;
        private InputAction _nitroAction;
        private InputAction _pauseAction;

        private bool _inputEnabled = true;
        private bool _autoAccelerate;
        private bool _hasManualOverride;
        private VehicleDriveInput _manualOverride;

        // Edge-triggered & double-tap latches consumed in FixedUpdate
        private bool _pendingDriftPressed;
        private bool _pendingSpin360DoubleTap;
        private bool _pendingNitroPressed;
        private bool _pendingNitroDoubleTap;
        private bool _wasDriftDown;
        private bool _wasNitroDown;
        private float _lastDriftPressTime = -10f;
        private float _lastNitroPressTime = -10f;

        public VehicleControlInput CurrentInput { get; private set; }
        public VehicleDriveInput DriveInput => BuildDriveInputFrame(consumeLatches: false);
        public bool IsUsingGlobalInputManager => InputManager.Instance != null && InputManager.Instance.IsInitialized;

        private void OnEnable()
        {
            InitializeFallbackIfNeeded();
        }

        private void OnDisable()
        {
            DisableFallbackActions();
        }

        private void OnDestroy()
        {
            if (_pauseAction != null)
            {
                _pauseAction.performed -= HandleFallbackPause;
            }

            if (_runtimeActionsInstance != null)
            {
                Destroy(_runtimeActionsInstance);
                _runtimeActionsInstance = null;
            }
        }

        private void Update()
        {
            if (!_inputEnabled)
            {
                CurrentInput = default;
                return;
            }

            if (!_hasManualOverride)
            {
                if (Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame)
                {
                    _autoAccelerate = !_autoAccelerate;
                    GameEvents.RaiseRaceCallout(
                        _autoAccelerate ? "AUTO-ACCEL: ON (T)" : "AUTO-ACCEL: OFF (T)",
                        new Color(0f, 0.9f, 1f, 1f));
                }

                SampleEdgeAndDoubleTapButtons();
            }

            VehicleDriveInput raw = ReadContinuousAxes();
            if (_autoAccelerate && raw.Brake < 0.1f && !_hasManualOverride)
            {
                raw.Throttle = 1f;
            }
            CurrentInput = new VehicleControlInput
            {
                Throttle = raw.Throttle,
                Brake = raw.Brake,
                Steer = raw.Steer
            };
        }

        public void SetInputEnabled(bool enabled)
        {
            _inputEnabled = enabled;
            if (!enabled)
            {
                CurrentInput = default;
                _pendingDriftPressed = false;
                _pendingSpin360DoubleTap = false;
                _pendingNitroPressed = false;
                _pendingNitroDoubleTap = false;
            }
        }

        public void SetFallbackInputAsset(InputActionAsset asset)
        {
            fallbackInputActions = asset;
            if (isActiveAndEnabled)
            {
                InitializeFallbackIfNeeded();
            }
        }

        public void SetManualInputOverride(float throttle, float brake, float steer)
        {
            SetManualInputOverride(new VehicleDriveInput
            {
                Throttle = Mathf.Clamp01(throttle),
                Brake = Mathf.Clamp01(brake),
                Steer = Mathf.Clamp(steer, -1f, 1f)
            });
        }

        public void SetManualInputOverride(VehicleDriveInput driveInput)
        {
            _hasManualOverride = true;
            _manualOverride = driveInput;
            CurrentInput = new VehicleControlInput
            {
                Throttle = driveInput.Throttle,
                Brake = driveInput.Brake,
                Steer = driveInput.Steer
            };
        }

        public void ClearManualInputOverride()
        {
            _hasManualOverride = false;
            _manualOverride = default;
            CurrentInput = default;
        }

        public VehicleControlInput ReadInput()
        {
            VehicleDriveInput frame = ReadContinuousAxes();
            return new VehicleControlInput
            {
                Throttle = frame.Throttle,
                Brake = frame.Brake,
                Steer = frame.Steer
            };
        }

        public VehicleDriveInput ConsumeFixedDriveInput()
        {
            return BuildDriveInputFrame(consumeLatches: true);
        }

        private VehicleDriveInput BuildDriveInputFrame(bool consumeLatches)
        {
            if (!_inputEnabled)
            {
                return default;
            }

            if (_hasManualOverride)
            {
                VehicleDriveInput manual = _manualOverride;
                if (consumeLatches)
                {
                    _manualOverride.DriftPressed = false;
                    _manualOverride.NitroPressed = false;
                    _manualOverride.NitroDoubleTap = false;
                    _manualOverride.Spin360DoubleTap = false;
                }

                return manual;
            }

            VehicleDriveInput frame = ReadContinuousAxes();
            if (_autoAccelerate && frame.Brake < 0.1f)
            {
                frame.Throttle = 1f;
            }
            frame.DriftPressed = _pendingDriftPressed;
            frame.Spin360DoubleTap = _pendingSpin360DoubleTap;
            frame.NitroPressed = _pendingNitroPressed;
            frame.NitroDoubleTap = _pendingNitroDoubleTap;

            if (consumeLatches)
            {
                _pendingDriftPressed = false;
                _pendingSpin360DoubleTap = false;
                _pendingNitroPressed = false;
                _pendingNitroDoubleTap = false;
            }

            return frame;
        }

        private void SampleEdgeAndDoubleTapButtons()
        {
            bool driftDown;
            bool nitroDown;

            if (IsUsingGlobalInputManager)
            {
                driftDown = InputManager.Instance.IsDriftPressed;
                nitroDown = InputManager.Instance.IsNitroPressed;
            }
            else if (_fallbackPlayerMap != null && _fallbackPlayerMap.enabled)
            {
                driftDown = _driftAction != null && _driftAction.IsPressed();
                nitroDown = _nitroAction != null && _nitroAction.IsPressed();
            }
            else
            {
                driftDown = false;
                nitroDown = false;
            }

            float now = Time.unscaledTime;

            if (driftDown && !_wasDriftDown)
            {
                _pendingDriftPressed = true;
                if (now - _lastDriftPressTime <= Spin360DoubleTapWindowSec)
                {
                    _pendingSpin360DoubleTap = true;
                    _lastDriftPressTime = -10f;
                }
                else
                {
                    _lastDriftPressTime = now;
                }
            }

            if (nitroDown && !_wasNitroDown)
            {
                _pendingNitroPressed = true;
                if (now - _lastNitroPressTime <= NitroDoubleTapWindowSec)
                {
                    _pendingNitroDoubleTap = true;
                    _lastNitroPressTime = -10f;
                }
                else
                {
                    _lastNitroPressTime = now;
                }
            }

            _wasDriftDown = driftDown;
            _wasNitroDown = nitroDown;
        }

        private VehicleDriveInput ReadContinuousAxes()
        {
            if (_hasManualOverride)
            {
                return _manualOverride;
            }

            float steerSens = GameSettings.Instance != null ? GameSettings.Instance.Current.steeringSensitivity : 1f;

            if (IsUsingGlobalInputManager)
            {
                return new VehicleDriveInput
                {
                    Throttle = Mathf.Clamp01(InputManager.Instance.AccelerateValue),
                    Brake = Mathf.Clamp01(InputManager.Instance.BrakeValue),
                    Steer = Mathf.Clamp(InputManager.Instance.SteeringValue * steerSens, -1f, 1f),
                    DriftHeld = InputManager.Instance.IsDriftPressed
                };
            }

            if (_fallbackPlayerMap == null || !_fallbackPlayerMap.enabled)
            {
                return default;
            }

            return new VehicleDriveInput
            {
                Throttle = _accelerateAction != null ? Mathf.Clamp01(_accelerateAction.ReadValue<float>()) : 0f,
                Brake = _brakeAction != null ? Mathf.Clamp01(_brakeAction.ReadValue<float>()) : 0f,
                Steer = _steeringAction != null ? Mathf.Clamp(_steeringAction.ReadValue<float>() * steerSens, -1f, 1f) : 0f,
                DriftHeld = _driftAction != null && _driftAction.IsPressed()
            };
        }

        private void InitializeFallbackIfNeeded()
        {
            if (IsUsingGlobalInputManager)
            {
                return;
            }

            if (_runtimeActionsInstance == null && fallbackInputActions != null)
            {
                _runtimeActionsInstance = Instantiate(fallbackInputActions);
                _fallbackPlayerMap = _runtimeActionsInstance.FindActionMap(InputManager.PlayerMapName, false);
                if (_fallbackPlayerMap != null)
                {
                    _accelerateAction = _fallbackPlayerMap.FindAction("Accelerate", false);
                    _brakeAction = _fallbackPlayerMap.FindAction("Brake", false);
                    _steeringAction = _fallbackPlayerMap.FindAction("Steering", false);
                    _driftAction = _fallbackPlayerMap.FindAction("Drift", false);
                    _nitroAction = _fallbackPlayerMap.FindAction("Nitro", false);
                    _pauseAction = _fallbackPlayerMap.FindAction("Pause", false);

                    if (_pauseAction != null)
                    {
                        _pauseAction.performed += HandleFallbackPause;
                    }
                }
                else
                {
                    DebugLogger.LogWarning(LogCategory, "Fallback InputActionAsset is missing the 'Player' ActionMap.", this);
                }
            }

            _fallbackPlayerMap?.Enable();
        }

        private void DisableFallbackActions()
        {
            _fallbackPlayerMap?.Disable();
        }

        private static void HandleFallbackPause(InputAction.CallbackContext _)
        {
            ApplicationManager.Instance?.HandleEscapeRequest();
        }
    }
}
