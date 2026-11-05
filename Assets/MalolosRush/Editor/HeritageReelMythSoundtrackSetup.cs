#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
using System.Text;
[InitializeOnLoad]
public static class HeritageReelMythSoundtrackSetup
{
 const string Backup="_Backups/2026-11-05_MythMusicWalkPace/";
 static HeritageReelMythSoundtrackSetup(){EditorApplication.delayCall+=Auto;}
 static void Auto(){if(!File.Exists("Library/ReelMythSoundtrack.request"))return;File.Delete("Library/ReelMythSoundtrack.request");try{Apply();}catch(System.Exception e){File.WriteAllText("Logs/ReelCastInspection/myth_soundtrack.txt",e.ToString());Debug.LogException(e);}}
 [MenuItem("Tools/Malolos Rush/Heritage Reels/Apply Courage MYTH and Royal FACT timing")]
 public static void Apply()
 {
  Directory.CreateDirectory(Backup);var report=new StringBuilder();
  float[] mythCuts=Analyze("Myth_Courage",report),factCuts=Analyze("Fact_Royal",report);
  foreach(var guid in AssetDatabase.FindAssets("t:HeritageReelDefinition",new[]{"Assets/MalolosRush/UI/Resources/HeritageReels"}))
  {
   string path=AssetDatabase.GUIDToAssetPath(guid);var d=AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>(path);
   string backup=Backup+d.name+".asset.bak";if(!File.Exists(backup))File.Copy(path,backup);
   bool changed=false;
   foreach(var a in d.actors){string label=(a.label??"").ToUpperInvariant(),model=a.modelResource??"";if(label.Contains("AGUINALDO")||model.Contains("Katipunero")||model.Contains("Farmer")){a.walkClip="ReelClips/Cast/pedro";changed=true;}}
   int fact=System.Array.FindIndex(d.shots,s=>s.stamp==HeritageReelDefinition.Shot.Stamp.Fact);
   if(fact>0)
   {
    var old=d.shots.Select(s=>s.duration).ToArray();
    Retime(d,0,fact,mythCuts);Retime(d,fact,d.shots.Length-fact,factCuts);
    foreach(var actor in d.actors)
    {
     string model=actor.modelResource??"";
     if(model.Contains("Street")||model.Contains("Student")||model.Contains("PencilSkirt")||model.Contains("Reel_SK_Barong_M_Player_Barong_M")){actor.modelResource="ReelModels/_cast/Mixamo_20261104/bautista/Reel_bautista";report.AppendLine(d.name+" replaced modern outfit: "+actor.label);}
     if(model.Contains("Reel_SK_Farmer_M")){actor.modelResource="ReelModels/_cast/Mixamo_20261104/pedro/Reel_pedro";report.AppendLine(d.name+" replaced legacy Farmer/shorts mesh: "+actor.label);}
     foreach(var action in actor.actions??new HeritageReelDefinition.ActorAction[0]){int i=action.shot-1;if(i<0||i>=old.Length)continue;float ratio=d.shots[i].duration/old[i];action.at*=ratio;action.duration*=ratio;}
    }
    foreach(var ambient in d.ambient??new HeritageReelDefinition.Ambient[0])if(ambient.resource!=null){ambient.resource=ambient.resource.Replace("ReelModels/_cast/Reel_SK_Street_M_Player_Street_M","ReelModels/_cast/Reel_SK_Barong_M_Player_Barong_M").Replace("ReelModels/_cast/Reel_Skin_Student_Female_Player_Default_F_PencilSkirt_v06","ReelModels/_cast/Reel_BaroSaya_F_v01").Replace("ReelModels/_cast/Reel_SK_Barong_M_Player_Barong_M","ReelModels/_cast/Mixamo_20261104/bautista/Reel_bautista");}
    d.musicCues=new[]{new HeritageReelDefinition.MusicCue{shot=1,resource="ReelMusic/Myth_Courage",duration=8,oneShot=true},new HeritageReelDefinition.MusicCue{shot=fact+1,resource="ReelMusic/Fact_Royal",duration=8,oneShot=true}};
    d.separateStampSound=true;d.musicVolume=.16f;changed=true;
    report.AppendLine(d.name+": MYTH 0-8s Courage, FACT 8-16s Royal, source timeline "+d.TotalDuration+"s; separate trivia SFX");
   }
   if(changed)EditorUtility.SetDirty(d);
  }
  AssetDatabase.SaveAssets();File.WriteAllText("Logs/ReelCastInspection/myth_soundtrack.txt",report.ToString());Debug.Log(report.ToString());
 }
 static void Retime(HeritageReelDefinition d,int start,int count,float[] cuts)
 {
  float previous=0;for(int n=0;n<count;n++){float end=n==count-1?8f:count==3?cuts[n]:8f*(n+1)/count;d.shots[start+n].duration=(end-previous)*HeritageReelPlayer.PlaybackRate;previous=end;}
 }
 static float[] Analyze(string name,StringBuilder report)
 {
  var c=Resources.Load<AudioClip>("ReelMusic/"+name);c.LoadAudioData();var samples=new float[Mathf.Min(c.samples,c.frequency*8)*c.channels];c.GetData(samples,0);
  int hop=Mathf.Max(1,c.frequency*c.channels/20);int count=samples.Length/hop;var rms=new float[count];
  for(int i=0;i<count;i++){double sum=0;for(int j=0;j<hop;j++){float v=samples[i*hop+j];sum+=v*v;}rms[i]=Mathf.Sqrt((float)(sum/hop));}
  var cuts=new[]{Pick(rms,2.8f,2.3f,3.5f),Pick(rms,5.6f,5f,6.5f)};
  report.AppendLine(name+" full="+c.length+"s; first8s excerpt; energy-onset cut candidates="+cuts[0]+", "+cuts[1]+"s (listening review still needed)");return cuts;
 }
 static float Pick(float[] rms,float target,float from,float to)
 {
  float best=-1,at=target;for(int i=Mathf.Max(1,Mathf.RoundToInt(from*20));i<Mathf.Min(rms.Length,Mathf.RoundToInt(to*20));i++){float novelty=Mathf.Max(0,rms[i]-rms[i-1]);float score=novelty/(1+Mathf.Abs(i/20f-target));if(score>best){best=score;at=i/20f;}}return at;
 }
}
#endif


