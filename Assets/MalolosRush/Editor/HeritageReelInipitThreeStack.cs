#if UNITY_EDITOR
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
public static class HeritageReelInipitThreeStack
{
 const string Dir="Assets/MalolosRush/Art/Reels/Resources/ReelModels/inipit_three_stack/";
 const string Resource="ReelModels/inipit_three_stack/Reel_Inipit_ThreeStack";
 [MenuItem("Tools/Malolos Rush/Heritage Reels/Apply Inipit three-stack model")]
 public static void Apply()
 {
  var original=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MalolosRush/Art/Food/Inipit_ThreeStack_v01/Inipit_ThreeStack_v01.prefab");
  var ini=AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>("Assets/MalolosRush/UI/Resources/HeritageReels/Reel_Inipit.asset");
  var ens=AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>("Assets/MalolosRush/UI/Resources/HeritageReels/Reel_Ensaymada.asset");
  if(!original||!ini||!ens)throw new System.Exception("Missing Inipit model or reels");
  var copy=new GameObject("Reel_Inipit_ThreeStack");var visual=Object.Instantiate(original,copy.transform);visual.transform.localRotation=original.transform.localRotation;visual.transform.localScale=original.transform.localScale;foreach(var c in copy.GetComponentsInChildren<MonoBehaviour>(true))Object.DestroyImmediate(c);foreach(var c in copy.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(c);
  PrefabUtility.SaveAsPrefabAsset(copy,Dir+"Reel_Inipit_ThreeStack.prefab");Object.DestroyImmediate(copy);
  var stallSource=Resources.Load<GameObject>("ReelModels/ensaymada/Kitchen/Reel_EK_BakeshopStall");if(!stallSource)throw new System.Exception("Bakeshop stall missing");
  var stall=Object.Instantiate(stallSource);stall.name="Reel_Bakeshop_NoOldInipit";var filter=stall.GetComponentInChildren<MeshFilter>();var mesh=Object.Instantiate(filter.sharedMesh);var vertices=mesh.vertices;var originalTriangles=mesh.triangles;var kept=new List<int>();int removed=0;
  for(int i=0;i<originalTriangles.Length;i+=3){bool old=true;for(int j=0;j<3;j++){var v=vertices[originalTriangles[i+j]];old &= v.x>-.74f&&v.x<-.26f&&v.y>.829f&&v.y<.90f&&v.z>-.12f&&v.z<.22f;}if(old)removed++;else{kept.Add(originalTriangles[i]);kept.Add(originalTriangles[i+1]);kept.Add(originalTriangles[i+2]);}}
  if(removed<10)throw new System.Exception("Old Inipit mesh region not found");mesh.triangles=kept.ToArray();mesh.RecalculateBounds();string meshPath=Dir+"Stall_NoOldInipit.asset";var oldMesh=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);if(oldMesh){EditorUtility.CopySerialized(mesh,oldMesh);Object.DestroyImmediate(mesh);mesh=oldMesh;EditorUtility.SetDirty(mesh);}else AssetDatabase.CreateAsset(mesh,meshPath);filter.sharedMesh=mesh;PrefabUtility.SaveAsPrefabAsset(stall,Dir+"Reel_Bakeshop_NoOldInipit.prefab");Object.DestroyImmediate(stall);
  ini.stagePrefab=null;ini.stageResource=Resource;ini.fitSize=.4f;ini.stageOffset=new Vector3(0,.035f,0);ini.stageTilt=0;ini.stageYaw=0;ini.spinDegPerSec=0;EditorUtility.SetDirty(ini);
  var props=ens.props.Where(p=>p.resource!=Resource).ToList();foreach(var p in props)if(p.resource=="ReelModels/ensaymada/Kitchen/Reel_EK_BakeshopStall")p.resource="ReelModels/inipit_three_stack/Reel_Bakeshop_NoOldInipit";props.Add(new HeritageReelDefinition.Prop{resource=Resource,pos=new Vector3(-3.9f,.83f,1.2f),fitSize=.32f,shots="1"});ens.props=props.ToArray();EditorUtility.SetDirty(ens);AssetDatabase.SaveAssets();
 }
}
#endif
