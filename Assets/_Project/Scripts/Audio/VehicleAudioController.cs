using NextSpeed.Core;
using UnityEngine;

namespace NextSpeed.Audio
{
    /// <summary>
    /// Handles continuous vehicle audio layers (Engine RPM, Tire Skid, Nitro Thrust)
    /// and one-shot collision/stunt SFX via GameEvents. Decoupled from VehiclePhysics.
    /// </summary>
    public sealed class VehicleAudioController : MonoBehaviour
    {
        private AudioSource _engineSource;
        private AudioSource _skidSource;
        private AudioSource _nitroSource;
        private AudioSource _sfxOneShotSource;
        private int _ownerVehicleId;

        private void Awake()
        {
            _engineSource = CreateLoopSource("Audio_Engine", ProceduralAudioBank.EngineLoop, 0.30f);
            _skidSource = CreateLoopSource("Audio_Skid", ProceduralAudioBank.TireSkidLoop, 0f);
            _nitroSource = CreateLoopSource("Audio_Nitro", ProceduralAudioBank.NitroLoop, 0f);

            var oneShotGo = new GameObject("Audio_VehicleOneShot");
            oneShotGo.transform.SetParent(transform, false);
            _sfxOneShotSource = oneShotGo.AddComponent<AudioSource>();
            _sfxOneShotSource.playOnAwake = false;
            _sfxOneShotSource.spatialBlend = 0f;
        }

        private void OnEnable()
        {
            GameEvents.OnNitroTierChanged += HandleNitroTierChanged;
            GameEvents.OnVehicleCollision += HandleCollision;
            GameEvents.OnKnockdown += HandleKnockdown;
            GameEvents.OnLandingEvaluated += HandleLanding;
        }

        private void OnDisable()
        {
            GameEvents.OnNitroTierChanged -= HandleNitroTierChanged;
            GameEvents.OnVehicleCollision -= HandleCollision;
            GameEvents.OnKnockdown -= HandleKnockdown;
            GameEvents.OnLandingEvaluated -= HandleLanding;
        }

        public void SetOwnerVehicleId(int vehicleInstanceId)
        {
            _ownerVehicleId = vehicleInstanceId;
        }

        public void UpdateTelemetry(float speedRatio, bool isBraking, bool isDrifting, NitroTier nitroTier, bool isGrounded)
        {
            float sfxScale = AudioManager.Instance != null ? AudioManager.Instance.SfxVolume : 0.9f;

            if (_engineSource != null)
            {
                float nitroPitch = nitroTier != NitroTier.None ? 0.25f : 0f;
                float targetPitch = Mathf.Lerp(0.72f, 2.10f, Mathf.Clamp01(speedRatio)) + nitroPitch;
                _engineSource.pitch = Mathf.Lerp(_engineSource.pitch, targetPitch, 10f * Time.deltaTime);
                _engineSource.volume = Mathf.Lerp(0.18f, 0.42f, speedRatio) * sfxScale;
            }

            if (_skidSource != null)
            {
                bool shouldSkid = isGrounded && (isDrifting || (isBraking && speedRatio > 0.25f));
                float targetSkidVol = shouldSkid ? (isDrifting ? 0.34f : 0.20f) * sfxScale : 0f;
                _skidSource.volume = Mathf.Lerp(_skidSource.volume, targetSkidVol, 12f * Time.deltaTime);
                _skidSource.pitch = Mathf.Lerp(0.9f, 1.25f, speedRatio);
            }

            if (_nitroSource != null)
            {
                float targetNitroVol = nitroTier switch
                {
                    NitroTier.Normal => 0.34f * sfxScale,
                    NitroTier.Perfect => 0.44f * sfxScale,
                    NitroTier.Shockwave => 0.56f * sfxScale,
                    _ => 0f
                };
                _nitroSource.volume = Mathf.Lerp(_nitroSource.volume, targetNitroVol, 14f * Time.deltaTime);
                _nitroSource.pitch = nitroTier == NitroTier.Shockwave ? 1.35f : (nitroTier == NitroTier.Perfect ? 1.18f : 1.0f);
            }
        }

        public void PlayCountdownTone(bool isGo)
        {
            if (_sfxOneShotSource == null) return;
            float sfxScale = AudioManager.Instance != null ? AudioManager.Instance.SfxVolume : 0.9f;
            _sfxOneShotSource.PlayOneShot(isGo ? ProceduralAudioBank.CountdownGo : ProceduralAudioBank.CountdownBeep, 0.55f * sfxScale);
        }

        private AudioSource CreateLoopSource(string childName, AudioClip clip, float startVolume)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            AudioSource src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = true;
            src.spatialBlend = 0f;
            src.volume = startVolume;
            src.Play();
            return src;
        }

        private void HandleNitroTierChanged(int vehicleId, NitroTier tier)
        {
            if (_ownerVehicleId != 0 && vehicleId != _ownerVehicleId) return;
            if (tier == NitroTier.Shockwave && _sfxOneShotSource != null)
            {
                float sfxScale = AudioManager.Instance != null ? AudioManager.Instance.SfxVolume : 0.9f;
                _sfxOneShotSource.PlayOneShot(ProceduralAudioBank.ShockwaveBoom, 0.70f * sfxScale);
            }
        }

        private void HandleCollision(int vehicleId, float impactSpeed, Vector3 _)
        {
            if (_ownerVehicleId != 0 && vehicleId != _ownerVehicleId) return;
            if (_sfxOneShotSource == null || impactSpeed < 5f) return;
            float sfxScale = AudioManager.Instance != null ? AudioManager.Instance.SfxVolume : 0.9f;
            float vol = Mathf.Clamp01(impactSpeed / 35f) * 0.55f * sfxScale;
            _sfxOneShotSource.PlayOneShot(ProceduralAudioBank.CollisionCrunch, vol);
        }

        private void HandleKnockdown(int attackerId, int victimId, Vector3 _)
        {
            if (_ownerVehicleId != 0 && attackerId != _ownerVehicleId && victimId != _ownerVehicleId) return;
            if (_sfxOneShotSource == null) return;
            float sfxScale = AudioManager.Instance != null ? AudioManager.Instance.SfxVolume : 0.9f;
            _sfxOneShotSource.PlayOneShot(ProceduralAudioBank.ShockwaveBoom, 0.65f * sfxScale);
        }

        private void HandleLanding(int vehicleId, LandingQuality quality)
        {
            if (_ownerVehicleId != 0 && vehicleId != _ownerVehicleId) return;
            if (_sfxOneShotSource == null) return;
            float sfxScale = AudioManager.Instance != null ? AudioManager.Instance.SfxVolume : 0.9f;
            _sfxOneShotSource.PlayOneShot(ProceduralAudioBank.LandingThump, (quality == LandingQuality.Hard ? 0.65f : 0.35f) * sfxScale);
        }
    }
}
