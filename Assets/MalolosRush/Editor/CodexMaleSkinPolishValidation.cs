using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Playables;
using UnityEngine.Animations;

public static class CodexMaleSkinPolishValidation
{
 const string Root="Assets/MalolosRush/Art/Characters/Skins/Outfits/";
 const string Out="C:/Users/DON/Blender Projects/ChatGPT/MaleSkins_Polish_v02_codex_version/Checks/";
 static readonly StringBuilder Log=new StringBuilder();
 static void Check(bool ok,string message){Log.AppendLine((ok?"PASS ":"FAIL ")+message);if(!ok)throw new Exception(message);}
 public static void Run()
 {
  if(!Application.isBatchMode)throw new InvalidOperationException("Run this validation in a separate batch Unity session only.");
  try {
   AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
   EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
   var clip=AssetDatabase.LoadAllAssetsAtPath(Root+"Male/Animations/School_Boy_Run.fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
   Check(clip.isHumanMotion,"existing run clip is Humanoid");
   foreach(var key in new[]{"Barong","Presidential","Farmer","Street","Katipunero","Festival"}) {
    var path=Root+key+"/Male/";
    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path+"Player_"+key+"_M.prefab");Check(prefab!=null,key+" prefab resolves");
    var go=UnityEngine.Object.Instantiate(prefab);go.transform.position=Vector3.zero;
    var animator=go.GetComponentInChildren<Animator>();Check(animator!=null && animator.avatar!=null && animator.avatar.isHuman && animator.avatar.isValid,key+" valid Humanoid avatar");
    var smr=go.GetComponentInChildren<SkinnedMeshRenderer>();Check(smr!=null && smr.sharedMesh!=null,key+" mesh resolves");
    Check(smr.sharedMesh.triangles.Length/3==12000,key+" 12000 triangles");Check(smr.bones.All(b=>b!=null),key+" all renderer bones resolve");
    Check(smr.bounds.size.y>1 && smr.bounds.size.y<3 && smr.bounds.center.magnitude<10,key+" preserved game scale/bounds: "+smr.bounds);
    var mat=smr.sharedMaterial;Check(mat!=null && mat.shader!=null && !mat.shader.name.Contains("Error"),key+" shader/material resolves");
    Check(mat.GetTexture("_BaseMap")==AssetDatabase.LoadAssetAtPath<Texture2D>(path+"T_"+key+"_M.png"),key+" correct color texture");
    animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
    var graph=PlayableGraph.Create("MaleSkinPolishValidation");var output=AnimationPlayableOutput.Create(graph,"Run",animator);var playable=AnimationClipPlayable.Create(graph,clip);output.SetSourcePlayable(playable);graph.Play();
    if(key=="Presidential") {
     var weights=smr.sharedMesh.boneWeights;smr.updateWhenOffscreen=true;
     Check(smr.enabled && !smr.forceRenderingOff && smr.gameObject.activeInHierarchy,"Presidential renderer is active and visible");
     var pads=Enumerable.Range(0,weights.Length).Where(i=>weights[i].weight0>.9999f && smr.bones[weights[i].boneIndex0].name.EndsWith("Shoulder")).GroupBy(i=>smr.bones[weights[i].boneIndex0].name).ToArray();
     Check(pads.Length==2,"Presidential has two rigid shoulder groups");
     var baseline=new Mesh();smr.BakeMesh(baseline);var original=baseline.vertices;
     float maxError=0,maxMotion=0;Quaternion firstRotation=Quaternion.identity;
     var armBone=animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
     var cameraGO=new GameObject("ValidationCamera");var cam=cameraGO.AddComponent<Camera>();cam.backgroundColor=new Color(.18f,.19f,.21f);cam.clearFlags=CameraClearFlags.SolidColor;cam.orthographic=true;cam.orthographicSize=1.05f;
     var center=new Vector3(0,1.05f,0);cam.transform.position=center+new Vector3(.5f,.12f,3);cam.transform.LookAt(center);
     var lightGO=new GameObject("ValidationLight");var light=lightGO.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.3f;lightGO.transform.rotation=Quaternion.Euler(40,-25,0);RenderSettings.ambientLight=new Color(.6f,.6f,.6f);
     for(int frame=0;frame<12;frame++) {
      playable.SetTime(clip.length*frame/12.0);graph.Evaluate(0);
      if(frame==0)firstRotation=armBone.rotation;else maxMotion=Mathf.Max(maxMotion,Quaternion.Angle(firstRotation,armBone.rotation));
      var baked=new Mesh();smr.BakeMesh(baked);var v=baked.vertices;
      if(frame%4==0){baked.RecalculateBounds();smr.localBounds=baked.bounds;var focus=smr.transform.TransformPoint(baked.bounds.center);float size=baked.bounds.size.y*smr.transform.lossyScale.y;cam.transform.position=focus+new Vector3(.3f,.08f,3)*Mathf.Max(size,1);cam.transform.LookAt(focus);cam.orthographicSize=Mathf.Max(size*.65f,.1f);Log.AppendLine("CAPTURE bounds="+baked.bounds+" center="+focus+" renderer="+smr.enabled);var rt=new RenderTexture(760,900,24);cam.targetTexture=rt;cam.Render();var previous=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(760,900,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,760,900),0,0);tex.Apply();File.WriteAllBytes(Out+"../Previews/Unity_Presidential_Run_"+frame.ToString("00")+".png",tex.EncodeToPNG());RenderTexture.active=previous;cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);}
      foreach(var pad in pads) {
       var ids=pad.ToArray();Check(ids.Length>100,"Presidential "+pad.Key+" rigid vertices="+ids.Length);
       for(int a=0;a<ids.Length;a+=7)for(int b=a+1;b<ids.Length;b+=11)
        maxError=Mathf.Max(maxError,Mathf.Abs(Vector3.Distance(original[ids[a]],original[ids[b]])-Vector3.Distance(v[ids[a]],v[ids[b]])));
      }
      UnityEngine.Object.DestroyImmediate(baked);
     }
     Check(maxMotion>1,"Presidential run actually moves arm: "+maxMotion.ToString("F2")+" degrees");
     Check(maxError<.0001f,"Presidential actual run: 12 samples, max pad shape error="+maxError.ToString("G9")+"m");UnityEngine.Object.DestroyImmediate(baseline);UnityEngine.Object.DestroyImmediate(cameraGO);UnityEngine.Object.DestroyImmediate(lightGO);
    } else {
     for(int frame=0;frame<3;frame++){playable.SetTime(clip.length*frame/3.0);graph.Evaluate(0);var baked=new Mesh();smr.BakeMesh(baked);Check(baked.vertices.All(v=>float.IsFinite(v.x)&&float.IsFinite(v.y)&&float.IsFinite(v.z)),key+" finite running deformation "+frame);UnityEngine.Object.DestroyImmediate(baked);}
    }
    graph.Destroy();UnityEngine.Object.DestroyImmediate(go);
   }
   Log.AppendLine("COMPLETE: asset import and existing Humanoid running animation validation passed. No scene was saved.");File.WriteAllText(Out+"UNITY_VALIDATION.txt",Log.ToString());Debug.Log(Log.ToString());
  } catch(Exception ex) {Log.AppendLine(ex.ToString());File.WriteAllText(Out+"UNITY_VALIDATION.txt",Log.ToString());Debug.LogError(Log.ToString());EditorApplication.Exit(1);}
 }
}
