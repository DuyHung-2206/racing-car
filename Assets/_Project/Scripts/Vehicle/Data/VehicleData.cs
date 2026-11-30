using NextSpeed.Core;
using UnityEngine;

namespace NextSpeed.Vehicle.Data
{
    /// <summary>
    /// ScriptableObject defining configurable arcade vehicle parameters across Car Classes (C/B/A/S).
    /// </summary>
    [CreateAssetMenu(fileName = "NewVehicleData", menuName = "NEXT SPEED/Vehicle/Vehicle Data")]
    public sealed class VehicleData : ScriptableObject
    {
        [Header("Identity & Progression")]
        [SerializeField] private string vehicleId = "ns01_apex_gt";
        [SerializeField] private string displayName = "NS-01 Apex GT";
        [SerializeField] private VehicleClass vehicleClass = VehicleClass.ClassC;
        [Min(0)]
        [SerializeField] private int unlockCost = 0;
        [SerializeField] private string defaultPaintHex = "#1E6BFF";
        [SerializeField] private string accentColorHex = "#00E5FF";

        [Header("3D Visual Model")]
        [SerializeField] private GameObject visualModelPrefab;

        [Header("Speed & Acceleration")]
        [Tooltip("Maximum forward speed in km/h (without Nitro).")]
        [Min(40f)]
        [SerializeField] private float maxSpeedKmh = 240f;

        [Tooltip("Forward acceleration force scale (m/s^2).")]
        [Min(1f)]
        [SerializeField] private float acceleration = 26f;

        [Tooltip("Braking deceleration force scale (m/s^2).")]
        [Min(1f)]
        [SerializeField] private float braking = 34f;

        [Tooltip("Maximum reverse speed in km/h.")]
        [Min(10f)]
        [SerializeField] private float reverseSpeedKmh = 55f;

        [Tooltip("Natural deceleration when throttle is released (m/s^2).")]
        [Min(0.5f)]
        [SerializeField] private float deceleration = 8f;

        [Tooltip("How quickly throttle input ramps up/down.")]
        [Min(1f)]
        [SerializeField] private float throttleResponse = 10f;

        [Header("Steering, Drift & Nitro")]
        [Tooltip("Overall arcade cornering agility multiplier.")]
        [Range(0.2f, 3f)]
        [SerializeField] private float handling = 1.15f;

        [Tooltip("How quickly steering angle responds to player input.")]
        [Min(1f)]
        [SerializeField] private float steeringSensitivity = 8.5f;

        [Tooltip("Maximum wheel steering angle at low speed (degrees).")]
        [Range(5f, 55f)]
        [SerializeField] private float maxSteeringAngle = 34f;

        [Tooltip("Wheel steering angle at top speed (degrees) for high-speed stability.")]
        [Range(3f, 35f)]
        [SerializeField] private float highSpeedSteeringAngle = 14f;

        [Tooltip("Base lateral tire grip factor.")]
        [Range(0.2f, 3f)]
        [SerializeField] private float grip = 1.1f;

        [Tooltip("Lateral damping strength that prevents uncontrollable spin-outs.")]
        [Min(0.5f)]
        [SerializeField] private float lateralStability = 14f;

        [Tooltip("Drift agility & nitro build rating.")]
        [Range(0.5f, 2f)]
        [SerializeField] private float driftRating = 1.0f;

        [Tooltip("Nitro efficiency multiplier (higher = slower drain, faster charge).")]
        [Range(0.5f, 2f)]
        [SerializeField] private float nitroEfficiency = 1.0f;

        [Header("Rigidbody & Mass")]
        [Tooltip("Vehicle mass in kilograms.")]
        [Min(300f)]
        [SerializeField] private float mass = 1350f;

        [Tooltip("Linear aerodynamic damping applied by Rigidbody.")]
        [Min(0f)]
        [SerializeField] private float linearDamping = 0.08f;

        [Tooltip("Angular damping applied by Rigidbody.")]
        [Min(0f)]
        [SerializeField] private float angularDamping = 2.5f;

        [Tooltip("Local center of mass offset relative to Vehicle Root.")]
        [SerializeField] private Vector3 centerOfMassOffset = new Vector3(0f, -0.35f, 0.15f);

        [Header("Raycast Suspension")]
        [Tooltip("Maximum suspension travel distance from wheel anchor (meters).")]
        [Range(0.15f, 1.2f)]
        [SerializeField] private float suspensionDistance = 0.48f;

        [Tooltip("Visual/physics wheel radius (meters).")]
        [Range(0.15f, 0.8f)]
        [SerializeField] private float wheelRadius = 0.36f;

        [Tooltip("Suspension spring stiffness (N/m).")]
        [Min(1000f)]
        [SerializeField] private float suspensionSpring = 48000f;

        [Tooltip("Suspension shock damper strength (N*s/m).")]
        [Min(100f)]
        [SerializeField] private float suspensionDamper = 5600f;

        public string VehicleId => vehicleId;
        public string DisplayName => displayName;
        public VehicleClass VehicleClass => vehicleClass;
        public int UnlockCost => unlockCost;
        public string DefaultPaintHex => defaultPaintHex;
        public string AccentColorHex => accentColorHex;
        public GameObject VisualModelPrefab => visualModelPrefab;
        public float MaxSpeedKmh => maxSpeedKmh;
        public float Acceleration => acceleration;
        public float Braking => braking;
        public float ReverseSpeedKmh => reverseSpeedKmh;
        public float Deceleration => deceleration;
        public float ThrottleResponse => throttleResponse;
        public float Handling => handling;
        public float SteeringSensitivity => steeringSensitivity;
        public float MaxSteeringAngle => maxSteeringAngle;
        public float HighSpeedSteeringAngle => highSpeedSteeringAngle;
        public float Grip => grip;
        public float LateralStability => lateralStability;
        public float DriftRating => driftRating;
        public float NitroEfficiency => nitroEfficiency;
        public float Mass => mass;
        public float LinearDamping => linearDamping;
        public float AngularDamping => angularDamping;
        public Vector3 CenterOfMassOffset => centerOfMassOffset;
        public float SuspensionDistance => suspensionDistance;
        public float WheelRadius => wheelRadius;
        public float SuspensionSpring => suspensionSpring;
        public float SuspensionDamper => suspensionDamper;

        public void SetVisualModelPrefab(GameObject prefab)
        {
            visualModelPrefab = prefab;
        }

        public void ConfigureCarProfile(
            string id,
            string carName,
            VehicleClass carClass,
            int cost,
            float topSpeed,
            float accel,
            float handlingVal,
            float driftVal,
            float nitroVal,
            string paintHex,
            string accentHex)
        {
            vehicleId = id;
            displayName = carName;
            vehicleClass = carClass;
            unlockCost = Mathf.Max(0, cost);
            maxSpeedKmh = Mathf.Max(40f, topSpeed);
            acceleration = Mathf.Max(1f, accel);
            handling = Mathf.Clamp(handlingVal, 0.2f, 3f);
            driftRating = Mathf.Clamp(driftVal, 0.5f, 2f);
            nitroEfficiency = Mathf.Clamp(nitroVal, 0.5f, 2f);
            defaultPaintHex = paintHex;
            accentColorHex = accentHex;
        }

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(vehicleId)) vehicleId = "vehicle_default";
            if (string.IsNullOrWhiteSpace(displayName)) displayName = "Default Vehicle";

            unlockCost = Mathf.Max(0, unlockCost);
            maxSpeedKmh = Mathf.Max(40f, maxSpeedKmh);
            acceleration = Mathf.Max(1f, acceleration);
            braking = Mathf.Max(1f, braking);
            reverseSpeedKmh = Mathf.Max(10f, reverseSpeedKmh);
            deceleration = Mathf.Max(0.5f, deceleration);
            throttleResponse = Mathf.Max(1f, throttleResponse);
            handling = Mathf.Clamp(handling, 0.2f, 3f);
            steeringSensitivity = Mathf.Max(1f, steeringSensitivity);
            maxSteeringAngle = Mathf.Clamp(maxSteeringAngle, 5f, 55f);
            highSpeedSteeringAngle = Mathf.Clamp(highSpeedSteeringAngle, 3f, maxSteeringAngle);
            grip = Mathf.Clamp(grip, 0.2f, 3f);
            lateralStability = Mathf.Max(0.5f, lateralStability);
            driftRating = Mathf.Clamp(driftRating, 0.5f, 2f);
            nitroEfficiency = Mathf.Clamp(nitroEfficiency, 0.5f, 2f);
            mass = Mathf.Max(300f, mass);
            linearDamping = Mathf.Max(0f, linearDamping);
            angularDamping = Mathf.Max(0f, angularDamping);
            suspensionDistance = Mathf.Clamp(suspensionDistance, 0.15f, 1.2f);
            wheelRadius = Mathf.Clamp(wheelRadius, 0.15f, 0.8f);
            suspensionSpring = Mathf.Max(1000f, suspensionSpring);
            suspensionDamper = Mathf.Max(100f, suspensionDamper);
        }
    }
}
