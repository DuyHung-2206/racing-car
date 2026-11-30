using System.Collections.Generic;
using NextSpeed.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NextSpeed.UI
{
    /// <summary>
    /// Controls Audio, Graphics, and Sensitivity settings UI and persists changes via GameSettings.
    /// </summary>
    public sealed class SettingsPanelController : MonoBehaviour
    {
        [Header("Audio Sliders")]
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private TMP_Text masterVolumeValueText;
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private TMP_Text musicVolumeValueText;
        [SerializeField] private Slider sfxVolumeSlider;
        [SerializeField] private TMP_Text sfxVolumeValueText;

        [Header("Graphics Controls")]
        [SerializeField] private TMP_Dropdown qualityDropdown;
        [SerializeField] private TMP_Dropdown resolutionDropdown;
        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private Toggle vSyncToggle;

        [Header("Sensitivity & Controls")]
        [SerializeField] private Slider cameraSensitivitySlider;
        [SerializeField] private TMP_Text cameraSensitivityValueText;
        [SerializeField] private Slider steeringSensitivitySlider;
        [SerializeField] private TMP_Text steeringSensitivityValueText;

        [Header("Action Buttons")]
        [SerializeField] private Button applySaveButton;
        [SerializeField] private Button resetButton;
        [SerializeField] private Button closeButton;

        private readonly List<Vector2Int> _availableResolutions = new List<Vector2Int>();
        private bool _isBindingUI;

        private void OnEnable()
        {
            RegisterListeners();
            PopulateDropdowns();
            SyncFromCurrentSettings();
        }

        private void OnDisable()
        {
            UnregisterListeners();
        }

        public void Open()
        {
            gameObject.SetActive(true);
            PopulateDropdowns();
            SyncFromCurrentSettings();
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        private void RegisterListeners()
        {
            if (masterVolumeSlider != null) masterVolumeSlider.onValueChanged.AddListener(HandleVolumeSliderChanged);
            if (musicVolumeSlider != null) musicVolumeSlider.onValueChanged.AddListener(HandleVolumeSliderChanged);
            if (sfxVolumeSlider != null) sfxVolumeSlider.onValueChanged.AddListener(HandleVolumeSliderChanged);
            if (cameraSensitivitySlider != null) cameraSensitivitySlider.onValueChanged.AddListener(HandleSensitivitySliderChanged);
            if (steeringSensitivitySlider != null) steeringSensitivitySlider.onValueChanged.AddListener(HandleSensitivitySliderChanged);
            if (applySaveButton != null) applySaveButton.onClick.AddListener(HandleApplyAndSaveClicked);
            if (resetButton != null) resetButton.onClick.AddListener(HandleResetClicked);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
        }

        private void UnregisterListeners()
        {
            if (masterVolumeSlider != null) masterVolumeSlider.onValueChanged.RemoveListener(HandleVolumeSliderChanged);
            if (musicVolumeSlider != null) musicVolumeSlider.onValueChanged.RemoveListener(HandleVolumeSliderChanged);
            if (sfxVolumeSlider != null) sfxVolumeSlider.onValueChanged.RemoveListener(HandleVolumeSliderChanged);
            if (cameraSensitivitySlider != null) cameraSensitivitySlider.onValueChanged.RemoveListener(HandleSensitivitySliderChanged);
            if (steeringSensitivitySlider != null) steeringSensitivitySlider.onValueChanged.RemoveListener(HandleSensitivitySliderChanged);
            if (applySaveButton != null) applySaveButton.onClick.RemoveListener(HandleApplyAndSaveClicked);
            if (resetButton != null) resetButton.onClick.RemoveListener(HandleResetClicked);
            if (closeButton != null) closeButton.onClick.RemoveListener(Close);
        }

        private void PopulateDropdowns()
        {
            _isBindingUI = true;

            if (qualityDropdown != null)
            {
                qualityDropdown.ClearOptions();
                string[] qualityNames = QualitySettings.names;
                var options = new List<string>(qualityNames != null ? qualityNames.Length : 1);
                if (qualityNames != null && qualityNames.Length > 0)
                {
                    options.AddRange(qualityNames);
                }
                else
                {
                    options.Add("PC");
                }

                qualityDropdown.AddOptions(options);
            }

            if (resolutionDropdown != null)
            {
                resolutionDropdown.ClearOptions();
                _availableResolutions.Clear();

                var labels = new List<string>();
                Resolution[] systemResolutions = Screen.resolutions;
                if (systemResolutions != null)
                {
                    for (int i = 0; i < systemResolutions.Length; i++)
                    {
                        int w = systemResolutions[i].width;
                        int h = systemResolutions[i].height;
                        if (w < 1280 || h < 720) continue;

                        var candidate = new Vector2Int(w, h);
                        if (!_availableResolutions.Contains(candidate))
                        {
                            _availableResolutions.Add(candidate);
                            labels.Add($"{w} x {h}");
                        }
                    }
                }

                EnsureFallbackResolution(1280, 720, labels);
                EnsureFallbackResolution(1920, 1080, labels);
                EnsureFallbackResolution(2560, 1440, labels);

                resolutionDropdown.AddOptions(labels);
            }

            _isBindingUI = false;
        }

        private void EnsureFallbackResolution(int width, int height, List<string> labels)
        {
            var res = new Vector2Int(width, height);
            if (_availableResolutions.Contains(res)) return;
            _availableResolutions.Add(res);
            labels.Add($"{width} x {height}");
        }

        private void SyncFromCurrentSettings()
        {
            _isBindingUI = true;

            GameSettingsData data = GameSettings.Instance != null
                ? GameSettings.Instance.Current
                : GameSettingsData.CreateDefault(QualitySettings.GetQualityLevel());

            if (masterVolumeSlider != null) masterVolumeSlider.value = data.masterVolume;
            if (musicVolumeSlider != null) musicVolumeSlider.value = data.musicVolume;
            if (sfxVolumeSlider != null) sfxVolumeSlider.value = data.sfxVolume;
            UpdateVolumeLabels(data.masterVolume, data.musicVolume, data.sfxVolume);

            if (cameraSensitivitySlider != null) cameraSensitivitySlider.value = data.cameraSensitivity;
            if (steeringSensitivitySlider != null) steeringSensitivitySlider.value = data.steeringSensitivity;
            UpdateSensitivityLabels(data.cameraSensitivity, data.steeringSensitivity);

            if (qualityDropdown != null && qualityDropdown.options.Count > 0)
            {
                qualityDropdown.value = Mathf.Clamp(data.qualityLevel, 0, qualityDropdown.options.Count - 1);
                qualityDropdown.RefreshShownValue();
            }

            if (resolutionDropdown != null && _availableResolutions.Count > 0)
            {
                int index = _availableResolutions.FindIndex(r => r.x == data.resolutionWidth && r.y == data.resolutionHeight);
                if (index < 0) index = _availableResolutions.FindIndex(r => r.x == 1920 && r.y == 1080);
                resolutionDropdown.value = Mathf.Max(0, index);
                resolutionDropdown.RefreshShownValue();
            }

            if (fullscreenToggle != null) fullscreenToggle.isOn = data.fullscreen;
            if (vSyncToggle != null) vSyncToggle.isOn = data.vSyncEnabled;

            _isBindingUI = false;
        }

        private void HandleVolumeSliderChanged(float _)
        {
            if (_isBindingUI) return;
            float master = masterVolumeSlider != null ? masterVolumeSlider.value : 0.85f;
            float music = musicVolumeSlider != null ? musicVolumeSlider.value : 0.70f;
            float sfx = sfxVolumeSlider != null ? sfxVolumeSlider.value : 0.90f;

            UpdateVolumeLabels(master, music, sfx);
            AudioManager.Instance?.ApplyVolumes(master, music, sfx);
        }

        private void HandleSensitivitySliderChanged(float _)
        {
            if (_isBindingUI) return;
            float cam = cameraSensitivitySlider != null ? cameraSensitivitySlider.value : 1f;
            float steer = steeringSensitivitySlider != null ? steeringSensitivitySlider.value : 1f;
            UpdateSensitivityLabels(cam, steer);
        }

        private void HandleApplyAndSaveClicked()
        {
            float master = masterVolumeSlider != null ? masterVolumeSlider.value : 0.85f;
            float music = musicVolumeSlider != null ? musicVolumeSlider.value : 0.70f;
            float sfx = sfxVolumeSlider != null ? sfxVolumeSlider.value : 0.90f;

            int qualityIndex = qualityDropdown != null ? qualityDropdown.value : QualitySettings.GetQualityLevel();
            Vector2Int res = (_availableResolutions.Count > 0 && resolutionDropdown != null)
                ? _availableResolutions[Mathf.Clamp(resolutionDropdown.value, 0, _availableResolutions.Count - 1)]
                : new Vector2Int(1920, 1080);

            bool fullscreen = fullscreenToggle == null || fullscreenToggle.isOn;
            bool vSync = vSyncToggle == null || vSyncToggle.isOn;
            float camSens = cameraSensitivitySlider != null ? cameraSensitivitySlider.value : 1f;
            float steerSens = steeringSensitivitySlider != null ? steeringSensitivitySlider.value : 1f;

            if (GameSettings.Instance != null)
            {
                GameSettings.Instance.SetVolumes(master, music, sfx);
                GameSettings.Instance.SetGraphics(qualityIndex, res.x, res.y, fullscreen, vSync);
                GameSettings.Instance.SetSensitivity(camSens, steerSens);
                GameSettings.Instance.Save();
            }
            else
            {
                AudioManager.Instance?.ApplyVolumes(master, music, sfx);
            }
        }

        private void HandleResetClicked()
        {
            if (GameSettings.Instance != null)
            {
                GameSettings.Instance.ResetToDefaults();
            }

            SyncFromCurrentSettings();
        }

        private void UpdateVolumeLabels(float master, float music, float sfx)
        {
            if (masterVolumeValueText != null) masterVolumeValueText.SetText("{0}%", Mathf.RoundToInt(master * 100f));
            if (musicVolumeValueText != null) musicVolumeValueText.SetText("{0}%", Mathf.RoundToInt(music * 100f));
            if (sfxVolumeValueText != null) sfxVolumeValueText.SetText("{0}%", Mathf.RoundToInt(sfx * 100f));
        }

        private void UpdateSensitivityLabels(float cam, float steer)
        {
            if (cameraSensitivityValueText != null) cameraSensitivityValueText.SetText("{0:0.0}x", cam);
            if (steeringSensitivityValueText != null) steeringSensitivityValueText.SetText("{0:0.0}x", steer);
        }
    }
}
