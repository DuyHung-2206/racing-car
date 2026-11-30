using System;
using System.Collections.Generic;
using UnityEngine;

namespace NextSpeed.Save
{
    [Serializable]
    public sealed class CarSaveEntry
    {
        public string carId;
        public int paintIndex;
        public int topSpeedLevel;
        public int accelerationLevel;
        public int handlingLevel;
        public int nitroLevel;

        public int GetUpgradeLevel(Core.UpgradeStatType stat)
        {
            return stat switch
            {
                Core.UpgradeStatType.TopSpeed => topSpeedLevel,
                Core.UpgradeStatType.Acceleration => accelerationLevel,
                Core.UpgradeStatType.Handling => handlingLevel,
                Core.UpgradeStatType.Nitro => nitroLevel,
                _ => 0
            };
        }

        public void SetUpgradeLevel(Core.UpgradeStatType stat, int level)
        {
            int clamped = Mathf.Clamp(level, 0, 5);
            switch (stat)
            {
                case Core.UpgradeStatType.TopSpeed: topSpeedLevel = clamped; break;
                case Core.UpgradeStatType.Acceleration: accelerationLevel = clamped; break;
                case Core.UpgradeStatType.Handling: handlingLevel = clamped; break;
                case Core.UpgradeStatType.Nitro: nitroLevel = clamped; break;
            }
        }
    }

    [Serializable]
    public sealed class TrackBestTimeEntry
    {
        public string trackId;
        public float bestTotalTimeSec;
        public float bestLapTimeSec;
    }

    /// <summary>
    /// Serializable player progression save DTO.
    /// </summary>
    [Serializable]
    public sealed class PlayerSaveData
    {
        public const int CurrentSaveVersion = 1;
        public const string DefaultStarterCarId = "ns01_apex_gt";

        public int saveVersion = CurrentSaveVersion;
        public int credits = 1200;
        public int playerLevel = 1;
        public int totalExp = 0;
        public string selectedCarId = DefaultStarterCarId;
        public List<CarSaveEntry> ownedCars = new List<CarSaveEntry>();
        public List<string> completedCareerEventIds = new List<string>();
        public List<TrackBestTimeEntry> trackBestTimes = new List<TrackBestTimeEntry>();

        public static PlayerSaveData CreateDefault()
        {
            var data = new PlayerSaveData
            {
                saveVersion = CurrentSaveVersion,
                credits = 1200,
                playerLevel = 1,
                totalExp = 0,
                selectedCarId = DefaultStarterCarId
            };

            data.ownedCars.Add(new CarSaveEntry
            {
                carId = DefaultStarterCarId,
                paintIndex = 0,
                topSpeedLevel = 0,
                accelerationLevel = 0,
                handlingLevel = 0,
                nitroLevel = 0
            });

            return data;
        }
    }
}
