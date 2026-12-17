using UnityEngine;

namespace CW2.Scavenge
{
    /// <summary>
    /// A band of wind-blown snow haze: a generated streaky texture, tiled and scrolled sideways
    /// with the wind. Anchored in world space so it does not slide with the camera.
    /// </summary>
    public class BlizzardFog : MonoBehaviour
    {
        public Camera followCamera;
        public float worldY;
        public float height = 4f;
        [Range(0f, 1f)] public float alpha = 0.3f;
        public float speed = 1.2f;
        [Range(0f, 1f)] public float parallax = 0f;
        public int sortingOrder = -110;
        public int seed = 1;
        public Color tint = new Color(0.88f, 0.91f, 0.97f);

        SpriteRenderer sr;
        float tileWidth, scroll, baseAlpha;

        void Awake()
        {
            const int w = 512, h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            float sx = seed * 37.1f, sy = seed * 11.7f;
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                float band = Mathf.Sin(v * Mathf.PI);               // soft top and bottom
                band *= band;
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    // two noise samples cross-faded so the texture tiles left to right
                    float a = Streaks(u * 6f + sx, v * 9f + sy);
                    float b = Streaks((u - 1f) * 6f + sx, v * 9f + sy);
                    float n = Mathf.Lerp(a, b, u);
                    float val = Mathf.Clamp01((n - 0.38f) * 2.2f) * band;
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(val * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();

            float ppu = h / height;
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
            tileWidth = w / ppu;

            sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.sortingOrder = sortingOrder;
            baseAlpha = alpha;
            sr.color = new Color(tint.r, tint.g, tint.b, alpha);
            scroll = Random.Range(0f, tileWidth);
        }

        static float Streaks(float x, float y)
        {
            // long horizontal wisps: low frequency along x, higher along y
            float n = Mathf.PerlinNoise(x * 0.6f, y * 0.35f) * 0.6f + Mathf.PerlinNoise(x * 1.7f + 13f, y * 0.9f + 7f) * 0.4f;
            return n;
        }

        void LateUpdate()
        {
            if (followCamera == null) return;
            float s = WindGusts.Strength;
            scroll += speed * s * Time.deltaTime;
            float halfW = followCamera.orthographicSize * followCamera.aspect;
            sr.size = new Vector2(halfW * 2f + tileWidth * 2f, height);

            float camX = followCamera.transform.position.x;
            float origin = -scroll + camX * parallax;                 // world-locked phase, drifting with the wind
            float x = origin + tileWidth * Mathf.Round((camX - origin) / tileWidth);
            transform.position = new Vector3(x, worldY, 0f);
            var c = sr.color;
            c.a = Mathf.Clamp01(baseAlpha * Mathf.Lerp(1f, 1.6f, (s - 1f) / 1.2f));
            sr.color = c;
        }
    }
}
