using NextSpeed.Core;
using NextSpeed.Vehicle.Core;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEngine;

namespace NextSpeed.CameraSystem
{
    /// <summary>
    /// Third-person Arcade Chase Camera built on Cinemachine 3/6.
    /// Dynamically adjusts FOV, follow distance, height, drift offset, airborne framing,
    /// de-occlusion against walls, and damped collision/shockwave shake.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ChaseCameraController : MonoBehaviour
    {
        [Header("Cinemachine References")]
        [SerializeField] private CinemachineCamera cinemachineCamera;
        [SerializeField] private CinemachineFollow followComponent;
        [SerializeField] private CinemachineRotationComposer rotationComposer;
        [SerializeField] private CinemachineDeoccluder deoccluder;

        [Header("Target")]
        [SerializeField] private VehicleController targetVehicle;

        [Header("Base Framing")]
        [SerializeField] private Vector3 baseFollowOffset = new Vector3(0f, 2.25f, -6.1f);
        [SerializeField] private Vector3 baseTrackedLookOffset = new Vector3(0f, 1.05f, 3.8f);

        [Header("Dynamic Speed & Nitro Feel")]
        [SerializeField] private float baseFov = 62f;
        [SerializeField] private float maxSpeedFovBonus = 12f;
        [SerializeField] private float shockwaveFovBonus = 10f;
        [SerializeField] private float maxPullbackDistance = 1.15f;
        [SerializeField] private float airborneHeightOffset = -0.35f;
        [SerializeField] private float driftLateralOffset = 0.65f;

        private float _currentFov;
        private Vector3 _currentFollowOffset;
        private Vector3 _currentLookOffset;
        private float _shakeIntensity;
        private Transform _smoothedLookTarget;

        private void Awake()
        {
            EnsureRigComponents();
            _currentFov = baseFov;
            _currentFollowOffset = baseFollowOffset;
            _currentLookOffset = baseTrackedLookOffset;
        }

        private void OnEnable()
        {
            GameEvents.OnVehicleCollision += HandleCollision;
            GameEvents.OnKnockdown += HandleKnockdown;
            GameEvents.OnNitroTierChanged += HandleNitroTierChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnVehicleCollision -= HandleCollision;
            GameEvents.OnKnockdown -= HandleKnockdown;
            GameEvents.OnNitroTierChanged -= HandleNitroTierChanged;
        }

        public void SetTarget(VehicleController vehicle)
        {
            targetVehicle = vehicle;
            EnsureRigComponents();

            if (vehicle != null && cinemachineCamera != null)
            {
                if (_smoothedLookTarget == null)
                {
                    var lookGo = new GameObject("ChaseCam_TargetProxy");
                    _smoothedLookTarget = lookGo.transform;
                }

                _smoothedLookTarget.SetPositionAndRotation(vehicle.transform.position, vehicle.transform.rotation);

                CameraTarget target = cinemachineCamera.Target;
                target.TrackingTarget = _smoothedLookTarget;
                target.LookAtTarget = _smoothedLookTarget;
                target.CustomLookAtTarget = false;
                cinemachineCamera.Target = target;
            }
        }

        private void LateUpdate()
        {
            if (targetVehicle == null || cinemachineCamera == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float camSens = GameSettings.Instance != null ? GameSettings.Instance.Current.cameraSensitivity : 1.0f;

            // Smoothly align proxy target without dizzying high-frequency roll/spin flips
            if (_smoothedLookTarget != null)
            {
                Vector3 vel = targetVehicle.LinearVelocity;
                Vector3 horizontalVel = new Vector3(vel.x, 0f, vel.z);
                Vector3 desiredForward = horizontalVel.sqrMagnitude > 16f
                    ? Vector3.Slerp(targetVehicle.transform.forward, horizontalVel.normalized, 0.35f)
                    : targetVehicle.transform.forward;
                desiredForward.y = Mathf.Clamp(targetVehicle.transform.forward.y * 0.5f, -0.35f, 0.35f);
                if (desiredForward.sqrMagnitude < 0.001f) desiredForward = Vector3.forward;

                Quaternion targetRot = Quaternion.LookRotation(desiredForward.normalized, Vector3.up);
                _smoothedLookTarget.position = targetVehicle.transform.position;
                _smoothedLookTarget.rotation = Quaternion.Slerp(
                    _smoothedLookTarget.rotation,
                    targetRot,
                    Mathf.Clamp(8.5f * camSens * dt, 0.01f, 1f));
            }

            float maxSpeedKmh = targetVehicle.Stats != null ? targetVehicle.Stats.BaseMaxSpeedKmh : 240f;
            float speedRatio = Mathf.Clamp01(Mathf.Abs(targetVehicle.ForwardSpeedKmh) / Mathf.Max(60f, maxSpeedKmh));

            NitroTier nitroTier = targetVehicle.Nitro != null ? targetVehicle.Nitro.ActiveTier : NitroTier.None;
            float nitroFov = nitroTier switch
            {
                NitroTier.Normal => 5f,
                NitroTier.Perfect => 8f,
                NitroTier.Shockwave => shockwaveFovBonus,
                _ => 0f
            };

            float targetFov = baseFov + speedRatio * maxSpeedFovBonus + nitroFov;
            _currentFov = Mathf.Lerp(_currentFov, targetFov, 5.5f * dt);

            LensSettings lens = cinemachineCamera.Lens;
            lens.FieldOfView = _currentFov;
            cinemachineCamera.Lens = lens;

            // Dynamic follow offset (pull back on acceleration/nitro, drop slightly on jump, shift gently on drift)
            float pullback = speedRatio * maxPullbackDistance + (nitroTier != NitroTier.None ? 0.55f : 0f);
            float driftShift = (targetVehicle.Drift != null && targetVehicle.Drift.IsDrifting)
                ? -targetVehicle.Drift.DriftDirection * driftLateralOffset
                : 0f;
            float airDrop = (targetVehicle.Airborne != null && targetVehicle.Airborne.IsAirborne)
                ? airborneHeightOffset
                : 0f;

            Vector3 desiredOffset = baseFollowOffset + new Vector3(driftShift, airDrop, -pullback);
            _currentFollowOffset = Vector3.Lerp(_currentFollowOffset, desiredOffset, 6.5f * camSens * dt);

            Vector3 shakeOffset = Vector3.zero;
            if (_shakeIntensity > 0.001f)
            {
                shakeOffset = Random.insideUnitSphere * _shakeIntensity;
                _shakeIntensity = Mathf.MoveTowards(_shakeIntensity, 0f, 1.8f * dt);
            }

            if (followComponent != null)
            {
                followComponent.FollowOffset = _currentFollowOffset + shakeOffset;
            }

            if (rotationComposer != null)
            {
                Vector3 desiredLook = baseTrackedLookOffset + new Vector3(driftShift * 0.5f, 0f, 0f);
                _currentLookOffset = Vector3.Lerp(_currentLookOffset, desiredLook, 6f * dt);
                rotationComposer.TargetOffset = _currentLookOffset;
            }
        }

        public void AddShake(float amount)
        {
            _shakeIntensity = Mathf.Clamp(_shakeIntensity + amount, 0f, 0.45f);
        }

        private void EnsureRigComponents()
        {
            if (Camera.main != null && Camera.main.GetComponent<CinemachineBrain>() == null)
            {
                Camera.main.gameObject.AddComponent<CinemachineBrain>();
            }

            if (cinemachineCamera == null)
            {
                cinemachineCamera = GetComponentInChildren<CinemachineCamera>(true);
                if (cinemachineCamera == null)
                {
                    cinemachineCamera = gameObject.AddComponent<CinemachineCamera>();
                }
            }

            if (followComponent == null)
            {
                followComponent = cinemachineCamera.GetComponent<CinemachineFollow>();
                if (followComponent == null)
                {
                    followComponent = cinemachineCamera.gameObject.AddComponent<CinemachineFollow>();
                }
            }

            TrackerSettings tracker = followComponent.TrackerSettings;
            tracker.BindingMode = Unity.Cinemachine.TargetTracking.BindingMode.LockToTargetNoRoll;
            tracker.PositionDamping = new Vector3(0.18f, 0.25f, 0.10f);
            tracker.RotationDamping = new Vector3(0.35f, 0.28f, 0.35f);
            followComponent.TrackerSettings = tracker;
            followComponent.FollowOffset = baseFollowOffset;

            if (rotationComposer == null)
            {
                rotationComposer = cinemachineCamera.GetComponent<CinemachineRotationComposer>();
                if (rotationComposer == null)
                {
                    rotationComposer = cinemachineCamera.gameObject.AddComponent<CinemachineRotationComposer>();
                }
            }

            rotationComposer.TargetOffset = baseTrackedLookOffset;

            if (deoccluder == null)
            {
                deoccluder = cinemachineCamera.GetComponent<CinemachineDeoccluder>();
                if (deoccluder == null)
                {
                    deoccluder = cinemachineCamera.gameObject.AddComponent<CinemachineDeoccluder>();
                }
            }

            int wallLayer = LayerMask.NameToLayer("TrackWall");
            int groundLayer = LayerMask.NameToLayer("TrackGround");
            int mask = 1 << 0;
            if (wallLayer >= 0) mask |= 1 << wallLayer;
            if (groundLayer >= 0) mask |= 1 << groundLayer;
            deoccluder.CollideAgainst = mask;
        }

        private void HandleCollision(int vehicleId, float impactSpeed, Vector3 _)
        {
            if (targetVehicle == null || targetVehicle.GetEntityId().GetHashCode() != vehicleId) return;
            AddShake(Mathf.Clamp(impactSpeed / 90f, 0.08f, 0.35f));
        }

        private void HandleKnockdown(int attackerId, int victimId, Vector3 _)
        {
            if (targetVehicle == null) return;
            int id = targetVehicle.GetEntityId().GetHashCode();
            if (id == attackerId || id == victimId)
            {
                AddShake(0.30f);
            }
        }

        private void HandleNitroTierChanged(int vehicleId, NitroTier tier)
        {
            if (targetVehicle == null || targetVehicle.GetEntityId().GetHashCode() != vehicleId) return;
            if (tier == NitroTier.Shockwave)
            {
                AddShake(0.28f);
            }
            else if (tier == NitroTier.Perfect)
            {
                AddShake(0.14f);
            }
        }
    }
}
