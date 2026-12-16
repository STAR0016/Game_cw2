using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CW2.Scavenge.EditorTools
{
    /// <summary>
    /// One-click Windows build of the scavenging demo.
    /// Menu: CW2 / Build Windows Demo, or from the command line with -executeMethod and -buildOutput.
    /// </summary>
    public static class CW2Build
    {
        static readonly string[] Scenes =
        {
            "Assets/Scenes/Shelter.unity",            // first scene = the game starts in the shelter
            "Assets/Scenes/Scavenge_Map.unity",
            "Assets/Scenes/Scavenge_Apartment.unity",
            "Assets/Scenes/Scavenge_Store.unity",
            "Assets/Scenes/Scavenge_Clinic.unity",
            "Assets/Scenes/Scavenge_School.unity",
            "Assets/Scenes/Scavenge_Hospital.unity",
        };

        [MenuItem("CW2/Build Windows Demo")]
        public static void BuildFromMenu() => Build("Builds/CW2_Scavenging_Demo/CW2_Scavenging_Demo.exe");

        /// <summary>Entry point for batch mode: reads -buildOutput &lt;path to .exe&gt;.</summary>
        public static void BuildFromCommandLine()
        {
            string output = "Builds/CW2_Scavenging_Demo/CW2_Scavenging_Demo.exe";
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-buildOutput") output = args[i + 1];
            var report = Build(output);
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        static BuildReport Build(string output)
        {
            PlayerSettings.companyName = "COMP3218 CW2";
            PlayerSettings.productName = "CW2 Scavenging Demo";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.allowFullscreenSwitch = true;   // Alt+Enter toggles full screen
            PlayerSettings.runInBackground = true;

            var options = new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[CW2Build] {report.summary.result}: {output}  ({report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} errors)");
            return report;
        }
    }
}
