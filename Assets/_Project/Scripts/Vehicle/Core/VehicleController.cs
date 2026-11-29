using System.Collections.Generic;
using NextSpeed.Core;
using NextSpeed.Vehicle.Data;
using NextSpeed.Vehicle.Input;
using NextSpeed.Vehicle.Physics;
using NextSpeed.Vehicle.Visuals;
using UnityEngine;

namespace NextSpeed.Vehicle.Core
{
    /// <summary>
    /// Root coordinator for a NEXT SPEED vehicle prefab.
    /// Orchestrates Input -> FixedUpdate Physics -> LateUpdate Visuals while keeping
    /// Physics and Visuals strictly decoupled.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class VehicleController : MonoBehaviour
    {
        private const string LogCategory = "VehicleController";

        [Header("Configuration")]
        [SerializeField] private VehicleData vehicleData;

        [Header("Module Components")]
        [SerializeField] private VehicleInputHandler inputHandler;
        [SerializeField] private VehiclePhysics vehiclePhysics;
        [SerializeField] private VehicleVisuals vehicleVisuals;

        [Header("Hierarchy Roots")]
        [SerializeField] private Rigidbody vehicleRigidbody;
        [SerializeField] private Transform physicsRoot;
        [SerializeField] private Transform visualsRoot;

        [Header("Wheel Suspension Anchors (FL, FR, RL, RR)")]
        [SerializeField] private Transform wheelAnchorFL;
        [SerializeField] private Transform wheelAnchorFR;
        [SerializeField] private Transform wheelAnchorRL;
        [SerializeField] private Transform wheelAnchorRR;

        private readonly Transform[] _wheelAnchors = new Transform[4];

        public VehicleData Data => vehicleData;
        public VehicleStats Stats { get; private set; }
        public VehicleInputHandler InputHandler => inputHandler;
        public VehiclePhysics Physics => vehiclePhysics;
        public VehicleVisuals Visuals => vehicleVisuals;
        public Rigidbody Rigidbody => vehicleRigidbody;
        public Transform PhysicsRoot => physicsRoot;
        public Transform VisualsRoot => visualsRoot;
        public IReadOnlyList<Transform> WheelAnchors => _wheelAnchors;
        public bool IsConfiguredValid { get; private set; }

        public float CurrentSpeedMs => vehicleRigidbody != null ? vehicleRigidbody.linearVelocity.magnitude : 0f;
        public float CurrentSpeedKmh => CurrentSpeedMs * VehicleStats.MsToKmh;
        public float ForwardSpeedKmh => vehiclePhysics != null ? vehiclePhysics.ForwardSpeedKmh : CurrentSpeedKmh;
        public bool IsGrounded => vehiclePhysics != null && vehiclePhysics.IsGrounded;
        public int GroundedWheelCount => vehiclePhysics != null ? vehiclePhysics.GroundedWheelCount : 0;
        public VehicleMotionState MotionState => vehiclePhysics != null ? vehiclePhysics.MotionState : VehicleMotionState.Idle;
        public float CurrentSteerAngle => vehiclePhysics != null ? vehiclePhysics.CurrentSteerAngle : 0f;
        public VehicleControlInput CurrentInput => inputHandler != null ? inputHandler.CurrentInput : default;
        public Vector3 LinearVelocity => vehicleRigidbody != null ? vehicleRigidbody.linearVelocity : Vector3.zero;

        private void Reset()
        {
            vehicleRigidbody = GetComponent<Rigidbody>();
            inputHandler = GetComponentInChildren<VehicleInputHandler>(true);
            vehiclePhysics = GetComponentInChildren<VehiclePhysics>(true);
            vehicleVisuals = GetComponentInChildren<VehicleVisuals>(true);
        }

        private void Awake()
        {
            CacheReferences();
            Stats = new VehicleStats(vehicleData);
            IsConfiguredValid = ValidateSetup();
            ApplyRigidbodyConfiguration();

            if (vehiclePhysics != null)
            {
                vehiclePhysics.Initialize(vehicleRigidbody, Stats, _wheelAnchors);
            }
        }

        private void FixedUpdate()
        {
            if (vehiclePhysics == null)
            {
                return;
            }

            VehicleControlInput input = inputHandler != null ? inputHandler.CurrentInput : default;
            vehiclePhysics.TickFixed(input, Time.fixedDeltaTime);
        }

        private void LateUpdate()
        {
            if (vehicleVisuals == null)
            {
                return;
            }

            vehicleVisuals.UpdateVisuals(this, Time.deltaTime);
        }

        /// <summary>
        /// Assigns core hierarchy references (backward-compatible 8-parameter overload).
        /// </summary>
        public void ConfigureReferences(
            VehicleData data,
            Rigidbody rb,
            Transform physics,
            Transform visuals,
            Transform anchorFL,
            Transform anchorFR,
            Transform anchorRL,
            Transform anchorRR)
        {
            ConfigureReferences(
                data,
                rb,
                physics,
                visuals,
                anchorFL,
                anchorFR,
                anchorRL,
                anchorRR,
                inputHandler,
                vehiclePhysics,
                vehicleVisuals);
        }

        /// <summary>
        /// Assigns all core hierarchy and module component references.
        /// </summary>
        public void ConfigureReferences(
            VehicleData data,
            Rigidbody rb,
            Transform physics,
            Transform visuals,
            Transform anchorFL,
            Transform anchorFR,
            Transform anchorRL,
            Transform anchorRR,
            VehicleInputHandler input,
            VehiclePhysics physicsModule,
            VehicleVisuals visualsModule)
        {
            vehicleData = data;
            vehicleRigidbody = rb != null ? rb : GetComponent<Rigidbody>();
            physicsRoot = physics;
            visualsRoot = visuals;
            wheelAnchorFL = anchorFL;
            wheelAnchorFR = anchorFR;
            wheelAnchorRL = anchorRL;
            wheelAnchorRR = anchorRR;
            inputHandler = input;
            vehiclePhysics = physicsModule;
            vehicleVisuals = visualsModule;

            CacheReferences();
            Stats = new VehicleStats(vehicleData);
            IsConfiguredValid = ValidateSetup();

            if (vehiclePhysics != null)
            {
                vehiclePhysics.Initialize(vehicleRigidbody, Stats, _wheelAnchors);
            }
        }

        /// <summary>
        /// Applies mass, damping, center of mass, interpolation, and collision mode to the Rigidbody.
        /// Safe to call in both Play Mode and EditMode tests.
        /// </summary>
        public void ApplyRigidbodyConfiguration()
        {
            if (vehicleRigidbody == null)
            {
                vehicleRigidbody = GetComponent<Rigidbody>();
            }

            if (vehicleRigidbody == null)
            {
                DebugLogger.LogError(LogCategory, "Missing Rigidbody component on Vehicle root.", this);
                return;
            }

            if (Stats == null)
            {
                Stats = new VehicleStats(vehicleData);
            }

            vehicleRigidbody.mass = Stats.Mass;
            vehicleRigidbody.linearDamping = Stats.LinearDamping;
            vehicleRigidbody.angularDamping = Stats.AngularDamping;
            vehicleRigidbody.centerOfMass = Stats.CenterOfMassOffset;
            vehicleRigidbody.useGravity = true;
            vehicleRigidbody.isKinematic = false;
            vehicleRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            vehicleRigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        private void CacheReferences()
        {
            if (vehicleRigidbody == null)
            {
                vehicleRigidbody = GetComponent<Rigidbody>();
            }

            if (inputHandler == null)
            {
                inputHandler = GetComponentInChildren<VehicleInputHandler>(true);
            }

            if (vehiclePhysics == null)
            {
                vehiclePhysics = GetComponentInChildren<VehiclePhysics>(true);
            }

            if (vehicleVisuals == null)
            {
                vehicleVisuals = GetComponentInChildren<VehicleVisuals>(true);
            }

            _wheelAnchors[0] = wheelAnchorFL;
            _wheelAnchors[1] = wheelAnchorFR;
            _wheelAnchors[2] = wheelAnchorRL;
            _wheelAnchors[3] = wheelAnchorRR;
        }

        private bool ValidateSetup()
        {
            bool valid = true;

            if (vehicleData == null)
            {
                DebugLogger.LogWarning(LogCategory, "VehicleData is not assigned; falling back to default runtime VehicleStats.", this);
                valid = false;
            }

            if (vehicleRigidbody == null)
            {
                DebugLogger.LogError(LogCategory, "Vehicle Rigidbody reference is missing.", this);
                valid = false;
            }

            if (physicsRoot == null)
            {
                DebugLogger.LogWarning(LogCategory, "PhysicsRoot transform is not assigned.", this);
                valid = false;
            }

            if (visualsRoot == null)
            {
                DebugLogger.LogWarning(LogCategory, "VisualsRoot transform is not assigned.", this);
                valid = false;
            }

            for (int i = 0; i < _wheelAnchors.Length; i++)
            {
                if (_wheelAnchors[i] == null)
                {
                    DebugLogger.LogWarning(LogCategory, $"Wheel anchor index {i} is not assigned.", this);
                    valid = false;
                }
            }

            if (visualsRoot != null && visualsRoot.GetComponentsInChildren<Collider>(true).Length > 0)
            {
                DebugLogger.LogError(LogCategory, "VisualsRoot contains Collider components! Visual meshes must never affect physics.", this);
                valid = false;
            }

            return valid;
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 comOffset = vehicleData != null ? vehicleData.CenterOfMassOffset : new Vector3(0f, -0.35f, 0.15f);
            float rayDist = vehicleData != null ? vehicleData.SuspensionDistance + vehicleData.WheelRadius : 0.81f;

            Gizmos.color = Color.yellow;
            Vector3 worldCom = transform.TransformPoint(comOffset);
            Gizmos.DrawSphere(worldCom, 0.12f);

            Gizmos.color = Color.cyan;
            Transform[] anchors = { wheelAnchorFL, wheelAnchorFR, wheelAnchorRL, wheelAnchorRR };
            for (int i = 0; i < anchors.Length; i++)
            {
                if (anchors[i] == null)
                {
                    continue;
                }

                Vector3 start = anchors[i].position;
                Vector3 end = start - transform.up * rayDist;
                Gizmos.DrawWireSphere(start, 0.06f);
                Gizmos.DrawLine(start, end);
            }
        }
    }
}
