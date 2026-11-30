using UnityEngine;

namespace NextSpeed.Audio
{
    /// <summary>
    /// Generates clean procedural AudioClips at runtime so NEXT SPEED has full,
    /// royalty-free synthesized audio feedback even before external studio WAVs are imported.
    /// </summary>
    public static class ProceduralAudioBank
    {
        private const int SampleRate = 22050;

        private static AudioClip _engineLoop;
        private static AudioClip _tireSkidLoop;
        private static AudioClip _nitroLoop;
        private static AudioClip _shockwaveBoom;
        private static AudioClip _collisionCrunch;
        private static AudioClip _landingThump;
        private static AudioClip _countdownBeep;
        private static AudioClip _countdownGo;
        private static AudioClip _uiClick;
        private static AudioClip _musicLoop;

        public static AudioClip EngineLoop => _engineLoop ??= BuildEngineLoop();
        public static AudioClip TireSkidLoop => _tireSkidLoop ??= BuildSkidLoop();
        public static AudioClip NitroLoop => _nitroLoop ??= BuildNitroLoop();
        public static AudioClip ShockwaveBoom => _shockwaveBoom ??= BuildShockwaveBoom();
        public static AudioClip CollisionCrunch => _collisionCrunch ??= BuildCollisionCrunch();
        public static AudioClip LandingThump => _landingThump ??= BuildLandingThump();
        public static AudioClip CountdownBeep => _countdownBeep ??= BuildTone(660f, 0.16f, 0.45f);
        public static AudioClip CountdownGo => _countdownGo ??= BuildTone(990f, 0.34f, 0.60f);
        public static AudioClip UiClick => _uiClick ??= BuildTone(1200f, 0.06f, 0.30f);
        public static AudioClip MusicLoop => _musicLoop ??= BuildSynthwaveLoop();

        private static AudioClip BuildEngineLoop()
        {
            int samples = SampleRate; // 1.0s seamless loop
            float[] data = new float[samples];
            const float baseFreq = 65f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float s = Mathf.Sin(2f * Mathf.PI * baseFreq * t) * 0.45f
                        + Mathf.Sin(2f * Mathf.PI * (baseFreq * 2f) * t) * 0.30f
                        + Mathf.Sin(2f * Mathf.PI * (baseFreq * 3f) * t) * 0.15f
                        + Mathf.Sin(2f * Mathf.PI * (baseFreq * 4f) * t) * 0.08f;
                data[i] = Mathf.Clamp(s, -0.9f, 0.9f);
            }

            AudioClip clip = AudioClip.Create("ENG_Procedural_Loop", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildSkidLoop()
        {
            int samples = SampleRate;
            float[] data = new float[samples];
            var rng = new System.Random(42);
            float lp = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.7f + noise * 0.3f;
                float squeal = Mathf.Sin(2f * Mathf.PI * 1050f * t) * 0.22f;
                data[i] = Mathf.Clamp((lp * 0.45f + squeal) * 0.6f, -0.85f, 0.85f);
            }

            AudioClip clip = AudioClip.Create("SFX_TireSkid_Loop", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildNitroLoop()
        {
            int samples = SampleRate;
            float[] data = new float[samples];
            var rng = new System.Random(101);
            float lp = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.85f + noise * 0.15f;
                float turbine = Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.25f;
                data[i] = Mathf.Clamp(lp * 0.7f + turbine, -0.9f, 0.9f);
            }

            AudioClip clip = AudioClip.Create("SFX_Nitro_Loop", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildShockwaveBoom()
        {
            int samples = Mathf.RoundToInt(SampleRate * 0.55f);
            float[] data = new float[samples];
            var rng = new System.Random(777);
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 6.5f);
                float freq = Mathf.Lerp(150f, 38f, t / 0.55f);
                float sub = Mathf.Sin(2f * Mathf.PI * freq * t);
                float crack = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 18f);
                data[i] = Mathf.Clamp((sub * 0.75f + crack * 0.4f) * env, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("SFX_Shockwave_Boom", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildCollisionCrunch()
        {
            int samples = Mathf.RoundToInt(SampleRate * 0.28f);
            float[] data = new float[samples];
            var rng = new System.Random(303);
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 12f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float thud = Mathf.Sin(2f * Mathf.PI * 95f * t);
                data[i] = Mathf.Clamp((noise * 0.65f + thud * 0.5f) * env, -0.9f, 0.9f);
            }

            AudioClip clip = AudioClip.Create("SFX_Collision_Crunch", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildLandingThump()
        {
            int samples = Mathf.RoundToInt(SampleRate * 0.18f);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 18f);
                float freq = Mathf.Lerp(120f, 48f, t / 0.18f);
                data[i] = Mathf.Clamp(Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.8f, -0.9f, 0.9f);
            }

            AudioClip clip = AudioClip.Create("SFX_Landing_Thump", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildTone(float hz, float duration, float gain)
        {
            int samples = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float env = 1f - (t / duration);
                data[i] = Mathf.Sin(2f * Mathf.PI * hz * t) * env * gain;
            }

            AudioClip clip = AudioClip.Create($"SFX_Tone_{hz}", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildSynthwaveLoop()
        {
            const float beatSec = 0.5f; // 120 BPM
            const int beats = 8; // 4.0s seamless loop
            int samples = Mathf.RoundToInt(SampleRate * beatSec * beats);
            float[] data = new float[samples];
            float[] bassNotes = { 55f, 55f, 65.41f, 73.42f, 55f, 55f, 82.41f, 73.42f };

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                int beatIdx = Mathf.Min(beats - 1, Mathf.FloorToInt(t / beatSec));
                float beatT = t - beatIdx * beatSec;

                float kickEnv = Mathf.Exp(-beatT * 14f);
                float kickFreq = Mathf.Lerp(110f, 45f, Mathf.Clamp01(beatT * 6f));
                float kick = Mathf.Sin(2f * Mathf.PI * kickFreq * beatT) * kickEnv * 0.40f;

                float bassEnv = Mathf.Clamp01(1f - beatT * 1.4f);
                float bassFreq = bassNotes[beatIdx];
                float bass = (Mathf.Sin(2f * Mathf.PI * bassFreq * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * bassFreq * 2f * t)) * bassEnv * 0.22f;

                float arpFreq = bassNotes[beatIdx] * ((Mathf.FloorToInt(beatT * 4f) % 2 == 0) ? 4f : 6f);
                float arp = Mathf.Sin(2f * Mathf.PI * arpFreq * t) * 0.08f;

                data[i] = Mathf.Clamp(kick + bass + arp, -0.7f, 0.7f);
            }

            AudioClip clip = AudioClip.Create("MUS_Race_Synthwave_Loop", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
