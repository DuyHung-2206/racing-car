using NextSpeed.Core;
using UnityEngine;

namespace NextSpeed.Track
{
    /// <summary>
    /// Trigger placed on stunt ramps to launch vehicles into Ramp Jump or Barrel Roll states.
    /// Uses IRampLaunchable to avoid circular dependencies with NextSpeed.Vehicle.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class RampTrigger : MonoBehaviour
    {
        [SerializeField] private RampType rampType = RampType.Flat;
        [SerializeField] private float forwardBoostMs = 6.5f;
        [SerializeField] private float upwardSpeedMs = 9.5f;
        [SerializeField] private int rollDirection = 1;

        public void Configure(RampType type, float fwdBoost = 6.5f, float upSpeed = 9.5f, int rollDir = 1)
        {
            rampType = type;
            forwardBoostMs = fwdBoost;
            upwardSpeedMs = upSpeed;
            rollDirection = rollDir >= 0 ? 1 : -1;

            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null) return;
            IRampLaunchable launchable = other.GetComponentInParent<IRampLaunchable>();
            if (launchable != null)
            {
                launchable.LaunchFromRamp(rampType, forwardBoostMs, upwardSpeedMs, rollDirection);
            }
        }
    }
}
