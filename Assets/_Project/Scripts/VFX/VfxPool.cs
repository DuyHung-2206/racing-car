using System.Collections.Generic;
using UnityEngine;

namespace NextSpeed.VFX
{
    /// <summary>
    /// Lightweight object pool for burst ParticleSystems (Sparks, Shockwave Ring, Landing Dust).
    /// </summary>
    public sealed class VfxPool
    {
        private readonly Queue<ParticleSystem> _pool = new Queue<ParticleSystem>();
        private readonly Color _defaultColor;
        private readonly float _startSize;
        private readonly float _startSpeed;
        private readonly int _burstCount;
        private readonly Transform _poolParent;

        public VfxPool(Transform parent, int prewarmCount, Color color, float startSize, float startSpeed, int burstCount)
        {
            _poolParent = parent;
            _defaultColor = color;
            _startSize = startSize;
            _startSpeed = startSpeed;
            _burstCount = burstCount;

            for (int i = 0; i < prewarmCount; i++)
            {
                ParticleSystem ps = CreateParticleInstance(i);
                ps.gameObject.SetActive(false);
                _pool.Enqueue(ps);
            }
        }

        public void SpawnBurst(Vector3 worldPos, Color? overrideColor = null)
        {
            ParticleSystem ps = _pool.Count > 0 ? _pool.Dequeue() : CreateParticleInstance(_pool.Count);
            ps.transform.position = worldPos;

            ParticleSystem.MainModule main = ps.main;
            main.startColor = overrideColor ?? _defaultColor;

            ps.gameObject.SetActive(true);
            ps.Clear();
            ps.Emit(_burstCount);
            _pool.Enqueue(ps);
        }

        private ParticleSystem CreateParticleInstance(int index)
        {
            var go = new GameObject($"PooledVFX_{index}");
            go.transform.SetParent(_poolParent, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = 0.45f;
            main.startSpeed = _startSpeed;
            main.startSize = _startSize;
            main.startColor = _defaultColor;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.35f;

            Renderer rend = ps.GetComponent<Renderer>();
            if (rend != null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
                if (shader != null)
                {
                    var mat = new Material(shader);
                    mat.color = _defaultColor;
                    rend.sharedMaterial = mat;
                }
            }

            return ps;
        }
    }
}
