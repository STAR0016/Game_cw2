using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CW2.Scavenge.EditorTools
{
    /// <summary>
    /// Renders each scavenging scene from a camera that sees the whole building, and writes the walkable
    /// layout (floors, ladders, containers, spawn/exit) next to it as JSON, so the layout can be checked
    /// against the painting without pressing Play. Menu: CW2 / Export Scene Previews. Output: Logs/previews.
    /// </summary>
    public static class CW2Preview
    {
        static readonly string[] Scenes = { "Scavenge_Apartment", "Scavenge_Store", "Scavenge_Clinic", "Scavenge_School", "Scavenge_Hospital" };

        [MenuItem("CW2/Export Scene Previews")]
        public static void ExportAll()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[CW2] Stop Play mode first, then run this menu again."); return; }
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/previews"));
            Directory.CreateDirectory(outDir);
            foreach (var name in Scenes)
            {
                EditorSceneManager.OpenScene($"Assets/Scenes/{name}.unity", OpenSceneMode.Single);
                var level = Object.FindAnyObjectByType<ScavengeLevel>();
                var bg = GameObject.Find("Background")?.GetComponent<SpriteRenderer>();
                if (level == null || bg == null) { Debug.LogWarning($"[CW2Preview] skip {name}"); continue; }
                var b = bg.bounds;

                var camGo = new GameObject("PreviewCam");
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = b.extents.y;
                cam.aspect = 16f / 9f;
                cam.transform.position = new Vector3(b.center.x, b.center.y, -10f);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                var rt = new RenderTexture(1920, 1080, 24);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
                Object.DestroyImmediate(camGo);

                var sb = new StringBuilder();
                sb.Append("{\"camera\":{\"cx\":").Append(F(b.center.x)).Append(",\"cy\":").Append(F(b.center.y))
                  .Append(",\"halfH\":").Append(F(b.extents.y)).Append("},\"floors\":[");
                for (int i = 0; i < level.floors.Count; i++)
                {
                    var f = level.floors[i];
                    if (i > 0) sb.Append(',');
                    sb.Append("{\"y\":").Append(F(f.y)).Append(",\"xMin\":").Append(F(f.xMin)).Append(",\"xMax\":").Append(F(f.xMax)).Append('}');
                }
                sb.Append("],\"links\":[");
                for (int i = 0; i < level.links.Count; i++)
                {
                    var l = level.links[i];
                    if (i > 0) sb.Append(',');
                    sb.Append("{\"x\":").Append(F(l.x)).Append(",\"lo\":").Append(l.lowerFloor).Append(",\"hi\":").Append(l.upperFloor).Append('}');
                }
                sb.Append("],\"containers\":[");
                var cs = Object.FindObjectsByType<LootContainer>();
                for (int i = 0; i < cs.Length; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append("{\"name\":\"").Append(cs[i].displayName.Replace("\"", "'")).Append("\",\"x\":").Append(F(cs[i].transform.position.x))
                      .Append(",\"y\":").Append(F(cs[i].transform.position.y)).Append('}');
                }
                sb.Append("],\"spawnX\":").Append(F(level.spawnX)).Append(",\"exitX\":").Append(F(level.exitX)).Append('}');
                File.WriteAllText(Path.Combine(outDir, name + ".json"), sb.ToString());
                Debug.Log($"[CW2Preview] wrote {name}");
            }
        }

        static string F(float v) => v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
    }
}
