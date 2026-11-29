using System;
using NextSpeed.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NextSpeed.Input
{
    /// <summary>
    /// Provides centralized access to NEXT SPEED InputActionMaps and enforces Player vs UI isolation.
    /// Contains zero vehicle physics or driving logic.
    /// </summary>
    public sealed class InputManager : MonoBehaviour, ICoreSystem
    {
        private const string LogCategory = "InputManager";
        public const string PlayerMapName = "Player";
        public const string UIMapName = "UI";

        public static InputManager Instance { get; private set; }

        [SerializeField] private InputActionAsset inputActions;

        public bool IsInitialized { get; private set; }
        public InputActionAsset InputActions => inputActions;
        public string ActiveMapName { get; private set; } = UIMapName;

        public float AccelerateValue => _playerMap != null && _playerMap.enabled && _accelerateAction != null
            ? _accelerateAction.ReadValue<float>()
            : 0f;

        public float BrakeValue => _playerMap != null && _playerMap.enabled && _brakeAction != null
            ? _brakeAction.ReadValue<float>()
            : 0f;

        public float SteeringValue => _playerMap != null && _playerMap.enabled && _steeringAction != null
            ? _steeringAction.ReadValue<float>()
            : 0f;

        public bool IsDriftPressed => _playerMap != null && _playerMap.enabled && _driftAction != null && _driftAction.IsPressed();
        public bool IsNitroPressed => _playerMap != null && _playerMap.enabled && _nitroAction != null && _nitroAction.IsPressed();

        public event Action OnDriftPerformed;
        public event Action OnNitroPerformed;
        public event Action OnPausePerformed;
        public event Action OnUICancelPerformed;
        public event Action<string> OnActionMapChanged;

        private InputActionMap _playerMap;
        private InputActionMap _uiMap;

        private InputAction _accelerateAction;
        private InputAction _brakeAction;
        private InputAction _steeringAction;
        private InputAction _driftAction;
        private InputAction _nitroAction;
        private InputAction _pauseAction;
        private InputAction _uiCancelAction;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            UnbindEvents();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void SetInputActionsAsset(InputActionAsset asset)
        {
            inputActions = asset;
        }

        public void Initialize()
        {
            if (IsInitialized)
            {
                return;
            }

            if (Instance != null && Instance != this)
            {
                return;
            }

            Instance = this;

            if (inputActions == null)
            {
                DebugLogger.LogError(LogCategory, "InputActionAsset is not assigned on InputManager.", this);
                return;
            }

            CacheMapsAndActions();
            BindEvents();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
                ApplyActionMapForState(GameManager.Instance.CurrentState);
            }
            else
            {
                EnableUIInput();
            }

            IsInitialized = true;
            DebugLogger.Log(LogCategory, $"Initialized. Active ActionMap: {ActiveMapName}", this);
        }

        public void EnablePlayerInput()
        {
            if (_playerMap == null || _uiMap == null)
            {
                return;
            }

            _uiMap.Disable();
            _playerMap.Enable();
            SetActiveMapName(PlayerMapName);
        }

        public void EnableUIInput()
        {
            if (_playerMap == null || _uiMap == null)
            {
                return;
            }

            _playerMap.Disable();
            _uiMap.Enable();
            SetActiveMapName(UIMapName);
        }

        public void DisableAllInput()
        {
            _playerMap?.Disable();
            _uiMap?.Disable();
            SetActiveMapName("None");
        }

        public void SwitchActionMap(string mapName)
        {
            if (string.Equals(mapName, PlayerMapName, StringComparison.OrdinalIgnoreCase))
            {
                EnablePlayerInput();
            }
            else if (string.Equals(mapName, UIMapName, StringComparison.OrdinalIgnoreCase))
            {
                EnableUIInput();
            }
            else
            {
                DebugLogger.LogWarning(LogCategory, $"Unknown ActionMap '{mapName}'.", this);
            }
        }

        private void CacheMapsAndActions()
        {
            _playerMap = inputActions.FindActionMap(PlayerMapName, false);
            _uiMap = inputActions.FindActionMap(UIMapName, false);

            if (_playerMap == null)
            {
                DebugLogger.LogError(LogCategory, "Missing 'Player' ActionMap in InputActionAsset.", this);
            }
            else
            {
                _accelerateAction = _playerMap.FindAction("Accelerate", false);
                _brakeAction = _playerMap.FindAction("Brake", false);
                _steeringAction = _playerMap.FindAction("Steering", false);
                _driftAction = _playerMap.FindAction("Drift", false);
                _nitroAction = _playerMap.FindAction("Nitro", false);
                _pauseAction = _playerMap.FindAction("Pause", false);
            }

            if (_uiMap == null)
            {
                DebugLogger.LogError(LogCategory, "Missing 'UI' ActionMap in InputActionAsset.", this);
            }
            else
            {
                _uiCancelAction = _uiMap.FindAction("Cancel", false);
            }
        }

        private void BindEvents()
        {
            UnbindEvents();

            if (_driftAction != null)
            {
                _driftAction.performed += HandleDriftPerformed;
            }

            if (_nitroAction != null)
            {
                _nitroAction.performed += HandleNitroPerformed;
            }

            if (_pauseAction != null)
            {
                _pauseAction.performed += HandlePausePerformed;
            }

            if (_uiCancelAction != null)
            {
                _uiCancelAction.performed += HandleUICancelPerformed;
            }
        }

        private void UnbindEvents()
        {
            if (_driftAction != null)
            {
                _driftAction.performed -= HandleDriftPerformed;
            }

            if (_nitroAction != null)
            {
                _nitroAction.performed -= HandleNitroPerformed;
            }

            if (_pauseAction != null)
            {
                _pauseAction.performed -= HandlePausePerformed;
            }

            if (_uiCancelAction != null)
            {
                _uiCancelAction.performed -= HandleUICancelPerformed;
            }
        }

        private void HandleGameStateChanged(GameState previous, GameState current)
        {
            ApplyActionMapForState(current);
        }

        private void ApplyActionMapForState(GameState state)
        {
            switch (state)
            {
                case GameState.Countdown:
                case GameState.Racing:
                    EnablePlayerInput();
                    break;
                case GameState.Paused:
                case GameState.MainMenu:
                case GameState.Garage:
                case GameState.Results:
                case GameState.Loading:
                case GameState.Initializing:
                    EnableUIInput();
                    break;
                default:
                    EnableUIInput();
                    break;
            }
        }

        private void HandleDriftPerformed(InputAction.CallbackContext _)
        {
            OnDriftPerformed?.Invoke();
        }

        private void HandleNitroPerformed(InputAction.CallbackContext _)
        {
            OnNitroPerformed?.Invoke();
        }

        private void HandlePausePerformed(InputAction.CallbackContext _)
        {
            OnPausePerformed?.Invoke();
            ApplicationManager.Instance?.HandleEscapeRequest();
        }

        private void HandleUICancelPerformed(InputAction.CallbackContext _)
        {
            OnUICancelPerformed?.Invoke();
            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentState == GameState.Paused ||
                 GameManager.Instance.CurrentState == GameState.Garage))
            {
                ApplicationManager.Instance?.HandleEscapeRequest();
            }
        }

        private void SetActiveMapName(string mapName)
        {
            if (ActiveMapName == mapName)
            {
                return;
            }

            ActiveMapName = mapName;
            DebugLogger.LogVerbose(LogCategory, $"ActionMap switched -> {ActiveMapName}", this);
            OnActionMapChanged?.Invoke(ActiveMapName);
        }
    }
}
