using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HiddenPeak.EditorTools
{
    /// <summary>
    /// Menü: Hidden Peak → Android APK Al. Android ayarlarını yapar ve Builds/Android/HiddenPeak.apk üretir.
    /// Telefona kurmak için APK'yı telefona kopyalayıp açman yeterli ("bilinmeyen kaynaklar" izni gerekebilir).
    /// </summary>
    public static class HiddenPeakBuild
    {
        const string ScenePath = "Assets/HiddenPeak/Scenes/Game.unity";
        public const string ApkPath = "Builds/Android/HiddenPeak.apk";

        public static void ConfigureAndroid()
        {
            var t = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(t, "com.cucegames.hiddenpeak");
            PlayerSettings.SetScriptingBackend(t, ScriptingImplementation.IL2CPP);
            // ARM64: Google Play şartı ve yeni telefonlar artık 32-bit çalıştırmıyor. ARMv7 eski telefonlar için.
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion == "0.1") PlayerSettings.bundleVersion = "0.1.0";
            EditorUserBuildSettings.buildAppBundle = false; // test için APK (Play Store için AAB gerekir)
        }

        [MenuItem("Hidden Peak/Android APK Al")]
        public static void BuildApk()
        {
            ConfigureAndroid();
            Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            Debug.Log($"[HiddenPeak] Android build: {s.result}, {s.totalErrors} hata, {s.totalSize / (1024f * 1024f):0.0} MB, {s.totalTime.TotalSeconds:0} sn → {Path.GetFullPath(ApkPath)}");
            if (s.result == BuildResult.Succeeded && !Application.isBatchMode) EditorUtility.RevealInFinder(ApkPath);
        }
    }
}
