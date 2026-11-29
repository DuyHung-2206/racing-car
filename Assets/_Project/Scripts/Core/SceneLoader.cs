using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NextSpeed.Core
{
    /// <summary>
    /// Handles validated asynchronous scene transitions with loading state synchronization.
    /// </summary>
    public sealed class SceneLoader : MonoBehaviour, ICoreSystem
    {
        private const string LogCategory = "SceneLoader";

        public static SceneLoader Instance { get; private set; }

        public bool IsInitialized { get; private set; }
        public bool IsLoading { get; private set; }
        public string CurrentSceneName => SceneManager.GetActiveScene().name;

        public event Action<string> OnSceneLoadStarted;
        public event Action<float> OnSceneLoadProgress;
        public event Action<string> OnSceneLoadCompleted;
        public event Action<string, string> OnSceneLoadFailed;

        private Coroutine _activeLoadCoroutine;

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
            IsLoading = false;
            IsInitialized = true;
            DebugLogger.Log(LogCategory, $"Initialized. Active scene: {CurrentSceneName}", this);
        }

        public bool SceneExists(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                return false;
            }

            return Application.CanStreamedLevelBeLoaded(sceneName);
        }

        public bool LoadScene(string sceneName, GameState targetStateAfterLoad)
        {
            if (IsLoading)
            {
                DebugLogger.LogWarning(LogCategory, $"Ignored load request for '{sceneName}' while another scene is loading.", this);
                return false;
            }

            if (string.IsNullOrWhiteSpace(sceneName))
            {
                const string reason = "Scene name is null or empty.";
                DebugLogger.LogError(LogCategory, reason, this);
                OnSceneLoadFailed?.Invoke(sceneName ?? string.Empty, reason);
                return false;
            }

            if (!SceneExists(sceneName))
            {
                string reason = $"Scene '{sceneName}' is not registered in Build Settings / Build Profiles or cannot be loaded.";
                DebugLogger.LogError(LogCategory, reason, this);
                OnSceneLoadFailed?.Invoke(sceneName, reason);
                return false;
            }

            if (Time.timeScale != 1f)
            {
                Time.timeScale = 1f;
            }

            _activeLoadCoroutine = StartCoroutine(LoadSceneAsyncRoutine(sceneName, targetStateAfterLoad));
            return true;
        }

        private IEnumerator LoadSceneAsyncRoutine(string sceneName, GameState targetStateAfterLoad)
        {
            IsLoading = true;
            GameManager.Instance?.SetState(GameState.Loading);
            OnSceneLoadStarted?.Invoke(sceneName);
            DebugLogger.Log(LogCategory, $"Loading scene '{sceneName}'...", this);

            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            if (operation == null)
            {
                IsLoading = false;
                const string reason = "SceneManager.LoadSceneAsync returned null.";
                DebugLogger.LogError(LogCategory, $"{reason} Scene: '{sceneName}'.", this);
                OnSceneLoadFailed?.Invoke(sceneName, reason);
                yield break;
            }

            while (!operation.isDone)
            {
                float progress = Mathf.Clamp01(operation.progress / 0.9f);
                OnSceneLoadProgress?.Invoke(progress);
                yield return null;
            }

            OnSceneLoadProgress?.Invoke(1f);
            IsLoading = false;
            _activeLoadCoroutine = null;

            GameManager.Instance?.SetState(targetStateAfterLoad);
            OnSceneLoadCompleted?.Invoke(sceneName);
            DebugLogger.Log(LogCategory, $"Completed loading scene '{sceneName}' -> State {targetStateAfterLoad}.", this);
        }
    }
}
