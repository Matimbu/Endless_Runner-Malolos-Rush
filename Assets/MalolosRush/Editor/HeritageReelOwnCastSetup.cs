#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
using System.Text;
[InitializeOnLoad]
public static class HeritageReelOwnCastSetup
{
 const string Base="Assets/MalolosRush/Art/Reels/Resources/";
 const string Cast="ReelModels/_cast/Mixamo_20261104/";
 const string Backup="_Backups/2026-11-05_OwnCastClips/";
 static HeritageReelOwnCastSetup(){EditorApplication.delayCall+=AutoApply;}
 static void AutoApply(){if(!File.Exists("Library/ReelOwnCastSetup.request"))return;File.Delete("Library/ReelOwnCastSetup.request");try{Apply();}catch(System.Exception e){File.WriteAllText("Logs/ReelCastInspection/apply.txt",e.ToString());Debug.LogException(e);}}
 [MenuItem("Tools/Malolos Rush/Heritage Reels/Apply DON's own character clips and shared BGM")]
 public static void Apply()
 {
  Directory.CreateDirectory(Backup);Directory.CreateDirectory(Base+"ReelClips/Cast");var report=new StringBuilder();
  foreach(var n in new[]{"female","bautista","rizal","luna","pedro"})
  {
   var path=Base+Cast+n+"/"+n+".fbx";var importer=(ModelImporter)AssetImporter.GetAtPath(path);
   var clips=importer.clipAnimations;if(clips.Length==0)clips=importer.defaultClipAnimations;
   foreach(var c in clips){c.loopTime=true;c.loopPose=true;c.lockRootRotation=true;c.lockRootHeightY=true;c.lockRootPositionXZ=true;}
   importer.clipAnimations=clips;importer.importCameras=false;importer.importLights=false;importer.SaveAndReimport();
   var source=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__"));
   string target=Base+"ReelClips/Cast/"+n+".anim";var dest=AssetDatabase.LoadAssetAtPath<AnimationClip>(target);
   if(dest==null){dest=Object.Instantiate(source);AssetDatabase.CreateAsset(dest,target);}else EditorUtility.CopySerialized(source,dest);
   dest.name=n;EditorUtility.SetDirty(dest);report.AppendLine(n+": own embedded clip "+source.length.ToString("0.00")+"s");
  }
  FixMabini(report);
  foreach(var guid in AssetDatabase.FindAssets("t:HeritageReelDefinition",new[]{"Assets/MalolosRush/UI/Resources/HeritageReels"}))
  {
   string path=AssetDatabase.GUIDToAssetPath(guid);var d=AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>(path);bool changed=false;
   string backup=Backup+d.name+".asset.bak";if(!File.Exists(backup))File.Copy(path,backup);
   foreach(var a in d.actors)
   {
    string label=(a.label??"").ToUpperInvariant();string person=null;
    if(label.Contains("RIZAL"))person="rizal";
    else if(label.Contains("BAUTISTA"))person="bautista";
    else if(label.Contains("LUNA"))person="luna";
    else if(label.Contains("PATERNO")||label.Contains("PEDRO"))person="pedro";
    else if((a.modelResource??"").Contains("BaroSaya")||label.Contains("ALBERTA"))person="female";
    if(person==null)continue;
    a.modelResource=Cast+person+"/Reel_"+person;a.walkClip="ReelClips/Cast/"+person;
    if(person=="female")
    {
      a.upperBodyOnly=true;a.seated=false;a.walk=Vector3.zero;a.idleClip="ReelClips/Cast/female";
      a.actions=(a.actions??new HeritageReelDefinition.ActorAction[0]).Where(x=>x.kind!=HeritageReelDefinition.ActorAction.Kind.Walk&&x.kind!=HeritageReelDefinition.ActorAction.Kind.Sit).ToArray();
    }
    changed=true;report.AppendLine(d.name+" / "+a.label+" -> "+person);
   }
   if(changed)EditorUtility.SetDirty(d);
  }
  int music=HeritageReelMusicSetup.ApplySharedMusic();report.AppendLine("Shared quiet BGM added to "+music+" previously silent reels");
  AssetDatabase.SaveAssets();File.WriteAllText("Logs/ReelCastInspection/apply.txt",report.ToString());Debug.Log(report.ToString());
 }
 static void FixMabini(StringBuilder report)
 {
  string path=Base+"ReelModels/_cast/Mabini_Wheelchair_v01/Reel_Mabini_Wheelchair_v01.prefab";
  var src=AssetDatabase.LoadAssetAtPath<GameObject>(path);
  if(src.transform.Find("ImportedMesh")!=null){report.AppendLine("Mabini wrapper already upright");return;}
  var root=new GameObject("Reel_Mabini_Wheelchair_v01");var mesh=new GameObject("ImportedMesh");mesh.transform.SetParent(root.transform,false);
  mesh.transform.localRotation=src.transform.localRotation;mesh.transform.localPosition=src.transform.localPosition;mesh.transform.localScale=src.transform.localScale;
  mesh.AddComponent<MeshFilter>().sharedMesh=src.GetComponent<MeshFilter>().sharedMesh;
  mesh.AddComponent<MeshRenderer>().sharedMaterials=src.GetComponent<MeshRenderer>().sharedMaterials;
  PrefabUtility.SaveAsPrefabAsset(root,path);Object.DestroyImmediate(root);report.AppendLine("Mabini: upright parent preserves mesh import rotation under reel yaw");
 }
}
#endif
