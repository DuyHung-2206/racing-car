using NextSpeed.Core;
using NextSpeed.Track;
using UnityEngine;

namespace NextSpeed.Progression
{
    /// <summary>
    /// ScriptableObject defining a Career mode event, unlock prerequisites, and rewards.
    /// </summary>
    [CreateAssetMenu(fileName = "NewCareerEvent", menuName = "NEXT SPEED/Progression/Career Event")]
    public sealed class CareerEventData : ScriptableObject
    {
        [SerializeField] private string eventId = "career_01";
        [SerializeField] private int chapter = 1;
        [SerializeField] private string eventTitle = "Harbor Initiation";
        [SerializeField] private RaceModeType mode = RaceModeType.QuickRace;
        [SerializeField] private TrackData track;
        [SerializeField] private VehicleClass requiredClass = VehicleClass.ClassC;
        [SerializeField] private string requiredPreviousEventId = string.Empty;
        [SerializeField] private AIDifficulty difficulty = AIDifficulty.Easy;
        [Min(1)]
        [SerializeField] private int lapCount = 2;
        [Range(0, 5)]
        [SerializeField] private int aiCount = 3;
        [Range(1, 6)]
        [SerializeField] private int targetRank = 3;
        [Min(100)]
        [SerializeField] private int rewardCredits = 1200;
        [Min(50)]
        [SerializeField] private int rewardExp = 250;

        public string EventId => eventId;
        public int Chapter => chapter;
        public string EventTitle => eventTitle;
        public RaceModeType Mode => mode;
        public TrackData Track => track;
        public VehicleClass RequiredClass => requiredClass;
        public string RequiredPreviousEventId => requiredPreviousEventId;
        public AIDifficulty Difficulty => difficulty;
        public int LapCount => lapCount;
        public int AICount => mode == RaceModeType.TimeTrial ? 0 : aiCount;
        public int TargetRank => targetRank;
        public int RewardCredits => rewardCredits;
        public int RewardExp => rewardExp;

        public void Configure(
            string id,
            int chap,
            string title,
            RaceModeType raceMode,
            TrackData trackData,
            VehicleClass reqClass,
            string prevId,
            AIDifficulty diff,
            int laps,
            int ai,
            int targetPos,
            int credits,
            int exp)
        {
            eventId = id;
            chapter = chap;
            eventTitle = title;
            mode = raceMode;
            track = trackData;
            requiredClass = reqClass;
            requiredPreviousEventId = prevId ?? string.Empty;
            difficulty = diff;
            lapCount = Mathf.Max(1, laps);
            aiCount = raceMode == RaceModeType.TimeTrial ? 0 : Mathf.Clamp(ai, 1, 5);
            targetRank = Mathf.Clamp(targetPos, 1, 6);
            rewardCredits = Mathf.Max(100, credits);
            rewardExp = Mathf.Max(50, exp);
        }
    }
}
