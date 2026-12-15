using UnityEditor;

namespace CW2.Scavenge.EditorTools
{
    /// <summary>One click (or batch mode): character setup, every scene, then the previews.</summary>
    public static class CW2All
    {
        [MenuItem("CW2/Rebuild Everything (character + scenes)")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { UnityEngine.Debug.LogWarning("[CW2] Stop Play mode first, then run this menu again."); return; }
            CharacterSetup.Setup();
            CharacterSetup.Preview();
            UnityEngine.Debug.Log("[CW2All] " + ScavengeSceneBuilder.BuildAll());
            CW2Preview.ExportAll();
            // Leave the map open, so the Game view and Play show where the game starts.
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Scavenge_Map.unity");
        }
    }
}
