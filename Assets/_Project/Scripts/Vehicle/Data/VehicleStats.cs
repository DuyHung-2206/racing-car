using UnityEngine;

namespace NextSpeed.Vehicle.Data
{
    /// <summary>
    /// Runtime vehicle statistics derived from a read-only VehicleData asset.
    /// Applies Garage upgrade levels and temporary Nitro/Surface modifiers without mutating assets.
    /// </summary>
    public sealed class VehicleStats
    {
        public const float KmhToMs = 1f / 3.6f;
        public const float MsToKmh = 3.6f;

        private readonly VehicleData _source;

        // Upgrade multipliers from Progression/Garage (1.0 at level 0)
        public float UpgradeSpeedMultiplier { get; private set; } = 1f;
        public float UpgradeAccelMultiplier { get; private set; } = 1f;
        public float UpgradeHandlingMultiplier { get; private set; } = 1f;
        public float UpgradeNitroMultiplier { get; private set; } = 1f;

        // Dynamic runtime multipliers (Nitro, Surface, Stunt)
        public float SpeedMultiplier { get; set; } = 1f;
        public float AccelerationMultiplier { get; set; } = 1f;
        public float HandlingMultiplier { get; set; } = 1f;
        public float GripMultiplier { get; set; } = 1f;

        public VehicleStats(VehicleData source)
        {
            _source = source;
        }

        public bool HasValidSource => _source != null;

        public void ApplyUpgradeLevels(int topSpeedLevel, int accelLevel, int handlingLevel, int nitroLevel)
        {
            UpgradeSpeedMultiplier = 1f + Mathf.Clamp(topSpeedLevel, 0, 5) * 0.045f;
            UpgradeAccelMultiplier = 1f + Mathf.Clamp(accelLevel, 0, 5) * 0.06f;
            UpgradeHandlingMultiplier = 1f + Mathf.Clamp(handlingLevel, 0, 5) * 0.05f;
            UpgradeNitroMultiplier = 1f + Mathf.Clamp(nitroLevel, 0, 5) * 0.07f;
        }

        public float BaseMaxSpeedKmh => (_source != null ? _source.MaxSpeedKmh : 240f) * UpgradeSpeedMultiplier;
        public float MaxSpeedMs => BaseMaxSpeedKmh * KmhToMs * Mathf.Max(0.1f, SpeedMultiplier);
        public float MaxSpeedKmh => MaxSpeedMs * MsToKmh;

        public float Acceleration => (_source != null ? _source.Acceleration : 22f) * UpgradeAccelMultiplier * Mathf.Max(0.1f, AccelerationMultiplier);
        public float Braking => _source != null ? _source.Braking : 28f;
        public float ReverseSpeedMs => (_source != null ? _source.ReverseSpeedKmh : 55f) * KmhToMs;
        public float ReverseSpeedKmh => _source != null ? _source.ReverseSpeedKmh : 55f;
        public float Deceleration => _source != null ? _source.Deceleration : 8f;
        public float ThrottleResponse => _source != null ? _source.ThrottleResponse : 8f;

        public float Handling => (_source != null ? _source.Handling : 1f) * UpgradeHandlingMultiplier * Mathf.Max(0.1f, HandlingMultiplier);
        public float SteeringSensitivity => _source != null ? _source.SteeringSensitivity : 6.5f;
        public float MaxSteeringAngle => _source != null ? _source.MaxSteeringAngle : 32f;
        public float HighSpeedSteeringAngle => _source != null ? _source.HighSpeedSteeringAngle : 11f;
        public float Grip => (_source != null ? _source.Grip : 1f) * Mathf.Max(0.1f, GripMultiplier);
        public float LateralStability => _source != null ? _source.LateralStability : 12f;
        public float DriftRating => _source != null ? _source.DriftRating : 1f;
        public float NitroEfficiency => (_source != null ? _source.NitroEfficiency : 1f) * UpgradeNitroMultiplier;

        public float Mass => _source != null ? _source.Mass : 1350f;
        public float LinearDamping => _source != null ? _source.LinearDamping : 0.08f;
        public float AngularDamping => _source != null ? _source.AngularDamping : 2.5f;
        public Vector3 CenterOfMassOffset => _source != null ? _source.CenterOfMassOffset : new Vector3(0f, -0.35f, 0.15f);

        public float SuspensionDistance => _source != null ? _source.SuspensionDistance : 0.45f;
        public float WheelRadius => _source != null ? _source.WheelRadius : 0.36f;
        public float SuspensionSpring => _source != null ? _source.SuspensionSpring : 38000f;
        public float SuspensionDamper => _source != null ? _source.SuspensionDamper : 4200f;
    }
}
