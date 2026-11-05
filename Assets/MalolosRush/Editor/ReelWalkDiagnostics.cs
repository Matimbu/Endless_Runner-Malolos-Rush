#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.Animations;
using UnityEngine.Playables;
public static class ReelWalkDiagnostics
{
 public static string Measure(string clipName)
 {
 var g=Object.Instantiate(Resources.Load<GameObject>("ReelModels/_cast/Reel_SK_Barong_M_Player_Barong_M"));var a=g.GetComponentInChildren<Animator>();a.runtimeAnimatorController=null;a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;
 var clip=Resources.Load<AnimationClip>("ReelClips/"+clipName);var graph=PlayableGraph.Create("WalkMeasure");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);var cp=AnimationClipPlayable.Create(graph,clip);cp.SetSpeed(0);var output=AnimationPlayableOutput.Create(graph,"Test",a);output.SetSourcePlayable(cp);graph.Play();
 var ids=new[]{HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.LeftUpperArm,HumanBodyBones.RightUpperArm};
 var poses=new Quaternion[ids.Length];cp.SetTime(clip.length-.001f);graph.Evaluate(0);for(int i=0;i<ids.Length;i++)poses[i]=a.GetBoneTransform(ids[i]).localRotation;
 cp.SetTime(.001f);graph.Evaluate(0);float max=0;for(int i=0;i<ids.Length;i++)max=Mathf.Max(max,Quaternion.Angle(poses[i],a.GetBoneTransform(ids[i]).localRotation));
 graph.Destroy();Object.DestroyImmediate(g);return clipName+" seam max limb angle="+max.ToString("0.00")+" degrees";
 }
}
public sealed class ReelLiveValidation : MonoBehaviour
{
 public static string LastResult="";
 public static void Run(){var g=new GameObject("ReelLiveValidation");g.AddComponent<ReelLiveValidation>().StartCoroutine(Check());}
 static System.Collections.IEnumerator Check()
 {
  LastResult="running";
  var d=ScriptableObject.CreateInstance<HeritageReelDefinition>();d.title="Walk validation";d.reelId="walk_validation";d.actorsAlwaysVisible=true;
  d.shots=new[]{new HeritageReelDefinition.Shot{duration=7,camFrom=new Vector3(0,1.3f,8),camTo=new Vector3(0,1.3f,8),lookFrom=Vector3.up,lookTo=Vector3.up}};
  d.actors=new[]{new HeritageReelDefinition.Actor{label="LIVE WALK",modelResource="ReelModels/_cast/Reel_SK_Barong_M_Player_Barong_M",pos=new Vector3(-3,0,0),walk=Vector3.right*1.35f}};
  var walk=HeritageReelPlayer.Play(d);
  var vote=HeritageReelPlayer.Play(Resources.Load<HeritageReelDefinition>("HeritageReels/Reel_Barasoain"));vote.Seek(13.2f);
  var anim=walk.GetComponentInChildren<Animator>();var bone=anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
  float elapsed=0,maxRate=0,totalMotion=0;int frames=0;var previous=bone.localRotation;
  while(elapsed<4.1f){yield return new WaitForEndOfFrame();float dt=Time.unscaledDeltaTime;elapsed+=dt;float delta=Quaternion.Angle(previous,bone.localRotation);if(frames>3){maxRate=Mathf.Max(maxRate,delta/Mathf.Max(.001f,dt));totalMotion+=delta;}previous=bone.localRotation;frames++;}
  var audio=vote.GetComponent<AudioSource>();bool returned=audio!=null&&audio.clip!=null&&audio.clip.name=="Barasoain_1"&&audio.isPlaying;
  LastResult="live done: frames="+frames+", limb motion="+totalMotion.ToString("0.0")+"deg, max angular rate="+maxRate.ToString("0.0")+"deg/s, transition returned="+returned;
  System.IO.File.WriteAllText("Logs/ReelCapture/walk_audio_live_validation.txt",LastResult);Debug.Log(LastResult);
  walk.Close();vote.Close();Object.Destroy(d);Object.Destroy(Object.FindFirstObjectByType<ReelLiveValidation>().gameObject);
 }
}
#endif

