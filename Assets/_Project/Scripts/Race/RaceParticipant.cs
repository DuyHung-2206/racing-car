using System;
using NextSpeed.Vehicle.Core;
using UnityEngine;

namespace NextSpeed.Race
{
    /// <summary>
    /// Tracks sequential checkpoint validation, lap timing, progress score, and finish/elimination status.
    /// </summary>
    [Serializable]
    public sealed class RaceParticipant
    {
        public int ParticipantId { get; }
        public string DisplayName { get; }
        public bool IsPlayer { get; }
        public VehicleController Vehicle { get; }
        public int TotalLaps { get; }
        public int CheckpointCount { get; }

        public int CurrentLap { get; private set; } = 1;
        public int NextCheckpointIndex { get; private set; }
        public int CheckpointsPassedInLap { get; private set; }
        public float NormalizedTrackProgress { get; private set; }
        public float TotalProgressScore { get; private set; }

        public bool IsFinished { get; private set; }
        public bool IsEliminated { get; private set; }
        public float FinishTimeSec { get; private set; }
        public float BestLapTimeSec { get; private set; }
        public int CurrentRank { get; set; }

        private float _lapStartTimeSec;

        public RaceParticipant(
            int id,
            string displayName,
            bool isPlayer,
            VehicleController vehicle,
            int totalLaps,
            int checkpointCount)
        {
            ParticipantId = id;
            DisplayName = displayName;
            IsPlayer = isPlayer;
            Vehicle = vehicle;
            TotalLaps = Mathf.Max(1, totalLaps);
            CheckpointCount = Mathf.Max(1, checkpointCount);
            CurrentLap = 1;
            NextCheckpointIndex = 0;
            CheckpointsPassedInLap = 0;
            CurrentRank = id + 1;
        }

        public void UpdateProgress(float normalizedLoopProgress)
        {
            NormalizedTrackProgress = Mathf.Clamp01(normalizedLoopProgress);
            if (IsFinished)
            {
                TotalProgressScore = 10000000f - FinishTimeSec;
                return;
            }

            if (IsEliminated)
            {
                TotalProgressScore = -1000f + (CurrentLap - 1) * 100f + CheckpointsPassedInLap;
                return;
            }

            TotalProgressScore = (CurrentLap - 1) * 100000f
                                 + CheckpointsPassedInLap * 1000f
                                 + NormalizedTrackProgress * 100f;
        }

        /// <summary>
        /// Validates strict sequential checkpoint order. Returns true when a lap is completed.
        /// </summary>
        public bool TryPassCheckpoint(int checkpointIndex, float currentRaceTimeSec, out bool raceFinishedNow)
        {
            raceFinishedNow = false;
            if (IsFinished || IsEliminated || checkpointIndex != NextCheckpointIndex)
            {
                return false;
            }

            CheckpointsPassedInLap++;
            NextCheckpointIndex = (NextCheckpointIndex + 1) % CheckpointCount;

            if (CheckpointsPassedInLap >= CheckpointCount)
            {
                float lapTime = currentRaceTimeSec - _lapStartTimeSec;
                if (BestLapTimeSec <= 0f || lapTime < BestLapTimeSec)
                {
                    BestLapTimeSec = lapTime;
                }

                _lapStartTimeSec = currentRaceTimeSec;

                if (CurrentLap >= TotalLaps)
                {
                    MarkFinished(currentRaceTimeSec);
                    raceFinishedNow = true;
                }
                else
                {
                    CurrentLap++;
                    CheckpointsPassedInLap = 0;
                }

                return true;
            }

            return false;
        }

        public void MarkFinished(float timeSec)
        {
            if (IsFinished) return;
            IsFinished = true;
            FinishTimeSec = timeSec;
            TotalProgressScore = 10000000f - FinishTimeSec;
        }

        public void MarkEliminated()
        {
            if (IsFinished || IsEliminated) return;
            IsEliminated = true;
        }
    }
}
