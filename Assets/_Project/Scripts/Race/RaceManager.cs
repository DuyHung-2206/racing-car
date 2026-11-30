using System;
using System.Collections;
using System.Collections.Generic;
using NextSpeed.AI;
using NextSpeed.Audio;
using NextSpeed.CameraSystem;
using NextSpeed.Core;
using NextSpeed.Progression;
using NextSpeed.Track;
using NextSpeed.Vehicle.Core;
using NextSpeed.Vehicle.Data;
using NextSpeed.VFX;
using UnityEngine;

namespace NextSpeed.Race
{
    public struct RaceCompletionReport
    {
        public int PlayerRank;
        public int TotalRacers;
        public float FinishTimeSec;
        public float BestLapTimeSec;
        public int Knockdowns;
        public int Stunts;
        public bool WasEliminated;
        public RaceRewardSummary Rewards;
        public List<RaceParticipant> Standings;
    }

    /// <summary>
    /// Authoritative Race Lifecycle coordinator:
    /// Loading -> Countdown (3-2-1-GO) -> Racing <-> Paused -> Finished -> Results.
    /// Spawns Player & AI racers, validates checkpoints, computes rankings, and awards rewards once.
    /// </summary>
    public sealed class RaceManager : MonoBehaviour
    {
        private const string LogCategory = "RaceManager";

        private static readonly string[] AiNames =
        {
            "AI_Viper",
            "AI_Nova",
            "AI_Kestrel",
            "AI_Apex",
            "AI_Phantom"
        };

        [Header("Scene References")]
        [SerializeField] private TrackManager trackManager;
        [SerializeField] private ChaseCameraController chaseCamera;
        [SerializeField] private AsphaltPostProcessController postProcessController;
        [SerializeField] private GameObject vehiclePrefab;
        [SerializeField] private AIDifficultyConfig[] difficultyConfigs;

        private readonly List<RaceParticipant> _participants = new List<RaceParticipant>();
        private readonly Dictionary<int, RaceParticipant> _participantByColliderRoot = new Dictionary<int, RaceParticipant>();
        private readonly List<VehicleVfxController> _aiVfxControllers = new List<VehicleVfxController>();
        private readonly List<VehicleController> _aiVehicles = new List<VehicleController>();

        private RaceParticipant _playerParticipant;
        private VehicleAudioController _playerAudio;
        private VehicleVfxController _playerVfx;

        private string _raceInstanceGuid;
        private float _raceTimerSec;
        private float _eliminationTimerSec;
        private float _wrongWayTimer;
        private float _slipstreamCalloutCooldown;
        private bool _isWrongWay;
        private bool _isCountdownActive;
        private bool _isRaceActive;
        private bool _isFinished;

        public RaceParticipant PlayerParticipant => _playerParticipant;
        public VehicleController PlayerVehicle => _playerParticipant?.Vehicle;
        public IReadOnlyList<RaceParticipant> Standings => _participants;
        public float RaceTimerSec => _raceTimerSec;
        public float EliminationTimerSec => _eliminationTimerSec;
        public bool IsEliminationMode => RaceLaunchContext.Mode == RaceModeType.Elimination;

        public event Action<string> OnCountdownTextChanged;
        public event Action OnStandingsUpdated;
        public event Action<bool> OnWrongWayChanged;
        public event Action<RaceCompletionReport> OnRaceCompleted;

        private void Awake()
        {
            if (trackManager == null) trackManager = FindAnyObjectByType<TrackManager>();
            if (chaseCamera == null) chaseCamera = FindAnyObjectByType<ChaseCameraController>();
            if (postProcessController == null) postProcessController = FindAnyObjectByType<AsphaltPostProcessController>();
        }

        private void Start()
        {
            InitializeRace();
        }

        private void OnEnable()
        {
            if (trackManager != null)
            {
                trackManager.OnAnyCheckpointTriggered += HandleCheckpointTriggered;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
            }
        }

        private void OnDisable()
        {
            if (trackManager != null)
            {
                trackManager.OnAnyCheckpointTriggered -= HandleCheckpointTriggered;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            }
        }

        public void Configure(
            TrackManager track,
            ChaseCameraController cameraController,
            GameObject playerVehiclePrefab,
            AIDifficultyConfig[] aiConfigs)
        {
            trackManager = track;
            chaseCamera = cameraController;
            vehiclePrefab = playerVehiclePrefab;
            difficultyConfigs = aiConfigs;
        }

        public void InitializeRace()
        {
            if (trackManager == null || vehiclePrefab == null)
            {
                DebugLogger.LogError(LogCategory, "Missing TrackManager or VehiclePrefab on RaceManager.", this);
                return;
            }

            _raceInstanceGuid = Guid.NewGuid().ToString("N");
            _participants.Clear();
            _participantByColliderRoot.Clear();
            _aiVfxControllers.Clear();
            _aiVehicles.Clear();

            _raceTimerSec = 0f;
            _eliminationTimerSec = 25f;
            _wrongWayTimer = 0f;
            _isWrongWay = false;
            _isFinished = false;
            _isRaceActive = false;

            int totalLaps = RaceLaunchContext.LapCount;
            if (trackManager.TrackData != null && RaceLaunchContext.Mode == RaceModeType.Career && totalLaps <= 0)
            {
                totalLaps = trackManager.TrackData.DefaultLaps;
            }

            int checkpointCount = Mathf.Max(1, trackManager.CheckpointCount);
            var grid = trackManager.StartGridSlots;
            int aiCount = RaceLaunchContext.Mode == RaceModeType.TimeTrial ? 0 : RaceLaunchContext.AICount;
            int totalRacers = Mathf.Min(1 + aiCount, grid != null ? grid.Count : 1);

            // Spawn Player at back of grid (classic arcade tension) or slot 0 in Time Trial
            int playerSlot = totalRacers - 1;
            SpawnPlayer(grid, playerSlot, totalLaps, checkpointCount);

            AIDifficultyConfig aiCfg = ResolveDifficultyConfig(RaceLaunchContext.Difficulty);
            int aiSpawned = 0;
            for (int slot = 0; slot < totalRacers; slot++)
            {
                if (slot == playerSlot) continue;
                SpawnAI(grid, slot, aiSpawned, totalLaps, checkpointCount, aiCfg);
                aiSpawned++;
            }

            UpdateStandings();
            StartCoroutine(CountdownRoutine());
        }

        private void Update()
        {
            if (!_isRaceActive || _isFinished)
            {
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused)
            {
                return;
            }

            float dt = Time.deltaTime;
            _raceTimerSec += dt;

            UpdateParticipantProgress();
            UpdateStandings();
            PumpPlayerAudioAndVfx();
            PumpAiVfx();
            UpdateSlipstream(dt);
            CheckWrongWay(dt);

            if (IsEliminationMode)
            {
                TickEliminationMode(dt);
            }
        }

        private void SpawnPlayer(IReadOnlyList<Transform> grid, int slotIndex, int totalLaps, int checkpointCount)
        {
            Transform spawn = (grid != null && slotIndex < grid.Count) ? grid[slotIndex] : transform;
            GameObject go = Instantiate(vehiclePrefab, spawn.position, spawn.rotation);
            go.name = "PlayerVehicle_Active";
            go.tag = "Player";

            VehicleController controller = go.GetComponent<VehicleController>();
            ApplyPlayerProgressionToVehicle(controller);
            controller.SetControlsEnabled(false);
            controller.SetRespawnCallback(HandleVehicleRespawnRequested);

            _playerAudio = go.AddComponent<VehicleAudioController>();
            _playerAudio.SetOwnerVehicleId(controller.GetEntityId().GetHashCode());

            _playerVfx = go.AddComponent<VehicleVfxController>();
            _playerVfx.SetOwnerVehicleId(controller.GetEntityId().GetHashCode());

            _playerParticipant = new RaceParticipant(0, "YOU", true, controller, totalLaps, checkpointCount);
            _participants.Add(_playerParticipant);
            _participantByColliderRoot[go.GetEntityId().GetHashCode()] = _playerParticipant;

            if (chaseCamera != null)
            {
                chaseCamera.SetTarget(controller);
            }

            if (postProcessController != null)
            {
                postProcessController.SetTarget(controller);
            }
        }

        private void SpawnAI(
            IReadOnlyList<Transform> grid,
            int slotIndex,
            int aiIndex,
            int totalLaps,
            int checkpointCount,
            AIDifficultyConfig aiCfg)
        {
            Transform spawn = (grid != null && slotIndex < grid.Count) ? grid[slotIndex] : transform;
            GameObject go = Instantiate(vehiclePrefab, spawn.position, spawn.rotation);
            go.name = AiNames[aiIndex % AiNames.Length];
            go.tag = "AIOpponent";

            VehicleController controller = go.GetComponent<VehicleController>();
            ApplyAiCarProfile(controller, aiIndex);
            controller.SetRespawnCallback(HandleVehicleRespawnRequested);

            AIVehicleDriver driver = go.AddComponent<AIVehicleDriver>();
            float laneOffset = (slotIndex % 2 == 0) ? -4.2f : 4.2f;
            driver.Configure(
                controller,
                trackManager.WaypointPath,
                aiCfg,
                laneOffset,
                _playerParticipant != null ? _playerParticipant.Vehicle.transform : null);
            driver.SetInputEnabled(false);

            VehicleVfxController vfx = go.AddComponent<VehicleVfxController>();
            vfx.SetOwnerVehicleId(controller.GetEntityId().GetHashCode());
            _aiVfxControllers.Add(vfx);
            _aiVehicles.Add(controller);

            var participant = new RaceParticipant(aiIndex + 1, go.name, false, controller, totalLaps, checkpointCount);
            _participants.Add(participant);
            _participantByColliderRoot[go.GetEntityId().GetHashCode()] = participant;
        }

        private void ApplyPlayerProgressionToVehicle(VehicleController controller)
        {
            ProgressionManager prog = ProgressionManager.Instance;
            if (prog == null || controller == null) return;

            VehicleData selectedData = prog.GetSelectedVehicleData();
            if (selectedData != null)
            {
                string id = selectedData.VehicleId;
                controller.SetVehicleData(
                    selectedData,
                    prog.GetUpgradeLevel(id, UpgradeStatType.TopSpeed),
                    prog.GetUpgradeLevel(id, UpgradeStatType.Acceleration),
                    prog.GetUpgradeLevel(id, UpgradeStatType.Handling),
                    prog.GetUpgradeLevel(id, UpgradeStatType.Nitro));

                controller.Visuals?.ApplyPaintColor(prog.GetCarPaintColor(id));
            }
        }

        private static readonly Color[] FallbackAiPaints =
        {
            new Color(1.00f, 0.16f, 0.33f, 1f), // Crimson Pulse
            new Color(1.00f, 0.62f, 0.00f, 1f), // Solar Amber
            new Color(0.22f, 1.00f, 0.08f, 1f), // Volt Lime
            new Color(0.84f, 0.00f, 0.98f, 1f), // Hyper Violet
            new Color(0.91f, 0.93f, 0.96f, 1f)  // Obsidian White
        };

        private void ApplyAiCarProfile(VehicleController controller, int aiIndex)
        {
            ProgressionManager prog = ProgressionManager.Instance;
            if (prog != null && prog.Catalog != null && prog.Catalog.Cars != null && prog.Catalog.Cars.Count > 0)
            {
                // Match car class tier fairly to Player's selected car
                VehicleData playerCar = prog.GetSelectedVehicleData();
                int targetClass = playerCar != null ? (int)playerCar.VehicleClass : 0;
                VehicleData chosen = prog.Catalog.Cars[Mathf.Clamp(targetClass, 0, prog.Catalog.Cars.Count - 1)];
                controller.SetVehicleData(chosen);
                Color paint = prog.Catalog.GetPaintColor((aiIndex + 1) % Mathf.Max(1, prog.Catalog.PaintPresets.Count));
                controller.Visuals?.ApplyPaintColor(paint);
                return;
            }

            // Fallback livery when launching a track scene directly without Bootstrap/ProgressionManager
            controller?.Visuals?.ApplyPaintColor(FallbackAiPaints[aiIndex % FallbackAiPaints.Length]);
        }

        private AIDifficultyConfig ResolveDifficultyConfig(AIDifficulty difficulty)
        {
            if (difficultyConfigs != null)
            {
                for (int i = 0; i < difficultyConfigs.Length; i++)
                {
                    if (difficultyConfigs[i] != null && difficultyConfigs[i].Difficulty == difficulty)
                    {
                        return difficultyConfigs[i];
                    }
                }
            }

            AIDifficultyConfig runtimeDefault = ScriptableObject.CreateInstance<AIDifficultyConfig>();
            switch (difficulty)
            {
                case AIDifficulty.Easy:
                    runtimeDefault.Configure(AIDifficulty.Easy, 0.82f, 0.35f, 0.05f);
                    break;
                case AIDifficulty.Hard:
                    runtimeDefault.Configure(AIDifficulty.Hard, 1.03f, 0.85f, 0.10f);
                    break;
                default:
                    runtimeDefault.Configure(AIDifficulty.Normal, 0.94f, 0.60f, 0.08f);
                    break;
            }

            return runtimeDefault;
        }

        private IEnumerator CountdownRoutine()
        {
            _isCountdownActive = true;
            GameManager.Instance?.SetState(GameState.Countdown);

            string[] steps = { "3", "2", "1" };
            for (int i = 0; i < steps.Length; i++)
            {
                OnCountdownTextChanged?.Invoke(steps[i]);
                _playerAudio?.PlayCountdownTone(false);
                yield return new WaitForSeconds(1.0f);
            }

            OnCountdownTextChanged?.Invoke("GO!");
            _playerAudio?.PlayCountdownTone(true);

            _isCountdownActive = false;
            _isRaceActive = true;
            GameManager.Instance?.SetState(GameState.Racing);

            for (int i = 0; i < _participants.Count; i++)
            {
                _participants[i].Vehicle?.SetControlsEnabled(true);
            }

            yield return new WaitForSeconds(0.85f);
            OnCountdownTextChanged?.Invoke(string.Empty);
        }

        private void HandleCheckpointTriggered(int checkpointIndex, Collider other)
        {
            if (!_isRaceActive || _isFinished || other == null) return;

            VehicleController vc = other.GetComponentInParent<VehicleController>();
            if (vc == null) return;

            if (!_participantByColliderRoot.TryGetValue(vc.gameObject.GetEntityId().GetHashCode(), out RaceParticipant participant))
            {
                return;
            }

            participant.TryPassCheckpoint(checkpointIndex, _raceTimerSec, out bool raceFinishedNow);
            if (raceFinishedNow && participant.IsPlayer)
            {
                CompleteRace(wasEliminated: false);
            }
        }

        private void UpdateParticipantProgress()
        {
            if (trackManager == null || trackManager.WaypointPath == null) return;

            float maxLateral = trackManager.WaypointPath.TrackHalfWidth + 13.5f;
            float maxLateralSq = maxLateral * maxLateral;

            for (int i = 0; i < _participants.Count; i++)
            {
                RaceParticipant p = _participants[i];
                if (p.Vehicle == null) continue;
                Vector3 pos = p.Vehicle.transform.position;
                float norm = trackManager.WaypointPath.ComputeNormalizedProgress(pos, out int segIdx);
                p.UpdateProgress(norm);

                if (!p.Vehicle.IsWrecked)
                {
                    Vector3 a = trackManager.WaypointPath.GetWaypoint(segIdx);
                    Vector3 b = trackManager.WaypointPath.GetWaypoint(segIdx + 1);
                    Vector3 ab = b - a;
                    float lenSqr = ab.sqrMagnitude;
                    float t = lenSqr > 0.001f ? Mathf.Clamp01(Vector3.Dot(pos - a, ab) / lenSqr) : 0f;
                    Vector3 proj = a + ab * t;
                    float dx = pos.x - proj.x;
                    float dz = pos.z - proj.z;
                    if (dx * dx + dz * dz > maxLateralSq || pos.y < proj.y - 4.5f)
                    {
                        HandleVehicleRespawnRequested(p.Vehicle);
                    }
                }
            }
        }

        private void UpdateStandings()
        {
            _participants.Sort((a, b) => b.TotalProgressScore.CompareTo(a.TotalProgressScore));
            for (int i = 0; i < _participants.Count; i++)
            {
                _participants[i].CurrentRank = i + 1;
            }

            OnStandingsUpdated?.Invoke();
        }

        private void TickEliminationMode(float dt)
        {
            int activeCount = 0;
            RaceParticipant lastActive = null;

            for (int i = 0; i < _participants.Count; i++)
            {
                if (!_participants[i].IsEliminated && !_participants[i].IsFinished)
                {
                    activeCount++;
                    lastActive = _participants[i];
                }
            }

            if (activeCount <= 1)
            {
                if (_playerParticipant != null && !_playerParticipant.IsEliminated)
                {
                    _playerParticipant.MarkFinished(_raceTimerSec);
                    CompleteRace(wasEliminated: false);
                }

                return;
            }

            _eliminationTimerSec -= dt;
            if (_eliminationTimerSec <= 0f && lastActive != null)
            {
                lastActive.MarkEliminated();
                lastActive.Vehicle?.SetControlsEnabled(false);
                _eliminationTimerSec = 20f;

                if (lastActive.IsPlayer)
                {
                    CompleteRace(wasEliminated: true);
                }
                else
                {
                    GameEvents.RaiseRaceCallout($"{lastActive.DisplayName} ELIMINATED!", new Color(1f, 0.16f, 0.33f, 1f));
                }
            }
        }

        private void PumpPlayerAudioAndVfx()
        {
            VehicleController pv = PlayerVehicle;
            if (pv == null) return;

            float maxSpeed = pv.Stats != null ? pv.Stats.BaseMaxSpeedKmh : 240f;
            float ratio = Mathf.Clamp01(Mathf.Abs(pv.ForwardSpeedKmh) / Mathf.Max(60f, maxSpeed));
            bool braking = pv.MotionState == Vehicle.Physics.VehicleMotionState.Braking;
            bool drifting = pv.Drift != null && pv.Drift.IsDrifting;
            NitroTier tier = pv.Nitro != null ? pv.Nitro.ActiveTier : NitroTier.None;

            _playerAudio?.UpdateTelemetry(ratio, braking, drifting, tier, pv.IsGrounded);
            _playerVfx?.UpdateTelemetry(tier, drifting, pv.IsGrounded);
        }

        private void PumpAiVfx()
        {
            for (int i = 0; i < _aiVehicles.Count; i++)
            {
                VehicleController ai = _aiVehicles[i];
                VehicleVfxController vfx = _aiVfxControllers[i];
                if (ai == null || vfx == null) continue;

                bool drifting = ai.Drift != null && ai.Drift.IsDrifting;
                NitroTier tier = ai.Nitro != null ? ai.Nitro.ActiveTier : NitroTier.None;
                vfx.UpdateTelemetry(tier, drifting, ai.IsGrounded);
            }
        }

        private void UpdateSlipstream(float dt)
        {
            if (_slipstreamCalloutCooldown > 0f)
            {
                _slipstreamCalloutCooldown -= dt;
            }

            VehicleController pv = PlayerVehicle;
            if (pv == null || pv.IsWrecked || pv.Nitro == null || pv.ForwardSpeedKmh < 110f)
            {
                return;
            }

            Vector3 pPos = pv.transform.position;
            Vector3 pFwd = pv.transform.forward;
            bool inSlipstream = false;

            for (int i = 0; i < _aiVehicles.Count; i++)
            {
                VehicleController ai = _aiVehicles[i];
                if (ai == null || ai.IsWrecked) continue;

                Vector3 delta = ai.transform.position - pPos;
                float dist = delta.magnitude;
                if (dist >= 6f && dist <= 24f && Vector3.Dot(pFwd, delta / dist) > 0.90f)
                {
                    inSlipstream = true;
                    break;
                }
            }

            if (inSlipstream)
            {
                pv.Nitro.AddNitro(9f * dt);
                if (_slipstreamCalloutCooldown <= 0f)
                {
                    _slipstreamCalloutCooldown = 3.5f;
                    GameEvents.RaiseRaceCallout("SLIPSTREAM +NITRO", new Color(0f, 0.9f, 1f, 1f));
                }
            }
        }

        private void CheckWrongWay(float dt)
        {
            VehicleController pv = PlayerVehicle;
            if (pv == null || trackManager == null || trackManager.WaypointPath == null || pv.IsWrecked)
            {
                return;
            }

            trackManager.WaypointPath.ComputeNormalizedProgress(pv.transform.position, out int segIdx);
            Vector3 tangent = trackManager.WaypointPath.GetTangent(segIdx);
            float dot = Vector3.Dot(pv.transform.forward, tangent);

            if (dot < -0.45f && pv.ForwardSpeedKmh > 25f)
            {
                _wrongWayTimer += dt;
                if (_wrongWayTimer > 1.0f && !_isWrongWay)
                {
                    _isWrongWay = true;
                    OnWrongWayChanged?.Invoke(true);
                }
            }
            else
            {
                _wrongWayTimer = 0f;
                if (_isWrongWay)
                {
                    _isWrongWay = false;
                    OnWrongWayChanged?.Invoke(false);
                }
            }
        }

        private void HandleVehicleRespawnRequested(VehicleController vc)
        {
            if (vc == null) return;
            if (trackManager != null && trackManager.WaypointPath != null)
            {
                trackManager.WaypointPath.GetSafeRespawnPose(vc.transform.position, out Vector3 pos, out Quaternion rot);
                vc.RespawnAt(pos, rot, 0.42f);
            }
            else
            {
                vc.RespawnAt(vc.transform.position + Vector3.up * 0.5f, vc.transform.rotation, 0.35f);
            }
        }

        private void HandleGameStateChanged(GameState _, GameState current)
        {
            if (_playerAudio == null) return;
            AudioListener.pause = current == GameState.Paused;
        }

        private void CompleteRace(bool wasEliminated)
        {
            if (_isFinished) return;
            _isFinished = true;
            _isRaceActive = false;

            if (_isWrongWay)
            {
                _isWrongWay = false;
                OnWrongWayChanged?.Invoke(false);
            }

            for (int i = 0; i < _participants.Count; i++)
            {
                _participants[i].Vehicle?.SetControlsEnabled(false);
            }

            UpdateStandings();
            GameManager.Instance?.SetState(GameState.Results);

            int rank = _playerParticipant != null ? _playerParticipant.CurrentRank : _participants.Count;
            int knockdowns = PlayerVehicle != null ? PlayerVehicle.KnockdownCount : 0;
            int stunts = PlayerVehicle != null ? PlayerVehicle.StuntCount : 0;
            float finishTime = _playerParticipant != null && _playerParticipant.FinishTimeSec > 0f
                ? _playerParticipant.FinishTimeSec
                : _raceTimerSec;
            float bestLap = _playerParticipant != null && _playerParticipant.BestLapTimeSec > 0f
                ? _playerParticipant.BestLapTimeSec
                : finishTime;

            RaceRewardSummary rewards = default;
            if (ProgressionManager.Instance != null && !wasEliminated)
            {
                rewards = ProgressionManager.Instance.AwardRaceRewards(
                    _raceInstanceGuid,
                    RaceLaunchContext.Mode,
                    RaceLaunchContext.TrackId,
                    rank,
                    _participants.Count,
                    knockdowns,
                    stunts,
                    RaceLaunchContext.CareerEventId,
                    finishTime,
                    bestLap);
            }

            var report = new RaceCompletionReport
            {
                PlayerRank = rank,
                TotalRacers = _participants.Count,
                FinishTimeSec = finishTime,
                BestLapTimeSec = bestLap,
                Knockdowns = knockdowns,
                Stunts = stunts,
                WasEliminated = wasEliminated,
                Rewards = rewards,
                Standings = new List<RaceParticipant>(_participants)
            };

            OnRaceCompleted?.Invoke(report);
        }
    }
}
