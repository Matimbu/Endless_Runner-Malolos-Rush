#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;
using System.Reflection;
[InitializeOnLoad]
public static class ReelPacingPreview
{
 const string Armed="ReelPacingPreview.Armed";
 static ReelPacingPreview(){EditorApplication.playModeStateChanged+=State;EditorApplication.delayCall+=Start;}
 static void Start(){if(!File.Exists("Library/ReelPacingPreview.request"))return;File.Delete("Library/ReelPacingPreview.request");SessionState.SetBool(Armed,true);EditorApplication.isPlaying=true;}
 static void State(PlayModeStateChange s){if(s!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Armed,false))return;EditorApplication.delayCall+=()=>{new GameObject("ReelPacingValidation").AddComponent<ReelPacingValidation>().StartCoroutine(ReelPacingValidation.Check());};}
 public static void Complete(){SessionState.SetBool(Armed,false);EditorApplication.isPlaying=false;}
}
public sealed class ReelPacingValidation:MonoBehaviour
{
 public static System.Collections.IEnumerator Check()
 {
  var d=ScriptableObject.CreateInstance<HeritageReelDefinition>();d.title="Pacing test";d.actorsAlwaysVisible=true;
  d.shots=new[]{new HeritageReelDefinition.Shot{duration=2.4f,camFrom=new Vector3(-1,1.5f,5),camTo=new Vector3(1,1.5f,5),lookFrom=Vector3.up,lookTo=Vector3.up,sway=.01f}};
  d.actors=new[]{new HeritageReelDefinition.Actor{label="TEST",modelResource="ReelModels/_cast/Mixamo_20261104/pedro/Reel_pedro",actions=new[]{new HeritageReelDefinition.ActorAction{shot=1,kind=HeritageReelDefinition.ActorAction.Kind.Clap,duration=2.4f}}}};
  var p=HeritageReelPlayer.Play(d);var vote=HeritageReelPlayer.Play(Resources.Load<HeritageReelDefinition>("HeritageReels/Reel_Barasoain"));vote.Seek(13.1f);
  var flags=BindingFlags.NonPublic|BindingFlags.Instance;var clock=typeof(HeritageReelPlayer).GetField("t",flags);var camera=(Camera)typeof(HeritageReelPlayer).GetField("cam",flags).GetValue(p);
  p.Paused=true;vote.Paused=true;for(int warm=0;warm<5;warm++)yield return new WaitForEndOfFrame();p.Seek(0);vote.Seek(13.1f);p.Paused=false;vote.Paused=false;
  float elapsed=0;float early=0;float priorClock=0;Vector3 hold=Vector3.zero;
  while(elapsed<4.1f){yield return new WaitForEndOfFrame();elapsed+=Time.unscaledDeltaTime;float currentClock=(float)clock.GetValue(p);if(currentClock<2.3f)early=(currentClock-priorClock)/Mathf.Max(.001f,Mathf.Min(Time.unscaledDeltaTime,.1f));priorClock=currentClock;if(elapsed>3.5f && hold==Vector3.zero)hold=camera.transform.position;}
  var audio=vote.GetComponent<AudioSource>();float drift=Vector3.Distance(hold,camera.transform.position);
  string report="PlaybackRate="+HeritageReelPlayer.PlaybackRate+"; measured early clock rate="+early+"; final camera drift="+drift+"m; transition returned="+(audio.clip!=null&&audio.clip.name=="Barasoain_1")+"; music pitch="+audio.pitch;
  File.WriteAllText("Logs/ReelCastInspection/pacing.txt",report);Debug.Log(report);p.Close();vote.Close();Object.Destroy(d);
  HeritageReelCapture.RunMany(new[]{"Reel_Barasoain","Reel_MarceloStatue"},new[]{new[]{11.7f,12.2f,28.8f,29.7f},new[]{22.5f,24.8f}},new[]{"pacing_barasoain","pacing_marcelo"});
  while(!HeritageReelCapture.LastResult.StartsWith("batch done"))yield return null;
  File.AppendAllText("Logs/ReelCastInspection/pacing.txt","; "+HeritageReelCapture.LastResult);ReelPacingPreview.Complete();
 }
}
#endif

