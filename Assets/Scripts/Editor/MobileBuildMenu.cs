#nullable enable
using System;
using System.Diagnostics;
using System.IO;
using Sakuya.Unity;
using Sakuya.Unity.Rhythm;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;
#if UNITY_IOS
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
#endif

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

        [MenuItem("Tools/Sakuya/Build macOS")]
        public static void BuildMacOS() => Build(BuildTarget.StandaloneOSX, false);

        [MenuItem("Tools/Sakuya/Build macOS Development")]
        public static void BuildMacOSDevelopment() => Build(BuildTarget.StandaloneOSX, true);

        private static void Build(BuildTarget target, bool development)
        {
            var timer = Stopwatch.StartNew();
            try
            {
                if (!File.Exists(RhythmUnityConfig.ScenePath))
                    throw new BuildFailedException("Rhythm scene is missing. Run Tools/Sakuya/Setup Rhythm Scene first.");
                BuildTargetGroup group = BuildPipeline.GetBuildTargetGroup(target);
                if (!BuildPipeline.IsBuildTargetSupported(group, target))
                    throw new BuildFailedException($"Install the {target} build support module in Unity Hub.");
                // Switching targets during -executeMethod is not supported; batch callers pass -buildTarget.
                if (EditorUserBuildSettings.activeBuildTarget != target &&
                    (Application.isBatchMode || !EditorUserBuildSettings.SwitchActiveBuildTarget(group, target)))
                    throw new BuildFailedException($"Select {target} first (batch mode: -buildTarget {target}).");

                NamedBuildTarget named = NamedBuildTarget.FromBuildTargetGroup(group);
                PlayerSettings.productName = PlayerSettingsConfig.AppName;
                PlayerSettings.companyName = PlayerSettingsConfig.CompanyName;
                PlayerSettings.bundleVersion = PlayerSettingsConfig.BundleVersion;
                PlayerSettings.SetApplicationIdentifier(named, PlayerSettingsConfig.ApplicationIdentifier);
                if (target != BuildTarget.StandaloneOSX)
                    PlayerSettings.SetScriptingBackend(named, ScriptingImplementation.IL2CPP);
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
                PlayerSettings.allowedAutorotateToPortrait = false;
                PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
                PlayerSettings.allowedAutorotateToLandscapeLeft = true;
                PlayerSettings.allowedAutorotateToLandscapeRight = true;
                PlayerSettings.statusBarHidden = true;
                string output;
                if (target == BuildTarget.iOS)
                {
                    PlayerSettings.iOS.targetOSVersionString = PlayerSettingsConfig.IosMinimumVersion;
                    PlayerSettings.iOS.buildNumber = PlayerSettingsConfig.IosBuildNumber;
                    PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneOnly;
                    PlayerSettings.iOS.requiresFullScreen = true;
                    PlayerSettings.iOS.deferSystemGesturesMode = UnityEngine.iOS.SystemGestureDeferMode.All;
                    PlayerSettings.iOS.appleEnableAutomaticSigning = true;
                    output = PlayerSettingsConfig.IosOutputPath;
                }
                else if (target == BuildTarget.Android)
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
                else
                {
                    PlayerSettings.defaultScreenWidth = PlayerSettingsConfig.MacWindowWidth;
                    PlayerSettings.defaultScreenHeight = PlayerSettingsConfig.MacWindowHeight;
                    PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                    PlayerSettings.resizableWindow = true;
                    output = PlayerSettingsConfig.MacOutputPath;
                }
                EditorUserBuildSettings.development = development;
                Directory.CreateDirectory(Path.GetDirectoryName(output)!);
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { RhythmUnityConfig.ScenePath }, locationPathName = output, target = target,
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

#if UNITY_IOS
        [PostProcessBuild]
        public static void SetIOSExportCompliance(BuildTarget target, string outputPath)
        {
            if (target != BuildTarget.iOS) return;
            string plistPath = Path.Combine(outputPath, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            plist.WriteToFile(plistPath);
        }
#endif
    }
}
