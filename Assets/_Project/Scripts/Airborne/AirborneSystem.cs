using System;
using NextSpeed.Core;
using UnityEngine;

namespace NextSpeed.Airborne
{
    public struct AirborneLandingResult
    {
        public LandingQuality Quality;
        public float NitroReward;
        public float SpeedMultiplier;
        public int CompletedBarrelRolls;
        public int CompletedSpins;
    }

    /// <summary>
    /// Handles Ramp Jumps, Barrel Rolls with predictive auto-leveling, 360 Spins,
    /// air attitude trim, and Clean/Hard/Wreck landing evaluation.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AirborneSystem : MonoBehaviour
    {
        public const float AirborneGraceSec = 0.08f;
        public const float Spin360RateDegPerSec = 540f;
        public const float BarrelRollRateDegPerSec = 420f;
        public const float AutoLevelLeadTimeSec = 0.25f;

        public bool IsAirborne { get; private set; }
        public bool IsBarrelRolling { get; private set; }
        public bool IsSpinning360 { get; private set; }
        public bool HasSpinKnockdownOffense => IsSpinning360;

        public float AirTime { get; private set; }
        public float VisualRollAngleDeg { get; private set; }
        public float VisualSpinYawDeg { get; private set; }
        public float AirPitchOffsetDeg { get; private set; }
        public int CompletedBarrelRolls { get; private set; }
        public int CompletedSpins { get; private set; }

        public event Action<AirborneLandingResult> OnLanded;

        private float _ungroundedTimer;
        private float _accumulatedRollDeg;
        private float _accumulatedSpinDeg;
        private int _rollDirection = 1;
        private int _spinDirection = 1;
        private bool _launchedFromRamp;
        private float _pendingRampBoost;
        private float _pendingVerticalLaunch;
        private float _rampLaunchCooldown;
        private int _ownerVehicleId;

        public void SetOwnerVehicleId(int vehicleInstanceId)
        {
            _ownerVehicleId = vehicleInstanceId;
        }

        public void ResetState()
        {
            IsAirborne = false;
            IsBarrelRolling = false;
            IsSpinning360 = false;
            AirTime = 0f;
            VisualRollAngleDeg = 0f;
            VisualSpinYawDeg = 0f;
            AirPitchOffsetDeg = 0f;
            CompletedBarrelRolls = 0;
            CompletedSpins = 0;
            _ungroundedTimer = 0f;
            _accumulatedRollDeg = 0f;
            _accumulatedSpinDeg = 0f;
            _launchedFromRamp = false;
            _pendingRampBoost = 0f;
            _pendingVerticalLaunch = 0f;
            _rampLaunchCooldown = 0f;
        }

        public void TriggerRampLaunch(RampType rampType, float forwardBoostMs, float upwardSpeedMs, int rollDir)
        {
            if (_rampLaunchCooldown > 0f)
            {
                return;
            }

            _rampLaunchCooldown = 0.85f;
            _launchedFromRamp = true;
            _pendingRampBoost = Mathf.Max(_pendingRampBoost, Mathf.Min(forwardBoostMs, 7.0f));
            _pendingVerticalLaunch = Mathf.Max(_pendingVerticalLaunch, Mathf.Min(upwardSpeedMs, 7.5f));

            if (rampType == RampType.BarrelRoll)
            {
                IsBarrelRolling = true;
                _rollDirection = rollDir >= 0 ? 1 : -1;
            }
        }

        public bool ConsumePendingLaunch(out float forwardBoostMs, out float upwardSpeedMs)
        {
            if (_pendingRampBoost <= 0.001f && _pendingVerticalLaunch <= 0.001f)
            {
                forwardBoostMs = 0f;
                upwardSpeedMs = 0f;
                return false;
            }

            forwardBoostMs = _pendingRampBoost;
            upwardSpeedMs = _pendingVerticalLaunch;
            _pendingRampBoost = 0f;
            _pendingVerticalLaunch = 0f;
            return true;
        }

        public bool TryTrigger360Spin(float speedKmh, bool isGrounded, float steerInput)
        {
            if (IsSpinning360 || (isGrounded && speedKmh < 80f))
            {
                return false;
            }

            IsSpinning360 = true;
            _accumulatedSpinDeg = 0f;
            _spinDirection = Mathf.Abs(steerInput) > 0.1f ? (steerInput >= 0f ? 1 : -1) : 1;
            return true;
        }

        /// <summary>
        /// Ticks airborne & stunt state and returns Air Time Nitro earned this tick.
        /// </summary>
        public float TickFixed(
            bool isGrounded,
            float throttleInput,
            float brakeInput,
            float verticalVelocityMs,
            float heightAboveGround,
            float dt)
        {
            if (dt <= 0f)
            {
                return 0f;
            }

            _rampLaunchCooldown = Mathf.Max(0f, _rampLaunchCooldown - dt);
            float airNitroGain = 0f;

            // 1. Update active 360 Spin (can occur grounded or airborne)
            if (IsSpinning360)
            {
                float deltaSpin = Spin360RateDegPerSec * dt;
                _accumulatedSpinDeg += deltaSpin;
                VisualSpinYawDeg = _spinDirection * Mathf.Repeat(_accumulatedSpinDeg, 360f);

                if (_accumulatedSpinDeg >= 360f)
                {
                    CompletedSpins++;
                    IsSpinning360 = false;
                    VisualSpinYawDeg = 0f;

                    if (_ownerVehicleId != 0)
                    {
                        GameEvents.RaiseStuntCompleted(_ownerVehicleId, StuntType.Spin360, 18f);
                    }
                }
            }
            else
            {
                VisualSpinYawDeg = 0f;
            }

            // 2. Airborne entry / sustain / landing transition
            if (!isGrounded)
            {
                _ungroundedTimer += dt;
                if (!IsAirborne && (_ungroundedTimer >= AirborneGraceSec || _launchedFromRamp))
                {
                    IsAirborne = true;
                    AirTime = 0f;
                }

                if (IsAirborne)
                {
                    AirTime += dt;
                    airNitroGain = 12f * dt;

                    // Subtle pitch attitude trim with W/S
                    float pitchInput = brakeInput - throttleInput;
                    AirPitchOffsetDeg = Mathf.Clamp(AirPitchOffsetDeg + pitchInput * 20f * dt, -18f, 18f);

                    if (IsBarrelRolling)
                    {
                        float estTimeToLand = verticalVelocityMs < -0.5f
                            ? heightAboveGround / Mathf.Abs(verticalVelocityMs)
                            : 2.0f;

                        if (estTimeToLand <= AutoLevelLeadTimeSec && _accumulatedRollDeg >= 270f)
                        {
                            // Predictive landing auto-leveling to nearest 360-degree upright orientation
                            VisualRollAngleDeg = Mathf.MoveTowardsAngle(VisualRollAngleDeg, 0f, 540f * dt);
                        }
                        else
                        {
                            float step = BarrelRollRateDegPerSec * dt;
                            _accumulatedRollDeg += step;
                            VisualRollAngleDeg = Mathf.Repeat(_accumulatedRollDeg * _rollDirection, 360f);
                        }

                        CompletedBarrelRolls = Mathf.FloorToInt((_accumulatedRollDeg + 45f) / 360f);
                    }
                }
            }
            else
            {
                _ungroundedTimer = 0f;
                if (IsAirborne)
                {
                    // Guard against callers ticking while grounded without calling EvaluateLanding:
                    // keep upright smoothly so the car can never freeze rolled sideways on track.
                    AirPitchOffsetDeg = Mathf.MoveTowards(AirPitchOffsetDeg, 0f, 360f * dt);
                    VisualRollAngleDeg = Mathf.MoveTowardsAngle(VisualRollAngleDeg, 0f, 720f * dt);
                }
                else
                {
                    AirPitchOffsetDeg = Mathf.MoveTowards(AirPitchOffsetDeg, 0f, 90f * dt);
                    VisualRollAngleDeg = Mathf.MoveTowardsAngle(VisualRollAngleDeg, 0f, 360f * dt);
                    _launchedFromRamp = false;
                }
            }

            return airNitroGain;
        }

        public AirborneLandingResult EvaluateLanding(float chassisPitchDeg, float chassisRollDeg, bool isRoofHit)
        {
            float absPitch = Mathf.Abs(chassisPitchDeg);
            float absRoll = Mathf.Abs(chassisRollDeg);

            LandingQuality quality;
            float reward = 0f;
            float speedMult = 1.0f;

            if (isRoofHit || absRoll > 65f || absPitch > 55f)
            {
                quality = LandingQuality.Wreck;
                speedMult = 0f;
            }
            else if (absPitch > 28f || absRoll > 35f)
            {
                quality = LandingQuality.Hard;
                speedMult = 0.80f;
            }
            else
            {
                quality = LandingQuality.Clean;
                speedMult = _launchedFromRamp ? 1.05f : 1.0f;

                if (_launchedFromRamp)
                {
                    reward += 10f;
                    if (_ownerVehicleId != 0)
                    {
                        GameEvents.RaiseStuntCompleted(_ownerVehicleId, StuntType.RampJump, 10f);
                    }
                }

                if (CompletedBarrelRolls > 0)
                {
                    float rollBonus = CompletedBarrelRolls * 22f;
                    reward += rollBonus;
                    if (_ownerVehicleId != 0)
                    {
                        GameEvents.RaiseStuntCompleted(_ownerVehicleId, StuntType.BarrelRoll, rollBonus);
                    }
                }
            }

            var result = new AirborneLandingResult
            {
                Quality = quality,
                NitroReward = reward,
                SpeedMultiplier = speedMult,
                CompletedBarrelRolls = CompletedBarrelRolls,
                CompletedSpins = CompletedSpins
            };

            IsAirborne = false;
            IsBarrelRolling = false;
            AirTime = 0f;
            VisualRollAngleDeg = 0f;
            AirPitchOffsetDeg = 0f;
            _accumulatedRollDeg = 0f;
            CompletedBarrelRolls = 0;
            _launchedFromRamp = false;

            if (_ownerVehicleId != 0)
            {
                GameEvents.RaiseLandingEvaluated(_ownerVehicleId, quality);
            }

            OnLanded?.Invoke(result);
            return result;
        }
    }
}
