using NextSpeed.Core;
using NextSpeed.Vehicle.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NextSpeed.CameraSystem
{
    /// <summary>
    /// Dynamically drives URP post-processing (Bloom, Chromatic Aberration, Motion Blur, Vignette)
    /// based on speed and Nitro tier, plus Asphalt 9-style brief slow-motion Knockdown punch.
    /// </summary>
    public sealed class AsphaltPostProcessController : MonoBehaviour
    {
        private static readonly Color DefaultVignette = new Color(0.02f, 0.03f, 0.08f, 1f);
        private static readonly Color ShockwaveVignette = new Color(0.28f, 0.02f, 0.36f, 1f);

        [SerializeField] private Volume postVolume;

        private VehicleController _targetVehicle;
        private VolumeProfile _runtimeProfile;
        private Bloom _bloom;
        private ChromaticAberration _chromatic;
        private Vignette _vignette;
        private MotionBlur _motionBlur;

        private float _hitStopTimer;
        private bool _hitStopActive;

        private void Awake()
        {
            if (postVolume == null)
            {
                postVolume = GetComponent<Volume>();
            }

            BindRuntimeProfile();
        }

        private void OnEnable()
        {
            GameEvents.OnKnockdown += HandleKnockdown;
        }

        private void OnDisable()
        {
            GameEvents.OnKnockdown -= HandleKnockdown;
            RestoreTimeScaleIfHitStop();
        }

        private void OnDestroy()
        {
            RestoreTimeScaleIfHitStop();
            if (_runtimeProfile != null)
            {
                Destroy(_runtimeProfile);
                _runtimeProfile = null;
            }
        }

        public void Configure(Volume vol)
        {
            postVolume = vol;
            BindRuntimeProfile();
        }

        public void SetTarget(VehicleController vehicle)
        {
            _targetVehicle = vehicle;
        }

        private void BindRuntimeProfile()
        {
            if (postVolume == null || postVolume.sharedProfile == null)
            {
                return;
            }

            if (_runtimeProfile == null)
            {
                _runtimeProfile = Instantiate(postVolume.sharedProfile);
                postVolume.profile = _runtimeProfile;
            }

            _runtimeProfile.TryGet(out _bloom);
            _runtimeProfile.TryGet(out _chromatic);
            _runtimeProfile.TryGet(out _vignette);
            _runtimeProfile.TryGet(out _motionBlur);
        }

        private void Update()
        {
            float unscaledDt = Time.unscaledDeltaTime;

            // Handle Asphalt 9-style brief Knockdown impact hit-stop without overriding Pause
            if (_hitStopActive)
            {
                if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused)
                {
                    _hitStopActive = false;
                    _hitStopTimer = 0f;
                }
                else
                {
                    _hitStopTimer -= unscaledDt;
                    if (_hitStopTimer <= 0f)
                    {
                        RestoreTimeScaleIfHitStop();
                    }
                    else
                    {
                        Time.timeScale = Mathf.Lerp(0.38f, 1.0f, 1f - (_hitStopTimer / 0.16f));
                    }
                }
            }

            if (_targetVehicle == null || _runtimeProfile == null)
            {
                return;
            }

            float speedKmh = Mathf.Abs(_targetVehicle.ForwardSpeedKmh);
            float maxBase = _targetVehicle.Stats != null ? _targetVehicle.Stats.BaseMaxSpeedKmh : 240f;
            float speedRatio = Mathf.Clamp01(speedKmh / Mathf.Max(120f, maxBase));
            NitroTier nitroTier = _targetVehicle.Nitro != null ? _targetVehicle.Nitro.ActiveTier : NitroTier.None;

            float targetBloom = 0.95f + speedRatio * 0.25f;
            float targetChromatic = speedRatio * 0.16f;
            float targetVignette = 0.20f + speedRatio * 0.08f;
            Color targetVigColor = DefaultVignette;

            if (nitroTier == NitroTier.Normal)
            {
                targetBloom = 1.25f;
                targetChromatic = Mathf.Max(targetChromatic, 0.22f);
            }
            else if (nitroTier == NitroTier.Perfect)
            {
                targetBloom = 1.45f;
                targetChromatic = Mathf.Max(targetChromatic, 0.34f);
                targetVignette = 0.30f;
            }
            else if (nitroTier == NitroTier.Shockwave)
            {
                targetBloom = 1.85f;
                targetChromatic = 0.55f;
                targetVignette = 0.38f;
                targetVigColor = ShockwaveVignette;
            }

            float targetBlur = Mathf.Clamp01((speedKmh - 140f) / 180f) * 0.32f;
            if (nitroTier == NitroTier.Shockwave) targetBlur = 0.42f;

            float lerpSpeed = 8f * unscaledDt;
            if (_bloom != null)
            {
                _bloom.intensity.value = Mathf.Lerp(_bloom.intensity.value, targetBloom, lerpSpeed);
            }

            if (_chromatic != null)
            {
                _chromatic.intensity.value = Mathf.Lerp(_chromatic.intensity.value, targetChromatic, lerpSpeed);
            }

            if (_vignette != null)
            {
                _vignette.intensity.value = Mathf.Lerp(_vignette.intensity.value, targetVignette, lerpSpeed);
                _vignette.color.value = Color.Lerp(_vignette.color.value, targetVigColor, lerpSpeed);
            }

            if (_motionBlur != null)
            {
                _motionBlur.intensity.value = Mathf.Lerp(_motionBlur.intensity.value, targetBlur, lerpSpeed);
            }
        }

        private void HandleKnockdown(int attackerId, int victimId, Vector3 _)
        {
            if (_targetVehicle == null || _targetVehicle.GetEntityId().GetHashCode() != attackerId)
            {
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused)
            {
                return;
            }

            _hitStopActive = true;
            _hitStopTimer = 0.16f;
            Time.timeScale = 0.38f;
        }

        private void RestoreTimeScaleIfHitStop()
        {
            if (!_hitStopActive)
            {
                return;
            }

            _hitStopActive = false;
            _hitStopTimer = 0f;
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Paused)
            {
                Time.timeScale = 1f;
            }
        }
    }
}
