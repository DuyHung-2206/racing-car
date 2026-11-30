using System.Collections.Generic;
using NextSpeed.Airborne;
using NextSpeed.Drift;
using NextSpeed.Vehicle.Core;
using NextSpeed.Vehicle.Physics;
using UnityEngine;

namespace NextSpeed.Vehicle.Visuals
{
    /// <summary>
    /// Updates cosmetic wheel rotation, steering angle, suspension travel, chassis lean/pitch,
    /// drift slip visual angle, Barrel Roll / 360 Spin rotation, paint color, and brake lights.
    /// Strictly never modifies Rigidbody physics.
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
        [SerializeField] private Renderer[] paintableBodyRenderers;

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
        private readonly List<(Renderer renderer, int matIndex)> _paintTargets = new List<(Renderer, int)>();
        private MaterialPropertyBlock _brakeLightBlock;
        private MaterialPropertyBlock _paintBlock;

        private GameObject _currentVisualPrefab;
        private GameObject _spawnedVisualInstance;
        private float _wheelSpinAngleDeg;
        private float _currentBodyRoll;
        private float _currentBodyPitch;
        private float _currentBodyYaw;
        private bool _isGhostBlinkActive;

        private void Awake()
        {
            CacheWheelArray();
            CachePaintRenderers();
            _brakeLightBlock = new MaterialPropertyBlock();
            _paintBlock = new MaterialPropertyBlock();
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
            CachePaintRenderers();
        }

        public void ApplyVisualModel(GameObject modelPrefab)
        {
            if (modelPrefab == null || modelPrefab == _currentVisualPrefab)
            {
                return;
            }

            Transform visualsRoot = bodyMeshRoot != null && bodyMeshRoot.parent != null
                ? bodyMeshRoot.parent
                : transform.Find("Visuals");

            if (visualsRoot == null)
            {
                visualsRoot = transform;
            }

            // Hide initial prefab visual children without mutating prefab asset structure
            for (int i = 0; i < visualsRoot.childCount; i++)
            {
                Transform child = visualsRoot.GetChild(i);
                if (child == null || (_spawnedVisualInstance != null && child.gameObject == _spawnedVisualInstance))
                {
                    continue;
                }

                child.gameObject.SetActive(false);
            }

            if (_spawnedVisualInstance != null)
            {
                Destroy(_spawnedVisualInstance);
                _spawnedVisualInstance = null;
            }

            _currentVisualPrefab = modelPrefab;
            _spawnedVisualInstance = Instantiate(modelPrefab, visualsRoot, false);
            _spawnedVisualInstance.name = "Model_" + modelPrefab.name;
            _spawnedVisualInstance.transform.localPosition = Vector3.zero;
            _spawnedVisualInstance.transform.localRotation = Quaternion.identity;

            // Visual meshes must never interfere with VehiclePhysics colliders or wheel raycasts
            Collider[] extraColliders = _spawnedVisualInstance.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < extraColliders.Length; i++)
            {
                if (extraColliders[i] != null)
                {
                    Destroy(extraColliders[i]);
                }
            }

            Transform newBody = _spawnedVisualInstance.transform.Find("BodyMesh");
            if (newBody == null) newBody = _spawnedVisualInstance.transform;
            bodyMeshRoot = newBody;

            wheelVisualFL = _spawnedVisualInstance.transform.Find("Wheel_FL");
            wheelVisualFR = _spawnedVisualInstance.transform.Find("Wheel_FR");
            wheelVisualRL = _spawnedVisualInstance.transform.Find("Wheel_RL");
            wheelVisualRR = _spawnedVisualInstance.transform.Find("Wheel_RR");

            Transform rearObj = _spawnedVisualInstance.transform.Find("RearLightBar");
            if (rearObj == null) rearObj = newBody.Find("RearLightBar");
            rearLightRenderer = rearObj != null ? rearObj.GetComponent<Renderer>() : FindRearLightRenderer(_spawnedVisualInstance.transform);

            CacheWheelArray();
            paintableBodyRenderers = null;
            _paintTargets.Clear();
            CachePaintRenderers();
        }

        public void ApplyPaintColor(Color paintColor)
        {
            CachePaintRenderers();
            if (_paintTargets.Count == 0 && (paintableBodyRenderers == null || paintableBodyRenderers.Length == 0))
            {
                return;
            }

            if (_paintBlock == null)
            {
                _paintBlock = new MaterialPropertyBlock();
            }

            if (_paintTargets.Count > 0)
            {
                for (int i = 0; i < _paintTargets.Count; i++)
                {
                    var target = _paintTargets[i];
                    if (target.renderer == null) continue;
                    target.renderer.GetPropertyBlock(_paintBlock, target.matIndex);
                    _paintBlock.SetColor(BaseColorId, paintColor);
                    target.renderer.SetPropertyBlock(_paintBlock, target.matIndex);
                }

                return;
            }

            for (int i = 0; i < paintableBodyRenderers.Length; i++)
            {
                Renderer r = paintableBodyRenderers[i];
                if (r == null) continue;

                r.GetPropertyBlock(_paintBlock);
                _paintBlock.SetColor(BaseColorId, paintColor);
                r.SetPropertyBlock(_paintBlock);
            }
        }

        public void SetGhostEffect(bool active)
        {
            _isGhostBlinkActive = active;
            if (!active && bodyMeshRoot != null && !bodyMeshRoot.gameObject.activeSelf)
            {
                bodyMeshRoot.gameObject.SetActive(true);
            }
        }

        public void UpdateVisuals(VehicleController controller, float deltaTime)
        {
            if (controller == null || controller.Physics == null || deltaTime <= 0f)
            {
                return;
            }

            CacheWheelArray();

            if (_isGhostBlinkActive && bodyMeshRoot != null)
            {
                bool visible = Mathf.FloorToInt(Time.time * 12f) % 2 == 0;
                if (bodyMeshRoot.gameObject.activeSelf != visible)
                {
                    bodyMeshRoot.gameObject.SetActive(visible);
                }
            }

            VehiclePhysics physics = controller.Physics;
            float wheelRadius = controller.Stats != null ? controller.Stats.WheelRadius : 0.36f;
            float maxSpeedMs = controller.Stats != null ? controller.Stats.MaxSpeedMs : 66.67f;
            float forwardSpeedMs = physics.ForwardSpeedMs;

            float angularSpeedDegPerSec = (forwardSpeedMs / Mathf.Max(0.1f, wheelRadius)) * Mathf.Rad2Deg;
            _wheelSpinAngleDeg = Mathf.Repeat(_wheelSpinAngleDeg + angularSpeedDegPerSec * deltaTime, 360f);

            float steerAngle = physics.CurrentSteerAngle;
            Quaternion frontRotation = Quaternion.Euler(0f, steerAngle, 0f) * Quaternion.Euler(_wheelSpinAngleDeg, 0f, 0f);
            Quaternion rearRotation = Quaternion.Euler(_wheelSpinAngleDeg, 0f, 0f);

            WheelHitState[] wheelStates = physics.WheelStates;
            var anchors = controller.WheelAnchors;

            for (int i = 0; i < 4; i++)
            {
                Transform wheel = _wheelVisuals[i];
                if (wheel == null) continue;

                wheel.localRotation = i < 2 ? frontRotation : rearRotation;

                if (anchors != null && i < anchors.Count && anchors[i] != null && wheelStates != null && i < wheelStates.Length)
                {
                    float anchorLocalY = controller.transform.InverseTransformPoint(anchors[i].position).y;
                    float maxExtendDist = controller.Stats != null
                        ? (controller.Stats.SuspensionDistance + controller.Stats.WheelRadius)
                        : 0.84f;
                    float effectiveHitDist = wheelStates[i].IsGrounded ? wheelStates[i].HitDistance : maxExtendDist;
                    float targetCenterLocalY = Mathf.Clamp(anchorLocalY - (effectiveHitDist - wheelRadius), 0.24f, 0.52f);

                    Vector3 localPos = wheel.localPosition;
                    localPos.y = Mathf.Lerp(localPos.y, targetCenterLocalY, wheelHeightSmoothing * deltaTime);
                    wheel.localPosition = localPos;
                }
            }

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

                DriftSystem drift = controller.Drift;
                float targetDriftYaw = (drift != null && drift.IsDrifting) ? drift.SlipAngleDeg * 0.42f : 0f;

                _currentBodyRoll = Mathf.Lerp(_currentBodyRoll, targetRoll, bodyTiltSmoothing * deltaTime);
                _currentBodyPitch = Mathf.Lerp(_currentBodyPitch, targetPitch, bodyTiltSmoothing * deltaTime);
                _currentBodyYaw = Mathf.Lerp(_currentBodyYaw, targetDriftYaw, bodyTiltSmoothing * deltaTime);

                AirborneSystem airborne = controller.Airborne;
                float airRoll = airborne != null ? airborne.VisualRollAngleDeg : 0f;
                float airSpin = airborne != null ? airborne.VisualSpinYawDeg : 0f;
                float airPitch = airborne != null ? airborne.AirPitchOffsetDeg : 0f;

                // Apply stunt rotations (Barrel Roll & 360 Spin) to VisualsRoot so Body AND Wheels rotate together as one unit
                Transform visualsRoot = controller.VisualsRoot != null ? controller.VisualsRoot : bodyMeshRoot.parent;
                if (visualsRoot != null && visualsRoot != controller.transform)
                {
                    Vector3 stuntPivot = new Vector3(0f, 0.62f, 0f);
                    Quaternion stuntRot = Quaternion.Euler(airPitch, airSpin, airRoll);
                    visualsRoot.localRotation = stuntRot;
                    visualsRoot.localPosition = stuntPivot - (stuntRot * stuntPivot);

                    bodyMeshRoot.localRotation = Quaternion.Euler(_currentBodyPitch, _currentBodyYaw, _currentBodyRoll);
                }
                else
                {
                    bodyMeshRoot.localRotation = Quaternion.Euler(
                        _currentBodyPitch + airPitch,
                        _currentBodyYaw + airSpin,
                        _currentBodyRoll + airRoll);
                }
            }

            UpdateBrakeLight(physics.MotionState == VehicleMotionState.Braking || physics.MotionState == VehicleMotionState.Reversing);
        }

        private void CacheWheelArray()
        {
            _wheelVisuals[0] = wheelVisualFL;
            _wheelVisuals[1] = wheelVisualFR;
            _wheelVisuals[2] = wheelVisualRL;
            _wheelVisuals[3] = wheelVisualRR;
        }

        private void CachePaintRenderers()
        {
            if (_paintTargets.Count > 0)
            {
                return;
            }

            if (bodyMeshRoot == null)
            {
                return;
            }

            var list = new List<Renderer>(4);
            Renderer[] renderers = bodyMeshRoot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || !r.gameObject.activeInHierarchy) continue;

                Material[] mats = r.sharedMaterials;
                bool matchedMaterial = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] == null) continue;
                    string matName = mats[m].name;
                    if (matName.Contains("Body", System.StringComparison.OrdinalIgnoreCase) ||
                        matName.Contains("AFRC_Mat_Col", System.StringComparison.OrdinalIgnoreCase) ||
                        matName.Contains("Paint", System.StringComparison.OrdinalIgnoreCase))
                    {
                        _paintTargets.Add((r, m));
                        matchedMaterial = true;
                    }
                }

                if (matchedMaterial || r.gameObject.name == "LowerChassis" || r.gameObject.name == "Cabin")
                {
                    list.Add(r);
                    if (!matchedMaterial)
                    {
                        _paintTargets.Add((r, 0));
                    }
                }
            }

            paintableBodyRenderers = list.ToArray();
        }

        private static Renderer FindRearLightRenderer(Transform root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                Material[] mats = r.sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] == null) continue;
                    string n = mats[m].name;
                    if (n.Contains("RearLight", System.StringComparison.OrdinalIgnoreCase) ||
                        n.Contains("Back_Light", System.StringComparison.OrdinalIgnoreCase) ||
                        n.Contains("AFRC_Emission", System.StringComparison.OrdinalIgnoreCase))
                    {
                        return r;
                    }
                }
            }

            return null;
        }

        private void UpdateBrakeLight(bool isBrakingOrReversing)
        {
            if (rearLightRenderer == null) return;

            if (_brakeLightBlock == null) _brakeLightBlock = new MaterialPropertyBlock();

            Color baseColor = isBrakingOrReversing ? new Color(1f, 0.12f, 0.22f, 1f) : new Color(0.42f, 0.04f, 0.08f, 1f);
            Color emissionColor = isBrakingOrReversing ? baseColor * 3.0f : baseColor * 0.4f;

            rearLightRenderer.GetPropertyBlock(_brakeLightBlock);
            _brakeLightBlock.SetColor(BaseColorId, baseColor);
            _brakeLightBlock.SetColor(EmissionColorId, emissionColor);
            rearLightRenderer.SetPropertyBlock(_brakeLightBlock);
        }
    }
}
