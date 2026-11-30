using NextSpeed.Core;
using UnityEngine;

namespace NextSpeed.AI
{
    /// <summary>
    /// ScriptableObject tuning AI opponent pace, cornering, overtaking, and Nitro aggression.
    /// </summary>
    [CreateAssetMenu(fileName = "NewAIDifficultyConfig", menuName = "NEXT SPEED/AI/Difficulty Config")]
    public sealed class AIDifficultyConfig : ScriptableObject
    {
        [SerializeField] private AIDifficulty difficulty = AIDifficulty.Normal;
        [Range(0.65f, 1.15f)]
        [SerializeField] private float paceMultiplier = 0.95f;
        [Range(0f, 1f)]
        [SerializeField] private float nitroAggression = 0.65f;
        [Range(0f, 0.2f)]
        [SerializeField] private float rubberBandRange = 0.08f;
        [SerializeField] private float rubberBandActivationDist = 80f;
        [SerializeField] private float lookAheadMin = 14f;
        [SerializeField] private float lookAheadMax = 45f;
        [SerializeField] private float cornerBrakeThresholdDeg = 28f;

        public AIDifficulty Difficulty => difficulty;
        public float PaceMultiplier => paceMultiplier;
        public float NitroAggression => nitroAggression;
        public float RubberBandRange => rubberBandRange;
        public float RubberBandActivationDist => rubberBandActivationDist;
        public float LookAheadMin => lookAheadMin;
        public float LookAheadMax => lookAheadMax;
        public float CornerBrakeThresholdDeg => cornerBrakeThresholdDeg;

        public void Configure(AIDifficulty diff, float pace, float nitro, float rubberBand)
        {
            difficulty = diff;
            paceMultiplier = pace;
            nitroAggression = nitro;
            rubberBandRange = rubberBand;
        }
    }
}
