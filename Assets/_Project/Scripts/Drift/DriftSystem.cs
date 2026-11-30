using System;
using UnityEngine;

namespace NextSpeed.Drift
{
    /// <summary>
    /// Arcade Drift state machine: controlled slip angle (15-45 deg), high speed retention (85-92%),
    /// smooth post-drift grip recovery, anti-infinite drift guard, and Nitro generation.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DriftSystem : MonoBehaviour
    {
        public const float EntryMinSpeedKmh = 80f;
        public const float SustainMinSpeedKmh = 60f;
        public const float ExitSpeedKmh = 55f;
        public const float MaxContinuousDriftSec = 8.0f;

        [Header("Arcade Drift Tuning")]
        [Range(10f, 30f)]
        [SerializeField] private float minSlipAngleDeg = 16f;

        [Range(25f, 55f)]
        [SerializeField] private float maxSlipAngleDeg = 42f;

        [Range(0.25f, 0.85f)]
        [SerializeField] private float driftingLateralGripScale = 0.46f;

        [Range(0.75f, 0.96f)]
        [SerializeField] private float speedRetentionFactor = 0.88f;

        [Min(0.05f)]
        [SerializeField] private float gripRecoveryDuration = 0.25f;

        public bool IsDrifting { get; private set; }
        public int DriftDirection { get; private set; }
        public float SlipAngleDeg { get; private set; }
        public float DriftDuration { get; private set; }
        public float AccumulatedDriftMeters { get; private set; }
        public float AccumulatedNitroEarned { get; private set; }
        public float LateralGripScale { get; private set; } = 1.0f;
        public float YawAssistMultiplier => IsDrifting ? 1.38f : 1.0f;
        public float SpeedRetention => IsDrifting ? speedRetentionFactor : 1.0f;

        public event Action OnDriftStarted;
        public event Action<float> OnDriftEnded;

        private float _lowAngleExitTimer;
        private float _recoveryTimer;

        public void ResetState()
        {
            IsDrifting = false;
            DriftDirection = 0;
            SlipAngleDeg = 0f;
            DriftDuration = 0f;
            AccumulatedDriftMeters = 0f;
            AccumulatedNitroEarned = 0f;
            LateralGripScale = 1.0f;
            _lowAngleExitTimer = 0f;
            _recoveryTimer = 0f;
        }

        public void ForceEndDrift()
        {
            if (!IsDrifting)
            {
                return;
            }

            float totalEarned = AccumulatedNitroEarned;
            IsDrifting = false;
            DriftDirection = 0;
            SlipAngleDeg = 0f;
            _lowAngleExitTimer = 0f;
            _recoveryTimer = gripRecoveryDuration;
            OnDriftEnded?.Invoke(totalEarned);
        }

        /// <summary>
        /// Updates Drift state and returns Nitro earned during this fixed tick.
        /// </summary>
        public float TickFixed(
            bool isGrounded,
            float forwardSpeedKmh,
            float steerInput,
            bool driftHeld,
            bool nitroTriggered,
            float nitroEfficiency,
            float dt)
        {
            if (dt <= 0f)
            {
                return 0f;
            }

            if (!IsDrifting)
            {
                // Smoothly recover full lateral grip after exiting a drift
                if (_recoveryTimer > 0f)
                {
                    _recoveryTimer = Mathf.Max(0f, _recoveryTimer - dt);
                    float t = 1f - (_recoveryTimer / Mathf.Max(0.01f, gripRecoveryDuration));
                    LateralGripScale = Mathf.Lerp(driftingLateralGripScale, 1.0f, t);
                }
                else
                {
                    LateralGripScale = 1.0f;
                }

                if (isGrounded &&
                    forwardSpeedKmh >= EntryMinSpeedKmh &&
                    driftHeld &&
                    Mathf.Abs(steerInput) >= 0.25f &&
                    !nitroTriggered)
                {
                    BeginDrift(steerInput);
                }

                return 0f;
            }

            // Exit conditions: Nitro drift-cancel boost, airborne, too slow, or max drift duration guard
            if (nitroTriggered || !isGrounded || forwardSpeedKmh < ExitSpeedKmh || DriftDuration >= MaxContinuousDriftSec)
            {
                ForceEndDrift();
                return 0f;
            }

            DriftDuration += dt;
            float speedMs = Mathf.Max(0f, forwardSpeedKmh / 3.6f);
            AccumulatedDriftMeters += speedMs * dt;

            // Compute controlled arcade slip angle in [minSlipAngleDeg..maxSlipAngleDeg]
            float sameDirSteer = steerInput * DriftDirection;
            float targetSlipRatio = driftHeld
                ? Mathf.Lerp(0.45f, 1.0f, Mathf.Clamp01((sameDirSteer + 0.3f) / 1.3f))
                : Mathf.Clamp01(sameDirSteer);

            float targetSlip = DriftDirection * Mathf.Lerp(0f, maxSlipAngleDeg, targetSlipRatio);
            if (driftHeld && Mathf.Abs(targetSlip) < minSlipAngleDeg)
            {
                targetSlip = DriftDirection * minSlipAngleDeg;
            }

            SlipAngleDeg = Mathf.MoveTowards(SlipAngleDeg, targetSlip, 120f * dt);

            if (!driftHeld && Mathf.Abs(SlipAngleDeg) < 8f)
            {
                _lowAngleExitTimer += dt;
                if (_lowAngleExitTimer >= 0.20f)
                {
                    ForceEndDrift();
                    return 0f;
                }
            }
            else if (forwardSpeedKmh < SustainMinSpeedKmh && !driftHeld)
            {
                ForceEndDrift();
                return 0f;
            }
            else
            {
                _lowAngleExitTimer = 0f;
            }

            LateralGripScale = driftingLateralGripScale;

            // Nitro charge scales from +14/s to +20/s based on slip angle quality
            float slipQuality = Mathf.Clamp01(Mathf.Abs(SlipAngleDeg) / maxSlipAngleDeg);
            float nitroGain = Mathf.Lerp(14f, 20f, slipQuality) * Mathf.Max(0.5f, nitroEfficiency) * dt;
            AccumulatedNitroEarned += nitroGain;
            return nitroGain;
        }

        private void BeginDrift(float steerInput)
        {
            IsDrifting = true;
            DriftDirection = steerInput >= 0f ? 1 : -1;
            DriftDuration = 0f;
            AccumulatedDriftMeters = 0f;
            AccumulatedNitroEarned = 0f;
            _lowAngleExitTimer = 0f;
            _recoveryTimer = 0f;
            SlipAngleDeg = DriftDirection * minSlipAngleDeg;
            LateralGripScale = driftingLateralGripScale;
            OnDriftStarted?.Invoke();
        }
    }
}
