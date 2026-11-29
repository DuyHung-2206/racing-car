using NextSpeed.Core;
using NextSpeed.Input;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NextSpeed.Vehicle.Input
{
    /// <summary>
    /// Allocation-free snapshot of PLAN 03 driving controls.
    /// </summary>
    public struct VehicleControlInput
    {
        public float Throttle;
        public float Brake;
        public float Steer;
    }

    /// <summary>
    /// Reads PLAN 03 driving inputs (W/S/A/D, Arrow keys, Pause) from the existing Input System.
    /// Reuses InputManager when launched from 00_Bootstrap, or binds directly to the shared
    /// NextSpeed_InputActions asset when testing 99_Test_Vehicle standalone.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VehicleInputHandler : MonoBehaviour
    {
        private const string LogCategory = "VehicleInputHandler";

        [Header("Shared Input Asset (Fallback when playing Test Scene directly)")]
        [SerializeField] private InputActionAsset fallbackInputActions;

        private InputActionAsset _runtimeActionsInstance;
        private InputActionMap _fallbackPlayerMap;
        private InputAction _accelerateAction;
        private InputAction _brakeAction;
        private InputAction _steeringAction;
        private InputAction _pauseAction;

        private bool _hasManualOverride;
        private VehicleControlInput _manualOverride;

        public VehicleControlInput CurrentInput { get; private set; }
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
            CurrentInput = ReadInput();
        }

        public void SetFallbackInputAsset(InputActionAsset asset)
        {
            fallbackInputActions = asset;
            if (isActiveAndEnabled)
            {
                InitializeFallbackIfNeeded();
            }
        }

        /// <summary>
        /// Allows automated PlayMode tests to inject deterministic controls without hardware input.
        /// </summary>
        public void SetManualInputOverride(float throttle, float brake, float steer)
        {
            _hasManualOverride = true;
            _manualOverride = new VehicleControlInput
            {
                Throttle = Mathf.Clamp01(throttle),
                Brake = Mathf.Clamp01(brake),
                Steer = Mathf.Clamp(steer, -1f, 1f)
            };
            CurrentInput = _manualOverride;
        }

        public void ClearManualInputOverride()
        {
            _hasManualOverride = false;
            CurrentInput = default;
        }

        public VehicleControlInput ReadInput()
        {
            if (_hasManualOverride)
            {
                return _manualOverride;
            }

            if (IsUsingGlobalInputManager)
            {
                return new VehicleControlInput
                {
                    Throttle = Mathf.Clamp01(InputManager.Instance.AccelerateValue),
                    Brake = Mathf.Clamp01(InputManager.Instance.BrakeValue),
                    Steer = Mathf.Clamp(InputManager.Instance.SteeringValue, -1f, 1f)
                };
            }

            if (_fallbackPlayerMap == null || !_fallbackPlayerMap.enabled)
            {
                return default;
            }

            return new VehicleControlInput
            {
                Throttle = _accelerateAction != null ? Mathf.Clamp01(_accelerateAction.ReadValue<float>()) : 0f,
                Brake = _brakeAction != null ? Mathf.Clamp01(_brakeAction.ReadValue<float>()) : 0f,
                Steer = _steeringAction != null ? Mathf.Clamp(_steeringAction.ReadValue<float>(), -1f, 1f) : 0f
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
                // Clone the asset at runtime so enabling actions never dirties the asset file in Editor.
                _runtimeActionsInstance = Instantiate(fallbackInputActions);
                _fallbackPlayerMap = _runtimeActionsInstance.FindActionMap(InputManager.PlayerMapName, false);
                if (_fallbackPlayerMap != null)
                {
                    _accelerateAction = _fallbackPlayerMap.FindAction("Accelerate", false);
                    _brakeAction = _fallbackPlayerMap.FindAction("Brake", false);
                    _steeringAction = _fallbackPlayerMap.FindAction("Steering", false);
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
