#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Builds a sideloadable, debug-signed online test APK without changing release signing settings.</summary>
public static class OnlineDefenseBuild
{
    public const string DebugOutput = "Builds/Android/MalolosRush-Capstone-Debug.apk", ReleaseOutput = "Builds/Android/MalolosRush-Capstone-Release.apk";
    static bool development = true;
    public static string Output => development ? DebugOutput : ReleaseOutput;
    const string StatusFile = "Builds/Android/capstone-build-status.json";
    static bool scheduled;
    [Serializable] sealed class Status
    {
        public string state, apk, message, finishedUtc;
        public double seconds;
        public long bytes;
    }
    [MenuItem("Tools/Malolos Rush/Build Online Test APK")]
    public static void Start() => Start(true);

    /// <summary>The same capstone/survey APK without the Development flag (9 Nov: about 7 fps faster on the Redmi, 135 MB smaller). Developer Mode stays OFF.</summary>
    [MenuItem("Tools/Malolos Rush/Build Online Test APK (Release, for the survey)")]
    public static void StartRelease() => Start(false);

    static void Start(bool dev)
    {
        development = dev;
        if (scheduled || BuildPipeline.isBuildingPlayer) throw new InvalidOperationException("An APK build is already running.");
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play mode before building.");
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android) throw new InvalidOperationException("Select the Android build target first.");
        if (PlayerSettings.Android.useCustomKeystore) throw new InvalidOperationException("This test build expects the registered Android debug signing key.");
        var asset = Resources.Load<TextAsset>("OnlineServices");
        var config = asset != null ? JsonUtility.FromJson<OnlineAccounts.Settings>(asset.text) : null;
        if (config == null || string.IsNullOrWhiteSpace(config.firebaseApiKey) || string.IsNullOrWhiteSpace(config.googleWebClientId)
            || string.IsNullOrWhiteSpace(config.databaseUrl)) throw new InvalidOperationException("Complete the Firebase configuration before building.");
        Directory.CreateDirectory("Builds/Android");
        Write(new Status { state = "queued", apk = Path.GetFullPath(Output) });
        scheduled = true;
        EditorApplication.delayCall += BuildNow;
    }
    public static void BuildNow()
    {
        EditorApplication.delayCall -= BuildNow;
        if (BuildPipeline.isBuildingPlayer) return;
        var began = DateTime.UtcNow;
        bool appBundle = EditorUserBuildSettings.buildAppBundle;
        bool export = EditorUserBuildSettings.exportAsGoogleAndroidProject;
        Write(new Status { state = "building", apk = Path.GetFullPath(Output) });
        try
        {
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                target = BuildTarget.Android,
                locationPathName = Output,
                options = development ? BuildOptions.Development : BuildOptions.None
            });
            bool success = report.summary.result == BuildResult.Succeeded;
            var errors = report.steps.SelectMany(s => s.messages).Where(m => m.type == LogType.Error || m.type == LogType.Exception)
                .Select(m => m.content).Take(30).ToArray();
            Write(new Status { state = success ? "succeeded" : "failed", apk = Path.GetFullPath(Output),
                seconds = (DateTime.UtcNow - began).TotalSeconds, bytes = success ? new FileInfo(Output).Length : 0,
                finishedUtc = DateTime.UtcNow.ToString("O"), message = string.Join("\n", errors) });
            Debug.Log("[Online APK] " + report.summary.result + ": " + Path.GetFullPath(Output));
        }
        catch (Exception error)
        {
            Write(new Status { state = "failed", apk = Path.GetFullPath(Output), message = error.ToString(),
                seconds = (DateTime.UtcNow - began).TotalSeconds, finishedUtc = DateTime.UtcNow.ToString("O") });
            Debug.LogException(error);
        }
        finally
        {
            EditorUserBuildSettings.buildAppBundle = appBundle;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = export;
            scheduled = false;
        }
    }
    static void Write(Status value) => File.WriteAllText(StatusFile, JsonUtility.ToJson(value, true));
}
#endif
