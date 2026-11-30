using System;
using System.IO;
using UnityEngine;

namespace NextSpeed.Core
{
    [Serializable]
    public struct GameSettingsData
    {
        public float masterVolume;
        public float musicVolume;
        public float sfxVolume;
        public int qualityLevel;
        public int resolutionWidth;
        public int resolutionHeight;
        public bool fullscreen;
        public bool vSyncEnabled;
        public float cameraSensitivity;
        public float steeringSensitivity;

        public static GameSettingsData CreateDefault(int defaultQualityLevel)
        {
            return new GameSettingsData
            {
                masterVolume = 0.85f,
                musicVolume = 0.70f,
                sfxVolume = 0.90f,
                qualityLevel = defaultQualityLevel,
                resolutionWidth = 1920,
                resolutionHeight = 1080,
                fullscreen = true,
                vSyncEnabled = true,
                cameraSensitivity = 1.0f,
                steeringSensitivity = 1.0f
            };
        }
    }

    /// <summary>
    /// Manages persistent user audio and graphics settings using atomic local JSON storage.
    /// </summary>
    public sealed class GameSettings : MonoBehaviour, ICoreSystem
    {
        private const string LogCategory = "GameSettings";
        private const string SettingsFileName = "nextspeed_settings.json";

        public static GameSettings Instance { get; private set; }

        public bool IsInitialized { get; private set; }
        public GameSettingsData Current => _current;

        public event Action<GameSettingsData> OnSettingsChanged;

        private GameSettingsData _current;
        private string _settingsPath;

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
            _settingsPath = Path.Combine(Application.persistentDataPath, SettingsFileName);
            Load();
            ApplyAll();
            IsInitialized = true;
            DebugLogger.Log(LogCategory, $"Initialized. Settings path: {_settingsPath}", this);
        }

        public void Load()
        {
            int defaultQuality = QualitySettings.GetQualityLevel();
            if (!string.IsNullOrEmpty(_settingsPath) && TryReadJson(_settingsPath, out GameSettingsData loaded))
            {
                _current = Sanitize(loaded, defaultQuality);
                return;
            }

            string backupPath = _settingsPath + ".bak";
            if (!string.IsNullOrEmpty(_settingsPath) && TryReadJson(backupPath, out GameSettingsData backupLoaded))
            {
                DebugLogger.LogWarning(LogCategory, "Primary settings file unreadable; restored from backup.");
                _current = Sanitize(backupLoaded, defaultQuality);
                Save();
                return;
            }

            _current = Sanitize(GameSettingsData.CreateDefault(defaultQuality), defaultQuality);
        }

        public void Save()
        {
            if (string.IsNullOrEmpty(_settingsPath))
            {
                _settingsPath = Path.Combine(Application.persistentDataPath, SettingsFileName);
            }

            try
            {
                string directory = Path.GetDirectoryName(_settingsPath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string json = JsonUtility.ToJson(_current, true);
                string tempPath = _settingsPath + ".tmp";
                string backupPath = _settingsPath + ".bak";

                File.WriteAllText(tempPath, json);

                if (File.Exists(_settingsPath))
                {
                    File.Copy(_settingsPath, backupPath, true);
                    File.Delete(_settingsPath);
                }

                File.Move(tempPath, _settingsPath);
                DebugLogger.LogVerbose(LogCategory, "Saved settings to disk.");
            }
            catch (Exception ex)
            {
                DebugLogger.LogError(LogCategory, $"Failed to save settings: {ex.Message}", this);
            }
        }

        public void SetVolumes(float master, float music, float sfx)
        {
            _current.masterVolume = Mathf.Clamp01(master);
            _current.musicVolume = Mathf.Clamp01(music);
            _current.sfxVolume = Mathf.Clamp01(sfx);
            NotifyChanged();
        }

        public void SetGraphics(int qualityIndex, int width, int height, bool fullscreen, bool vSync)
        {
            _current.qualityLevel = ClampQualityIndex(qualityIndex);
            _current.resolutionWidth = Mathf.Max(640, width);
            _current.resolutionHeight = Mathf.Max(480, height);
            _current.fullscreen = fullscreen;
            _current.vSyncEnabled = vSync;
            ApplyGraphics();
            NotifyChanged();
        }

        public void SetSensitivity(float cameraSens, float steeringSens)
        {
            _current.cameraSensitivity = Mathf.Clamp(cameraSens, 0.5f, 2.0f);
            _current.steeringSensitivity = Mathf.Clamp(steeringSens, 0.5f, 2.0f);
            NotifyChanged();
        }

        public void ResetToDefaults()
        {
            _current = Sanitize(GameSettingsData.CreateDefault(QualitySettings.GetQualityLevel()), QualitySettings.GetQualityLevel());
            ApplyAll();
            Save();
            NotifyChanged();
        }

        public void ApplyAll()
        {
            ApplyGraphics();
            NotifyChanged();
        }

        public void ApplyGraphics()
        {
            int clampedQuality = ClampQualityIndex(_current.qualityLevel);
            if (QualitySettings.names != null && QualitySettings.names.Length > 0)
            {
                QualitySettings.SetQualityLevel(clampedQuality, true);
            }

            QualitySettings.vSyncCount = _current.vSyncEnabled ? 1 : 0;

            FullScreenMode mode = _current.fullscreen
                ? FullScreenMode.FullScreenWindow
                : FullScreenMode.Windowed;

            if (_current.resolutionWidth > 0 && _current.resolutionHeight > 0)
            {
                Screen.SetResolution(_current.resolutionWidth, _current.resolutionHeight, mode);
            }
            else
            {
                Screen.fullScreenMode = mode;
            }
        }

        public static GameSettingsData Sanitize(GameSettingsData data, int fallbackQuality)
        {
            data.masterVolume = Mathf.Clamp01(data.masterVolume);
            data.musicVolume = Mathf.Clamp01(data.musicVolume);
            data.sfxVolume = Mathf.Clamp01(data.sfxVolume);
            data.qualityLevel = ClampQualityIndex(data.qualityLevel < 0 ? fallbackQuality : data.qualityLevel);
            data.resolutionWidth = data.resolutionWidth >= 640 ? data.resolutionWidth : 1920;
            data.resolutionHeight = data.resolutionHeight >= 480 ? data.resolutionHeight : 1080;
            data.cameraSensitivity = data.cameraSensitivity <= 0.01f ? 1.0f : Mathf.Clamp(data.cameraSensitivity, 0.5f, 2.0f);
            data.steeringSensitivity = data.steeringSensitivity <= 0.01f ? 1.0f : Mathf.Clamp(data.steeringSensitivity, 0.5f, 2.0f);
            return data;
        }

        private static int ClampQualityIndex(int index)
        {
            string[] names = QualitySettings.names;
            if (names == null || names.Length == 0)
            {
                return 0;
            }

            return Mathf.Clamp(index, 0, names.Length - 1);
        }

        private bool TryReadJson(string path, out GameSettingsData data)
        {
            data = default;
            if (!File.Exists(path))
            {
                return false;
            }

            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return false;
                }

                data = JsonUtility.FromJson<GameSettingsData>(json);
                return true;
            }
            catch (Exception ex)
            {
                DebugLogger.LogWarning(LogCategory, $"Failed reading '{path}': {ex.Message}");
                return false;
            }
        }

        private void NotifyChanged()
        {
            OnSettingsChanged?.Invoke(_current);
        }
    }
}
