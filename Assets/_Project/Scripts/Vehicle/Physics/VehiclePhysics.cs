using NextSpeed.Vehicle.Data;
using NextSpeed.Vehicle.Input;
using UnityEngine;

namespace NextSpeed.Vehicle.Physics
{
    /// <summary>
    /// Custom Arcade Vehicle Physics driven strictly in FixedUpdate via Rigidbody forces:
    /// 4-wheel Raycast Suspension, anti-roll stability, responsive acceleration, braking/reverse,
    /// speed-sensitive steering, and strong lateral grip.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VehiclePhysics : MonoBehaviour
    {
        [Header("Ground Detection")]
        [SerializeField] private LayerMask groundLayerMask;

        [Header("Arcade Stability Tuning")]
        [Tooltip("Anti-roll bar stiffness resisting body lean across left/right wheel pairs.")]
        [Min(0f)]
        [SerializeField] private float antiRollStiffness = 14000f;

        [Tooltip("Roll angle (degrees) above which gentle upright stabilization activates.")]
        [Range(5f, 45f)]
        [SerializeField] private float uprightThresholdDeg = 16f;

        [Tooltip("Strength of upright stabilizing torque when rolling excessively.")]
        [Min(0f)]
        [SerializeField] private float uprightStrength = 10f;

        [Tooltip("Aerodynamic downforce at top speed (m/s^2 equivalent) keeping tires planted on slopes.")]
        [Min(0f)]
        [SerializeField] private float downforceAcceleration = 14f;

        [Header("Steering & Yaw Tuning")]
        [Tooltip("How fast the chassis yaw rate converges to the target turning rate.")]
        [Min(1f)]
        [SerializeField] private float yawResponsiveness = 11f;

        [Tooltip("Maximum yaw turn rate at low speed (rad/s).")]
        [Range(0.5f, 4f)]
        [SerializeField] private float lowSpeedMaxYawRate = 2.15f;

        [Tooltip("Maximum yaw turn rate at top speed (rad/s) for high-speed stability.")]
        [Range(0.4f, 3f)]
        [SerializeField] private float highSpeedMaxYawRate = 1.15f;

        [Tooltip("Effective wheelbase used for arcade yaw calculation (meters).")]
        [Min(1f)]
        [SerializeField] private float wheelbase = 2.8f;

        private readonly WheelGroundCheck _groundCheck = new WheelGroundCheck();
        private Rigidbody _rb;
        private VehicleStats _stats;
        private Transform[] _wheelAnchors;

        private float _smoothedThrottle;
        private float _smoothedBrake;
        private float _smoothedSteer;
        private float _reverseHoldTimer;

        public bool IsGrounded => _groundCheck.IsGrounded;
        public int GroundedWheelCount => _groundCheck.GroundedWheelCount;
        public WheelHitState[] WheelStates => _groundCheck.WheelStates;
        public Vector3 AverageGroundNormal => _groundCheck.AverageGroundNormal;

        public float ForwardSpeedMs { get; private set; }
        public float ForwardSpeedKmh => ForwardSpeedMs * VehicleStats.MsToKmh;
        public float CurrentSteerAngle { get; private set; }
        public float SmoothedThrottle => _smoothedThrottle;
        public float SmoothedBrake => _smoothedBrake;
        public float SmoothedSteer => _smoothedSteer;
        public VehicleMotionState MotionState { get; private set; } = VehicleMotionState.Idle;
        public Vector3 LinearVelocity => _rb != null ? _rb.linearVelocity : Vector3.zero;

        public void Initialize(Rigidbody rb, VehicleStats stats, Transform[] wheelAnchors)
        {
            _rb = rb;
            _stats = stats;
            _wheelAnchors = wheelAnchors;

            if (groundLayerMask.value == 0)
            {
                int trackGroundLayer = LayerMask.NameToLayer("TrackGround");
                groundLayerMask = trackGroundLayer >= 0
                    ? (1 << 0) | (1 << trackGroundLayer)
                    : (1 << 0);
            }
        }

        public void SetGroundLayerMask(LayerMask mask)
        {
            groundLayerMask = mask;
        }

        public void TickFixed(VehicleControlInput input, float dt)
        {
            if (_rb == null || _stats == null || _wheelAnchors == null || dt <= 0f)
            {
                return;
            }

            // 1. Evaluate 4-wheel raycast ground contact
            _groundCheck.Evaluate(
                transform,
                _wheelAnchors,
                _stats.SuspensionDistance,
                _stats.WheelRadius,
                groundLayerMask);

            // 2. Apply suspension spring + damper forces at each wheel anchor
            ApplySuspensionForces();
            ApplyAntiRollPair(0, 1);
            ApplyAntiRollPair(2, 3);
            ApplyUprightStabilization();

            // 3. Smooth control inputs (FPS-independent)
            _smoothedThrottle = Mathf.MoveTowards(_smoothedThrottle, Mathf.Clamp01(input.Throttle), _stats.ThrottleResponse * dt);
            _smoothedBrake = Mathf.MoveTowards(_smoothedBrake, Mathf.Clamp01(input.Brake), _stats.ThrottleResponse * 1.5f * dt);

            float steerTarget = Mathf.Clamp(input.Steer, -1f, 1f);
            float steerRate = Mathf.Abs(steerTarget) > 0.05f
                ? _stats.SteeringSensitivity
                : _stats.SteeringSensitivity * 1.35f;
            _smoothedSteer = Mathf.MoveTowards(_smoothedSteer, steerTarget, steerRate * dt);

            Vector3 groundNormal = _groundCheck.AverageGroundNormal;
            Vector3 forwardOnSlope = Vector3.ProjectOnPlane(transform.forward, groundNormal).normalized;
            if (forwardOnSlope.sqrMagnitude < 0.001f)
            {
                forwardOnSlope = transform.forward;
            }

            Vector3 rightOnSlope = Vector3.ProjectOnPlane(transform.right, groundNormal).normalized;
            if (rightOnSlope.sqrMagnitude < 0.001f)
            {
                rightOnSlope = transform.right;
            }

            Vector3 velocity = _rb.linearVelocity;
            ForwardSpeedMs = Vector3.Dot(velocity, forwardOnSlope);
            float maxSpeedMs = _stats.MaxSpeedMs;
            float speedRatio = Mathf.Clamp01(Mathf.Abs(ForwardSpeedMs) / Mathf.Max(1f, maxSpeedMs));

            // Update visual steering angle regardless of ground state so wheels still turn smoothly
            float maxAngle = Mathf.Lerp(_stats.MaxSteeringAngle, _stats.HighSpeedSteeringAngle, speedRatio);
            CurrentSteerAngle = _smoothedSteer * maxAngle;

            if (!IsGrounded)
            {
                MotionState = VehicleMotionState.Airborne;
                return;
            }

            // 4. Longitudinal motion: Acceleration, Braking, Reverse, Coasting & Speed Cap
            ApplyLongitudinalForces(forwardOnSlope, maxSpeedMs, speedRatio, dt);

            // 5. Lateral grip & speed-sensitive arcade steering
            ApplySteeringAndLateralGrip(rightOnSlope, speedRatio);

            // 6. High-speed downforce keeps tires planted over crests and slopes
            if (downforceAcceleration > 0f && speedRatio > 0.05f)
            {
                _rb.AddForce(-transform.up * (downforceAcceleration * speedRatio * speedRatio), ForceMode.Acceleration);
            }
        }

        private void ApplySuspensionForces()
        {
            WheelHitState[] states = _groundCheck.WheelStates;
            Vector3 up = transform.up;

            for (int i = 0; i < 4; i++)
            {
                if (!states[i].IsGrounded)
                {
                    continue;
                }

                Vector3 anchorPos = states[i].AnchorWorldPosition;
                float springForce = states[i].Compression * _stats.SuspensionSpring;
                float verticalVel = Vector3.Dot(_rb.GetPointVelocity(anchorPos), up);
                float damperForce = -verticalVel * _stats.SuspensionDamper;
                float totalForce = Mathf.Max(0f, springForce + damperForce);

                _rb.AddForceAtPosition(up * totalForce, anchorPos, ForceMode.Force);
            }
        }

        private void ApplyAntiRollPair(int leftIndex, int rightIndex)
        {
            if (antiRollStiffness <= 0f)
            {
                return;
            }

            WheelHitState[] states = _groundCheck.WheelStates;
            WheelHitState left = states[leftIndex];
            WheelHitState right = states[rightIndex];

            if (!left.IsGrounded && !right.IsGrounded)
            {
                return;
            }

            float travelDiff = left.NormalizedCompression - right.NormalizedCompression;
            float antiRollForce = travelDiff * antiRollStiffness;
            Vector3 up = transform.up;

            if (left.IsGrounded)
            {
                _rb.AddForceAtPosition(up * antiRollForce, left.AnchorWorldPosition, ForceMode.Force);
            }

            if (right.IsGrounded)
            {
                _rb.AddForceAtPosition(-up * antiRollForce, right.AnchorWorldPosition, ForceMode.Force);
            }
        }

        private void ApplyUprightStabilization()
        {
            if (uprightStrength <= 0f)
            {
                return;
            }

            float rollAngle = Vector3.SignedAngle(transform.up, _groundCheck.AverageGroundNormal, transform.forward);
            float absRoll = Mathf.Abs(rollAngle);
            if (absRoll <= uprightThresholdDeg)
            {
                return;
            }

            float excess = (absRoll - uprightThresholdDeg) / 45f;
            float torqueMag = Mathf.Sign(rollAngle) * excess * uprightStrength;
            _rb.AddTorque(transform.forward * torqueMag, ForceMode.Acceleration);
        }

        private void ApplyLongitudinalForces(Vector3 forwardOnSlope, float maxSpeedMs, float speedRatio, float dt)
        {
            bool brakeHeld = _smoothedBrake > 0.05f;
            bool throttleHeld = _smoothedThrottle > 0.05f;

            if (brakeHeld)
            {
                // Braking takes precedence over throttle when moving forward
                if (ForwardSpeedMs > 1.0f)
                {
                    _reverseHoldTimer = 0f;
                    float brakeAccel = _stats.Braking * _smoothedBrake;
                    float maxDecel = ForwardSpeedMs / dt;
                    float applied = Mathf.Min(brakeAccel, maxDecel);
                    _rb.AddForce(-forwardOnSlope * applied, ForceMode.Acceleration);
                    MotionState = VehicleMotionState.Braking;
                    return;
                }

                // Transition into reverse cleanly once nearly stopped
                if (ForwardSpeedMs > -0.25f && _reverseHoldTimer < 0.12f)
                {
                    _reverseHoldTimer += dt;
                    float stopAccel = Mathf.Clamp(ForwardSpeedMs / dt, -_stats.Braking, _stats.Braking);
                    _rb.AddForce(-forwardOnSlope * stopAccel, ForceMode.Acceleration);
                    MotionState = VehicleMotionState.Braking;
                    return;
                }

                float reverseMax = _stats.ReverseSpeedMs;
                if (-ForwardSpeedMs < reverseMax)
                {
                    float reverseAccel = _stats.Acceleration * 0.65f * _smoothedBrake;
                    _rb.AddForce(-forwardOnSlope * reverseAccel, ForceMode.Acceleration);
                }
                else
                {
                    float excessReverse = (-ForwardSpeedMs) - reverseMax;
                    _rb.AddForce(forwardOnSlope * (excessReverse * 6f), ForceMode.Acceleration);
                }

                MotionState = VehicleMotionState.Reversing;
                return;
            }

            _reverseHoldTimer = 0f;

            if (throttleHeld)
            {
                if (ForwardSpeedMs < maxSpeedMs)
                {
                    // Arcade torque curve: strong launch at low speed, smooth taper approaching top speed
                    float curveFactor = Mathf.Lerp(1.35f, 0.55f, speedRatio);
                    float forwardAccel = _stats.Acceleration * curveFactor * _smoothedThrottle;
                    _rb.AddForce(forwardOnSlope * forwardAccel, ForceMode.Acceleration);
                }
                else
                {
                    // Smooth aerodynamic speed cap without sudden velocity snapping
                    float excess = ForwardSpeedMs - maxSpeedMs;
                    _rb.AddForce(-forwardOnSlope * (excess * 5f), ForceMode.Acceleration);
                }

                MotionState = VehicleMotionState.Accelerating;
                return;
            }

            // Coasting / natural deceleration when neither throttle nor brake is pressed
            if (Mathf.Abs(ForwardSpeedMs) > 0.25f)
            {
                float coastDecel = Mathf.Min(_stats.Deceleration, Mathf.Abs(ForwardSpeedMs) / dt);
                _rb.AddForce(-forwardOnSlope * (Mathf.Sign(ForwardSpeedMs) * coastDecel), ForceMode.Acceleration);
                MotionState = VehicleMotionState.Coasting;
            }
            else
            {
                MotionState = VehicleMotionState.Idle;
            }
        }

        private void ApplySteeringAndLateralGrip(Vector3 rightOnSlope, float speedRatio)
        {
            float absSpeed = Mathf.Abs(ForwardSpeedMs);
            float lowSpeedTurnFactor = Mathf.Clamp01(absSpeed / 2.5f);
            float directionSign = ForwardSpeedMs >= -0.25f ? 1f : -1f;

            // Compute smooth target yaw rate (rad/s) from steering angle and speed
            float steerRad = CurrentSteerAngle * Mathf.Deg2Rad;
            float rawYawRate = (absSpeed / Mathf.Max(1f, wheelbase)) * Mathf.Sin(steerRad) * _stats.Handling * directionSign;
            float maxYaw = Mathf.Lerp(lowSpeedMaxYawRate, highSpeedMaxYawRate, speedRatio);
            float targetYawRate = Mathf.Clamp(rawYawRate, -maxYaw, maxYaw) * lowSpeedTurnFactor;

            float currentYawRate = Vector3.Dot(_rb.angularVelocity, transform.up);
            float yawDelta = targetYawRate - currentYawRate;
            _rb.AddTorque(transform.up * (yawDelta * yawResponsiveness), ForceMode.Acceleration);

            // Lateral grip counteracts unwanted sideways sliding while preserving crisp arcade turns
            float lateralSpeed = Vector3.Dot(_rb.linearVelocity, rightOnSlope);
            float gripAccel = -lateralSpeed * _stats.LateralStability * _stats.Grip;
            _rb.AddForce(rightOnSlope * gripAccel, ForceMode.Acceleration);
        }
    }
}
