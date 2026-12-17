using UnityEngine;

namespace CW2.Scavenge
{
    /// <summary>
    /// Shared wind for the blizzard: a slow drift plus a gust every 9-18 seconds.
    /// Snow, blowing haze and the wind sound all read <see cref="Strength"/> (1 = calm, ~2.2 = gust).
    /// </summary>
    public class WindGusts : MonoBehaviour
    {
        public static float Strength = 1f;

        public float minGap = 9f, maxGap = 18f;
        public float gustPeak = 2.2f;
        public float gustLength = 4.5f;

        float nextGust, gustTime = -1f, peak;

        void Start() => nextGust = Time.time + Random.Range(3f, 7f);

        void Update()
        {
            float target = 1f + 0.18f * Mathf.PerlinNoise(Time.time * 0.25f, 0.5f);
            if (gustTime < 0f && Time.time >= nextGust)
            {
                gustTime = 0f;
                peak = Random.Range(gustPeak * 0.7f, gustPeak);
            }
            if (gustTime >= 0f)
            {
                gustTime += Time.deltaTime;
                float k = Mathf.Clamp01(gustTime / gustLength);
                target += (peak - 1f) * Mathf.Sin(k * Mathf.PI);
                if (k >= 1f) { gustTime = -1f; nextGust = Time.time + Random.Range(minGap, maxGap); }
            }
            Strength = Mathf.Lerp(Strength, target, Time.deltaTime * 3f);
        }

        void OnDestroy() => Strength = 1f;
    }
}
