using NextSpeed.Core;
using UnityEngine;

namespace NextSpeed.Track
{
    /// <summary>
    /// ScriptableObject describing a distinct race track environment, lap count, and Time Trial medals.
    /// </summary>
    [CreateAssetMenu(fileName = "NewTrackData", menuName = "NEXT SPEED/Track/Track Data")]
    public sealed class TrackData : ScriptableObject
    {
        [SerializeField] private string trackId = "track_city";
        [SerializeField] private string displayName = "Neo Harbor City";
        [SerializeField] private string sceneName = SceneNames.RaceCity;
        [TextArea(2, 4)]
        [SerializeField] private string themeDescription = "Neon-lit metropolitan circuit with twin barrel-roll ramps and harbor chicanes.";
        [SerializeField] private VehicleClass recommendedClass = VehicleClass.ClassC;
        [Min(1)]
        [SerializeField] private int defaultLaps = 2;
        [Min(200)]
        [SerializeField] private int baseRewardCredits = 1000;
        [Min(20f)]
        [SerializeField] private float goldTimeSec = 75f;
        [Min(20f)]
        [SerializeField] private float silverTimeSec = 88f;
        [Min(20f)]
        [SerializeField] private float bronzeTimeSec = 105f;
        [SerializeField] private Color themeAccentColor = new Color(0f, 0.9f, 1f, 1f);

        public string TrackId => trackId;
        public string DisplayName => displayName;
        public string SceneName => sceneName;
        public string ThemeDescription => themeDescription;
        public VehicleClass RecommendedClass => recommendedClass;
        public int DefaultLaps => defaultLaps;
        public int BaseRewardCredits => baseRewardCredits;
        public float GoldTimeSec => goldTimeSec;
        public float SilverTimeSec => silverTimeSec;
        public float BronzeTimeSec => bronzeTimeSec;
        public Color ThemeAccentColor => themeAccentColor;

        public void Configure(
            string id,
            string title,
            string scene,
            string desc,
            VehicleClass recClass,
            int laps,
            int reward,
            float gold,
            float silver,
            float bronze,
            Color accent)
        {
            trackId = id;
            displayName = title;
            sceneName = scene;
            themeDescription = desc;
            recommendedClass = recClass;
            defaultLaps = Mathf.Max(1, laps);
            baseRewardCredits = Mathf.Max(200, reward);
            goldTimeSec = Mathf.Max(20f, gold);
            silverTimeSec = Mathf.Max(goldTimeSec + 5f, silver);
            bronzeTimeSec = Mathf.Max(silverTimeSec + 5f, bronze);
            themeAccentColor = accent;
        }
    }
}
