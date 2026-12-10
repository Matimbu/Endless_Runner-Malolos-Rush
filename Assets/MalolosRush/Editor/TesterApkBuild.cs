#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Builds a sideloadable tester APK with the SAME app ID and debug signature as the capstone build (so Google sign-in and
/// "adb install -r" keep working and no player data is wiped), but Developer Mode starts ON (AdminMode rule 5).
/// The capstone/survey build stays unflavored: use Tools > Malolos Rush > Build Online Test APK for that one.</summary>
public static class TesterApkBuild
{
    public const string DebugOutput = "Builds/Android/MalolosRush-Tester-Debug.apk", ReleaseOutput = "Builds/Android/MalolosRush-Tester-Release.apk";
    static bool development = true;
    static string Output => development ? DebugOutput : ReleaseOutput;
    const string StatusFile = "Builds/Android/tester-build-status.json";
    const string Flavor = "Assets/MalolosRush/Resources/BuildFlavor.txt";
    static bool scheduled;
    [Serializable] sealed class Status { public string state, apk, message, finishedUtc; public double seconds; public long bytes; }

    [MenuItem("Tools/Malolos Rush/Build Tester APK (Developer Mode on)")]
    public static void Start() => Start(true);

    /// <summary>Same tester APK without the Development flag, to measure how much the development build costs on a phone.</summary>
    [MenuItem("Tools/Malolos Rush/Build Tester APK (Release speed test)")]
    public static void StartRelease() => Start(false);

    static void Start(bool dev)
    {
        development = dev;
        if (scheduled || BuildPipeline.isBuildingPlayer) throw new InvalidOperationException("An APK build is already running.");
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play mode before building.");
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android) throw new InvalidOperationException("Select the Android build target first.");
        if (PlayerSettings.Android.useCustomKeystore) throw new InvalidOperationException("This test build expects the registered Android debug signing key.");
        Directory.CreateDirectory("Builds/Android");
        Write(new Status { state = "queued", apk = Path.GetFullPath(Output) });
        scheduled = true;
        EditorApplication.update += BuildOnUpdate;   // runs on the next editor tick (delayCall was not reliably firing)
    }

    static void BuildOnUpdate() { EditorApplication.update -= BuildOnUpdate; BuildNow(); }

    /// <summary>10 Dec: the same release tester build for a windowless Unity (-batchmode -quit -executeMethod TesterApkBuild.BatchRelease).
    /// The result goes to tester-build-status.json as usual.</summary>
    public static void BatchRelease() { development = false; Directory.CreateDirectory("Builds/Android"); BuildNow(); }

    static void BuildNow()
    {
        if (BuildPipeline.isBuildingPlayer) return;
        var began = DateTime.UtcNow;
        bool appBundle = EditorUserBuildSettings.buildAppBundle, export = EditorUserBuildSettings.exportAsGoogleAndroidProject;
        Write(new Status { state = "building", apk = Path.GetFullPath(Output) });
        try
        {
            File.WriteAllText(Flavor, "developer"); AssetDatabase.ImportAsset(Flavor);
            EditorUserBuildSettings.buildAppBundle = false; EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                target = BuildTarget.Android, locationPathName = Output, options = development ? BuildOptions.Development : BuildOptions.None
            });
            bool ok = report.summary.result == BuildResult.Succeeded;
            var errors = report.steps.SelectMany(s => s.messages).Where(m => m.type == LogType.Error || m.type == LogType.Exception).Select(m => m.content).Take(30);
            Write(new Status { state = ok ? "succeeded" : "failed", apk = Path.GetFullPath(Output), seconds = (DateTime.UtcNow - began).TotalSeconds,
                bytes = ok ? new FileInfo(Output).Length : 0, finishedUtc = DateTime.UtcNow.ToString("O"), message = string.Join("\n", errors) });
        }
        catch (Exception error)
        {
            Write(new Status { state = "failed", apk = Path.GetFullPath(Output), message = error.ToString(), seconds = (DateTime.UtcNow - began).TotalSeconds, finishedUtc = DateTime.UtcNow.ToString("O") });
            Debug.LogException(error);
        }
        finally
        {
            if (File.Exists(Flavor)) AssetDatabase.DeleteAsset(Flavor);   // the flavor must never stay in the project
            EditorUserBuildSettings.buildAppBundle = appBundle; EditorUserBuildSettings.exportAsGoogleAndroidProject = export;
            scheduled = false;
        }
    }
    static void Write(Status value) => File.WriteAllText(StatusFile, JsonUtility.ToJson(value, true));
}
#endif
