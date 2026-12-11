using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LastOrders.EditorTools
{
    /// <summary>One-click Windows build into Builds/Windows (next to the Assets folder).</summary>
    public static class BuildMenu
    {
        [MenuItem("Last Orders/Build Windows")]
        public static void BuildWindows()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Windows"));
            Directory.CreateDirectory(dir);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/LastOrders/Scenes/LastOrders.unity" },
                locationPathName = Path.Combine(dir, "LastOrders.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log("[Last Orders] Windows build done: " + dir + " (" + (report.summary.totalSize / (1024 * 1024)) + " MB)");
                EditorUtility.RevealInFinder(options.locationPathName);
            }
            else
            {
                Debug.LogError("[Last Orders] Windows build failed: " + report.summary.result);
            }
        }
    }
}
