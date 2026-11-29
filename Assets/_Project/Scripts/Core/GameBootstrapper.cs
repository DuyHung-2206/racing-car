using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NextSpeed.Core
{
    /// <summary>
    /// Composition root responsible for single-instance core initialization and launching Main Menu.
    /// </summary>
    public sealed class GameBootstrapper : MonoBehaviour
    {
        private const string LogCategory = "GameBootstrapper";

        private static GameBootstrapper _instance;
        private static bool _hasBootstrapped;

        [Header("Startup")]
        [SerializeField] private bool loadMainMenuOnStart = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
            _hasBootstrapped = false;
        }

        private void Awake()
        {
            if (_hasBootstrapped && _instance != null && _instance != this)
            {
                DebugLogger.LogVerbose(LogCategory, "Duplicate GameBootstrapper detected; destroying extra instance.", this);
                Destroy(gameObject);
                return;
            }

            _instance = this;
            _hasBootstrapped = true;
            DontDestroyOnLoad(gameObject);

            InitializeCoreSystemsInOrder();
        }

        private void Start()
        {
            if (_instance != this)
            {
                return;
            }

            string activeScene = SceneManager.GetActiveScene().name;
            if (loadMainMenuOnStart && activeScene == SceneNames.Bootstrap)
            {
                if (SceneLoader.Instance != null)
                {
                    SceneLoader.Instance.LoadScene(SceneNames.MainMenu, GameState.MainMenu);
                }
                else
                {
                    DebugLogger.LogError(LogCategory, "SceneLoader instance missing during Bootstrap Start.", this);
                }
            }
            else if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Initializing)
            {
                GameManager.Instance.SetState(ResolveStateForScene(activeScene));
            }
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
                _hasBootstrapped = false;
            }
        }

        private void InitializeCoreSystemsInOrder()
        {
            var initialized = new HashSet<ICoreSystem>();

            InitializeIfPresent<GameSettings>(initialized);
            InitializeIfPresent<AudioManager>(initialized);
            InitializeIfPresent<GameManager>(initialized);
            InitializeIfPresent<SceneLoader>(initialized);
            InitializeIfPresent<ApplicationManager>(initialized);

            ICoreSystem[] additionalSystems = GetComponentsInChildren<ICoreSystem>(true);
            for (int i = 0; i < additionalSystems.Length; i++)
            {
                ICoreSystem system = additionalSystems[i];
                if (system == null || initialized.Contains(system))
                {
                    continue;
                }

                system.Initialize();
                initialized.Add(system);
            }

            DebugLogger.Log(LogCategory, $"Core initialization complete. Total systems initialized: {initialized.Count}", this);
        }

        private void InitializeIfPresent<T>(HashSet<ICoreSystem> initialized) where T : MonoBehaviour, ICoreSystem
        {
            T system = GetComponentInChildren<T>(true);
            if (system == null)
            {
                system = gameObject.AddComponent<T>();
            }

            if (!system.IsInitialized)
            {
                system.Initialize();
            }

            initialized.Add(system);
        }

        private static GameState ResolveStateForScene(string sceneName)
        {
            return sceneName switch
            {
                SceneNames.MainMenu => GameState.MainMenu,
                SceneNames.Garage => GameState.Garage,
                SceneNames.RaceCity => GameState.Racing,
                SceneNames.TestVehicle => GameState.Racing,
                _ => GameState.MainMenu
            };
        }
    }
}
