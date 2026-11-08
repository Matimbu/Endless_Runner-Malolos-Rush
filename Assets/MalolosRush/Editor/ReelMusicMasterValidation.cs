#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using System.IO;
using System.Linq;
[InitializeOnLoad]
public static class ReelMusicMasterValidation
{
 const string Armed="ReelMusicMasterValidation.Armed";
 static ReelMusicMasterValidation(){EditorApplication.playModeStateChanged+=State;EditorApplication.update+=Poll;EditorApplication.delayCall+=Start;}
 static void Start(){if(!File.Exists("Library/ReelMusicMasterValidation.request"))return;if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;return;}File.Delete("Library/ReelMusicMasterValidation.request");SessionState.SetBool(Armed,true);EditorApplication.isPlaying=true;}
 static void State(PlayModeStateChange s){if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Armed,false))EditorApplication.delayCall+=()=>{var go=new GameObject("ReelMusicMasterValidation");Object.DontDestroyOnLoad(go);go.AddComponent<ReelMusicMasterLive>().StartCoroutine(ReelMusicMasterLive.Check());};}
 static void Poll(){if(!EditorApplication.isPlaying&&!EditorApplication.isCompiling)Start();if(!EditorApplication.isPlaying||!SessionState.GetBool("ReelMusicMasterValidation.Capturing",false)||!HeritageReelCapture.LastResult.StartsWith("batch done"))return;File.AppendAllText("Logs/ReelCastInspection/music_master_validation.txt","; "+HeritageReelCapture.LastResult);SessionState.SetBool(Armed,false);SessionState.SetBool("ReelMusicMasterValidation.Capturing",false);EditorApplication.isPlaying=false;}
 public static void Fail(System.Exception e){File.WriteAllText("Logs/ReelCastInspection/music_master_validation.txt",e.ToString());Debug.LogException(e);SessionState.SetBool(Armed,false);EditorApplication.isPlaying=false;}
}
public sealed class ReelMusicMasterLive:MonoBehaviour
{
 public static System.Collections.IEnumerator Check()
 {
  float bootUntil=Time.realtimeSinceStartup+5f;while(Time.realtimeSinceStartup<bootUntil)yield return null;
  string[] files={"Reel_Katipunero","Reel_GoldenCrown","Reel_SingkabanOutfit","Reel_HeneralLuna","Reel_PresidentialOutfit","Reel_MarceloStatue","Reel_SingkabanPowerUp"};
  HeritageReelPlayer live=null;
  try
  {
   foreach(var file in files)
   {
    var d=Resources.Load<HeritageReelDefinition>("HeritageReels/"+file);if(d==null||!d.IsPlayable||d.musicTimeline==null)throw new System.Exception("Unplayable music master "+file);
    if(d.isOutfitShowcase&&(d.TotalDuration<10||d.TotalDuration>15))throw new System.Exception("Outfit length "+d.TotalDuration);
    if(Mathf.Abs(d.TotalDuration-d.soundtrackDuration)>.01f)throw new System.Exception("Soundtrack duration mismatch");
    var audioTrack=d.musicTimeline.GetOutputTracks().OfType<AudioTrack>().First();var clip=audioTrack.GetClips().Single();if(clip.timeScale!=1||Mathf.Abs((float)clip.duration-d.TotalDuration)>.01f)throw new System.Exception("Audio stretched or wrong length");
    var p=HeritageReelPlayer.Play(d);p.Paused=true;p.Seek(1f);var director=p.GetComponent<PlayableDirector>();if(director==null||Mathf.Abs((float)director.time-1f)>.01f)throw new System.Exception("Director seek mismatch");
    if(!p.GetComponentsInChildren<Component>(true).Any(c=>c!=null&&c.GetType().FullName=="Unity.Cinemachine.CinemachineCamera"))throw new System.Exception("Cinemachine missing");
    string detail=file;
    foreach(var a in p.GetComponentsInChildren<Animator>(true))detail+=" / animator "+a.name+" scale="+a.transform.localScale;
    foreach(var r in p.GetComponentsInChildren<SkinnedMeshRenderer>(true))detail+=" / mesh "+r.name+" size="+r.bounds.size;
    File.AppendAllText("Logs/ReelCastInspection/music_master_details.txt",detail+"\n");
    p.Close();
   }
   live=HeritageReelPlayer.Play(Resources.Load<HeritageReelDefinition>("HeritageReels/Reel_Katipunero"));live.Paused=true;live.Seek(.5f);
  }
  catch(System.Exception e){ReelMusicMasterValidation.Fail(e);yield break;}
  for(int i=0;i<5;i++)yield return null;
  var master=live.GetComponent<PlayableDirector>();live.Paused=false;double start=master.time;float wall=Time.realtimeSinceStartup;
  while(Time.realtimeSinceStartup-wall<1.2f)yield return null;
  double rate=(master.time-start)/(Time.realtimeSinceStartup-wall);
  File.WriteAllText("Logs/ReelCastInspection/music_master_clock.txt","rate="+rate+" state="+master.state+" time="+master.time+" dsp="+AudioSettings.dspTime+" paused="+live.Paused+" active="+live.isActiveAndEnabled);live.Close();if(rate<.9||rate>1.1){ReelMusicMasterValidation.Fail(new System.Exception("Bad live soundtrack clock rate "+rate));yield break;}File.WriteAllText("Logs/ReelCastInspection/music_master_validation.txt","PASS seven soundtrack-master reels: fixed duration, no audio stretch, seek, Cinemachine; live DSP timeline rate="+rate);
  var times=files.Select(file=>{var d=Resources.Load<HeritageReelDefinition>("HeritageReels/"+file);return new[]{.8f,d.TotalDuration*.55f,Mathf.Max(1f,d.TotalDuration-1.2f)};}).ToArray();
  HeritageReelCapture.RunMany(files,times,files.Select(file=>"musicmaster_"+file).ToArray());SessionState.SetBool("ReelMusicMasterValidation.Capturing",true);
 }
}
#endif

 



 


