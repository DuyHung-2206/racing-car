using System;
using UnityEngine;

namespace NextSpeed.Core
{
    /// <summary>
    /// Lightweight typed event hub decoupling gameplay modules from Audio, VFX, Camera, and HUD.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<int, NitroTier> OnNitroTierChanged;
        public static event Action<int, StuntType, float> OnStuntCompleted;
        public static event Action<int, int, Vector3> OnKnockdown;
        public static event Action<int, float, Vector3> OnVehicleCollision;
        public static event Action<int, LandingQuality> OnLandingEvaluated;
        public static event Action<string, Color> OnRaceCallout;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnNitroTierChanged = null;
            OnStuntCompleted = null;
            OnKnockdown = null;
            OnVehicleCollision = null;
            OnLandingEvaluated = null;
            OnRaceCallout = null;
        }

        public static void RaiseNitroTierChanged(int vehicleInstanceId, NitroTier tier)
            => OnNitroTierChanged?.Invoke(vehicleInstanceId, tier);

        public static void RaiseStuntCompleted(int vehicleInstanceId, StuntType stuntType, float nitroBonus)
            => OnStuntCompleted?.Invoke(vehicleInstanceId, stuntType, nitroBonus);

        public static void RaiseKnockdown(int attackerId, int victimId, Vector3 impactPoint)
            => OnKnockdown?.Invoke(attackerId, victimId, impactPoint);

        public static void RaiseVehicleCollision(int vehicleInstanceId, float impactSpeedMs, Vector3 contactPoint)
            => OnVehicleCollision?.Invoke(vehicleInstanceId, impactSpeedMs, contactPoint);

        public static void RaiseLandingEvaluated(int vehicleInstanceId, LandingQuality quality)
            => OnLandingEvaluated?.Invoke(vehicleInstanceId, quality);

        public static void RaiseRaceCallout(string message, Color accentColor)
            => OnRaceCallout?.Invoke(message, accentColor);
    }
}
