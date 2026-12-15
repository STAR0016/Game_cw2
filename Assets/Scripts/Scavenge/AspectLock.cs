using UnityEngine;

namespace CW2.Scavenge
{
    /// <summary>
    /// Keeps the game at 16:9 whatever the window shape: black bars at the sides of a very wide
    /// window, or above and below a tall one. The UI follows the same frame (see ViewportFrame).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class AspectLock : MonoBehaviour
    {
        public float aspect = 16f / 9f;

        Camera cam;
        int lastW, lastH;

        void Awake()
        {
            cam = GetComponent<Camera>();
            Apply();
        }

        void Update()
        {
            if (Screen.width != lastW || Screen.height != lastH) Apply();
        }

        void Apply()
        {
            lastW = Screen.width; lastH = Screen.height;
            if (lastW <= 0 || lastH <= 0) return;
            float window = (float)lastW / lastH;
            if (window > aspect)
            {
                float k = aspect / window;
                cam.rect = new Rect((1f - k) / 2f, 0f, k, 1f);
            }
            else
            {
                float k = window / aspect;
                cam.rect = new Rect(0f, (1f - k) / 2f, 1f, k);
            }
        }

        /// <summary>Fits a UI rect (child of a full-screen overlay canvas) to the camera's 16:9 frame.</summary>
        public static void FitUi(RectTransform frame, UnityEngine.UI.CanvasScaler scaler, Camera camera)
        {
            if (frame == null || camera == null) return;
            var r = camera.rect;
            frame.anchorMin = new Vector2(r.xMin, r.yMin);
            frame.anchorMax = new Vector2(r.xMax, r.yMax);
            frame.offsetMin = frame.offsetMax = Vector2.zero;
            // Scale UI by whichever side of the frame fills the window.
            if (scaler != null) scaler.matchWidthOrHeight = r.height >= 0.999f ? 1f : 0f;
        }
    }
}
