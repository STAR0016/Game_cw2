using UnityEngine;

namespace CW2.Scavenge
{
    /// <summary>Follows the camera by a fraction of its movement, so distant layers drift slower.</summary>
    public class ParallaxLayer : MonoBehaviour
    {
        public Transform cameraTransform;
        [Range(0f, 1f)] public float factor = 0.8f;
        Vector3 start, camStart;

        void Start()
        {
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
            start = transform.position;
            if (cameraTransform != null) camStart = cameraTransform.position;
        }

        void LateUpdate()
        {
            if (cameraTransform == null) return;
            Vector3 d = cameraTransform.position - camStart;
            transform.position = new Vector3(start.x + d.x * factor, start.y + d.y * factor, start.z);
        }
    }
}
