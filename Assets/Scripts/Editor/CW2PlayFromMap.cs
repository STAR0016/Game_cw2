using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CW2.Scavenge.EditorTools
{
    /// <summary>
    /// Pressing Play always starts the game from the night map (Build Settings scene 0), whichever
    /// scene is open in the editor. Toggle: CW2 / Play From Map (on by default).
    /// </summary>
    [InitializeOnLoad]
    public static class CW2PlayFromMap
    {
        const string Key = "CW2_PlayFromMap";
        const string Menu = "CW2/Play From Map";
        const string MapScene = "Assets/Scenes/Scavenge_Map.unity";

        static CW2PlayFromMap() { EditorApplication.delayCall += Apply; }

        static bool On => EditorPrefs.GetBool(Key, true);

        static void Apply()
        {
            Menu_SetChecked();
            EditorSceneManager.playModeStartScene = On ? AssetDatabase.LoadAssetAtPath<SceneAsset>(MapScene) : null;
        }

        [MenuItem(Menu)]
        static void Toggle()
        {
            EditorPrefs.SetBool(Key, !On);
            Apply();
            Debug.Log(On ? "[CW2] Play now starts from the map." : "[CW2] Play now starts from the open scene.");
        }

        static void Menu_SetChecked() => UnityEditor.Menu.SetChecked(Menu, On);
    }
}
