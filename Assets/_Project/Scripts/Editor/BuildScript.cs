using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MuseumCompanion.EditorTools
{
    /// <summary>Build APK Android. Batchmode: -buildTarget Android -executeMethod MuseumCompanion.EditorTools.BuildScript.BuildAndroid</summary>
    public static class BuildScript
    {
        public const string ApkPath = "Builds/MuseumCompanion.apk";

        [MenuItem("Museum/Build/Android APK", priority = 50)]
        public static void BuildAndroid()
        {
            ProjectSetup.ApplyPlayerSettings();
            Directory.CreateDirectory("Builds");
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            // License key không nằm trong repo: gán từ Tools/vuforia_license.txt ngay trước khi build, build xong xóa lại.
            if (VuforiaSetup.HasKeyFile) VuforiaSetup.ApplyLicense();
            else Debug.LogWarning("[BuildScript] Không có Tools/vuforia_license.txt: APK sẽ không có Vuforia license key, camera AR không chạy.");
            BuildReport report;
            try
            {
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = ApkPath,
                    target = BuildTarget.Android,
                    options = BuildOptions.None,
                });
            }
            finally { if (VuforiaSetup.HasKeyFile) VuforiaSetup.ClearLicense(); }
            var s = report.summary;
            Debug.Log($"[BuildScript] {s.result}: {ApkPath}, {s.totalSize / 1048576f:0.0} MB, {s.totalTime.TotalMinutes:0.0} phút, {s.totalErrors} lỗi");
            if (Application.isBatchMode && s.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
