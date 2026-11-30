using NextSpeed.Core;
using UnityEngine;

namespace NextSpeed.VFX
{
    /// <summary>
    /// Manages Nitro Flames/Trails (Normal Amber / Perfect Cyan / Shockwave Magenta),
    /// Drift Tire Smoke, Asphalt Skidmark TrailRenderers, and pooled Impact/Stunt bursts.
    /// </summary>
    public sealed class VehicleVfxController : MonoBehaviour
    {
        private static readonly Color AmberColor = new Color(1.00f, 0.62f, 0.00f, 1f);
        private static readonly Color CyanColor = new Color(0.00f, 0.90f, 1.00f, 1f);
        private static readonly Color MagentaColor = new Color(0.84f, 0.00f, 0.98f, 1f);
        private static readonly Color SmokeColor = new Color(0.82f, 0.85f, 0.90f, 0.45f);
        private static readonly Color SparkColor = new Color(1.00f, 0.72f, 0.25f, 1f);

        private ParticleSystem _nitroExhaustL;
        private ParticleSystem _nitroExhaustR;
        private Light _nitroRearLight;
        private ParticleSystem _driftSmokeL;
        private ParticleSystem _driftSmokeR;
        private TrailRenderer _skidTrailL;
        private TrailRenderer _skidTrailR;
        private VfxPool _burstPool;
        private int _ownerVehicleId;

        private void Awake()
        {
            BuildContinuousEffects();
            var poolRoot = new GameObject("VFX_Pool");
            poolRoot.transform.SetParent(transform, false);
            _burstPool = new VfxPool(poolRoot.transform, 4, SparkColor, 0.28f, 11f, 14);
        }

        private void OnEnable()
        {
            GameEvents.OnVehicleCollision += HandleCollision;
            GameEvents.OnKnockdown += HandleKnockdown;
            GameEvents.OnNitroTierChanged += HandleNitroChanged;
            GameEvents.OnLandingEvaluated += HandleLanding;
        }

        private void OnDisable()
        {
            GameEvents.OnVehicleCollision -= HandleCollision;
            GameEvents.OnKnockdown -= HandleKnockdown;
            GameEvents.OnNitroTierChanged -= HandleNitroChanged;
            GameEvents.OnLandingEvaluated -= HandleLanding;
        }

        public void SetOwnerVehicleId(int vehicleInstanceId)
        {
            _ownerVehicleId = vehicleInstanceId;
        }

        public void UpdateTelemetry(NitroTier nitroTier, bool isDrifting, bool isGrounded)
        {
            bool nitroOn = nitroTier != NitroTier.None;
            Color nitroColor = nitroTier switch
            {
                NitroTier.Perfect => CyanColor,
                NitroTier.Shockwave => MagentaColor,
                _ => AmberColor
            };

            UpdateNitroEmitter(_nitroExhaustL, nitroOn, nitroColor * 2.4f, nitroTier == NitroTier.Shockwave ? 1.55f : 1.05f);
            UpdateNitroEmitter(_nitroExhaustR, nitroOn, nitroColor * 2.4f, nitroTier == NitroTier.Shockwave ? 1.55f : 1.05f);

            if (_nitroRearLight != null)
            {
                _nitroRearLight.color = nitroColor;
                float targetIntensity = nitroTier switch
                {
                    NitroTier.Normal => 4.5f,
                    NitroTier.Perfect => 6.5f,
                    NitroTier.Shockwave => 10.0f,
                    _ => 0f
                };
                _nitroRearLight.intensity = Mathf.Lerp(_nitroRearLight.intensity, targetIntensity, 14f * Time.deltaTime);
                _nitroRearLight.enabled = _nitroRearLight.intensity > 0.05f;
            }

            bool emitSmoke = isGrounded && isDrifting;
            SetEmitterState(_driftSmokeL, emitSmoke);
            SetEmitterState(_driftSmokeR, emitSmoke);

            if (_skidTrailL != null) _skidTrailL.emitting = emitSmoke;
            if (_skidTrailR != null) _skidTrailR.emitting = emitSmoke;
        }

        private void BuildContinuousEffects()
        {
            _nitroExhaustL = CreateEmitter("VFX_Nitro_L", new Vector3(-0.46f, 0.42f, -2.20f), AmberColor * 2.2f, 0.44f, -14f);
            _nitroExhaustR = CreateEmitter("VFX_Nitro_R", new Vector3(0.46f, 0.42f, -2.20f), AmberColor * 2.2f, 0.44f, -14f);

            var lightGo = new GameObject("VFX_NitroLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.56f, -2.38f);
            _nitroRearLight = lightGo.AddComponent<Light>();
            _nitroRearLight.type = LightType.Point;
            _nitroRearLight.range = 8.0f;
            _nitroRearLight.intensity = 0f;
            _nitroRearLight.shadows = LightShadows.None;
            _nitroRearLight.enabled = false;

            _driftSmokeL = CreateEmitter("VFX_DriftSmoke_L", new Vector3(-0.88f, 0.12f, -1.42f), SmokeColor, 0.65f, 1.5f);
            _driftSmokeR = CreateEmitter("VFX_DriftSmoke_R", new Vector3(0.88f, 0.12f, -1.42f), SmokeColor, 0.65f, 1.5f);

            _skidTrailL = CreateSkidTrail("VFX_Skid_L", new Vector3(-0.88f, 0.04f, -1.38f));
            _skidTrailR = CreateSkidTrail("VFX_Skid_R", new Vector3(0.88f, 0.04f, -1.38f));
        }

        private ParticleSystem CreateEmitter(string name, Vector3 localPos, Color color, float size, float speedZ)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            if (speedZ < 0f)
            {
                go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = 0.25f;
            main.startSpeed = Mathf.Abs(speedZ);
            main.startSize = size;
            main.startColor = color;
            main.maxParticles = 40;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 28f;
            emission.enabled = false;

            Renderer rend = ps.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
                if (shader != null)
                {
                    var mat = new Material(shader);
                    mat.color = color;
                    rend.sharedMaterial = mat;
                }
            }

            return ps;
        }

        private TrailRenderer CreateSkidTrail(string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;

            TrailRenderer tr = go.AddComponent<TrailRenderer>();
            tr.time = 2.5f;
            tr.startWidth = 0.24f;
            tr.endWidth = 0.24f;
            tr.minVertexDistance = 0.35f;
            tr.emitting = false;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.startColor = new Color(0.05f, 0.05f, 0.06f, 0.72f);
            tr.endColor = new Color(0.05f, 0.05f, 0.06f, 0f);

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            if (shader != null)
            {
                var mat = new Material(shader);
                mat.color = new Color(0.05f, 0.05f, 0.06f, 0.72f);
                tr.sharedMaterial = mat;
            }

            return tr;
        }

        private static void UpdateNitroEmitter(ParticleSystem ps, bool active, Color color, float sizeScale)
        {
            if (ps == null) return;
            ParticleSystem.MainModule main = ps.main;
            main.startColor = color;
            main.startSize = 0.35f * sizeScale;
            SetEmitterState(ps, active);
        }

        private static void SetEmitterState(ParticleSystem ps, bool active)
        {
            if (ps == null) return;
            ParticleSystem.EmissionModule emission = ps.emission;
            if (emission.enabled != active)
            {
                emission.enabled = active;
                if (active && !ps.isPlaying) ps.Play();
                else if (!active && ps.isPlaying) ps.Stop();
            }
        }

        private void HandleCollision(int vehicleId, float impactSpeed, Vector3 contactPoint)
        {
            if (_ownerVehicleId != 0 && vehicleId != _ownerVehicleId) return;
            if (impactSpeed > 6f) _burstPool?.SpawnBurst(contactPoint, SparkColor);
        }

        private void HandleKnockdown(int attackerId, int victimId, Vector3 impactPoint)
        {
            if (_ownerVehicleId != 0 && attackerId != _ownerVehicleId && victimId != _ownerVehicleId) return;
            _burstPool?.SpawnBurst(impactPoint, MagentaColor);
        }

        private void HandleNitroChanged(int vehicleId, NitroTier tier)
        {
            if (_ownerVehicleId != 0 && vehicleId != _ownerVehicleId) return;
            if (tier == NitroTier.Shockwave)
            {
                _burstPool?.SpawnBurst(transform.position + Vector3.up * 0.5f, MagentaColor);
            }
        }

        private void HandleLanding(int vehicleId, LandingQuality quality)
        {
            if (_ownerVehicleId != 0 && vehicleId != _ownerVehicleId) return;
            if (quality == LandingQuality.Clean)
            {
                _burstPool?.SpawnBurst(transform.position + Vector3.up * 0.2f, CyanColor);
            }
            else if (quality == LandingQuality.Hard)
            {
                _burstPool?.SpawnBurst(transform.position + Vector3.up * 0.2f, SparkColor);
            }
        }
    }
}
