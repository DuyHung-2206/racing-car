using NextSpeed.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NextSpeed.UI
{
    /// <summary>
    /// Pause menu overlay inside Race scenes (Resume, Restart, Settings, Main Menu).
    /// </summary>
    public sealed class RacePauseController : MonoBehaviour
    {
        [SerializeField] private GameObject pausePanelRoot;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private SettingsPanelController settingsPanel;

        private void Awake()
        {
            if (pausePanelRoot != null) pausePanelRoot.SetActive(false);
            if (settingsPanel != null) settingsPanel.Close();
        }

        private void OnEnable()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(HandleResume);
            if (restartButton != null) restartButton.onClick.AddListener(HandleRestart);
            if (settingsButton != null) settingsButton.onClick.AddListener(HandleSettings);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(HandleMainMenu);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
                UpdateVisibility(GameManager.Instance.CurrentState);
            }
        }

        private void OnDisable()
        {
            if (resumeButton != null) resumeButton.onClick.RemoveListener(HandleResume);
            if (restartButton != null) restartButton.onClick.RemoveListener(HandleRestart);
            if (settingsButton != null) settingsButton.onClick.RemoveListener(HandleSettings);
            if (mainMenuButton != null) mainMenuButton.onClick.RemoveListener(HandleMainMenu);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            }
        }

        private void HandleGameStateChanged(GameState _, GameState current)
        {
            UpdateVisibility(current);
        }

        private void UpdateVisibility(GameState state)
        {
            bool paused = state == GameState.Paused;
            if (pausePanelRoot != null) pausePanelRoot.SetActive(paused);
            if (!paused && settingsPanel != null) settingsPanel.Close();
        }

        private void HandleResume()
        {
            ApplicationManager.Instance?.Resume();
        }

        private void HandleRestart()
        {
            Time.timeScale = 1f;
            string currentScene = SceneManager.GetActiveScene().name;
            if (SceneLoader.Instance != null)
            {
                SceneLoader.Instance.LoadScene(currentScene, GameState.Countdown);
            }
            else
            {
                SceneManager.LoadScene(currentScene);
            }
        }

        private void HandleSettings()
        {
            if (settingsPanel != null) settingsPanel.Open();
        }

        private void HandleMainMenu()
        {
            Time.timeScale = 1f;
            if (SceneLoader.Instance != null)
            {
                SceneLoader.Instance.LoadScene(SceneNames.MainMenu, GameState.MainMenu);
            }
            else
            {
                SceneManager.LoadScene(SceneNames.MainMenu);
            }
        }
    }
}
