using NextSpeed.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NextSpeed.UI
{
    /// <summary>
    /// Minimal placeholder scene navigation and pause banner controller for PLAN 02 scenes.
    /// </summary>
    public sealed class PlaceholderSceneController : MonoBehaviour
    {
        private const string LogCategory = "PlaceholderSceneController";

        [SerializeField] private Button backToMenuButton;
        [SerializeField] private GameObject pauseOverlayPanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseBackToMenuButton;

        private void Awake()
        {
            if (pauseOverlayPanel != null)
            {
                pauseOverlayPanel.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (backToMenuButton != null)
            {
                backToMenuButton.onClick.AddListener(HandleBackToMenu);
            }

            if (resumeButton != null)
            {
                resumeButton.onClick.AddListener(HandleResume);
            }

            if (pauseBackToMenuButton != null)
            {
                pauseBackToMenuButton.onClick.AddListener(HandleBackToMenu);
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
                UpdatePauseOverlay(GameManager.Instance.CurrentState);
            }
        }

        private void OnDisable()
        {
            if (backToMenuButton != null)
            {
                backToMenuButton.onClick.RemoveListener(HandleBackToMenu);
            }

            if (resumeButton != null)
            {
                resumeButton.onClick.RemoveListener(HandleResume);
            }

            if (pauseBackToMenuButton != null)
            {
                pauseBackToMenuButton.onClick.RemoveListener(HandleBackToMenu);
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            }
        }

        private void HandleGameStateChanged(GameState _, GameState current)
        {
            UpdatePauseOverlay(current);
        }

        private void UpdatePauseOverlay(GameState state)
        {
            if (pauseOverlayPanel != null)
            {
                pauseOverlayPanel.SetActive(state == GameState.Paused);
            }
        }

        private void HandleResume()
        {
            ApplicationManager.Instance?.Resume();
        }

        private void HandleBackToMenu()
        {
            if (SceneLoader.Instance == null)
            {
                DebugLogger.LogError(LogCategory, "SceneLoader is unavailable. Start from 00_Bootstrap.", this);
                return;
            }

            SceneLoader.Instance.LoadScene(SceneNames.MainMenu, GameState.MainMenu);
        }
    }
}
