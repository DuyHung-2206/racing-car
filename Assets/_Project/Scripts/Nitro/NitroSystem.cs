using System;
using NextSpeed.Core;
using UnityEngine;

namespace NextSpeed.Nitro
{
    /// <summary>
    /// 3-tier Arcade Nitro system: Normal, Perfect (timed blue window), and Shockwave (100% + double-tap).
    /// Zero direct dependency on Rigidbody or UI.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NitroSystem : MonoBehaviour
    {
        public const float MaxCapacity = 100f;
        public const float MinActivationThreshold = 15f;
        public const float PerfectWindowSpawnThreshold = 30f;
        public const float PerfectWindowOffsetBelowStart = 12f;
        public const float PerfectWindowWidth = 18f;
        public const float ShockwaveThreshold = 99.5f;

        [Header("Initial State")]
        [Range(0f, 100f)]
        [SerializeField] private float startingNitro = 40f;

        public float CurrentNitro { get; private set; }
        public float NormalizedNitro => CurrentNitro / MaxCapacity;
        public NitroTier ActiveTier { get; private set; } = NitroTier.None;
        public bool IsActive => ActiveTier != NitroTier.None;

        public bool HasPerfectWindow { get; private set; }
        public float PerfectWindowMin { get; private set; }
        public float PerfectWindowMax { get; private set; }
        public bool IsInPerfectWindow => HasPerfectWindow && CurrentNitro >= PerfectWindowMin && CurrentNitro <= PerfectWindowMax;

        public bool HasKnockdownAura => ActiveTier == NitroTier.Shockwave;
        public bool HasKnockdownImmunity => ActiveTier == NitroTier.Shockwave;

        public float SpeedMultiplier => ActiveTier switch
        {
            NitroTier.Normal => 1.18f,
            NitroTier.Perfect => 1.26f,
            NitroTier.Shockwave => 1.35f,
            _ => 1.0f
        };

        public float AccelMultiplier => ActiveTier switch
        {
            NitroTier.Normal => 1.35f,
            NitroTier.Perfect => 1.65f,
            NitroTier.Shockwave => 2.20f,
            _ => 1.0f
        };

        public event Action<NitroTier> OnTierChanged;

        private float _activeElapsed;
        private int _ownerVehicleId;

        private void Awake()
        {
            ResetMeter(startingNitro);
        }

        public void SetOwnerVehicleId(int vehicleInstanceId)
        {
            _ownerVehicleId = vehicleInstanceId;
        }

        public void ResetMeter(float amount = 40f)
        {
            CurrentNitro = Mathf.Clamp(amount, 0f, MaxCapacity);
            ClearWindow();
            SetTier(NitroTier.None);
            _activeElapsed = 0f;
        }

        public void AddNitro(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            CurrentNitro = Mathf.Clamp(CurrentNitro + amount, 0f, MaxCapacity);
        }

        public void CancelNitro()
        {
            if (ActiveTier == NitroTier.None)
            {
                return;
            }

            ClearWindow();
            _activeElapsed = 0f;
            SetTier(NitroTier.None);
        }

        public void TickFixed(bool nitroPressed, bool nitroDoubleTap, bool brakeCancel, float efficiencyMultiplier, float dt)
        {
            if (dt <= 0f)
            {
                return;
            }

            if (brakeCancel && ActiveTier != NitroTier.None)
            {
                CancelNitro();
                return;
            }

            // Shockwave activation takes highest priority when full
            if (nitroDoubleTap && CurrentNitro >= ShockwaveThreshold && ActiveTier != NitroTier.Shockwave)
            {
                ActivateShockwave();
            }
            else if (nitroPressed)
            {
                HandleSingleNitroPress();
            }

            if (ActiveTier == NitroTier.None)
            {
                return;
            }

            _activeElapsed += dt;

            // Expire Perfect Window once needle drops below it
            if (HasPerfectWindow && CurrentNitro < PerfectWindowMin)
            {
                HasPerfectWindow = false;
            }

            float drainRate = GetDrainRatePerSec(ActiveTier) / Mathf.Max(0.5f, efficiencyMultiplier);
            CurrentNitro -= drainRate * dt;

            if (CurrentNitro <= 0f)
            {
                CurrentNitro = 0f;
                CancelNitro();
            }
        }

        private void HandleSingleNitroPress()
        {
            if (ActiveTier == NitroTier.None)
            {
                if (CurrentNitro < MinActivationThreshold)
                {
                    return;
                }

                _activeElapsed = 0f;
                if (CurrentNitro >= PerfectWindowSpawnThreshold)
                {
                    PerfectWindowMax = Mathf.Max(4f, CurrentNitro - PerfectWindowOffsetBelowStart);
                    PerfectWindowMin = Mathf.Max(0f, PerfectWindowMax - PerfectWindowWidth);
                    HasPerfectWindow = PerfectWindowMax > PerfectWindowMin;
                }
                else
                {
                    ClearWindow();
                }

                SetTier(NitroTier.Normal);
                return;
            }

            if (ActiveTier == NitroTier.Normal)
            {
                if (IsInPerfectWindow)
                {
                    ClearWindow();
                    SetTier(NitroTier.Perfect);
                    return;
                }

                // Allow tactical early shutoff after the 0.35s double-tap Shockwave grace window
                if (_activeElapsed > 0.36f)
                {
                    CancelNitro();
                }
            }
        }

        private void ActivateShockwave()
        {
            ClearWindow();
            _activeElapsed = 0f;
            SetTier(NitroTier.Shockwave);
        }

        private static float GetDrainRatePerSec(NitroTier tier)
        {
            return tier switch
            {
                NitroTier.Normal => 16f,
                NitroTier.Perfect => 20f,
                NitroTier.Shockwave => 32f,
                _ => 0f
            };
        }

        private void ClearWindow()
        {
            HasPerfectWindow = false;
            PerfectWindowMin = 0f;
            PerfectWindowMax = 0f;
        }

        private void SetTier(NitroTier newTier)
        {
            if (ActiveTier == newTier)
            {
                return;
            }

            ActiveTier = newTier;
            OnTierChanged?.Invoke(ActiveTier);
            if (_ownerVehicleId != 0)
            {
                GameEvents.RaiseNitroTierChanged(_ownerVehicleId, ActiveTier);
            }
        }
    }
}
