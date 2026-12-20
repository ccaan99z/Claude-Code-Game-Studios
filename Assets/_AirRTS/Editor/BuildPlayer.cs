using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace AirRTS.EditorTools
{
    public static class BuildPlayer
    {
        public static void BuildWindows()
        {
            try
            {
                PlayerSettings.productName = "Air Warfare RTS";
                PlayerSettings.companyName = "AirRTS Prototype";
                PlayerSettings.defaultScreenWidth = 1920;
                PlayerSettings.defaultScreenHeight = 1080;
                PlayerSettings.defaultIsNativeResolution = false;
                PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
                PlayerSettings.runInBackground = true;
                Directory.CreateDirectory("Builds/Windows");
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { SandboxSceneBuilder.ScenePath },
                    locationPathName = "Builds/Windows/AirWarfareRTS.exe",
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None
                });
                if (report.summary.result == BuildResult.Succeeded) return;
                Debug.LogError($"Windows build failed: {report.summary.result}");
            }
            catch (System.Exception ex) { Debug.LogException(ex); }
            EditorApplication.Exit(1);
        }
    }
}
