using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ProjectGF.PrismRicochet.Editor
{
    /// <summary>
    /// Headless CLI & Editor menu build pipeline for Game-001 (Prism Ricochet).
    /// Supports both Development/Release .apk (direct phone playtesting) and .aab (Google Play Closed Testing).
    /// </summary>
    public static class PrismRicochetBuildPipeline
    {
        private const string ApkOutputPath = "Builds/Android/PrismRicochet.apk";
        private const string AabOutputPath = "Builds/Android/PrismRicochet.aab";

        [MenuItem("Project GF/Check Android Build Support")]
        public static void CheckAndroidSupport()
        {
            bool supported = BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android);
            if (supported)
            {
                Debug.Log("[Project GF] Android Build Support IS installed and ready.");
            }
            else
            {
                Debug.LogWarning("[Project GF] Android Build Support is NOT installed yet for this Unity Editor. Run Shared/Tools/install-android-support.ps1 or add Android Build Support + OpenJDK + Android SDK/NDK in Unity Hub.");
            }
        }

        [MenuItem("Project GF/Build Android APK (Game-001)")]
        public static void BuildAndroidApk()
        {
            BuildAndroid(false, ApkOutputPath);
        }

        [MenuItem("Project GF/Build Android AAB (Google Play Bundle)")]
        public static void BuildAndroidAab()
        {
            BuildAndroid(true, AabOutputPath);
        }

        private static void BuildAndroid(bool buildAppBundle, string relativeOutputPath)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                string msg = "[Project GF] Cannot build Android artifact yet: Android Build Support module is missing in Unity 6000.7.1f1. Install it via Shared/Tools/install-android-support.ps1 or Unity Hub -> Installs -> Add modules.";
                Debug.LogError(msg);
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(2);
                }
                return;
            }

            PrismRicochetSceneBootstrapper.BootstrapAll();

            EditorUserBuildSettings.buildAppBundle = buildAppBundle;
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string fullOutput = Path.Combine(projectRoot, relativeOutputPath);
            string outDir = Path.GetDirectoryName(fullOutput);
            if (!string.IsNullOrEmpty(outDir) && !Directory.Exists(outDir))
            {
                Directory.CreateDirectory(outDir);
            }

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { PrismRicochetSceneBootstrapper.MainScenePath },
                locationPathName = fullOutput,
                targetGroup = BuildTargetGroup.Android,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Project GF] Android build SUCCEEDED: {fullOutput} ({report.summary.totalSize / (1024 * 1024)} MB)");
            }
            else
            {
                Debug.LogError($"[Project GF] Android build FAILED with result: {report.summary.result}");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
            }
        }
    }
}
