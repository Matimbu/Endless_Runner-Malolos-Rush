using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;

/// <summary>Explicit testing build; no Git, publication or scene edits.</summary>
public static class CodexCoreTestBuild
{
    const string Folder="C:/Users/DON/Blender Projects/ChatGPT/Capstone_Core_Completion_v01_codex_version/Build/";
    public static void Queue()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Finish Play Mode and compilation before building.");
        Directory.CreateDirectory(Folder);
        if(File.Exists(Folder+"MalolosRush_Core_Test_v01.apk"))throw new InvalidOperationException("Keep the existing versioned APK; choose a new output version.");
        File.WriteAllText(Folder+"STATUS.txt","Queued Android testing APK build.\n");
        EditorApplication.delayCall+=Build;
    }
    static void Build()
    {
        bool bundle=EditorUserBuildSettings.buildAppBundle;
        try
        {
            File.WriteAllText(Folder+"STATUS.txt","Building Android IL2CPP development APK.\n");
            EditorUserBuildSettings.buildAppBundle=false;
            var options=new BuildPlayerOptions {
                scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),
                target=BuildTarget.Android,
                locationPathName=Folder+"MalolosRush_Core_Test_v01.apk",
                options=BuildOptions.Development|BuildOptions.CompressWithLz4
            };
            var report=BuildPipeline.BuildPlayer(options);
            File.WriteAllText(Folder+"BUILD_REPORT.txt","Result: "+report.summary.result+"\nBytes: "+report.summary.totalSize+"\nErrors: "+report.summary.totalErrors+"\nWarnings: "+report.summary.totalWarnings+"\nDuration: "+report.summary.totalTime+"\nOutput: "+report.summary.outputPath+"\n");
            File.WriteAllText(Folder+"STATUS.txt",report.summary.result.ToString());
        }
        catch(Exception error) {File.WriteAllText(Folder+"STATUS.txt","FAILED\n"+error);Debug.LogException(error);}
        finally {EditorUserBuildSettings.buildAppBundle=bundle;}
    }
}
