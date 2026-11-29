using NextSpeed.Vehicle.Core;
using NextSpeed.Vehicle.Physics;
using UnityEngine;

namespace NextSpeed.Vehicle.Visuals
{
    /// <summary>
    /// Updates purely cosmetic wheel rotation, steering angle, suspension travel,
    /// chassis lean/pitch, and brake lights in LateUpdate. Never modifies Rigidbody.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VehicleVisuals : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Header("Visual References")]
        [SerializeField] private Transform bodyMeshRoot;
        [SerializeField] private Transform wheelVisualFL;
        [SerializeField] private Transform wheelVisualFR;
        [SerializeField] private Transform wheelVisualRL;
        [SerializeField] private Transform wheelVisualRR;
        [SerializeField] private Renderer rearLightRenderer;

        [Header("Visual Feedback Tuning")]
        [Range(0f, 8f)]
        [SerializeField] private float maxBodyRollDeg = 3.5f;

        [Range(0f, 5f)]
        [SerializeField] private float maxAccelSquatDeg = 1.6f;

        [Range(0f, 6f)]
        [SerializeField] private float maxBrakeDiveDeg = 2.4f;

        [Min(1f)]
        [SerializeField] private float bodyTiltSmoothing = 8f;

        [Min(1f)]
        [SerializeField] private float wheelHeightSmoothing = 24f;

        private readonly Transform[] _wheelVisuals = new Transform[4];
        private MaterialPropertyBlock _brakeLightBlock;

        private float _wheelSpinAngleDeg;
        private float _currentBodyRoll;
        private float _currentBodyPitch;

        private void Awake()
        {
            CacheWheelArray();
            _brakeLightBlock = new MaterialPropertyBlock();
        }

        public void ConfigureVisuals(
            Transform bodyMesh,
            Transform fl,
            Transform fr,
            Transform rl,
            Transform rr,
            Renderer rearLight = null)
        {
            bodyMeshRoot = bodyMesh;
            wheelVisualFL = fl;
            wheelVisualFR = fr;
            wheelVisualRL = rl;
            wheelVisualRR = rr;
            rearLightRenderer = rearLight;
            CacheWheelArray();
        }

        public void UpdateVisuals(VehicleController controller, float deltaTime)
        {
            if (controller == null || controller.Physics == null || deltaTime <= 0f)
            {
                return;
            }

            CacheWheelArray();

            VehiclePhysics physics = controller.Physics;
            float wheelRadius = controller.Stats != null ? controller.Stats.WheelRadius : 0.36f;
            float maxSpeedMs = controller.Stats != null ? controller.Stats.MaxSpeedMs : 66.67f;
            float forwardSpeedMs = physics.ForwardSpeedMs;

            // 1. Accumulate wheel roll angle (deg) from forward linear speed
            float angularSpeedDegPerSec = (forwardSpeedMs / Mathf.Max(0.1f, wheelRadius)) * Mathf.Rad2Deg;
            _wheelSpinAngleDeg = Mathf.Repeat(_wheelSpinAngleDeg + angularSpeedDegPerSec * deltaTime, 360f);

            float steerAngle = physics.CurrentSteerAngle;
            Quaternion frontRotation = Quaternion.Euler(0f, steerAngle, 0f) * Quaternion.Euler(_wheelSpinAngleDeg, 0f, 0f);
            Quaternion rearRotation = Quaternion.Euler(_wheelSpinAngleDeg, 0f, 0f);

            // 2. Sync each wheel visual height to suspension hit distance and apply spin/steer
            WheelHitState[] wheelStates = physics.WheelStates;
            var anchors = controller.WheelAnchors;

            for (int i = 0; i < 4; i++)
            {
                Transform wheel = _wheelVisuals[i];
                if (wheel == null)
                {
                    continue;
                }

                wheel.localRotation = i < 2 ? frontRotation : rearRotation;

                if (anchors != null && i < anchors.Count && anchors[i] != null && wheelStates != null && i < wheelStates.Length)
                {
                    // Anchor local position is relative to Physics/WheelAnchors; convert to root local Y
                    float anchorLocalY = controller.transform.InverseTransformPoint(anchors[i].position).y;
                    float targetCenterLocalY = anchorLocalY - (wheelStates[i].HitDistance - wheelRadius);

                    Vector3 localPos = wheel.localPosition;
                    localPos.y = Mathf.Lerp(localPos.y, targetCenterLocalY, wheelHeightSmoothing * deltaTime);
                    wheel.localPosition = localPos;
                }
            }

            // 3. Subtle body roll & pitch feedback on bodyMeshRoot only
            if (bodyMeshRoot != null)
            {
                float speedRatio = Mathf.Clamp01(Mathf.Abs(forwardSpeedMs) / Mathf.Max(1f, maxSpeedMs));
                float targetRoll = -physics.SmoothedSteer * speedRatio * maxBodyRollDeg;

                float targetPitch = 0f;
                if (physics.MotionState == VehicleMotionState.Braking)
                {
                    targetPitch = maxBrakeDiveDeg * physics.SmoothedBrake;
                }
                else if (physics.MotionState == VehicleMotionState.Accelerating)
                {
                    targetPitch = -maxAccelSquatDeg * physics.SmoothedThrottle * (1f - speedRatio * 0.5f);
                }

                _currentBodyRoll = Mathf.Lerp(_currentBodyRoll, targetRoll, bodyTiltSmoothing * deltaTime);
                _currentBodyPitch = Mathf.Lerp(_currentBodyPitch, targetPitch, bodyTiltSmoothing * deltaTime);
                bodyMeshRoot.localRotation = Quaternion.Euler(_currentBodyPitch, 0f, _currentBodyRoll);
            }

            // 4. Brake light feedback via MaterialPropertyBlock (0 B GC alloc)
            UpdateBrakeLight(physics.MotionState == VehicleMotionState.Braking || physics.MotionState == VehicleMotionState.Reversing);
        }

        private void CacheWheelArray()
        {
            _wheelVisuals[0] = wheelVisualFL;
            _wheelVisuals[1] = wheelVisualFR;
            _wheelVisuals[2] = wheelVisualRL;
            _wheelVisuals[3] = wheelVisualRR;
        }

        private void UpdateBrakeLight(bool isBrakingOrReversing)
        {
            if (rearLightRenderer == null)
            {
                return;
            }

            if (_brakeLightBlock == null)
            {
                _brakeLightBlock = new MaterialPropertyBlock();
            }

            Color baseColor = isBrakingOrReversing ? new Color(1f, 0.12f, 0.22f, 1f) : new Color(0.42f, 0.04f, 0.08f, 1f);
            Color emissionColor = isBrakingOrReversing ? baseColor * 3.0f : baseColor * 0.4f;

            rearLightRenderer.GetPropertyBlock(_brakeLightBlock);
            _brakeLightBlock.SetColor(BaseColorId, baseColor);
            _brakeLightBlock.SetColor(EmissionColorId, emissionColor);
            rearLightRenderer.SetPropertyBlock(_brakeLightBlock);
        }
    }
}
