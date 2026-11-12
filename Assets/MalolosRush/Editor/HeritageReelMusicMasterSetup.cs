#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.Timeline;
using System.IO;
using System.Linq;
using System.Text;
[InitializeOnLoad]
public static class HeritageReelMusicMasterSetup
{
 const string Root="Assets/MalolosRush/Art/Reels/Resources/";
 const string Reels="Assets/MalolosRush/UI/Resources/HeritageReels/";
 const string Backup="_Backups/2026-11-05_MusicMasterTimeline/";
 [System.Serializable] public class Plan {public string source;public float start,duration;public float[] cuts;public string review;}
 static HeritageReelMusicMasterSetup(){EditorApplication.delayCall+=Auto;}
 static void Auto(){if(!File.Exists("Library/ReelMusicMasterSetup.request"))return;if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;EditorApplication.delayCall+=Auto;return;}File.Delete("Library/ReelMusicMasterSetup.request");try{Apply();}catch(System.Exception e){File.WriteAllText("Logs/ReelCastInspection/music_master_setup.txt",e.ToString());Debug.LogException(e);}}
 static void Back(string path){string target=Backup+Path.GetFileName(path)+".bak";if(File.Exists(path)&&!File.Exists(target))File.Copy(path,target);}
 [MenuItem("Tools/Malolos Rush/Heritage Reels/Apply music-master showcases and Singkaban release")]
 public static void Apply()
 {
  Directory.CreateDirectory(Backup);Directory.CreateDirectory(Root+"ReelTimelines");Directory.CreateDirectory(Root+"ReelMusic/Excerpts");
  var report=new StringBuilder();
  string katResource=Excerpt("Katipunero","Assets/MalolosRush/Art/Reels/AudioSources/Katipunero_Full.mp3",report);
  string royalResource=Excerpt("Royal_Outfits",Root+"ReelMusic/Fact_Royal.mp3",report);
  var kat=Get("Reel_Katipunero");
  Showcase(kat,"Katipunero & Farmer",katResource,new[]{new HeritageReelDefinition.Actor{label="KATIPUNERO",modelResource="ReelModels/_cast/Reel_Skin_Katipunero_SK_Katipunero_Mixamo_RideSkin 1",pos=new Vector3(-.55f,0,0)},new HeritageReelDefinition.Actor{label="FARMER",modelResource="ReelModels/_cast/Mixamo_20261104/bautista/Reel_bautista",pos=new Vector3(.55f,0,0)}},"Game costume interpretation",report);
  var golden=Get("Reel_GoldenCrown","golden_crown");golden.unlockRule=HeritageReelDefinition.UnlockRule.SkinOwned;golden.unlockId="Skin_Singkaban_F_Test";golden.unlockHint="Unlock the Singkaban Festival Traje de Mestiza";
  Showcase(golden,"Singkaban Festival Traje de Mestiza",royalResource,new[]{new HeritageReelDefinition.Actor{label="SINGKABAN FESTIVAL TRAJE DE MESTIZA",modelResource="ReelModels/_cast/Reel_Skin_Singkaban_F_Test_Player_Singkaban_F_Royal_v01"}},"Singkaban festival Filipiniana gown",report);
  string festival=CopySkin("SK_Festival_M","Reel_Festival_MusicMaster");
  var sing=Get("Reel_SingkabanOutfit");sing.unlockRule=HeritageReelDefinition.UnlockRule.SkinOwned;sing.unlockId="SK_Festival_M";sing.unlockHint="Unlock the Singkaban Festival Barong";
  Showcase(sing,"Singkaban Festival Barong",royalResource,new[]{new HeritageReelDefinition.Actor{label="SINGKABAN FESTIVAL BARONG",modelResource=festival}},"Blue, green and gold festival costume",report);
  Historical("Reel_HeneralLuna","Assets/MalolosRush/Art/Reels/AudioSources/Luna_Full.mp3",report);
  Historical("Reel_PresidentialOutfit","Assets/MalolosRush/Art/Reels/AudioSources/Aguinaldo_Full.mp3",report);
  var president=Get("Reel_PresidentialOutfit");if(president.shots.Length>2){var close=president.shots[2];close.camFrom=new Vector3(.2f,1.45f,2.2f);close.camTo=new Vector3(0,1.4f,1.9f);close.lookFrom=new Vector3(0,1.15f,0);close.lookTo=new Vector3(0,1.15f,0);EditorUtility.SetDirty(president);}
  Historical("Reel_MarceloStatue",Root+"ReelMusic/Marcelo.mp3",report);
  Culture(report);
  var catalog=HeritageMuseumCatalog.Load();Back(AssetDatabase.GetAssetPath(catalog));
  foreach(var e in catalog.entries)
  {
   if(e.id=="golden_crown"){e.displayName="Singkaban Festival Traje de Mestiza";e.reelId="golden_crown";e.ownedSkinId="Skin_Singkaban_F_Test";e.requirement="Unlock the Singkaban Festival Traje de Mestiza";e.teaser="Female Singkaban Filipiniana gown";}
   if(e.id=="singkaban_suit"){e.displayName="Singkaban Festival Barong";e.reelId="singkaban_outfit";e.teaser="Male Singkaban festival barong";}
  }
  EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();report.AppendLine("Pedro Paterno / Officer card unchanged: DON deferred naming and scene.");
  File.WriteAllText("Logs/ReelCastInspection/music_master_setup.txt",report.ToString());Debug.Log(report.ToString());
 }
 static HeritageReelDefinition Get(string file,string id=null)
 {
  string p=Reels+file+".asset";Back(p);var d=AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>(p);if(d==null){d=ScriptableObject.CreateInstance<HeritageReelDefinition>();d.reelId=id;AssetDatabase.CreateAsset(d,p);}return d;
 }
 static string CopySkin(string id,string name)
 {
  const string dir="ReelModels/_cast/MusicMaster/";Directory.CreateDirectory(Root+dir);
  var skin=AssetDatabase.LoadAssetAtPath<SkinDefinition>("Assets/MalolosRush/Data/Skins/"+id+".asset");
  var source=string.IsNullOrEmpty(skin.previewResourcePath)?skin.visualPrefab:Resources.Load<GameObject>(skin.previewResourcePath);if(source==null)throw new System.Exception("Missing "+id);
  var copy=Object.Instantiate(source);copy.name=name;
  foreach(var script in copy.GetComponentsInChildren<MonoBehaviour>(true))Object.DestroyImmediate(script);
  foreach(var col in copy.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(col);
  foreach(var body in copy.GetComponentsInChildren<Rigidbody>(true))Object.DestroyImmediate(body);
  PrefabUtility.SaveAsPrefabAsset(copy,Root+dir+name+".prefab");Object.DestroyImmediate(copy);return dir+name;
 }
 static void Showcase(HeritageReelDefinition d,string title,string resource,HeritageReelDefinition.Actor[] actors,string label,StringBuilder report)
 {
  var audio=Resources.Load<AudioClip>(resource);var plan=JsonUtility.FromJson<Plan>(File.ReadAllText(Root+resource+".plan.json"));
  d.title=title;d.era="Outfit showcase";d.isOutfitShowcase=true;d.stagePrefab=null;d.stageResource="";d.stageShots="";d.props=new HeritageReelDefinition.Prop[0];d.ambient=new HeritageReelDefinition.Ambient[0];d.actors=actors;d.actorsAlwaysVisible=true;d.animatorController=null;d.nearClip=.03f;d.bigGround=false;d.groundColor=new Color(.21f,.24f,.23f);d.backdrop=new Color(.35f,.4f,.43f);d.cinematic=true;d.filmGrain=false;d.reconstructionNotice="GAME COSTUME SHOWCASE";
  float x=title=="Singkaban Festival Traje de Mestiza"?-1:1;float previous=0;var ends=plan.cuts.Concat(new[]{audio.length}).ToArray();
  var from=new[]{new Vector3(-x*.8f,1.1f,4.9f),new Vector3(x*.8f,1.35f,3.5f),new Vector3(x*1.8f,1.2f,3.7f),new Vector3(-x*.5f,1.0f,3.9f),new Vector3(0,1.2f,4.7f)};
  var to=new[]{new Vector3(-x*.5f,1.15f,4.5f),new Vector3(x*.6f,1.35f,3.35f),new Vector3(x*1.2f,1.3f,3.6f),new Vector3(-x*.3f,1.05f,3.75f),new Vector3(0,1.25f,4.8f)};
  d.shots=new HeritageReelDefinition.Shot[5];for(int i=0;i<5;i++){d.shots[i]=new HeritageReelDefinition.Shot{duration=ends[i]-previous,camFrom=from[i],camTo=to[i],lookFrom=new Vector3(0,i==1?1.15f:.95f,0),lookTo=new Vector3(0,i==1?1.15f:.95f,0),fov=actors.Length>1?45:38,sway=.003f,ease=HeritageReelDefinition.Shot.EaseKind.Smooth,caption=i==4?title+"\n"+label:"",cite=i==4?"Game costume showcase / stylized interpretation":"",transition=i==0?HeritageReelDefinition.Shot.Cut.Hard:HeritageReelDefinition.Shot.Cut.Dissolve};previous=ends[i];}
  foreach(var actor in actors){actor.shots="1-5";actor.walk=Vector3.zero;actor.actions=new HeritageReelDefinition.ActorAction[0];}
  d.endTitle=title;d.endCaption=label;d.sourceNotes+="\n5 Nov: fixed musical excerpt outfit showcase; costumes are game interpretations, not identified historical eyewitnesses.";
  AttachTimeline(d,audio,resource,report);
 }
 static void Historical(string name,string source,StringBuilder report)
 {
  var d=Get(name);var audio=AssetDatabase.LoadAssetAtPath<AudioClip>(source);if(audio==null)throw new System.Exception("Missing historical soundtrack: "+source);
  float scale=audio.length/d.TotalDuration;var old=d.shots.Select(s=>s.duration).ToArray();foreach(var shot in d.shots)shot.duration*=scale;
  foreach(var actor in d.actors)foreach(var a in actor.actions??new HeritageReelDefinition.ActorAction[0]){int i=a.shot-1;if(i>=0&&i<old.Length){float k=d.shots[i].duration/old[i];a.at*=k;a.duration*=k;}}
  AttachTimeline(d,audio,null,report);report.AppendLine(name+": full soundtrack preserved "+audio.length+"s");
 }
 static void AttachTimeline(HeritageReelDefinition d,AudioClip audio,string resource,StringBuilder report)
 {
  string p=Root+"ReelTimelines/"+d.name+".playable";var timeline=AssetDatabase.LoadAssetAtPath<TimelineAsset>(p);if(timeline==null){timeline=ScriptableObject.CreateInstance<TimelineAsset>();AssetDatabase.CreateAsset(timeline,p);}else foreach(var track in timeline.GetRootTracks().ToArray())timeline.DeleteTrack(track);
  timeline.durationMode=TimelineAsset.DurationMode.FixedLength;timeline.fixedDuration=audio.length;
  var audioTrack=timeline.CreateTrack<AudioTrack>(null,"MASTER SOUNDTRACK / original speed");var audioClip=audioTrack.CreateClip<AudioPlayableAsset>();((AudioPlayableAsset)audioClip.asset).clip=audio;((AudioPlayableAsset)audioClip.asset).loop=false;audioClip.start=0;audioClip.duration=audio.length;audioClip.timeScale=1;audioClip.easeOutDuration=.18;
  float start=0;var markers=timeline.CreateTrack<MarkerTrack>(null,"CAMERA CUTS / educational reveals");for(int i=0;i<d.shots.Length;i++){var marker=markers.CreateMarker<HeritageReelShotMarker>(start);marker.shotNumber=i+1;marker.note=d.shots[i].caption;start+=d.shots[i].duration;}
  if(d.isOutfitShowcase)foreach(var actor in d.actors)
  {
   var track=timeline.CreateTrack<AnimationTrack>(null,actor.label);track.trackOffset=TrackOffset.ApplySceneOffsets;var clip=track.CreateClip<AnimationPlayableAsset>();var asset=(AnimationPlayableAsset)clip.asset;asset.clip=Resources.Load<AnimationClip>("ReelClips/Idle");asset.loop=AnimationPlayableAsset.LoopMode.On;asset.applyFootIK=false;asset.removeStartOffset=true;clip.start=0;clip.duration=d.shots.Take(3).Sum(s=>s.duration)+.2;clip.timeScale=.8;
   float accent=d.shots.Take(3).Sum(s=>s.duration);
   var gesture=track.CreateClip<AnimationPlayableAsset>();var g=(AnimationPlayableAsset)gesture.asset;g.clip=Resources.Load<AnimationClip>("ReelClips/Talk_A");g.loop=AnimationPlayableAsset.LoopMode.Off;g.removeStartOffset=true;gesture.start=accent;gesture.duration=1.4;gesture.timeScale=.8;gesture.easeInDuration=.2;gesture.easeOutDuration=.2;
   var settle=track.CreateClip<AnimationPlayableAsset>();var rest=(AnimationPlayableAsset)settle.asset;rest.clip=Resources.Load<AnimationClip>("ReelClips/Idle");rest.loop=AnimationPlayableAsset.LoopMode.On;rest.removeStartOffset=true;settle.start=accent+1.2;settle.duration=audio.length-settle.start;settle.timeScale=.8;settle.easeInDuration=.2;
  }
  d.musicTimeline=timeline;d.soundtrackDuration=audio.length;d.musicVolume=.16f;d.separateStampSound=false;
  d.musicCues=new[]{new HeritageReelDefinition.MusicCue{shot=1,resource=resource??"",duration=audio.length,oneShot=true}};
  // A direct Timeline AudioTrack binding supplies historical people audio even without a Resources cue.
  EditorUtility.SetDirty(timeline);EditorUtility.SetDirty(d);report.AppendLine(d.name+": Timeline/audio/camera duration="+audio.length+"s; pitch/timeScale=1");
 }
 static string Excerpt(string name,string source,StringBuilder report)
 {
  string resource="ReelMusic/Excerpts/"+name;string wav=Root+resource+".wav",json=Root+resource+".plan.json";
  if(File.Exists(wav)&&File.Exists(json)){report.AppendLine(name+": kept locked excerpt "+File.ReadAllText(json));return resource;}
  var audio=AssetDatabase.LoadAssetAtPath<AudioClip>(source);if(audio==null)throw new System.Exception("Missing "+source);audio.LoadAudioData();var all=new float[audio.samples*audio.channels];audio.GetData(all,0);
  int hop=Mathf.Max(1,audio.frequency*audio.channels/20);var envelope=new float[all.Length/hop];for(int i=0;i<envelope.Length;i++){double sum=0;for(int j=0;j<hop;j++){float v=all[i*hop+j];sum+=v*v;}envelope[i]=Mathf.Sqrt((float)(sum/hop));}
  float start=Pick(envelope,0,Mathf.Min(30,audio.length-15),4);float duration=Pick(envelope,start+12,start+15,start+13)-start;duration=Mathf.Clamp(duration,12,15);
  float[] target={duration*.16f,duration*.4f,duration*.64f,duration-3};var cuts=new float[4];for(int i=0;i<4;i++){float lo=i==0?1.5f:cuts[i-1]+1.5f;float hi=i==3?duration-2.8f:target[i]+.35f;cuts[i]=Mathf.Clamp(Pick(envelope,start+Mathf.Max(lo,target[i]-.35f),start+hi,start+target[i])-start,lo,hi);}
  int first=Mathf.RoundToInt(start*audio.frequency)*audio.channels;int count=Mathf.RoundToInt(duration*audio.frequency)*audio.channels;count=Mathf.Min(count,all.Length-first);WriteWav(wav,all,first,count,audio.frequency,audio.channels);
  var plan=new Plan{source=source,start=start,duration=count/(float)(audio.frequency*audio.channels),cuts=cuts,review="Fixed waveform-onset excerpt. Phrase/melody listening review pending; never auto-stretch or reselect on reapply."};File.WriteAllText(json,JsonUtility.ToJson(plan,true));AssetDatabase.ImportAsset(wav);report.AppendLine(name+": froze "+start+"-"+(start+plan.duration)+"s; duration="+plan.duration);return resource;
 }
 static float Pick(float[] env,float lo,float hi,float target){float score=-1,result=lo;for(int i=Mathf.Max(1,Mathf.RoundToInt(lo*20));i<Mathf.Min(env.Length,Mathf.RoundToInt(hi*20));i++){float value=Mathf.Max(0,env[i]-env[i-1])/(1+Mathf.Abs(i/20f-target)*.1f);if(value>score){score=value;result=i/20f;}}return result;}
 static void WriteWav(string path,float[] data,int start,int count,int frequency,int channels){using(var w=new BinaryWriter(File.Create(path))){w.Write(Encoding.ASCII.GetBytes("RIFF"));w.Write(36+count*2);w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)channels);w.Write(frequency);w.Write(frequency*channels*2);w.Write((short)(channels*2));w.Write((short)16);w.Write(Encoding.ASCII.GetBytes("data"));w.Write(count*2);for(int i=0;i<count;i++)w.Write((short)Mathf.RoundToInt(Mathf.Clamp(data[start+i],-1,1)*32767));}}
 static void Culture(StringBuilder report)
 {
  string dir=Root+"ReelModels/singkaban_release_v02/";var model=AssetDatabase.LoadAssetAtPath<GameObject>(dir+"Singkaban_Reel.fbx");if(model==null)throw new System.Exception("Missing fetched Singkaban FBX");var importer=(ModelImporter)AssetImporter.GetAtPath(dir+"Singkaban_Reel.fbx");importer.importAnimation=false;importer.importCameras=false;importer.importLights=false;importer.SaveAndReimport();
  var wrapper=new GameObject("Reel_Singkaban_Release_v02");var inst=Object.Instantiate(model);inst.transform.SetParent(wrapper.transform,false);
  var mat=AssetDatabase.LoadAssetAtPath<Material>(dir+"Palette.mat");if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,dir+"Palette.mat");}mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"Singkaban_Reel.fbm/T_Singkaban_Palette.png"));mat.SetFloat("_Smoothness",.15f);foreach(var r in inst.GetComponentsInChildren<Renderer>(true))r.sharedMaterials=r.sharedMaterials.Select(_=>mat).ToArray();
  PrefabUtility.SaveAsPrefabAsset(wrapper,dir+"Reel_Singkaban_Release_v02.prefab");Object.DestroyImmediate(wrapper);
  var d=Get("Reel_SingkabanPowerUp");d.stageResource="ReelModels/singkaban_release_v02/Reel_Singkaban_Release_v02";d.stagePrefab=null;d.stageShots="";d.fitSize=0;d.stageOffset=Vector3.zero;d.stageYaw=0;d.props=new HeritageReelDefinition.Prop[0];d.actors=new HeritageReelDefinition.Actor[0];d.ambient=new HeritageReelDefinition.Ambient[0];d.cinematic=true;d.bigGround=false;d.backdrop=new Color(.52f,.73f,.82f);d.stripScripts=true;d.animatorController=null;d.isOutfitShowcase=false;
  string musicResource=Excerpt("Culture_Singkaban",Root+"ReelMusic/Shared_Epic.mp3",report);var audio=Resources.Load<AudioClip>(musicResource);float length=audio.length;
  d.shots=new[]{new HeritageReelDefinition.Shot{duration=length*.4f,camFrom=new Vector3(0,3.4f,8.2f),camTo=new Vector3(0,3.25f,7.8f),lookFrom=new Vector3(0,1,-4),lookTo=new Vector3(0,1.1f,-4),fov=44,sway=.003f,caption="Singkaban Festival",cite="Illustrative parade set / not a surveyed historical street"},new HeritageReelDefinition.Shot{duration=length*.6f,camFrom=new Vector3(.5f,2.8f,7.5f),camTo=new Vector3(.2f,2.7f,7.1f),lookFrom=new Vector3(0,1.2f,-3),lookTo=new Vector3(0,1.2f,-3),fov=43,sway=.003f,caption="Singkaban Festival Power-up",cite="Game parade interpretation",transition=HeritageReelDefinition.Shot.Cut.Dissolve}};
  d.sourceNotes+="\n5 Nov: release folder from Matimbu/Malolos-Rush-Assets, branch reels/singkaban-scene-v02 commit16082a5. Static illustrated performers/environment; not rigged dance animation. Gameplay power-up unchanged.";
  AttachTimeline(d,audio,musicResource,report);report.AppendLine("Culture Singkaban Festival Power-up now uses private-repo release prefab.");
 }
}
#endif





 
