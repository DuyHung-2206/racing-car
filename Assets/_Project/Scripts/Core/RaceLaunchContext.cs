using UnityEngine;

namespace NextSpeed.Core
{
    /// <summary>
    /// Carries the selected race parameters from MainMenu/Career into the loaded Track scene.
    /// </summary>
    public static class RaceLaunchContext
    {
        public static RaceModeType Mode { get; private set; } = RaceModeType.QuickRace;
        public static string TrackId { get; private set; } = "track_city";
        public static string TrackSceneName { get; private set; } = SceneNames.RaceCity;
        public static AIDifficulty Difficulty { get; private set; } = AIDifficulty.Normal;
        public static int LapCount { get; private set; } = 2;
        public static int AICount { get; private set; } = 3;
        public static string CareerEventId { get; private set; } = string.Empty;
        public static string EventTitle { get; private set; } = "NEO HARBOR QUICK RACE";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ResetToDefault();
        }

        public static void SetQuickRace(
            RaceModeType mode,
            string trackId,
            string sceneName,
            AIDifficulty difficulty,
            int laps,
            int aiCount,
            string title)
        {
            Mode = mode;
            TrackId = string.IsNullOrEmpty(trackId) ? "track_city" : trackId;
            TrackSceneName = string.IsNullOrEmpty(sceneName) ? SceneNames.RaceCity : sceneName;
            Difficulty = difficulty;
            LapCount = Mathf.Clamp(laps, 1, 5);
            AICount = mode == RaceModeType.TimeTrial ? 0 : Mathf.Clamp(aiCount, 1, 5);
            CareerEventId = string.Empty;
            EventTitle = string.IsNullOrEmpty(title) ? "QUICK RACE" : title;
        }

        public static void SetCareerEvent(
            string eventId,
            string title,
            RaceModeType mode,
            string trackId,
            string sceneName,
            AIDifficulty difficulty,
            int laps,
            int aiCount)
        {
            Mode = mode;
            TrackId = string.IsNullOrEmpty(trackId) ? "track_city" : trackId;
            TrackSceneName = string.IsNullOrEmpty(sceneName) ? SceneNames.RaceCity : sceneName;
            Difficulty = difficulty;
            LapCount = Mathf.Clamp(laps, 1, 5);
            AICount = mode == RaceModeType.TimeTrial ? 0 : Mathf.Clamp(aiCount, 1, 5);
            CareerEventId = eventId ?? string.Empty;
            EventTitle = string.IsNullOrEmpty(title) ? "CAREER EVENT" : title;
        }

        public static void ResetToDefault()
        {
            SetQuickRace(RaceModeType.QuickRace, "track_city", SceneNames.RaceCity, AIDifficulty.Normal, 2, 3, "NEO HARBOR CIRCUIT");
        }
    }
}
