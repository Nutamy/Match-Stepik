using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Сборка для Google Play: Android App Bundle (.aab), подписанный ключом загрузки.
/// Порядок как у тестового APK: сначала Addressables под Android, потом плеер.
/// Ключ задаётся в Player Settings → Publishing Settings (файл и псевдоним сохраняются в проекте,
/// пароли — нет: Unity держит их до закрытия редактора). Пароли можно положить и в переменные
/// окружения MATCH_STEPIK_KEYSTORE_PASS и MATCH_STEPIK_KEY_PASS. Подробно: docs/RELEASE_BUILD.md.
/// После удачной сборки номер сборки (version code) увеличивается: Google Play не принимает повтор.
/// </summary>
public static class AndroidReleaseBuild
{
    private const string OutputFolder = "Builds";
    private const string KeystorePassEnv = "MATCH_STEPIK_KEYSTORE_PASS";
    private const string KeyPassEnv = "MATCH_STEPIK_KEY_PASS";

    [MenuItem("Build/Android Release AAB (Google Play)")]
    public static void BuildFromMenu()
    {
        var error = Validate(allowDebugKey: false);
        if (error != null)
        {
            Debug.LogError("[AndroidReleaseBuild] " + error);
            EditorUtility.DisplayDialog("Release AAB", error, "OK");
            return;
        }

        int code = PlayerSettings.Android.bundleVersionCode;
        if (!EditorUtility.DisplayDialog("Release AAB",
                $"Version {PlayerSettings.bundleVersion}, version code {code}.\nBuild the AAB for Google Play?",
                "Build", "Cancel"))
            return;

        var result = Build(allowDebugKey: false);
        EditorUtility.DisplayDialog("Release AAB", result, "OK");
    }

    /// <summary>Что мешает собрать релиз; null — всё готово.</summary>
    public static string Validate(bool allowDebugKey)
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            return "Active platform is not Android. File → Build Profiles → Android → Switch Platform.";
        if (PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android).StartsWith("com.UnityTechnologies"))
            return "Package name is still the Unity template.";
        if (allowDebugKey) return null;

        if (!PlayerSettings.Android.useCustomKeystore)
            return "No upload key. Player Settings → Publishing Settings → Keystore Manager: create or select the keystore, then turn on Custom Keystore.";
        if (string.IsNullOrEmpty(PlayerSettings.Android.keystoreName) || !File.Exists(PlayerSettings.Android.keystoreName))
            return "Keystore file not found: " + PlayerSettings.Android.keystoreName;
        if (string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName))
            return "Key alias is not selected in Publishing Settings.";

        // Пароли: из Publishing Settings этого запуска редактора или из переменных окружения
        if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass))
            PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable(KeystorePassEnv) ?? "";
        if (string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
            PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable(KeyPassEnv) ?? "";
        if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
            return "Enter the keystore and key passwords in Player Settings → Publishing Settings (Unity forgets them when the editor closes).";
        return null;
    }

    /// <summary>
    /// Собирает AAB. allowDebugKey — проверочная сборка с отладочным ключом Unity (Google Play её не примет,
    /// version code не меняется). Возвращает строку-итог для лога и окна.
    /// </summary>
    public static string Build(bool allowDebugKey)
    {
        var error = Validate(allowDebugKey);
        if (error != null) return "Not built: " + error;

        bool usedCustomKeystore = PlayerSettings.Android.useCustomKeystore;
        if (allowDebugKey) PlayerSettings.Android.useCustomKeystore = false;
        bool wasAppBundle = EditorUserBuildSettings.buildAppBundle;
        try
        {
            AddressableAssetSettings.CleanPlayerContent();
            AddressableAssetSettings.BuildPlayerContent(out var addressablesResult);
            if (!string.IsNullOrEmpty(addressablesResult.Error))
                return "Addressables build failed: " + addressablesResult.Error;

            int code = PlayerSettings.Android.bundleVersionCode;
            string suffix = allowDebugKey ? "-debugkey" : "";
            string path = $"{OutputFolder}/MatchStepik-{PlayerSettings.bundleVersion}-{code}{suffix}.aab";
            Directory.CreateDirectory(OutputFolder);

            EditorUserBuildSettings.buildAppBundle = true;
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            // summary.totalSize — несжатый объём (у AAB около 900 МБ), поэтому показываем размер самого файла
            long bytes = File.Exists(path) ? new FileInfo(path).Length : 0;
            string result = $"{summary.result}: {summary.totalErrors} errors, {bytes / (1024 * 1024)} MB, " +
                            $"{summary.totalTime:hh\\:mm\\:ss}, {path}";
            Debug.Log("[AndroidReleaseBuild] " + result);

            if (summary.result == BuildResult.Succeeded && !allowDebugKey)
            {
                // Следующая загрузка в Google Play должна иметь больший номер
                PlayerSettings.Android.bundleVersionCode = code + 1;
                AssetDatabase.SaveAssets();
                result += $"\nNext version code: {code + 1}.";
            }
            return result;
        }
        finally
        {
            EditorUserBuildSettings.buildAppBundle = wasAppBundle;
            PlayerSettings.Android.useCustomKeystore = usedCustomKeystore;
        }
    }
}
