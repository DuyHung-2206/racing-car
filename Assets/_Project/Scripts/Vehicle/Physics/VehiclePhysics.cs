using System;
using NextSpeed.Airborne;
using NextSpeed.Core;
using NextSpeed.Drift;
using NextSpeed.Nitro;
using NextSpeed.Vehicle.Data;
using NextSpeed.Vehicle.Input;
using UnityEngine;

namespace NextSpeed.Vehicle.Physics
{
    /// <summary>
    /// Custom Arcade Vehicle Physics driven strictly in FixedUpdate via Rigidbody forces:
    /// 4-wheel Raycast Suspension, Anti-Roll, Acceleration, Braking/Reverse, Steering,
    /// Lateral Grip, plus integrated Nitro, Drift, and Airborne physics modifiers.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VehiclePhysics : MonoBehaviour
    {
        [Header("Ground Detection")]
        [SerializeField] private LayerMask groundLayerMask;

        [Header("Arcade Stability Tuning")]
        [Min(0f)]
        [SerializeField] private float antiRollStiffness = 18000f;

        [Range(5f, 45f)]
        [SerializeField] private float uprightThresholdDeg = 8f;

        [Min(0f)]
        [SerializeField] private float uprightStrength = 18f;

        [Min(0f)]
        [SerializeField] private float downforceAcceleration = 18f;

        [Header("Steering & Yaw Tuning")]
        [Min(1f)]
        [SerializeField] private float yawResponsiveness = 18f;

        [Range(0.5f, 4f)]
        [SerializeField] private float lowSpeedMaxYawRate = 2.65f;

        [Range(0.4f, 3f)]
        [SerializeField] private float highSpeedMaxYawRate = 1.48f;

        [Min(1f)]
        [SerializeField] private float wheelbase = 2.8f;

        private readonly WheelGroundCheck _groundCheck = new WheelGroundCheck();
        private Rigidbody _rb;
        private VehicleStats _stats;
        private Transform[] _wheelAnchors;

        private NitroSystem _nitro;
        private DriftSystem _drift;
        private AirborneSystem _airborne;

        private float _smoothedThrottle;
        private float _smoothedBrake;
        private float _smoothedSteer;
        private float _reverseHoldTimer;
        private float _flippedStuckTimer;
        private bool _wasAirborne;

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

        public event Action OnWreckTriggered;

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

        public void AttachGameplayModules(NitroSystem nitro, DriftSystem drift, AirborneSystem airborne)
        {
            _nitro = nitro;
            _drift = drift;
            _airborne = airborne;
        }

        public void SetGroundLayerMask(LayerMask mask)
        {
            groundLayerMask = mask;
        }

        public void ResetPhysicsState()
        {
            _smoothedThrottle = 0f;
            _smoothedBrake = 0f;
            _smoothedSteer = 0f;
            _reverseHoldTimer = 0f;
            _flippedStuckTimer = 0f;
            _wasAirborne = false;
            ForwardSpeedMs = 0f;
            CurrentSteerAngle = 0f;
            MotionState = VehicleMotionState.Idle;
            if (_stats != null)
            {
                _stats.SpeedMultiplier = 1f;
                _stats.AccelerationMultiplier = 1f;
                _stats.HandlingMultiplier = 1f;
                _stats.GripMultiplier = 1f;
            }
        }

        public void TickFixed(VehicleControlInput input, float dt)
        {
            TickFixed(new VehicleDriveInput
            {
                Throttle = input.Throttle,
                Brake = input.Brake,
                Steer = input.Steer
            }, dt);
        }

        public void TickFixed(VehicleDriveInput input, float dt)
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

            // 2. Apply suspension spring + progressive bump-stop + anti-roll + slope stabilization
            ApplySuspensionForces();
            ApplyAntiRollPair(0, 1);
            ApplyAntiRollPair(2, 3);
            ApplyUprightStabilization();
            ApplyGroundNormalStabilization();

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
            if (forwardOnSlope.sqrMagnitude < 0.001f) forwardOnSlope = transform.forward;

            Vector3 rightOnSlope = Vector3.ProjectOnPlane(transform.right, groundNormal).normalized;
            if (rightOnSlope.sqrMagnitude < 0.001f) rightOnSlope = transform.right;

            Vector3 velocity = _rb.linearVelocity;
            ForwardSpeedMs = Vector3.Dot(velocity, forwardOnSlope);

            // 4. Tick Airborne, Drift, and Nitro modules (if attached)
            TickGameplaySubsystems(input, forwardOnSlope, dt);

            float maxSpeedMs = _stats.MaxSpeedMs;
            float speedRatio = Mathf.Clamp01(Mathf.Abs(ForwardSpeedMs) / Mathf.Max(1f, maxSpeedMs));

            float maxAngle = Mathf.Lerp(_stats.MaxSteeringAngle, _stats.HighSpeedSteeringAngle, speedRatio);
            CurrentSteerAngle = _smoothedSteer * maxAngle;

            if (!IsGrounded)
            {
                MotionState = VehicleMotionState.Airborne;
                // Crisp arcade airborne gravity + mild yaw authority so jumps feel weighty, not floaty
                if (_rb.linearVelocity.y < 2f)
                {
                    _rb.AddForce(Vector3.down * 6.5f, ForceMode.Acceleration);
                }

                if (Mathf.Abs(steerTarget) > 0.05f)
                {
                    _rb.AddTorque(Vector3.up * (steerTarget * 2.1f), ForceMode.Acceleration);
                }

                // Recover if vehicle is ever stuck resting sideways or upside down
                if (Vector3.Dot(transform.up, Vector3.up) < 0.35f && _rb.linearVelocity.magnitude < 4.5f)
                {
                    _flippedStuckTimer += dt;
                    if (_flippedStuckTimer >= 1.2f)
                    {
                        _flippedStuckTimer = 0f;
                        OnWreckTriggered?.Invoke();
                    }
                }
                else
                {
                    _flippedStuckTimer = 0f;
                }

                return;
            }

            _flippedStuckTimer = 0f;

            // 5. Longitudinal motion (Acceleration, Braking, Reverse, Coasting, Speed Cap)
            ApplyLongitudinalForces(forwardOnSlope, maxSpeedMs, speedRatio, dt);

            // 6. Steering, Velocity Redirection & Lateral Grip (incorporating Drift lateral slip)
            ApplySteeringAndLateralGrip(forwardOnSlope, rightOnSlope, speedRatio, dt);

            // 7. Downforce
            if (downforceAcceleration > 0f && speedRatio > 0.05f)
            {
                _rb.AddForce(-transform.up * (downforceAcceleration * speedRatio * speedRatio), ForceMode.Acceleration);
            }
        }

        private void TickGameplaySubsystems(VehicleDriveInput input, Vector3 forwardOnSlope, float dt)
        {
            float nitroGain = 0f;
            float speedKmh = ForwardSpeedMs * VehicleStats.MsToKmh;

            if (_airborne != null)
            {
                if (_airborne.ConsumePendingLaunch(out float fwdBoost, out float upSpeed))
                {
                    Vector3 currentVel = _rb.linearVelocity;
                    currentVel += forwardOnSlope * fwdBoost;
                    currentVel.y = Mathf.Max(currentVel.y, upSpeed);
                    _rb.linearVelocity = currentVel;
                }

                if (input.Spin360DoubleTap)
                {
                    if (_airborne.TryTrigger360Spin(speedKmh, IsGrounded, input.Steer))
                    {
                        nitroGain += 18f;
                    }
                }

                float heightAboveGround = 0f;
                if (!IsGrounded)
                {
                    if (UnityEngine.Physics.Raycast(transform.position, Vector3.down, out RaycastHit downHit, 40f, groundLayerMask, QueryTriggerInteraction.Ignore))
                    {
                        heightAboveGround = downHit.distance;
                    }
                    else
                    {
                        heightAboveGround = 40f;
                    }
                }

                nitroGain += _airborne.TickFixed(
                    IsGrounded,
                    input.Throttle,
                    input.Brake,
                    _rb.linearVelocity.y,
                    heightAboveGround,
                    dt);

                if (_airborne.IsAirborne && !IsGrounded)
                {
                    _wasAirborne = true;
                }
                else if ((_wasAirborne || _airborne.IsAirborne) && IsGrounded)
                {
                    _wasAirborne = false;
                    float pitch = Mathf.DeltaAngle(0f, transform.eulerAngles.x);
                    float roll = Mathf.DeltaAngle(0f, transform.eulerAngles.z);
                    bool roofHit = Vector3.Dot(transform.up, _groundCheck.AverageGroundNormal) < 0.25f;

                    AirborneLandingResult landing = _airborne.EvaluateLanding(pitch, roll, roofHit);
                    nitroGain += landing.NitroReward;

                    if (landing.Quality == LandingQuality.Wreck)
                    {
                        OnWreckTriggered?.Invoke();
                    }
                    else if (Mathf.Abs(landing.SpeedMultiplier - 1f) > 0.01f)
                    {
                        _rb.linearVelocity *= landing.SpeedMultiplier;
                    }
                }
            }

            bool nitroWillTrigger = input.NitroPressed || input.NitroDoubleTap;
            bool wasDriftingBeforeNitro = _drift != null && _drift.IsDrifting;

            if (_drift != null)
            {
                nitroGain += _drift.TickFixed(
                    IsGrounded,
                    speedKmh,
                    input.Steer,
                    input.DriftHeld,
                    nitroWillTrigger,
                    _stats.NitroEfficiency,
                    dt);

                _stats.GripMultiplier = _drift.LateralGripScale;
                _stats.HandlingMultiplier = _drift.YawAssistMultiplier;
            }

            if (_nitro != null)
            {
                if (nitroGain > 0f)
                {
                    _nitro.AddNitro(nitroGain);
                }

                bool brakeCancel = input.Brake > 0.25f && ForwardSpeedMs > 3f;
                NitroTier prevTier = _nitro.ActiveTier;
                _nitro.TickFixed(
                    input.NitroPressed,
                    input.NitroDoubleTap,
                    brakeCancel,
                    _stats.NitroEfficiency,
                    dt);

                // Asphalt 9 Drift-Cancel Slingshot: crisp forward surge when cancelling a Drift into Nitro
                if (wasDriftingBeforeNitro && prevTier == NitroTier.None && _nitro.ActiveTier != NitroTier.None && IsGrounded)
                {
                    Vector3 vel = _rb.linearVelocity;
                    float currentFwd = Vector3.Dot(vel, forwardOnSlope);
                    float slingshotTarget = Mathf.Min(_stats.MaxSpeedMs * 1.15f, currentFwd + 5.5f);
                    if (slingshotTarget > currentFwd)
                    {
                        _rb.linearVelocity = vel + forwardOnSlope * (slingshotTarget - currentFwd);
                    }
                }

                _stats.SpeedMultiplier = _nitro.SpeedMultiplier;
                _stats.AccelerationMultiplier = _nitro.AccelMultiplier;
            }
        }

        private void ApplySuspensionForces()
        {
            WheelHitState[] states = _groundCheck.WheelStates;
            Vector3 up = transform.up;

            for (int i = 0; i < 4; i++)
            {
                if (!states[i].IsGrounded) continue;

                Vector3 anchorPos = states[i].AnchorWorldPosition;
                float springForce = states[i].Compression * _stats.SuspensionSpring;

                // Progressive bump-stop prevents chassis bumper from scraping asphalt under hard landings/downforce
                if (states[i].NormalizedCompression > 0.72f)
                {
                    float excess = (states[i].NormalizedCompression - 0.72f) / 0.28f;
                    springForce += excess * excess * _stats.SuspensionSpring * 3.5f;
                }

                float verticalVel = Vector3.Dot(_rb.GetPointVelocity(anchorPos), up);
                float damperForce = -verticalVel * _stats.SuspensionDamper;
                float totalForce = Mathf.Clamp(springForce + damperForce, 0f, _stats.Mass * 85f);

                _rb.AddForceAtPosition(up * totalForce, anchorPos, ForceMode.Force);
            }
        }

        private void ApplyGroundNormalStabilization()
        {
            if (_groundCheck.GroundedWheelCount < 2)
            {
                return;
            }

            Vector3 groundNormal = _groundCheck.AverageGroundNormal;
            Vector3 correctionAxis = Vector3.Cross(transform.up, groundNormal);
            _rb.AddTorque(correctionAxis * 22f, ForceMode.Acceleration);

            // Damp pitch & roll angular velocity for planted arcade feel over crests and landings
            Vector3 localAngVel = transform.InverseTransformDirection(_rb.angularVelocity);
            localAngVel.x *= 0.88f;
            localAngVel.z *= 0.88f;
            _rb.angularVelocity = transform.TransformDirection(localAngVel);
        }

        private void ApplyAntiRollPair(int leftIndex, int rightIndex)
        {
            if (antiRollStiffness <= 0f) return;

            WheelHitState[] states = _groundCheck.WheelStates;
            WheelHitState left = states[leftIndex];
            WheelHitState right = states[rightIndex];
            if (!left.IsGrounded && !right.IsGrounded) return;

            float travelDiff = left.NormalizedCompression - right.NormalizedCompression;
            float antiRollForce = travelDiff * antiRollStiffness;
            Vector3 up = transform.up;

            if (left.IsGrounded) _rb.AddForceAtPosition(up * antiRollForce, left.AnchorWorldPosition, ForceMode.Force);
            if (right.IsGrounded) _rb.AddForceAtPosition(-up * antiRollForce, right.AnchorWorldPosition, ForceMode.Force);
        }

        private void ApplyUprightStabilization()
        {
            if (uprightStrength <= 0f) return;

            float rollAngle = Vector3.SignedAngle(transform.up, _groundCheck.AverageGroundNormal, transform.forward);
            float absRoll = Mathf.Abs(rollAngle);
            if (absRoll <= uprightThresholdDeg) return;

            float excess = (absRoll - uprightThresholdDeg) / 45f;
            float torqueMag = Mathf.Sign(rollAngle) * excess * uprightStrength;
            _rb.AddTorque(transform.forward * torqueMag, ForceMode.Acceleration);
        }

        private void ApplyLongitudinalForces(Vector3 forwardOnSlope, float maxSpeedMs, float speedRatio, float dt)
        {
            bool brakeHeld = _smoothedBrake > 0.05f;
            bool throttleHeld = _smoothedThrottle > 0.05f;
            bool nitroActive = _nitro != null && _nitro.IsActive;

            if (brakeHeld && !nitroActive)
            {
                if (ForwardSpeedMs > 1.0f)
                {
                    _reverseHoldTimer = 0f;
                    float brakeAccel = _stats.Braking * _smoothedBrake;
                    float maxDecel = ForwardSpeedMs / dt;
                    _rb.AddForce(-forwardOnSlope * Mathf.Min(brakeAccel, maxDecel), ForceMode.Acceleration);
                    MotionState = VehicleMotionState.Braking;
                    return;
                }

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
                    _rb.AddForce(-forwardOnSlope * (_stats.Acceleration * 0.65f * _smoothedBrake), ForceMode.Acceleration);
                }
                else
                {
                    _rb.AddForce(forwardOnSlope * (((-ForwardSpeedMs) - reverseMax) * 6f), ForceMode.Acceleration);
                }

                MotionState = VehicleMotionState.Reversing;
                return;
            }

            _reverseHoldTimer = 0f;

            // Nitro acts as automatic forward thrust even if player momentarily eases throttle
            float effectiveThrottle = nitroActive ? Mathf.Max(1f, _smoothedThrottle) : _smoothedThrottle;
            float effectiveMaxSpeed = (_drift != null && _drift.IsDrifting)
                ? maxSpeedMs * _drift.SpeedRetention
                : maxSpeedMs;

            if (throttleHeld || nitroActive)
            {
                if (ForwardSpeedMs < effectiveMaxSpeed)
                {
                    float curveFactor = Mathf.Lerp(1.35f, 0.55f, speedRatio);
                    float forwardAccel = _stats.Acceleration * curveFactor * effectiveThrottle;
                    _rb.AddForce(forwardOnSlope * forwardAccel, ForceMode.Acceleration);
                }
                else
                {
                    float excess = ForwardSpeedMs - effectiveMaxSpeed;
                    _rb.AddForce(-forwardOnSlope * (excess * 5f), ForceMode.Acceleration);
                }

                MotionState = VehicleMotionState.Accelerating;
                return;
            }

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

        private void ApplySteeringAndLateralGrip(Vector3 forwardOnSlope, Vector3 rightOnSlope, float speedRatio, float dt)
        {
            float absSpeed = Mathf.Abs(ForwardSpeedMs);
            float lowSpeedTurnFactor = Mathf.Clamp01(absSpeed / 2.2f);
            float directionSign = ForwardSpeedMs >= -0.25f ? 1f : -1f;

            float steerRad = CurrentSteerAngle * Mathf.Deg2Rad;
            float rawYawRate = (absSpeed / Mathf.Max(1f, wheelbase)) * Mathf.Sin(steerRad) * _stats.Handling * directionSign;
            float maxYaw = Mathf.Lerp(lowSpeedMaxYawRate, highSpeedMaxYawRate, speedRatio) * _stats.HandlingMultiplier;
            float targetYawRate = Mathf.Clamp(rawYawRate, -maxYaw, maxYaw) * lowSpeedTurnFactor;

            float currentYawRate = Vector3.Dot(_rb.angularVelocity, transform.up);
            float yawDelta = targetYawRate - currentYawRate;
            _rb.AddTorque(transform.up * (yawDelta * yawResponsiveness), ForceMode.Acceleration);

            float lateralSpeed = Vector3.Dot(_rb.linearVelocity, rightOnSlope);
            float gripAccel = -lateralSpeed * _stats.LateralStability * _stats.Grip;
            _rb.AddForce(rightOnSlope * gripAccel, ForceMode.Acceleration);

            // Smoothly redirect forward momentum along nose when gripping corners (prevents sluggish understeer)
            bool isDrifting = _drift != null && _drift.IsDrifting;
            if (!isDrifting && ForwardSpeedMs > 4f)
            {
                Vector3 horizVel = _rb.linearVelocity;
                Vector3 verticalComponent = Vector3.Project(horizVel, _groundCheck.AverageGroundNormal);
                Vector3 planarVel = horizVel - verticalComponent;
                float planarSpeed = planarVel.magnitude;
                if (planarSpeed > 1f)
                {
                    Vector3 targetPlanar = forwardOnSlope * planarSpeed;
                    float alignStrength = Mathf.Clamp01(4.2f * _stats.Grip * dt);
                    Vector3 blended = Vector3.Lerp(planarVel, targetPlanar, alignStrength);
                    _rb.linearVelocity = blended + verticalComponent;
                }
            }
        }
    }
}
