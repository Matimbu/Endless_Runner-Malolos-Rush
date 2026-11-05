#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
[InitializeOnLoad]
public static class ReelMythSoundtrackValidation
{
 const string Armed="ReelMythSoundtrackValidation.Armed";
 static ReelMythSoundtrackValidation(){EditorApplication.playModeStateChanged+=State;EditorApplication.delayCall+=Start;EditorApplication.update+=Poll;}
 static void Start(){if(!File.Exists("Library/ReelMythSoundtrackValidation.request"))return;File.Delete("Library/ReelMythSoundtrackValidation.request");SessionState.SetBool(Armed,true);EditorApplication.isPlaying=true;}
 static void State(PlayModeStateChange s){if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Armed,false))EditorApplication.delayCall+=Check;}
 static void Check()
 {
  try
  {
   var myths=Resources.LoadAll<HeritageReelDefinition>("HeritageReels").Where(d=>d.separateStampSound).OrderBy(d=>d.name).ToArray();
   foreach(var d in myths)
   {
    if(Mathf.Abs(d.TotalDuration/HeritageReelPlayer.PlaybackRate-16)>.01f)throw new System.Exception("Wrong duration "+d.name);
    if(d.actors.Any(a=>(a.modelResource??"").Contains("Street")||(a.modelResource??"").Contains("Student")||(a.modelResource??"").Contains("Reel_SK_Barong_M_Player_Barong_M")||(a.modelResource??"").Contains("Reel_SK_Farmer_M")))throw new System.Exception("Modern costume remains");
    var p=HeritageReelPlayer.Play(d);p.Paused=true;
    var music=p.GetComponent<AudioSource>();p.Seek(.4f);if(music.clip.name!="Myth_Courage"||Mathf.Abs(music.time-.5f)>.08f)throw new System.Exception("MYTH cue failed");
    p.Seek(6.8f);if(music.clip.name!="Fact_Royal"||Mathf.Abs(music.time-.5f)>.08f)throw new System.Exception("FACT cue failed");
    int fact=System.Array.FindIndex(d.shots,x=>x.stamp==HeritageReelDefinition.Shot.Stamp.Fact);float at=.35f;for(int i=0;i<fact;i++)at+=d.shots[i].duration;p.Seek(at);
    var sfx=p.GetComponents<AudioSource>().First(a=>a.clip!=null&&a.clip.name=="Myth_Session");if(Mathf.Abs(sfx.time-4.925f)>.08f)throw new System.Exception("Separate fact SFX failed");p.Close();
   }
   var bar=Resources.Load<HeritageReelDefinition>("HeritageReels/Reel_Barasoain");var player=HeritageReelPlayer.Play(bar);player.Paused=true;var actor=bar.actors.First(a=>a.label=="AGUINALDO");var action=actor.actions.Last(a=>a.kind==HeritageReelDefinition.ActorAction.Kind.Walk);float t=action.at+.3f;for(int i=0;i<action.shot-1;i++)t+=bar.shots[i].duration;
   var root=player.GetComponentsInChildren<Transform>(true).First(x=>x.name=="AGUINALDO");player.Seek(t);var first=root.localPosition;player.Seek(t+.2f);float speed=Vector3.Distance(first,root.localPosition)/.2f*HeritageReelPlayer.PlaybackRate;if(speed>1.1f)throw new System.Exception("Aguinaldo still too fast: "+speed);player.Close();
   File.WriteAllText("Logs/ReelCastInspection/myth_soundtrack_validation.txt","PASS "+myths.Length+" myth reels: 16 real seconds, Courage->Royal at8s, independent factSFX, no modern cast; Aguinaldo real walk="+speed+"m/s");
   HeritageReelCapture.RunMany(myths.Select(d=>d.name).ToArray(),myths.Select(d=>new[]{1f,6.8f,10f}).ToArray(),myths.Select(d=>"musicfix_"+d.name).ToArray());SessionState.SetBool("ReelMythSoundtrackValidation.Capturing",true);
  }
  catch(System.Exception e){File.WriteAllText("Logs/ReelCastInspection/myth_soundtrack_validation.txt",e.ToString());Debug.LogException(e);SessionState.SetBool(Armed,false);EditorApplication.isPlaying=false;}
 }
 static void Poll(){if(!EditorApplication.isPlaying||!SessionState.GetBool(Armed,false)||!SessionState.GetBool("ReelMythSoundtrackValidation.Capturing",false)||!HeritageReelCapture.LastResult.StartsWith("batch done"))return;File.AppendAllText("Logs/ReelCastInspection/myth_soundtrack_validation.txt","; "+HeritageReelCapture.LastResult);SessionState.SetBool(Armed,false);SessionState.SetBool("ReelMythSoundtrackValidation.Capturing",false);EditorApplication.isPlaying=false;}
}
#endif


