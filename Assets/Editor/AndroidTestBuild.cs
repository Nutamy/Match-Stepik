using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Собирает тестовый APK: сначала Addressables под Android (иначе в APK попадают
// бандлы другой платформы и игра висит на экране загрузки), потом сам плеер.
public static class AndroidTestBuild
{
    private const string OutputPath = "Builds/MatchStepik-test.apk";

    [MenuItem("Build/Android Test APK")]
    public static void Build()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            Debug.LogError("[AndroidTestBuild] Active platform is not Android. Switch platform first.");
            return;
        }

        AddressableAssetSettings.CleanPlayerContent();
        AddressableAssetSettings.BuildPlayerContent(out var addressablesResult);
        if (!string.IsNullOrEmpty(addressablesResult.Error))
        {
            Debug.LogError("[AndroidTestBuild] Addressables build failed: " + addressablesResult.Error);
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = OutputPath,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None,
        };
        EditorUserBuildSettings.buildAppBundle = false;

        var report = BuildPipeline.BuildPlayer(options);
        var summary = report.summary;
        Debug.Log($"[AndroidTestBuild] {summary.result}: {summary.totalErrors} errors, " +
                  $"{summary.totalSize / (1024 * 1024)} MB, {summary.totalTime}, {OutputPath}");
    }
}
