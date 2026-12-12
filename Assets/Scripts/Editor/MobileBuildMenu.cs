#nullable enable
using System;
using System.Diagnostics;
using System.IO;
using Sakuya.Unity;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Sakuya.Editor
{
    public static class MobileBuildMenu
    {
        [MenuItem("Tools/Sakuya/Build iOS (Xcode project)")]
        public static void BuildIOS() => Build(BuildTarget.iOS, false);

        [MenuItem("Tools/Sakuya/Build iOS Development (Xcode project)")]
        public static void BuildIOSDevelopment() => Build(BuildTarget.iOS, true);

        [MenuItem("Tools/Sakuya/Build Android (APK)")]
        public static void BuildAndroid() => Build(BuildTarget.Android, false);

        [MenuItem("Tools/Sakuya/Build Android Development (APK)")]
        public static void BuildAndroidDevelopment() => Build(BuildTarget.Android, true);

        private static void Build(BuildTarget target, bool development)
        {
            var timer = Stopwatch.StartNew();
            try
            {
                if (!File.Exists(UnityConfig.ScenePath))
                    throw new BuildFailedException("Main scene is missing. Run Tools/Sakuya/Setup Scene first.");
                BuildTargetGroup group = BuildPipeline.GetBuildTargetGroup(target);
                if (!BuildPipeline.IsBuildTargetSupported(group, target))
                    throw new BuildFailedException($"Install the {target} build support module in Unity Hub.");
                // Switching targets during -executeMethod is not supported; batch callers pass -buildTarget.
                if (EditorUserBuildSettings.activeBuildTarget != target &&
                    (Application.isBatchMode || !EditorUserBuildSettings.SwitchActiveBuildTarget(group, target)))
                    throw new BuildFailedException($"Select {target} first (batch mode: -buildTarget {target}).");

                NamedBuildTarget named = target == BuildTarget.iOS ? NamedBuildTarget.iOS : NamedBuildTarget.Android;
                PlayerSettings.productName = PlayerSettingsConfig.AppName;
                PlayerSettings.companyName = PlayerSettingsConfig.CompanyName;
                PlayerSettings.bundleVersion = PlayerSettingsConfig.BundleVersion;
                PlayerSettings.SetApplicationIdentifier(named, PlayerSettingsConfig.ApplicationIdentifier);
                PlayerSettings.SetScriptingBackend(named, ScriptingImplementation.IL2CPP);
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
                PlayerSettings.allowedAutorotateToPortrait = true;
                PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
                PlayerSettings.allowedAutorotateToLandscapeLeft = false;
                PlayerSettings.allowedAutorotateToLandscapeRight = false;
                PlayerSettings.statusBarHidden = true;
                string output;
                if (target == BuildTarget.iOS)
                {
                    PlayerSettings.iOS.targetOSVersionString = PlayerSettingsConfig.IosMinimumVersion;
                    PlayerSettings.iOS.buildNumber = PlayerSettingsConfig.IosBuildNumber;
                    PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
                    PlayerSettings.iOS.requiresFullScreen = true;
                    PlayerSettings.iOS.deferSystemGesturesMode = UnityEngine.iOS.SystemGestureDeferMode.All;
                    PlayerSettings.iOS.appleEnableAutomaticSigning = true;
                    output = PlayerSettingsConfig.IosOutputPath;
                }
                else
                {
                    PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                    PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)PlayerSettingsConfig.AndroidMinimumApi;
                    PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
                    PlayerSettings.Android.bundleVersionCode = PlayerSettingsConfig.AndroidVersionCode;
                    PlayerSettings.Android.useCustomKeystore = false;
                    EditorUserBuildSettings.buildAppBundle = false;
                    EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                    output = PlayerSettingsConfig.AndroidOutputPath;
                }
                EditorUserBuildSettings.development = development;
                Directory.CreateDirectory(Path.GetDirectoryName(output)!);
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { UnityConfig.ScenePath }, locationPathName = output, target = target,
                    options = development ? BuildOptions.Development : BuildOptions.None
                });
                var summary = report.summary;
                string message = $"[Sakuya {target}] {summary.result}, errors={summary.totalErrors}, time={summary.totalTime}, output={output}";
                if (summary.result != BuildResult.Succeeded) throw new BuildFailedException(message);
                Debug.Log(message);
            }
            catch (Exception exception)
            {
                Debug.LogError($"[Sakuya {target}] Failed, errors>=1, elapsed={timer.Elapsed}: {exception.Message}");
                throw; // -executeMethod returns failure to the batch caller too.
            }
        }
    }
}
