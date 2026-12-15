using UnityEngine;

namespace CW2.Scavenge
{
    /// <summary>
    /// One layer of blizzard snow drifting across the camera view. Builds its own particle system.
    /// Several layers are stacked: fine flakes behind the building, fine and large flakes in front.
    /// Wind speed and density follow <see cref="WindGusts.Strength"/>.
    /// </summary>
    public class SnowFX : MonoBehaviour
    {
        public Material particleMaterial;
        public Camera followCamera;
        public float rate = 70f;
        public float wind = -1.4f;
        public int sortingOrder = 50;
        public Vector2 size = new Vector2(0.025f, 0.07f);
        public Vector2 opacity = new Vector2(0.35f, 0.8f);
        public Vector2 fall = new Vector2(0.6f, 1.2f);
        public float noiseStrength = 0.35f;

        ParticleSystem ps;

        void Awake()
        {
            ps = gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 5f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, opacity.x), new Color(0.9f, 0.93f, 1f, opacity.y));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 3000;
            main.prewarm = true;

            var emission = ps.emission;
            emission.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(40f, 0.5f, 1f);
            shape.rotation = new Vector3(90f, 0f, 0f);

            ApplyWind(1f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = noiseStrength;
            noise.frequency = 0.4f;

            var r = GetComponent<ParticleSystemRenderer>();
            if (particleMaterial != null) r.sharedMaterial = particleMaterial;
            r.sortingOrder = sortingOrder;

            ps.Play();
        }

        void ApplyWind(float s)
        {
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve((wind - 0.4f) * s, (wind + 0.4f) * s);
            vel.y = new ParticleSystem.MinMaxCurve(-fall.y, -fall.x);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var emission = ps.emission;
            emission.rateOverTime = rate * Mathf.Sqrt(s);
        }

        void Update() => ApplyWind(WindGusts.Strength);

        void LateUpdate()
        {
            if (followCamera == null) return;
            var c = followCamera.transform.position;
            transform.position = new Vector3(c.x + 6f, c.y + followCamera.orthographicSize + 1f, 0f);
        }
    }
}
