using UnityEngine;

namespace NextSpeed.Vehicle.Physics
{
    /// <summary>
    /// Per-wheel raycast suspension contact sample.
    /// </summary>
    public struct WheelHitState
    {
        public bool IsGrounded;
        public float HitDistance;
        public float Compression;
        public float NormalizedCompression;
        public Vector3 HitPoint;
        public Vector3 HitNormal;
        public Vector3 AnchorWorldPosition;
    }

    /// <summary>
    /// High-level motion state of the vehicle for HUD and visual feedback.
    /// </summary>
    public enum VehicleMotionState
    {
        Idle = 0,
        Accelerating = 1,
        Coasting = 2,
        Braking = 3,
        Reversing = 4,
        Airborne = 5
    }

    /// <summary>
    /// Evaluates 4-wheel downward raycasts against ground layers with zero per-frame allocations.
    /// </summary>
    public sealed class WheelGroundCheck
    {
        private const float RayStartOffset = 0.05f;

        private readonly WheelHitState[] _wheelStates = new WheelHitState[4];

        public WheelHitState[] WheelStates => _wheelStates;
        public int GroundedWheelCount { get; private set; }
        public bool IsGrounded => GroundedWheelCount > 0;
        public Vector3 AverageGroundNormal { get; private set; } = Vector3.up;

        public void Evaluate(
            Transform vehicleTransform,
            Transform[] wheelAnchors,
            float suspensionDistance,
            float wheelRadius,
            LayerMask groundLayerMask)
        {
            GroundedWheelCount = 0;
            Vector3 normalSum = Vector3.zero;

            if (vehicleTransform == null || wheelAnchors == null)
            {
                AverageGroundNormal = Vector3.up;
                return;
            }

            Vector3 up = vehicleTransform.up;
            Vector3 rayDir = -up;
            float maxRestLength = suspensionDistance + wheelRadius;
            float rayLength = maxRestLength + RayStartOffset;

            int count = Mathf.Min(4, wheelAnchors.Length);
            for (int i = 0; i < count; i++)
            {
                Transform anchor = wheelAnchors[i];
                if (anchor == null)
                {
                    _wheelStates[i] = default;
                    continue;
                }

                Vector3 anchorPos = anchor.position;
                Vector3 rayOrigin = anchorPos + up * RayStartOffset;

                if (UnityEngine.Physics.Raycast(rayOrigin, rayDir, out RaycastHit hit, rayLength, groundLayerMask, QueryTriggerInteraction.Ignore))
                {
                    float distanceFromAnchor = Mathf.Max(0f, hit.distance - RayStartOffset);
                    float compression = Mathf.Clamp(maxRestLength - distanceFromAnchor, 0f, suspensionDistance);
                    float normCompression = suspensionDistance > 0.0001f ? compression / suspensionDistance : 0f;

                    _wheelStates[i] = new WheelHitState
                    {
                        IsGrounded = true,
                        HitDistance = distanceFromAnchor,
                        Compression = compression,
                        NormalizedCompression = normCompression,
                        HitPoint = hit.point,
                        HitNormal = hit.normal,
                        AnchorWorldPosition = anchorPos
                    };

                    GroundedWheelCount++;
                    normalSum += hit.normal;
                }
                else
                {
                    _wheelStates[i] = new WheelHitState
                    {
                        IsGrounded = false,
                        HitDistance = maxRestLength,
                        Compression = 0f,
                        NormalizedCompression = 0f,
                        HitPoint = anchorPos + rayDir * maxRestLength,
                        HitNormal = up,
                        AnchorWorldPosition = anchorPos
                    };
                }
            }

            AverageGroundNormal = GroundedWheelCount > 0 && normalSum.sqrMagnitude > 0.0001f
                ? normalSum.normalized
                : Vector3.up;
        }
    }
}
