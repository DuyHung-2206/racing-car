using System;
using System.IO;
using NextSpeed.Core;
using UnityEngine;

namespace NextSpeed.Save
{
    /// <summary>
    /// Handles atomic JSON persistence for player progression with backup recovery and validation.
    /// </summary>
    public sealed class SaveManager : MonoBehaviour, ICoreSystem
    {
        private const string LogCategory = "SaveManager";
        private const string SaveFileName = "nextspeed_save.json";

        public static SaveManager Instance { get; private set; }

        public bool IsInitialized { get; private set; }
        public PlayerSaveData Data { get; private set; }
        public string SaveFilePath => _savePath;

        private string _savePath;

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

            InitializeWithCustomPath(Path.Combine(Application.persistentDataPath, SaveFileName));
        }

        public void InitializeWithCustomPath(string customSavePath)
        {
            Instance = this;
            _savePath = customSavePath;
            Load();
            IsInitialized = true;
            DebugLogger.Log(LogCategory, $"Initialized. Save path: {_savePath}", this);
        }

        public void Load()
        {
            if (!string.IsNullOrEmpty(_savePath) && TryReadAndValidate(_savePath, out PlayerSaveData primary))
            {
                Data = primary;
                return;
            }

            string backupPath = _savePath + ".bak";
            if (!string.IsNullOrEmpty(_savePath) && TryReadAndValidate(backupPath, out PlayerSaveData backup))
            {
                DebugLogger.LogWarning(LogCategory, "Primary save unreadable or invalid; restored from .bak.");
                Data = backup;
                Save();
                return;
            }

            Data = PlayerSaveData.CreateDefault();
            Save();
        }

        public bool Save()
        {
            if (Data == null)
            {
                DebugLogger.LogWarning(LogCategory, "Refused to overwrite save file with null Data.");
                return false;
            }

            SanitizeInPlace(Data);

            if (string.IsNullOrEmpty(_savePath))
            {
                _savePath = Path.Combine(Application.persistentDataPath, SaveFileName);
            }

            try
            {
                string dir = Path.GetDirectoryName(_savePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = JsonUtility.ToJson(Data, true);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return false;
                }

                string tempPath = _savePath + ".tmp";
                string backupPath = _savePath + ".bak";

                File.WriteAllText(tempPath, json);

                if (File.Exists(_savePath))
                {
                    File.Copy(_savePath, backupPath, true);
                    File.Delete(_savePath);
                }

                File.Move(tempPath, _savePath);
                return true;
            }
            catch (Exception ex)
            {
                DebugLogger.LogError(LogCategory, $"Failed to save data: {ex.Message}", this);
                return false;
            }
        }

        public void ResetProgressToDefault()
        {
            Data = PlayerSaveData.CreateDefault();
            Save();
        }

        private bool TryReadAndValidate(string path, out PlayerSaveData parsed)
        {
            parsed = null;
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

                PlayerSaveData candidate = JsonUtility.FromJson<PlayerSaveData>(json);
                if (candidate == null || candidate.ownedCars == null || candidate.ownedCars.Count == 0)
                {
                    return false;
                }

                SanitizeInPlace(candidate);
                parsed = candidate;
                return true;
            }
            catch (Exception ex)
            {
                DebugLogger.LogWarning(LogCategory, $"Corrupt save at '{path}': {ex.Message}");
                return false;
            }
        }

        private static void SanitizeInPlace(PlayerSaveData data)
        {
            data.saveVersion = Mathf.Max(PlayerSaveData.CurrentSaveVersion, data.saveVersion);
            data.credits = Mathf.Max(0, data.credits);
            data.playerLevel = Mathf.Max(1, data.playerLevel);
            data.totalExp = Mathf.Max(0, data.totalExp);

            if (data.ownedCars == null)
            {
                data.ownedCars = new System.Collections.Generic.List<CarSaveEntry>();
            }

            bool hasStarter = false;
            bool hasSelected = false;
            for (int i = data.ownedCars.Count - 1; i >= 0; i--)
            {
                CarSaveEntry entry = data.ownedCars[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.carId))
                {
                    data.ownedCars.RemoveAt(i);
                    continue;
                }

                entry.paintIndex = Mathf.Max(0, entry.paintIndex);
                entry.topSpeedLevel = Mathf.Clamp(entry.topSpeedLevel, 0, 5);
                entry.accelerationLevel = Mathf.Clamp(entry.accelerationLevel, 0, 5);
                entry.handlingLevel = Mathf.Clamp(entry.handlingLevel, 0, 5);
                entry.nitroLevel = Mathf.Clamp(entry.nitroLevel, 0, 5);

                if (entry.carId == PlayerSaveData.DefaultStarterCarId) hasStarter = true;
                if (entry.carId == data.selectedCarId) hasSelected = true;
            }

            if (!hasStarter)
            {
                data.ownedCars.Insert(0, new CarSaveEntry { carId = PlayerSaveData.DefaultStarterCarId });
            }

            if (string.IsNullOrWhiteSpace(data.selectedCarId) || !hasSelected)
            {
                data.selectedCarId = PlayerSaveData.DefaultStarterCarId;
            }

            data.completedCareerEventIds ??= new System.Collections.Generic.List<string>();
            data.trackBestTimes ??= new System.Collections.Generic.List<TrackBestTimeEntry>();
        }
    }
}
