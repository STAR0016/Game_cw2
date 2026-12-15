using System.Collections.Generic;
using UnityEngine;

namespace CW2.Scavenge
{
    [System.Serializable]
    public class Floor
    {
        public string name;
        public float y;
        public float xMin;
        public float xMax;
    }

    /// <summary>A ladder or staircase joining two floors at a given x.</summary>
    [System.Serializable]
    public class ClimbLink
    {
        public string name;
        public float x;
        public int lowerFloor;
        public int upperFloor;
        public float halfWidth = 0.45f;
        [Tooltip("True if the ladder is already painted in the background, so no sprite is drawn.")]
        public bool painted;
    }

    /// <summary>Walkable layout of one scavenging location, laid over its background painting.</summary>
    public class ScavengeLevel : MonoBehaviour
    {
        public string locationName = "Apartment Block";
        public List<Floor> floors = new List<Floor>();
        public List<ClimbLink> links = new List<ClimbLink>();

        [Header("Spawn / exit")]
        public int spawnFloor;
        public float spawnX;
        public int exitFloor;
        public float exitX;
        public float exitHalfWidth = 0.8f;

        [Header("Outdoors (snow footsteps outside this x range)")]
        public float indoorXMin = -100f;
        public float indoorXMax = 100f;

        [Header("Camera")]
        public Rect cameraBounds = new Rect(-15.36f, -8.64f, 30.72f, 17.28f);

        public Floor GetFloor(int index) => floors[Mathf.Clamp(index, 0, floors.Count - 1)];

        /// <summary>Finds a link the player can take from <paramref name="floor"/> at <paramref name="x"/>.</summary>
        public ClimbLink FindLink(int floor, float x, bool goingUp)
        {
            ClimbLink best = null;
            float bestDist = float.MaxValue;
            foreach (var l in links)
            {
                if (goingUp ? l.lowerFloor != floor : l.upperFloor != floor) continue;
                float d = Mathf.Abs(x - l.x);
                if (d <= l.halfWidth && d < bestDist) { best = l; bestDist = d; }
            }
            return best;
        }

        public bool IsAtExit(int floor, float x) => floor == exitFloor && Mathf.Abs(x - exitX) <= exitHalfWidth;

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 1f, 0.4f, 0.9f);
            foreach (var f in floors)
                Gizmos.DrawLine(new Vector3(f.xMin, f.y), new Vector3(f.xMax, f.y));
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f);
            foreach (var l in links)
            {
                if (l.lowerFloor < 0 || l.upperFloor >= floors.Count) continue;
                float y0 = floors[l.lowerFloor].y, y1 = floors[l.upperFloor].y;
                Gizmos.DrawLine(new Vector3(l.x - l.halfWidth, y0), new Vector3(l.x - l.halfWidth, y1));
                Gizmos.DrawLine(new Vector3(l.x + l.halfWidth, y0), new Vector3(l.x + l.halfWidth, y1));
            }
            if (floors.Count > 0)
            {
                Gizmos.color = new Color(0.3f, 0.7f, 1f, 0.9f);
                float ey = GetFloor(exitFloor).y;
                Gizmos.DrawWireCube(new Vector3(exitX, ey + 0.9f), new Vector3(exitHalfWidth * 2f, 1.8f));
            }
        }
    }
}
