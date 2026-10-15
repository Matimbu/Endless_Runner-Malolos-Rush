using UnityEditor;using UnityEngine;using System;using MalolosRush.Riding.SkinSwap;
public static class RidingSkinPreparation {
 public static GameObject CreatePreparedCopy(GameObject prefab,string folder="Assets/MalolosRush/RidingSkins"){
  if(!prefab||!AssetDatabase.Contains(prefab))throw new InvalidOperationException("Select a visual prefab or model asset in the Project window.");
  GameObject copy=null;
  try{
   copy=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
   if(copy.GetComponentsInChildren<Collider>(true).Length>0||copy.GetComponentsInChildren<Rigidbody>(true).Length>0)throw new InvalidOperationException("Use the skin's visual prefab, without the player collider or Rigidbody.");
   var binding=copy.GetComponent<RiderSkinBinding>();if(!binding)binding=copy.AddComponent<RiderSkinBinding>();binding.Bake();
   string[] parts=folder.Split('/');string path=parts[0];for(int i=1;i<parts.Length;i++){string next=path+"/"+parts[i];if(!AssetDatabase.IsValidFolder(next))AssetDatabase.CreateFolder(path,parts[i]);path=next;}
   string destination=AssetDatabase.GenerateUniqueAssetPath(folder+"/"+prefab.name+"_RideSkin.prefab");var saved=PrefabUtility.SaveAsPrefabAsset(copy,destination);AssetDatabase.SaveAssets();return saved;
  }finally{if(copy)UnityEngine.Object.DestroyImmediate(copy);}
 }
}
[CustomEditor(typeof(RiderSkinBinding))]
public class RiderSkinBindingEditor:Editor {
 public override void OnInspectorGUI(){DrawDefaultInspector();var binding=(RiderSkinBinding)target;if(GUILayout.Button("Auto-map and bake this skin")){Undo.RecordObject(binding,"Bake riding skin");try{binding.Bake();EditorUtility.SetDirty(binding);}catch(Exception e){Debug.LogError(e.Message,binding);}}EditorGUILayout.HelpBox(binding.IsBaked?"Binding baked. Assign a fit profile to the bike; runtime mesh Read/Write can stay disabled.":"Bake once per skin in Edit mode. Existing controllers and model assets are preserved.",MessageType.Info);}
}
[CustomEditor(typeof(BikeRiderRig))]
public class BikeRiderRigEditor:Editor {
 GameObject nextPrefab;RideFitProfile nextProfile;
 public override void OnInspectorGUI(){
  DrawDefaultInspector();var rig=(BikeRiderRig)target;
  EditorGUILayout.Space();nextPrefab=(GameObject)EditorGUILayout.ObjectField("Next skin visual prefab",nextPrefab,typeof(GameObject),false);nextProfile=(RideFitProfile)EditorGUILayout.ObjectField("Skin fit profile",nextProfile?nextProfile:rig.profile,typeof(RideFitProfile),false);
  if(GUILayout.Button("Prepare skin copy")){try{nextPrefab=RidingSkinPreparation.CreatePreparedCopy(nextPrefab);EditorGUIUtility.PingObject(nextPrefab);}catch(Exception e){Debug.LogError(e.Message,rig);}}
  if(GUILayout.Button("Swap to prepared skin")){if(!rig.SwapSkin(nextPrefab,nextProfile?nextProfile:rig.profile))Debug.LogError(rig.LastError,rig);SceneView.RepaintAll();}
  EditorGUILayout.BeginHorizontal();if(GUILayout.Button("Preview fitted ride")){if(!rig.EnterRide())Debug.LogError(rig.LastError,rig);SceneView.RepaintAll();}if(GUILayout.Button("Restore skin")){rig.ExitRide();SceneView.RepaintAll();}EditorGUILayout.EndHorizontal();
  if(rig.IsRiding){rig.ReFit();EditorGUILayout.LabelField("Resolved torso lean",rig.ResolvedTorsoLean.ToString("F0")+" degrees");EditorGUILayout.LabelField("Contact error",(rig.MaxContactError*1000).ToString("F2")+" mm");if(rig.MaxContactError>.02f)EditorGUILayout.HelpBox("Target is out of reach. Adjust seat position, pole hints or the skin fit profile.",MessageType.Warning);}
 }
 void OnSceneGUI(){var rig=(BikeRiderRig)target;if(!rig.IsRiding)return;foreach(var t in new[]{rig.seat,rig.leftGrip,rig.rightGrip,rig.leftPeg,rig.rightPeg,rig.leftElbow,rig.rightElbow,rig.leftKnee,rig.rightKnee})if(t){EditorGUI.BeginChangeCheck();Vector3 p=Handles.PositionHandle(t.position,t.rotation);if(EditorGUI.EndChangeCheck()){Undo.RecordObject(t,"Move rider target");t.position=p;rig.ReFit();}}}
 void OnDisable(){if(!Application.isPlaying&&target){((BikeRiderRig)target).ExitRide();}}
}
