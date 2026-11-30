using System;
using System.Collections.Generic;
using NextSpeed.Core;
using NextSpeed.Save;
using NextSpeed.Vehicle.Data;
using UnityEngine;

namespace NextSpeed.Progression
{
    public struct RaceRewardSummary
    {
        public int CreditsEarned;
        public int ExpEarned;
        public bool CareerObjectiveMet;
        public bool LeveledUp;
        public int NewLevel;
    }

    /// <summary>
    /// Authoritative economy, car unlock, upgrade, paint, and Career progression service.
    /// Guarantees non-negative credits, max level 5 cap, and no duplicate race rewards.
    /// </summary>
    public sealed class ProgressionManager : MonoBehaviour, ICoreSystem
    {
        private const string LogCategory = "ProgressionManager";
        public const int MaxUpgradeLevel = 5;

        public static ProgressionManager Instance { get; private set; }

        [SerializeField] private GameCatalog catalog;

        private readonly HashSet<string> _awardedRaceGuids = new HashSet<string>();

        public bool IsInitialized { get; private set; }
        public GameCatalog Catalog => catalog;
        public PlayerSaveData SaveData => SaveManager.Instance != null ? SaveManager.Instance.Data : null;

        public int Credits => SaveData != null ? SaveData.credits : 0;
        public int PlayerLevel => SaveData != null ? SaveData.playerLevel : 1;
        public int TotalExp => SaveData != null ? SaveData.totalExp : 0;
        public string SelectedCarId => SaveData != null ? SaveData.selectedCarId : PlayerSaveData.DefaultStarterCarId;

        public event Action OnProgressionUpdated;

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

        public void SetCatalog(GameCatalog gameCatalog)
        {
            catalog = gameCatalog;
        }

        public void Initialize()
        {
            if (IsInitialized) return;
            Instance = this;
            _awardedRaceGuids.Clear();
            IsInitialized = true;
            DebugLogger.Log(LogCategory, $"Initialized. Credits={Credits}, Level={PlayerLevel}, SelectedCar={SelectedCarId}", this);
        }

        public bool IsCarOwned(string carId)
        {
            return FindOwnedCarEntry(carId) != null;
        }

        public CarSaveEntry FindOwnedCarEntry(string carId)
        {
            if (SaveData == null || string.IsNullOrEmpty(carId)) return null;
            for (int i = 0; i < SaveData.ownedCars.Count; i++)
            {
                if (SaveData.ownedCars[i] != null && SaveData.ownedCars[i].carId == carId)
                {
                    return SaveData.ownedCars[i];
                }
            }

            return null;
        }

        public VehicleData GetSelectedVehicleData()
        {
            return catalog != null ? catalog.FindCar(SelectedCarId) : null;
        }

        public Color GetCarPaintColor(string carId)
        {
            CarSaveEntry entry = FindOwnedCarEntry(carId);
            VehicleData data = catalog != null ? catalog.FindCar(carId) : null;
            if (entry != null && catalog != null && catalog.PaintPresets != null && catalog.PaintPresets.Count > 0)
            {
                return catalog.GetPaintColor(entry.paintIndex, data != null ? data.DefaultPaintHex : "#1E6BFF");
            }

            if (data != null && ColorUtility.TryParseHtmlString(data.DefaultPaintHex, out Color c))
            {
                c.a = 1f;
                return c;
            }

            return new Color(0.12f, 0.42f, 1f, 1f);
        }

        public int GetUpgradeLevel(string carId, UpgradeStatType stat)
        {
            CarSaveEntry entry = FindOwnedCarEntry(carId);
            return entry != null ? entry.GetUpgradeLevel(stat) : 0;
        }

        public int GetUpgradeCost(string carId, UpgradeStatType stat)
        {
            int level = GetUpgradeLevel(carId, stat);
            if (level >= MaxUpgradeLevel) return 0;

            VehicleData data = catalog != null ? catalog.FindCar(carId) : null;
            int classMultiplier = data != null ? (int)data.VehicleClass + 1 : 1;
            return (level + 1) * 350 * classMultiplier;
        }

        public bool TrySelectCar(string carId)
        {
            if (SaveData == null || !IsCarOwned(carId))
            {
                return false;
            }

            SaveData.selectedCarId = carId;
            SaveManager.Instance?.Save();
            OnProgressionUpdated?.Invoke();
            return true;
        }

        public bool TryPurchaseCar(string carId)
        {
            if (SaveData == null || catalog == null || IsCarOwned(carId))
            {
                return false;
            }

            VehicleData car = catalog.FindCar(carId);
            if (car == null || car.VehicleId != carId || SaveData.credits < car.UnlockCost)
            {
                return false;
            }

            SaveData.credits -= car.UnlockCost;
            SaveData.ownedCars.Add(new CarSaveEntry
            {
                carId = carId,
                paintIndex = 0
            });
            SaveData.selectedCarId = carId;
            SaveManager.Instance?.Save();
            OnProgressionUpdated?.Invoke();
            return true;
        }

        public bool TryUpgradeStat(string carId, UpgradeStatType stat)
        {
            if (SaveData == null) return false;
            CarSaveEntry entry = FindOwnedCarEntry(carId);
            if (entry == null) return false;

            int currentLv = entry.GetUpgradeLevel(stat);
            if (currentLv >= MaxUpgradeLevel) return false;

            int cost = GetUpgradeCost(carId, stat);
            if (cost <= 0 || SaveData.credits < cost) return false;

            SaveData.credits -= cost;
            entry.SetUpgradeLevel(stat, currentLv + 1);
            SaveManager.Instance?.Save();
            OnProgressionUpdated?.Invoke();
            return true;
        }

        public bool TrySetCarPaint(string carId, int paintIndex)
        {
            if (SaveData == null) return false;
            CarSaveEntry entry = FindOwnedCarEntry(carId);
            if (entry == null) return false;

            entry.paintIndex = Mathf.Max(0, paintIndex);
            SaveManager.Instance?.Save();
            OnProgressionUpdated?.Invoke();
            return true;
        }

        public bool IsCareerEventCompleted(string eventId)
        {
            return SaveData != null && SaveData.completedCareerEventIds.Contains(eventId);
        }

        public bool IsCareerEventUnlocked(CareerEventData evt)
        {
            if (evt == null) return false;
            if (string.IsNullOrEmpty(evt.RequiredPreviousEventId)) return true;
            return IsCareerEventCompleted(evt.RequiredPreviousEventId);
        }

        public TrackBestTimeEntry GetBestTime(string trackId)
        {
            if (SaveData == null || string.IsNullOrEmpty(trackId)) return null;
            for (int i = 0; i < SaveData.trackBestTimes.Count; i++)
            {
                if (SaveData.trackBestTimes[i] != null && SaveData.trackBestTimes[i].trackId == trackId)
                {
                    return SaveData.trackBestTimes[i];
                }
            }

            return null;
        }

        public void RecordTrackBestTime(string trackId, float totalTimeSec, float bestLapSec)
        {
            if (SaveData == null || string.IsNullOrEmpty(trackId) || totalTimeSec <= 0.1f) return;

            TrackBestTimeEntry entry = GetBestTime(trackId);
            if (entry == null)
            {
                entry = new TrackBestTimeEntry
                {
                    trackId = trackId,
                    bestTotalTimeSec = totalTimeSec,
                    bestLapTimeSec = bestLapSec
                };
                SaveData.trackBestTimes.Add(entry);
            }
            else
            {
                if (entry.bestTotalTimeSec <= 0f || totalTimeSec < entry.bestTotalTimeSec)
                {
                    entry.bestTotalTimeSec = totalTimeSec;
                }

                if (bestLapSec > 0.1f && (entry.bestLapTimeSec <= 0f || bestLapSec < entry.bestLapTimeSec))
                {
                    entry.bestLapTimeSec = bestLapSec;
                }
            }

            SaveManager.Instance?.Save();
            OnProgressionUpdated?.Invoke();
        }

        public RaceRewardSummary AwardRaceRewards(
            string raceInstanceGuid,
            RaceModeType mode,
            string trackId,
            int rank,
            int totalRacers,
            int knockdowns,
            int stunts,
            string careerEventId,
            float finishTimeSec,
            float bestLapSec)
        {
            var summary = new RaceRewardSummary();

            if (SaveData == null || string.IsNullOrEmpty(raceInstanceGuid))
            {
                return summary;
            }

            // Guard against double-awarding the same finished race
            if (!_awardedRaceGuids.Add(raceInstanceGuid))
            {
                DebugLogger.LogWarning(LogCategory, $"Duplicate reward attempt blocked for race '{raceInstanceGuid}'.");
                return summary;
            }

            RecordTrackBestTime(trackId, finishTimeSec, bestLapSec);

            int baseReward = 1000;
            if (catalog != null && !string.IsNullOrEmpty(trackId))
            {
                var track = catalog.FindTrack(trackId);
                if (track != null) baseReward = track.BaseRewardCredits;
            }

            float rankMultiplier = rank switch
            {
                1 => 1.00f,
                2 => 0.72f,
                3 => 0.52f,
                _ => 0.35f
            };

            if (mode == RaceModeType.TimeTrial)
            {
                rankMultiplier = 0.65f;
            }

            int stuntBonus = Mathf.Max(0, knockdowns) * 90 + Mathf.Max(0, stunts) * 60;
            int creditsEarned = Mathf.Max(150, Mathf.RoundToInt(baseReward * rankMultiplier) + stuntBonus);
            int expEarned = Mathf.Max(60, Mathf.RoundToInt(220 * rankMultiplier) + stuntBonus / 2);

            CareerEventData careerEvt = (!string.IsNullOrEmpty(careerEventId) && catalog != null)
                ? catalog.FindCareerEvent(careerEventId)
                : null;

            if (careerEvt != null && rank <= careerEvt.TargetRank)
            {
                summary.CareerObjectiveMet = true;
                bool firstClear = !SaveData.completedCareerEventIds.Contains(careerEvt.EventId);
                if (firstClear)
                {
                    SaveData.completedCareerEventIds.Add(careerEvt.EventId);
                    creditsEarned += careerEvt.RewardCredits;
                    expEarned += careerEvt.RewardExp;
                }
                else
                {
                    creditsEarned += Mathf.RoundToInt(careerEvt.RewardCredits * 0.4f);
                }
            }

            int oldLevel = SaveData.playerLevel;
            SaveData.credits += creditsEarned;
            SaveData.totalExp += expEarned;
            SaveData.playerLevel = Mathf.Max(1, 1 + (SaveData.totalExp / 500));

            summary.CreditsEarned = creditsEarned;
            summary.ExpEarned = expEarned;
            summary.LeveledUp = SaveData.playerLevel > oldLevel;
            summary.NewLevel = SaveData.playerLevel;

            SaveManager.Instance?.Save();
            OnProgressionUpdated?.Invoke();
            return summary;
        }
    }
}
