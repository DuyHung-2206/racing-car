using NextSpeed.Core;
using NextSpeed.Track;
using NextSpeed.Vehicle.Core;
using UnityEngine;

namespace NextSpeed.AI
{
    /// <summary>
    /// AI Opponent brain implementing IVehicleInputSource so AI racers use the exact same
    /// VehicleController + VehiclePhysics simulation as the Player.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AIVehicleDriver : MonoBehaviour, IVehicleInputSource
    {
        [SerializeField] private AIDifficultyConfig difficultyConfig;
        [SerializeField] private TrackWaypointPath waypointPath;
        [SerializeField] private float preferredLaneOffset;

        private VehicleController _vehicle;
        private Transform _playerTransform;
        private bool _inputEnabled;
        private float _currentLaneOffset;
        private float _stuckTimer;
        private float _nitroCooldown;
        private int _sensorMask;

        public VehicleDriveInput DriveInput { get; private set; }

        private void Awake()
        {
            _vehicle = GetComponent<VehicleController>();
            _currentLaneOffset = preferredLaneOffset;

            int wallLayer = LayerMask.NameToLayer("TrackWall");
            int bodyLayer = LayerMask.NameToLayer("VehicleBody");
            _sensorMask = 1 << 0;
            if (wallLayer >= 0) _sensorMask |= 1 << wallLayer;
            if (bodyLayer >= 0) _sensorMask |= 1 << bodyLayer;
        }

        public void Configure(VehicleController controller, TrackWaypointPath path, AIDifficultyConfig config, float laneOffset, Transform playerTarget)
        {
            _vehicle = controller;
            waypointPath = path;
            difficultyConfig = config;
            preferredLaneOffset = laneOffset;
            _currentLaneOffset = laneOffset;
            _playerTransform = playerTarget;

            if (_vehicle != null)
            {
                _vehicle.SetInputSource(this);
            }
        }

        public void SetInputEnabled(bool enabled)
        {
            _inputEnabled = enabled;
            if (!enabled)
            {
                DriveInput = default;
                _stuckTimer = 0f;
            }
        }

        private void FixedUpdate()
        {
            if (!_inputEnabled || _vehicle == null || waypointPath == null || _vehicle.IsWrecked)
            {
                DriveInput = default;
                return;
            }

            float dt = Time.fixedDeltaTime;
            float speedMs = Mathf.Max(0f, _vehicle.CurrentSpeedMs);
            float speedKmh = _vehicle.CurrentSpeedKmh;

            // 1. Stuck recovery (<8 km/h for >2.5s)
            if (speedKmh < 8f)
            {
                _stuckTimer += dt;
                if (_stuckTimer > 2.5f)
                {
                    _stuckTimer = 0f;
                    waypointPath.GetSafeRespawnPose(transform.position, out Vector3 rPos, out Quaternion rRot);
                    _vehicle.RespawnAt(rPos, rRot, 0.45f);
                    return;
                }
            }
            else
            {
                _stuckTimer = 0f;
            }

            // 2. Forward obstacle / rival detection for overtaking lane selection
            UpdateOvertakingLane(dt);

            // 3. Pure pursuit look-ahead steering
            float minLook = difficultyConfig != null ? difficultyConfig.LookAheadMin : 14f;
            float maxLook = difficultyConfig != null ? difficultyConfig.LookAheadMax : 45f;
            float lookDist = Mathf.Clamp(speedMs * 0.45f, minLook, maxLook);

            Vector3 targetPoint = waypointPath.GetLookAheadTarget(transform.position, lookDist, _currentLaneOffset, out float upcomingTurnDeg);
            Vector3 toTarget = targetPoint - transform.position;
            toTarget.y = 0f;
            Vector3 flatForward = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;
            if (flatForward.sqrMagnitude < 0.001f) flatForward = Vector3.forward;

            float signedAngle = Vector3.SignedAngle(flatForward, toTarget.normalized, Vector3.up);
            float steer = Mathf.Clamp(signedAngle / 28f, -1f, 1f);

            // 4. Pace, corner speed control & subtle rubber-banding outside player's immediate sight
            float pace = difficultyConfig != null ? difficultyConfig.PaceMultiplier : 0.95f;
            if (_playerTransform != null && difficultyConfig != null)
            {
                float distToPlayer = Vector3.Distance(transform.position, _playerTransform.position);
                if (distToPlayer > difficultyConfig.RubberBandActivationDist)
                {
                    float aheadSign = Vector3.Dot(transform.position - _playerTransform.position, flatForward) > 0f ? -1f : 1f;
                    pace += aheadSign * difficultyConfig.RubberBandRange;
                }
            }

            float brakeThreshold = difficultyConfig != null ? difficultyConfig.CornerBrakeThresholdDeg : 28f;
            float throttle = Mathf.Clamp01(pace);
            float brake = 0f;
            bool driftHeld = false;

            if (upcomingTurnDeg > brakeThreshold && speedKmh > 135f)
            {
                throttle = 0.55f;
                if (Mathf.Abs(steer) > 0.45f)
                {
                    driftHeld = true;
                }
                else
                {
                    brake = 0.35f;
                }
            }

            // 5. Straight-line Nitro / Shockwave usage
            _nitroCooldown = Mathf.Max(0f, _nitroCooldown - dt);
            bool nitroPressed = false;
            bool nitroDoubleTap = false;

            if (_nitroCooldown <= 0f && _vehicle.Nitro != null && upcomingTurnDeg < 14f && Mathf.Abs(steer) < 0.25f)
            {
                float aggression = difficultyConfig != null ? difficultyConfig.NitroAggression : 0.65f;
                if (_vehicle.Nitro.CurrentNitro >= 99.5f && aggression >= 0.6f)
                {
                    nitroDoubleTap = true;
                    _nitroCooldown = 1.5f;
                }
                else if (!_vehicle.Nitro.IsActive && _vehicle.Nitro.CurrentNitro >= 45f && aggression >= 0.45f)
                {
                    nitroPressed = true;
                    _nitroCooldown = 1.2f;
                }
            }

            DriveInput = new VehicleDriveInput
            {
                Throttle = throttle,
                Brake = brake,
                Steer = steer,
                DriftHeld = driftHeld,
                NitroPressed = nitroPressed,
                NitroDoubleTap = nitroDoubleTap
            };
        }

        private void UpdateOvertakingLane(float dt)
        {
            float speedKmh = _vehicle != null ? _vehicle.CurrentSpeedKmh : 0f;
            if (speedKmh < 45f)
            {
                if (speedKmh > 25f)
                {
                    _currentLaneOffset = Mathf.MoveTowards(_currentLaneOffset, preferredLaneOffset, 1.5f * dt);
                }

                return;
            }

            Vector3 origin = transform.position + Vector3.up * 0.65f;
            float halfW = Mathf.Max(4f, waypointPath.TrackHalfWidth - 3f);

            bool centerBlocked = Physics.Raycast(origin + transform.forward * 2.5f, transform.forward, 16f, _sensorMask, QueryTriggerInteraction.Ignore);
            if (!centerBlocked)
            {
                _currentLaneOffset = Mathf.MoveTowards(_currentLaneOffset, preferredLaneOffset, 3.5f * dt);
                return;
            }

            Vector3 leftDir = Quaternion.Euler(0f, -14f, 0f) * transform.forward;
            Vector3 rightDir = Quaternion.Euler(0f, 14f, 0f) * transform.forward;

            bool leftBlocked = Physics.Raycast(origin + transform.forward * 2.5f, leftDir, 15f, _sensorMask, QueryTriggerInteraction.Ignore);
            bool rightBlocked = Physics.Raycast(origin + transform.forward * 2.5f, rightDir, 15f, _sensorMask, QueryTriggerInteraction.Ignore);

            if (!rightBlocked)
            {
                _currentLaneOffset = Mathf.MoveTowards(_currentLaneOffset, Mathf.Clamp(_currentLaneOffset + 5f, -halfW, halfW), 6f * dt);
            }
            else if (!leftBlocked)
            {
                _currentLaneOffset = Mathf.MoveTowards(_currentLaneOffset, Mathf.Clamp(_currentLaneOffset - 5f, -halfW, halfW), 6f * dt);
            }
        }
    }
}
