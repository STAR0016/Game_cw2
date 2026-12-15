using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CW2.Scavenge
{
    /// <summary>Gentle candle-like flicker around a target intensity that other scripts can change.</summary>
    [RequireComponent(typeof(Light2D))]
    public class LightFlicker : MonoBehaviour
    {
        public float targetIntensity = 0.9f;
        public float flickerAmount = 0.12f;
        public float flickerSpeed = 3f;
        public float fadeSpeed = 3f;

        Light2D light2D;
        float seed;
        float current;

        void Awake()
        {
            light2D = GetComponent<Light2D>();
            seed = Random.value * 100f;
            current = targetIntensity;
        }

        void Update()
        {
            current = Mathf.MoveTowards(current, targetIntensity, fadeSpeed * Time.deltaTime);
            float n = Mathf.PerlinNoise(seed, Time.time * flickerSpeed) - 0.5f;
            light2D.intensity = Mathf.Max(0f, current * (1f + n * 2f * flickerAmount));
        }
    }
}
