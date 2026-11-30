using NextSpeed.Core;
using UnityEngine;

namespace NextSpeed.Audio
{
    /// <summary>
    /// Plays adaptive background music respecting AudioManager volumes and subtle Shockwave ducking.
    /// </summary>
    public sealed class RaceMusicController : MonoBehaviour
    {
        private AudioSource _musicSource;
        private float _duckTimer;

        private void Awake()
        {
            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.clip = ProceduralAudioBank.MusicLoop;
            _musicSource.loop = true;
            _musicSource.playOnAwake = true;
            _musicSource.spatialBlend = 0f;
            _musicSource.volume = 0.25f;
            _musicSource.Play();
        }

        private void OnEnable()
        {
            GameEvents.OnNitroTierChanged += HandleNitro;
            GameEvents.OnKnockdown += HandleKnockdown;
        }

        private void OnDisable()
        {
            GameEvents.OnNitroTierChanged -= HandleNitro;
            GameEvents.OnKnockdown -= HandleKnockdown;
        }

        private void Update()
        {
            if (_musicSource == null) return;

            float musicVol = AudioManager.Instance != null ? AudioManager.Instance.MusicVolume : 0.70f;
            bool inRace = GameManager.Instance != null &&
                          (GameManager.Instance.CurrentState == GameState.Racing ||
                           GameManager.Instance.CurrentState == GameState.Countdown);

            float baseTarget = (inRace ? 0.38f : 0.22f) * musicVol;
            if (_duckTimer > 0f)
            {
                _duckTimer -= Time.unscaledDeltaTime;
                baseTarget *= 0.55f;
            }

            _musicSource.volume = Mathf.Lerp(_musicSource.volume, baseTarget, 6f * Time.unscaledDeltaTime);
        }

        private void HandleNitro(int _, NitroTier tier)
        {
            if (tier == NitroTier.Shockwave) _duckTimer = 0.45f;
        }

        private void HandleKnockdown(int _, int __, Vector3 ___)
        {
            _duckTimer = 0.35f;
        }
    }
}
