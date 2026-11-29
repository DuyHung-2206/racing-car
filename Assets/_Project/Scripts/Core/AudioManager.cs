using System;
using UnityEngine;

namespace NextSpeed.Core
{
    /// <summary>
    /// Manages master, music, and SFX volume levels. Vehicle audio is deferred to later plans.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour, ICoreSystem
    {
        private const string LogCategory = "AudioManager";

        public static AudioManager Instance { get; private set; }

        [Header("Optional Channels")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        public bool IsInitialized { get; private set; }
        public float MasterVolume { get; private set; } = 0.85f;
        public float MusicVolume { get; private set; } = 0.70f;
        public float SfxVolume { get; private set; } = 0.90f;

        public float EffectiveMusicVolume => MasterVolume * MusicVolume;
        public float EffectiveSfxVolume => MasterVolume * SfxVolume;

        public event Action<float, float, float> OnVolumeChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (GameSettings.Instance != null)
            {
                GameSettings.Instance.OnSettingsChanged -= HandleSettingsChanged;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void Initialize()
        {
            if (IsInitialized)
            {
                return;
            }

            if (Instance != null && Instance != this)
            {
                return;
            }

            Instance = this;

            if (GameSettings.Instance != null)
            {
                GameSettings.Instance.OnSettingsChanged -= HandleSettingsChanged;
                GameSettings.Instance.OnSettingsChanged += HandleSettingsChanged;
                ApplyFromSettings(GameSettings.Instance.Current);
            }
            else
            {
                ApplyVolumes(MasterVolume, MusicVolume, SfxVolume);
            }

            IsInitialized = true;
            DebugLogger.Log(LogCategory, $"Initialized (Master={MasterVolume:F2}, Music={MusicVolume:F2}, SFX={SfxVolume:F2}).", this);
        }

        public void SetMasterVolume(float volume)
        {
            ApplyVolumes(volume, MusicVolume, SfxVolume);
        }

        public void SetMusicVolume(float volume)
        {
            ApplyVolumes(MasterVolume, volume, SfxVolume);
        }

        public void SetSfxVolume(float volume)
        {
            ApplyVolumes(MasterVolume, MusicVolume, volume);
        }

        public void ApplyVolumes(float master, float music, float sfx)
        {
            MasterVolume = Mathf.Clamp01(master);
            MusicVolume = Mathf.Clamp01(music);
            SfxVolume = Mathf.Clamp01(sfx);

            AudioListener.volume = MasterVolume;

            if (musicSource != null)
            {
                musicSource.volume = MusicVolume;
            }

            if (sfxSource != null)
            {
                sfxSource.volume = SfxVolume;
            }

            OnVolumeChanged?.Invoke(MasterVolume, MusicVolume, SfxVolume);
        }

        private void HandleSettingsChanged(GameSettingsData data)
        {
            ApplyFromSettings(data);
        }

        private void ApplyFromSettings(GameSettingsData data)
        {
            ApplyVolumes(data.masterVolume, data.musicVolume, data.sfxVolume);
        }
    }
}
