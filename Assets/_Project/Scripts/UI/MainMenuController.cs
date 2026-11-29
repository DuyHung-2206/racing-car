using NextSpeed.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NextSpeed.UI
{
    /// <summary>
    /// Controls Main Menu navigation buttons, Career placeholder panel, and Settings panel.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        private const string LogCategory = "MainMenuController";

        [Header("Navigation Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button garageButton;
        [SerializeField] private Button careerButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button exitButton;

        [Header("Panels")]
        [SerializeField] private GameObject careerPlaceholderPanel;
        [SerializeField] private Button careerBackButton;
        [SerializeField] private SettingsPanelController settingsPanelController;

        private void Awake()
        {
            if (careerPlaceholderPanel != null)
            {
                careerPlaceholderPanel.SetActive(false);
            }

            if (settingsPanelController != null)
            {
                settingsPanelController.Close();
            }
        }

        private void OnEnable()
        {
            if (playButton != null) playButton.onClick.AddListener(HandlePlayClicked);
            if (garageButton != null) garageButton.onClick.AddListener(HandleGarageClicked);
            if (careerButton != null) careerButton.onClick.AddListener(HandleCareerClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(HandleSettingsClicked);
            if (exitButton != null) exitButton.onClick.AddListener(HandleExitClicked);
            if (careerBackButton != null) careerBackButton.onClick.AddListener(HandleCareerBackClicked);
        }

        private void OnDisable()
        {
            if (playButton != null) playButton.onClick.RemoveListener(HandlePlayClicked);
            if (garageButton != null) garageButton.onClick.RemoveListener(HandleGarageClicked);
            if (careerButton != null) careerButton.onClick.RemoveListener(HandleCareerClicked);
            if (settingsButton != null) settingsButton.onClick.RemoveListener(HandleSettingsClicked);
            if (exitButton != null) exitButton.onClick.RemoveListener(HandleExitClicked);
            if (careerBackButton != null) careerBackButton.onClick.RemoveListener(HandleCareerBackClicked);
        }

        private void HandlePlayClicked()
        {
            if (SceneLoader.Instance == null)
            {
                DebugLogger.LogError(LogCategory, "SceneLoader is unavailable. Start from 00_Bootstrap.", this);
                return;
            }

            SceneLoader.Instance.LoadScene(SceneNames.RaceCity, GameState.Racing);
        }

        private void HandleGarageClicked()
        {
            if (SceneLoader.Instance == null)
            {
                DebugLogger.LogError(LogCategory, "SceneLoader is unavailable. Start from 00_Bootstrap.", this);
                return;
            }

            SceneLoader.Instance.LoadScene(SceneNames.Garage, GameState.Garage);
        }

        private void HandleCareerClicked()
        {
            if (settingsPanelController != null)
            {
                settingsPanelController.Close();
            }

            if (careerPlaceholderPanel != null)
            {
                careerPlaceholderPanel.SetActive(true);
            }
        }

        private void HandleCareerBackClicked()
        {
            if (careerPlaceholderPanel != null)
            {
                careerPlaceholderPanel.SetActive(false);
            }
        }

        private void HandleSettingsClicked()
        {
            if (careerPlaceholderPanel != null)
            {
                careerPlaceholderPanel.SetActive(false);
            }

            if (settingsPanelController != null)
            {
                settingsPanelController.Open();
            }
        }

        private void HandleExitClicked()
        {
            if (ApplicationManager.Instance != null)
            {
                ApplicationManager.Instance.QuitApplication();
                return;
            }

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
