#if UNITY_EDITOR
using System; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.Build.Reporting; using UnityEngine;
public static class FreshDataApkBuild {
 const string Flavor="Assets/MalolosRush/Resources/BuildFlavor.txt";
 [MenuItem("Tools/Malolos Rush/Build Fresh Sync Test APK")]
 public static void Run() {
  var old=PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android); var app=EditorUserBuildSettings.buildAppBundle; var export=EditorUserBuildSettings.exportAsGoogleAndroidProject;
  try {
   PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"com.malolosrush.capstone.freshtest"); EditorUserBuildSettings.buildAppBundle=false; EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
   Directory.CreateDirectory("Builds/Android"); var p="Builds/Android/MalolosRush-FreshSync-Test.apk";
   // Tester build: a data reset wipes the saved switch, so this build starts with Developer Mode ON (see AdminMode rule 5).
   File.WriteAllText(Flavor,"developer"); AssetDatabase.ImportAsset(Flavor);
   var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=EditorBuildSettings.scenes.Where(x=>x.enabled).Select(x=>x.path).ToArray(),target=BuildTarget.Android,locationPathName=p,options=BuildOptions.Development});
   File.WriteAllText("Builds/Android/fresh-sync-status.txt",report.summary.result+"\n"+string.Join("\n",report.steps.SelectMany(s=>s.messages).Where(m=>m.type==LogType.Error||m.type==LogType.Exception).Select(m=>m.content)));
   if(report.summary.result!=BuildResult.Succeeded) throw new Exception("Build failed: "+report.summary.result);
  } finally {if(File.Exists(Flavor)) AssetDatabase.DeleteAsset(Flavor); PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,old);EditorUserBuildSettings.buildAppBundle=app;EditorUserBuildSettings.exportAsGoogleAndroidProject=export;}
 }
}
#endif
