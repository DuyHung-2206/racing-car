using System;
using System.Collections.Generic;
using NextSpeed.Airborne;
using NextSpeed.Core;
using NextSpeed.Drift;
using NextSpeed.Nitro;
using NextSpeed.Vehicle.Data;
using NextSpeed.Vehicle.Input;
using NextSpeed.Vehicle.Physics;
using NextSpeed.Vehicle.Visuals;
using UnityEngine;

namespace NextSpeed.Vehicle.Core
{
    /// <summary>
    /// Root coordinator for a NEXT SPEED vehicle (both Player and AI).
    /// Orchestrates Input -> FixedUpdate Physics (+ Nitro/Drift/Airborne) -> LateUpdate Visuals,
    /// plus Collision / Knockdown / Wreck & Respawn handling.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class VehicleController : MonoBehaviour, IRampLaunchable, INitroReceiver
    {
        private const string LogCategory = "VehicleController";

        [Header("Configuration")]
        [SerializeField] private VehicleData vehicleData;

        [Header("Module Components")]
        [SerializeField] private VehicleInputHandler inputHandler;
        [SerializeField] private VehiclePhysics vehiclePhysics;
        [SerializeField] private VehicleVisuals vehicleVisuals;
        [SerializeField] private NitroSystem nitroSystem;
        [SerializeField] private DriftSystem driftSystem;
        [SerializeField] private AirborneSystem airborneSystem;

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
        private IVehicleInputSource _activeInputSource;
        private Action<VehicleController> _respawnCallback;

        private float _wreckTimer;
        private float _invulnerableTimer;
        private int _bodyLayer = -1;
        private int _ghostLayer = -1;
        private int _wallLayer = -1;

        public VehicleData Data => vehicleData;
        public VehicleStats Stats { get; private set; }
        public VehicleInputHandler InputHandler => inputHandler;
        public VehiclePhysics Physics => vehiclePhysics;
        public VehicleVisuals Visuals => vehicleVisuals;
        public NitroSystem Nitro => nitroSystem;
        public DriftSystem Drift => driftSystem;
        public AirborneSystem Airborne => airborneSystem;
        public Rigidbody Rigidbody => vehicleRigidbody;
        public Transform PhysicsRoot => physicsRoot;
        public Transform VisualsRoot => visualsRoot;
        public IReadOnlyList<Transform> WheelAnchors => _wheelAnchors;
        public bool IsConfiguredValid { get; private set; }

        public bool IsWrecked { get; private set; }
        public bool IsInvulnerable => _invulnerableTimer > 0f;
        public int KnockdownCount { get; private set; }
        public int StuntCount { get; private set; }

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
            nitroSystem = GetComponentInChildren<NitroSystem>(true);
            driftSystem = GetComponentInChildren<DriftSystem>(true);
            airborneSystem = GetComponentInChildren<AirborneSystem>(true);
        }

        private void Awake()
        {
            CacheReferences();
            _bodyLayer = LayerMask.NameToLayer("VehicleBody");
            _ghostLayer = LayerMask.NameToLayer("VehicleGhost");
            _wallLayer = LayerMask.NameToLayer("TrackWall");

            Stats = new VehicleStats(vehicleData);
            if (vehicleData != null && vehicleData.VisualModelPrefab != null)
            {
                vehicleVisuals?.ApplyVisualModel(vehicleData.VisualModelPrefab);
            }

            IsConfiguredValid = ValidateSetup();
            ApplyRigidbodyConfiguration();

            int id = GetEntityId().GetHashCode();
            if (nitroSystem != null) nitroSystem.SetOwnerVehicleId(id);
            if (airborneSystem != null)
            {
                airborneSystem.SetOwnerVehicleId(id);
                airborneSystem.OnLanded -= HandleLanding;
                airborneSystem.OnLanded += HandleLanding;
            }

            if (vehiclePhysics != null)
            {
                vehiclePhysics.Initialize(vehicleRigidbody, Stats, _wheelAnchors);
                vehiclePhysics.AttachGameplayModules(nitroSystem, driftSystem, airborneSystem);
                vehiclePhysics.OnWreckTriggered -= TriggerWreck;
                vehiclePhysics.OnWreckTriggered += TriggerWreck;
            }

            if (_activeInputSource == null && inputHandler != null)
            {
                _activeInputSource = inputHandler;
            }
        }

        private void OnDestroy()
        {
            if (airborneSystem != null) airborneSystem.OnLanded -= HandleLanding;
            if (vehiclePhysics != null) vehiclePhysics.OnWreckTriggered -= TriggerWreck;
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;

            if (_invulnerableTimer > 0f)
            {
                _invulnerableTimer -= dt;
                if (_invulnerableTimer <= 0f)
                {
                    SetLayerRecursive(gameObject, _bodyLayer >= 0 ? _bodyLayer : 0);
                    vehicleVisuals?.SetGhostEffect(false);
                }
            }

            if (IsWrecked)
            {
                _wreckTimer -= dt;
                if (_wreckTimer <= 0f)
                {
                    CompleteWreckRespawn();
                }

                return;
            }

            if (vehiclePhysics == null)
            {
                return;
            }

            VehicleDriveInput driveInput = ReadDriveInputForFixedTick();
            vehiclePhysics.TickFixed(driveInput, dt);
        }

        private void LateUpdate()
        {
            if (vehicleVisuals == null)
            {
                return;
            }

            vehicleVisuals.UpdateVisuals(this, Time.deltaTime);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (IsWrecked || collision == null || collision.collider == null)
            {
                return;
            }

            float impactSpeed = collision.relativeVelocity.magnitude;
            Vector3 contactPoint = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;

            // Check opponent vehicle collision & Knockdown
            VehicleController otherVehicle = collision.collider.GetComponentInParent<VehicleController>();
            if (otherVehicle != null && otherVehicle != this)
            {
                HandleOpponentCollision(otherVehicle, impactSpeed, contactPoint);
                return;
            }

            // Environment wall collision
            Vector3 normal = collision.contactCount > 0 ? collision.GetContact(0).normal : -transform.forward;
            float headOnCos = Mathf.Abs(Vector3.Dot(transform.forward, normal));

            if (impactSpeed > 6f)
            {
                GameEvents.RaiseVehicleCollision(GetEntityId().GetHashCode(), impactSpeed, contactPoint);

                // Fatal high-speed head-on impact (>55 deg angle & >42 m/s)
                if (headOnCos > 0.82f && impactSpeed > 42f && !(nitroSystem != null && nitroSystem.HasKnockdownImmunity))
                {
                    TriggerWreck();
                    return;
                }

                if (headOnCos > 0.45f && impactSpeed > 15f && driftSystem != null && driftSystem.IsDrifting)
                {
                    driftSystem.ForceEndDrift();
                }
            }

            // Arcade wall-glide assist: keep momentum sliding along guardrail tangent instead of snagging
            bool isWallHit = (_wallLayer >= 0 && collision.collider.gameObject.layer == _wallLayer)
                || (_wallLayer < 0 && Mathf.Abs(normal.y) < 0.45f);
            if (isWallHit && headOnCos <= 0.88f && vehicleRigidbody != null && impactSpeed > 1.5f)
            {
                Vector3 horizNormal = new Vector3(normal.x, 0f, normal.z);
                if (horizNormal.sqrMagnitude > 0.01f)
                {
                    horizNormal.Normalize();
                    Vector3 vel = vehicleRigidbody.linearVelocity;
                    float preSpeed = new Vector3(vel.x, 0f, vel.z).magnitude;
                    Vector3 tangentVel = Vector3.ProjectOnPlane(new Vector3(vel.x, 0f, vel.z), horizNormal);
                    if (tangentVel.sqrMagnitude > 0.25f)
                    {
                        tangentVel = tangentVel.normalized * Mathf.Max(preSpeed * 0.84f, tangentVel.magnitude);
                        vehicleRigidbody.linearVelocity = new Vector3(tangentVel.x, vel.y, tangentVel.z) + horizNormal * 1.6f;

                        // Gently align nose along wall glide direction so car never pins into wall
                        Vector3 safeFwd = Vector3.Slerp(transform.forward, (tangentVel.normalized + horizNormal * 0.22f).normalized, 0.35f);
                        safeFwd.y = transform.forward.y;
                        if (safeFwd.sqrMagnitude > 0.01f)
                        {
                            vehicleRigidbody.MoveRotation(Quaternion.LookRotation(safeFwd.normalized, Vector3.up));
                        }
                    }
                }
            }
        }

        private void OnCollisionStay(Collision collision)
        {
            if (IsWrecked || vehicleRigidbody == null || collision == null || collision.collider == null || collision.contactCount <= 0)
            {
                return;
            }

            if (_wallLayer >= 0 && collision.collider.gameObject.layer == _wallLayer)
            {
                Vector3 horizNormal = Vector3.zero;
                for (int i = 0; i < collision.contactCount; i++)
                {
                    Vector3 cn = collision.GetContact(i).normal;
                    if (Mathf.Abs(cn.y) > 0.55f)
                    {
                        continue;
                    }

                    horizNormal += new Vector3(cn.x, 0f, cn.z);
                }

                if (horizNormal.sqrMagnitude < 0.01f)
                {
                    return;
                }

                horizNormal.Normalize();

                // Continuous separation push so the car never stays glued to curved corner guardrails
                float pushAccel = CurrentSpeedMs < 6f ? 9.5f : 3.5f;
                vehicleRigidbody.AddForce(horizNormal * pushAccel, ForceMode.Acceleration);

                // Strip velocity pushing deeper into the wall
                Vector3 vel = vehicleRigidbody.linearVelocity;
                float intoWall = Vector3.Dot(vel, horizNormal);
                if (intoWall < 0f)
                {
                    vehicleRigidbody.linearVelocity = vel - horizNormal * intoWall + horizNormal * 0.6f;
                }

                // Gently steer nose away from wall toward wall tangent if car tries to drive straight into it
                Vector3 horizFwd = new Vector3(transform.forward.x, 0f, transform.forward.z);
                if (horizFwd.sqrMagnitude > 0.01f)
                {
                    horizFwd.Normalize();
                    if (Vector3.Dot(horizFwd, horizNormal) < -0.15f)
                    {
                        Vector3 tangent = Vector3.ProjectOnPlane(horizFwd, horizNormal);
                        if (tangent.sqrMagnitude < 0.01f)
                        {
                            Vector3 cw = Vector3.Cross(Vector3.up, horizNormal);
                            tangent = Vector3.Dot(cw, horizFwd) >= 0f ? cw : -cw;
                        }

                        tangent.Normalize();
                        Vector3 desiredDir = (tangent * 0.85f + horizNormal * 0.35f).normalized;
                        float yawDeltaDeg = Vector3.SignedAngle(horizFwd, desiredDir, Vector3.up);
                        vehicleRigidbody.AddTorque(Vector3.up * (Mathf.Clamp(yawDeltaDeg / 35f, -1f, 1f) * 8.5f), ForceMode.Acceleration);
                    }
                }
            }
        }

        public void SetVehicleData(VehicleData newData, int topSpeedLv = 0, int accelLv = 0, int handlingLv = 0, int nitroLv = 0)
        {
            vehicleData = newData;
            Stats = new VehicleStats(vehicleData);
            Stats.ApplyUpgradeLevels(topSpeedLv, accelLv, handlingLv, nitroLv);
            if (vehicleData != null && vehicleData.VisualModelPrefab != null)
            {
                vehicleVisuals?.ApplyVisualModel(vehicleData.VisualModelPrefab);
            }

            ApplyRigidbodyConfiguration();
            if (vehiclePhysics != null)
            {
                vehiclePhysics.Initialize(vehicleRigidbody, Stats, _wheelAnchors);
            }
        }

        public void SetInputSource(IVehicleInputSource inputSource)
        {
            _activeInputSource = inputSource;
            if (inputHandler != null && !ReferenceEquals(inputHandler, inputSource))
            {
                inputHandler.enabled = false;
            }
        }

        public void SetControlsEnabled(bool enabled)
        {
            _activeInputSource?.SetInputEnabled(enabled);
        }

        public void SetRespawnCallback(Action<VehicleController> callback)
        {
            _respawnCallback = callback;
        }

        public void LaunchFromRamp(RampType rampType, float forwardBoostMs, float upwardSpeedMs, int rollDirection)
        {
            if (IsWrecked || airborneSystem == null)
            {
                return;
            }

            airborneSystem.TriggerRampLaunch(rampType, forwardBoostMs, upwardSpeedMs, rollDirection);
        }

        public void ReceiveNitroPickup(float amount, bool isGold)
        {
            if (IsWrecked || nitroSystem == null)
            {
                return;
            }

            nitroSystem.AddNitro(amount);
            if (CompareTag("Player"))
            {
                GameEvents.RaiseRaceCallout(
                    isGold ? $"+{amount:0} GOLD NITRO!" : $"+{amount:0} NITRO",
                    isGold ? new Color(1f, 0.72f, 0.1f, 1f) : new Color(0f, 0.9f, 1f, 1f));
            }
        }

        public void TriggerWreck()
        {
            if (IsWrecked || IsInvulnerable)
            {
                return;
            }

            IsWrecked = true;
            _wreckTimer = 1.2f;
            nitroSystem?.CancelNitro();
            driftSystem?.ForceEndDrift();
            SetLayerRecursive(gameObject, _ghostLayer >= 0 ? _ghostLayer : 2);
            vehicleVisuals?.SetGhostEffect(true);
            GameEvents.RaiseVehicleCollision(GetEntityId().GetHashCode(), 45f, transform.position);
        }

        public void RespawnAt(Vector3 position, Quaternion rotation, float resumeSpeedFactor = 0.4f)
        {
            IsWrecked = false;
            _invulnerableTimer = 2.0f;
            SetLayerRecursive(gameObject, _ghostLayer >= 0 ? _ghostLayer : 2);
            vehicleVisuals?.SetGhostEffect(true);

            airborneSystem?.ResetState();
            driftSystem?.ResetState();
            vehiclePhysics?.ResetPhysicsState();

            if (vehicleRigidbody != null)
            {
                vehicleRigidbody.position = position;
                vehicleRigidbody.rotation = rotation;
                float resumeSpeed = (Stats != null ? Stats.MaxSpeedMs : 60f) * Mathf.Clamp01(resumeSpeedFactor);
                vehicleRigidbody.linearVelocity = (rotation * Vector3.forward) * resumeSpeed;
                vehicleRigidbody.angularVelocity = Vector3.zero;
            }
            else
            {
                transform.SetPositionAndRotation(position, rotation);
            }
        }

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
            if (vehicleData != null && vehicleData.VisualModelPrefab != null)
            {
                vehicleVisuals?.ApplyVisualModel(vehicleData.VisualModelPrefab);
            }

            IsConfiguredValid = ValidateSetup();

            if (vehiclePhysics != null)
            {
                vehiclePhysics.Initialize(vehicleRigidbody, Stats, _wheelAnchors);
                vehiclePhysics.AttachGameplayModules(nitroSystem, driftSystem, airborneSystem);
            }
        }

        public void ApplyRigidbodyConfiguration()
        {
            if (vehicleRigidbody == null) vehicleRigidbody = GetComponent<Rigidbody>();
            if (vehicleRigidbody == null)
            {
                DebugLogger.LogError(LogCategory, "Missing Rigidbody component on Vehicle root.", this);
                return;
            }

            if (Stats == null) Stats = new VehicleStats(vehicleData);

            vehicleRigidbody.mass = Stats.Mass;
            vehicleRigidbody.linearDamping = Stats.LinearDamping;
            vehicleRigidbody.angularDamping = Stats.AngularDamping;
            vehicleRigidbody.centerOfMass = Stats.CenterOfMassOffset;
            vehicleRigidbody.useGravity = true;
            vehicleRigidbody.isKinematic = false;
            vehicleRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            vehicleRigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        private VehicleDriveInput ReadDriveInputForFixedTick()
        {
            if (_activeInputSource is VehicleInputHandler handler && handler.enabled)
            {
                return handler.ConsumeFixedDriveInput();
            }

            return _activeInputSource != null ? _activeInputSource.DriveInput : default;
        }

        private void HandleOpponentCollision(VehicleController other, float impactSpeed, Vector3 contactPoint)
        {
            if (other.IsWrecked || other.IsInvulnerable)
            {
                return;
            }

            bool otherImmune = other.Nitro != null && other.Nitro.HasKnockdownImmunity;
            if (otherImmune)
            {
                GameEvents.RaiseVehicleCollision(GetEntityId().GetHashCode(), impactSpeed, contactPoint);
                return;
            }

            bool iHaveShockwave = nitroSystem != null && nitroSystem.HasKnockdownAura;
            bool iAmSpinning = airborneSystem != null && airborneSystem.HasSpinKnockdownOffense;
            bool verticalTakedown = transform.position.y - other.transform.position.y > 1.0f;
            float speedAdvantageKmh = CurrentSpeedKmh - other.CurrentSpeedKmh;
            bool highSpeedRam = speedAdvantageKmh >= 45f && !(other.Airborne != null && other.Airborne.IsSpinning360);

            if (iHaveShockwave || iAmSpinning || verticalTakedown || highSpeedRam)
            {
                other.TriggerWreck();
                KnockdownCount++;
                nitroSystem?.AddNitro(30f);
                GameEvents.RaiseKnockdown(GetEntityId().GetHashCode(), other.GetEntityId().GetHashCode(), contactPoint);
                GameEvents.RaiseStuntCompleted(GetEntityId().GetHashCode(), StuntType.Knockdown, 30f);
            }
            else if (impactSpeed > 4f)
            {
                GameEvents.RaiseVehicleCollision(GetEntityId().GetHashCode(), impactSpeed, contactPoint);
            }
        }

        private void HandleLanding(AirborneLandingResult result)
        {
            if (result.Quality == LandingQuality.Clean && result.NitroReward > 0f)
            {
                StuntCount += Mathf.Max(1, result.CompletedBarrelRolls);
            }
        }

        private void CompleteWreckRespawn()
        {
            if (_respawnCallback != null)
            {
                _respawnCallback.Invoke(this);
            }
            else
            {
                RespawnAt(transform.position + Vector3.up * 0.5f, Quaternion.Euler(0f, transform.eulerAngles.y, 0f), 0.35f);
            }
        }

        private void CacheReferences()
        {
            if (vehicleRigidbody == null) vehicleRigidbody = GetComponent<Rigidbody>();
            if (inputHandler == null) inputHandler = GetComponentInChildren<VehicleInputHandler>(true);
            if (vehiclePhysics == null) vehiclePhysics = GetComponentInChildren<VehiclePhysics>(true);
            if (vehicleVisuals == null) vehicleVisuals = GetComponentInChildren<VehicleVisuals>(true);
            if (nitroSystem == null) nitroSystem = GetComponentInChildren<NitroSystem>(true);
            if (driftSystem == null) driftSystem = GetComponentInChildren<DriftSystem>(true);
            if (airborneSystem == null) airborneSystem = GetComponentInChildren<AirborneSystem>(true);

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

            if (vehicleRigidbody == null) valid = false;
            if (physicsRoot == null) valid = false;
            if (visualsRoot == null) valid = false;

            for (int i = 0; i < _wheelAnchors.Length; i++)
            {
                if (_wheelAnchors[i] == null) valid = false;
            }

            if (visualsRoot != null && visualsRoot.GetComponentsInChildren<Collider>(true).Length > 0)
            {
                DebugLogger.LogError(LogCategory, "VisualsRoot contains Collider components! Visual meshes must never affect physics.", this);
                valid = false;
            }

            return valid;
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            Transform t = go.transform;
            for (int i = 0; i < t.childCount; i++)
            {
                Transform child = t.GetChild(i);
                if (child.name == "Visuals") continue;
                SetLayerRecursive(child.gameObject, layer);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 comOffset = vehicleData != null ? vehicleData.CenterOfMassOffset : new Vector3(0f, -0.35f, 0.15f);
            float rayDist = vehicleData != null ? vehicleData.SuspensionDistance + vehicleData.WheelRadius : 0.81f;

            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(transform.TransformPoint(comOffset), 0.12f);

            Gizmos.color = Color.cyan;
            Transform[] anchors = { wheelAnchorFL, wheelAnchorFR, wheelAnchorRL, wheelAnchorRR };
            for (int i = 0; i < anchors.Length; i++)
            {
                if (anchors[i] == null) continue;
                Vector3 start = anchors[i].position;
                Gizmos.DrawWireSphere(start, 0.06f);
                Gizmos.DrawLine(start, start - transform.up * rayDist);
            }
        }
    }
}
