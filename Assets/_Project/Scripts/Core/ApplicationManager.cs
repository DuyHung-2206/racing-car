using System;
using UnityEngine;

namespace NextSpeed.Core
{
    /// <summary>
    /// Controls application lifecycle actions: Pause, Resume, Escape handling, and Quit.
    /// </summary>
    public sealed class ApplicationManager : MonoBehaviour, ICoreSystem
    {
        private const string LogCategory = "ApplicationManager";

        public static ApplicationManager Instance { get; private set; }

        public bool IsInitialized { get; private set; }
        public bool IsPaused => GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused;

        public event Action<bool> OnPauseStateChanged;

        private GameState _stateBeforePause = GameState.Racing;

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
            if (Instance == this)
            {
                Instance = null;
            }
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
            Time.timeScale = 1f;
            IsInitialized = true;
            DebugLogger.Log(LogCategory, "Initialized.", this);
        }

        public void Pause()
        {
            if (GameManager.Instance == null || IsPaused)
            {
                return;
            }

            GameState current = GameManager.Instance.CurrentState;
            if (current != GameState.Racing && current != GameState.Countdown && current != GameState.Garage)
            {
                return;
            }

            _stateBeforePause = current;
            Time.timeScale = 0f;
            GameManager.Instance.SetState(GameState.Paused);
            OnPauseStateChanged?.Invoke(true);
            DebugLogger.Log(LogCategory, $"Paused from state {_stateBeforePause}.", this);
        }

        public void Resume()
        {
            if (GameManager.Instance == null || !IsPaused)
            {
                return;
            }

            Time.timeScale = 1f;
            GameState restoreState = _stateBeforePause == GameState.Paused ? GameState.MainMenu : _stateBeforePause;
            GameManager.Instance.SetState(restoreState);
            OnPauseStateChanged?.Invoke(false);
            DebugLogger.Log(LogCategory, $"Resumed to state {restoreState}.", this);
        }

        public void TogglePause()
        {
            if (IsPaused)
            {
                Resume();
            }
            else
            {
                Pause();
            }
        }

        public void HandleEscapeRequest()
        {
            if (GameManager.Instance == null)
            {
                return;
            }

            switch (GameManager.Instance.CurrentState)
            {
                case GameState.Racing:
                case GameState.Countdown:
                    Pause();
                    break;
                case GameState.Paused:
                    Resume();
                    break;
                case GameState.Garage:
                    SceneLoader.Instance?.LoadScene(SceneNames.MainMenu, GameState.MainMenu);
                    break;
            }
        }

        public void QuitApplication()
        {
            Time.timeScale = 1f;
            GameSettings.Instance?.Save();
            DebugLogger.Log(LogCategory, "QuitApplication requested.", this);

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnApplicationQuit()
        {
            Time.timeScale = 1f;
            GameSettings.Instance?.Save();
        }
    }
}
