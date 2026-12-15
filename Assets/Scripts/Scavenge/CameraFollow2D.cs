using UnityEngine;

namespace CW2.Scavenge
{
    [RequireComponent(typeof(Camera))]
    public class CameraFollow2D : MonoBehaviour
    {
        public Transform target;
        public ScavengeLevel level;
        public Vector2 offset = new Vector2(0f, 1.2f);
        public float smoothTime = 0.25f;

        Camera cam;
        Vector3 velocity;

        void Awake() => cam = GetComponent<Camera>();

        void Start()
        {
            if (target != null) transform.position = Clamp(Desired());
        }

        void LateUpdate()
        {
            if (target == null) return;
            transform.position = Vector3.SmoothDamp(transform.position, Clamp(Desired()), ref velocity, smoothTime);
        }

        Vector3 Desired() => new Vector3(target.position.x + offset.x, target.position.y + offset.y, transform.position.z);

        Vector3 Clamp(Vector3 p)
        {
            if (level == null) return p;
            Rect b = level.cameraBounds;
            float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
            p.x = b.width > halfW * 2f ? Mathf.Clamp(p.x, b.xMin + halfW, b.xMax - halfW) : b.center.x;
            p.y = b.height > halfH * 2f ? Mathf.Clamp(p.y, b.yMin + halfH, b.yMax - halfH) : b.center.y;
            return p;
        }
    }
}
