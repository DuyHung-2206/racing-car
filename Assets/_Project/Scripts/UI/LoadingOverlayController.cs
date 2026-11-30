using NextSpeed.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NextSpeed.UI
{
    /// <summary>
    /// Persistent loading screen overlay bound to SceneLoader async progress events.
    /// </summary>
    public sealed class LoadingOverlayController : MonoBehaviour
    {
        [SerializeField] private GameObject overlayRoot;
        [SerializeField] private Image progressFill;
        [SerializeField] private TMP_Text loadingTitleText;

        private bool _subscribed;

        private void Awake()
        {
            if (overlayRoot != null) overlayRoot.SetActive(false);
        }

        private void Start()
        {
            TrySubscribe();
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void TrySubscribe()
        {
            if (_subscribed || SceneLoader.Instance == null) return;
            _subscribed = true;
            SceneLoader.Instance.OnSceneLoadStarted += HandleStart;
            SceneLoader.Instance.OnSceneLoadProgress += HandleProgress;
            SceneLoader.Instance.OnSceneLoadCompleted += HandleDone;
            SceneLoader.Instance.OnSceneLoadFailed += HandleFail;
        }

        private void OnDisable()
        {
            if (_subscribed && SceneLoader.Instance != null)
            {
                _subscribed = false;
                SceneLoader.Instance.OnSceneLoadStarted -= HandleStart;
                SceneLoader.Instance.OnSceneLoadProgress -= HandleProgress;
                SceneLoader.Instance.OnSceneLoadCompleted -= HandleDone;
                SceneLoader.Instance.OnSceneLoadFailed -= HandleFail;
            }
        }

        public void Configure(GameObject root, Image fill, TMP_Text label)
        {
            overlayRoot = root;
            progressFill = fill;
            loadingTitleText = label;
            if (overlayRoot != null) overlayRoot.SetActive(false);
        }

        private void HandleStart(string sceneName)
        {
            if (overlayRoot != null) overlayRoot.SetActive(true);
            if (progressFill != null) progressFill.fillAmount = 0f;
            if (loadingTitleText != null) loadingTitleText.text = $"LOADING {sceneName.ToUpperInvariant()}...";
        }

        private void HandleProgress(float progress)
        {
            if (progressFill != null) progressFill.fillAmount = Mathf.Clamp01(progress);
        }

        private void HandleDone(string _)
        {
            if (overlayRoot != null) overlayRoot.SetActive(false);
        }

        private void HandleFail(string _, string __)
        {
            if (overlayRoot != null) overlayRoot.SetActive(false);
        }
    }
}
