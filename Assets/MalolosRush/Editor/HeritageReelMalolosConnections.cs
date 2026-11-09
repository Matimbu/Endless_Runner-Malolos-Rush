#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.IO;
using System.Linq;
using UnityEngine.Timeline;
public static class HeritageReelMalolosConnections
{
 [MenuItem("Tools/Malolos Rush/Heritage Reels/Apply Malolos connections and named music")]
 public static void Apply(){
  Patch("HeneralLuna","heneral luna",new[]{"Antonio Luna served as a delegate to the Malolos Congress in September 1898.","He also served as assistant secretary of war in the revolutionary government.","In October 1898, Luna established the Academia Militar in Malolos.","Today's PMA traces its roots to that Malolos military academy.","Remember Luna's Malolos connection: lawmaking, military training and the Republic."},"NHCP: Antonio Luna marker (2016); Philippine Military Academy history","https://philhistoricsites.nhcp.gov.ph/registry_database/antonio-luna-1866-1899/");
  Patch("Katipunero","katipunero",new[]{"The Katipunan also had roots here in Malolos.","Isidoro Torres of Matimbo joined the Katipunan in 1892, using the name Matang Lawin.","He fought at Barasoain and later served in the Malolos Congress.","This outfit represents revolutionaries; it is not a portrait of Torres.","Malolos remembers Torres through a historical marker at his birthplace."},"NHCP: Heneral Isidoro D. Torres historical marker","https://philhistoricsites.nhcp.gov.ph/registry_database/heneral-isidoro-d-torres/");
  Patch("MarceloStatue","marcelo del pilar",new[]{"Marcelo H. del Pilar helped bring the women of Malolos's cause to Rizal.","He asked Rizal to write to the women who sought access to education.","Rizal answered with his letter to the young women of Malolos, dated 22 February 1889.","Del Pilar's Malolos connection is also a story of education and reform.","This monument recalls his legacy through the pen.","Remember the women of Malolos and their campaign for a school."},"Gemma Cruz Araneta, Manila Bulletin (22 Dec 2022); Rizal's letter (22 Feb 1889)","https://mb.com.ph/2022/12/22/rizal-wrote-to-20-women");
  AssetDatabase.SaveAssets();
 }
 static void Patch(string name,string music,string[] text,string cite,string url){
  var path="Assets/MalolosRush/UI/Resources/HeritageReels/Reel_"+name+".asset";var d=AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>(path);
  var backup="_Backups/2026-11-09_MalolosConnections/"+d.name+".asset";if(!File.Exists(backup))File.Copy(path,backup);
  for(int i=0;i<d.shots.Length;i++){d.shots[i].caption=text[Mathf.Min(i,text.Length-1)];d.shots[i].cite=cite;d.shots[i].chip="";d.shots[i].dateCard="";}
  d.sourceUrls=d.sourceUrls.Concat(new[]{url}).Distinct().ToArray();d.sourceLine="Sources: "+cite;
  string guid=name=="HeneralLuna"?"7e782ca81258d934d95dc7f25fa71183":name=="Katipunero"?"c3dc628b8fd3f514a9962189d72e7b68":"f9c6ac4240f8ca141abab1d938be198d";
  string timelinePath="Assets/MalolosRush/Art/Reels/Resources/ReelMusic/NamedConnections/"+name+".playable";
  if(!AssetDatabase.LoadAssetAtPath<TimelineAsset>(timelinePath))AssetDatabase.CopyAsset(AssetDatabase.GUIDToAssetPath(guid),timelinePath);
  d.musicTimeline=AssetDatabase.LoadAssetAtPath<TimelineAsset>(timelinePath);
  foreach(var track in d.musicTimeline.GetOutputTracks().OfType<AudioTrack>())foreach(var clip in track.GetClips()){var audio=clip.asset as AudioPlayableAsset;if(audio){audio.clip=Resources.Load<AudioClip>("ReelMusic/NamedConnections/"+music);EditorUtility.SetDirty(audio);}}d.musicCues=new[]{new HeritageReelDefinition.MusicCue{shot=1,resource="ReelMusic/NamedConnections/"+music}};d.musicVolume=.16f;
  EditorUtility.SetDirty(d);
 }
}
#endif
