#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.IO;
public static class HeritageReelMusicSetup
{
    [MenuItem("Tools/Malolos Rush/Heritage Reels/Apply DON's Reel Music")]
    public static void Apply()
    {
        Set("Reel_Barasoain", "Barasoain_1", "Barasoain_2", 5);
        Set("Reel_BautistaHouse", "Rizal_1", "Rizal_2", 5);
        Set("Reel_MalolosCathedral", "Cathedral");
        Set("Reel_MarceloStatue", "Marcelo");
        var barasoain=AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>("Assets/MalolosRush/UI/Resources/HeritageReels/Reel_Barasoain.asset");
        barasoain.musicCues[1].oneShot=true;
        EditorUtility.SetDirty(barasoain);
        foreach(var guid in AssetDatabase.FindAssets("t:HeritageReelDefinition",new[]{"Assets/MalolosRush/UI/Resources/HeritageReels"}))
        {
            var path=AssetDatabase.GUIDToAssetPath(guid);
            var reel=AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>(path);
            var cues=new System.Collections.Generic.List<HeritageReelDefinition.MusicCue>();
            for(int i=0;i<reel.shots.Length;i++)
            {
                var stamp=reel.shots[i].stamp;
                if(stamp==HeritageReelDefinition.Shot.Stamp.None)continue;
                cues.Add(new HeritageReelDefinition.MusicCue{shot=i+1,at=.25f,resource="ReelMusic/Myth_Session",clipOffset=stamp==HeritageReelDefinition.Shot.Stamp.Myth?0f:4.8f,duration=stamp==HeritageReelDefinition.Shot.Stamp.Myth?4.75f:4.8f,oneShot=true});
            }
            if(cues.Count==0)continue;
            string backup="_Backups/2026-11-05_ReelAudioWalk/"+reel.name+".asset.bak";
            if(!File.Exists(backup))File.Copy(path,backup);
            reel.musicCues=cues.ToArray();reel.musicVolume=.16f;EditorUtility.SetDirty(reel);
        }
        ApplySharedMusic();
        HeritageReelMythSoundtrackSetup.Apply();
        AssetDatabase.SaveAssets();
    }
    public static int ApplySharedMusic()
    {
        int changed=0;
        Directory.CreateDirectory("_Backups/2026-11-05_OwnCastClips");
        foreach(var guid in AssetDatabase.FindAssets("t:HeritageReelDefinition",new[]{"Assets/MalolosRush/UI/Resources/HeritageReels"}))
        {
            string path=AssetDatabase.GUIDToAssetPath(guid);
            var reel=AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>(path);
            if(!reel.IsPlayable || (reel.musicCues!=null && reel.musicCues.Length>0))continue;
            string backup="_Backups/2026-11-05_OwnCastClips/"+reel.name+".asset.bak";
            if(!File.Exists(backup))File.Copy(path,backup);
            reel.musicCues=new[]{new HeritageReelDefinition.MusicCue{shot=1,resource="ReelMusic/Shared_Epic"}};
            reel.musicVolume=.16f;
            EditorUtility.SetDirty(reel);changed++;
        }
        AssetDatabase.SaveAssets();return changed;
    }
    static void Set(string name, string first, string second = null, int shot = 1)
    {
        string path="Assets/MalolosRush/UI/Resources/HeritageReels/"+name+".asset";
        var reel=AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>(path);
        if(reel==null)throw new System.Exception("Missing reel: "+path);
        string backup="_Backups/2026-11-04_ReelMusic/"+name+".asset.bak";
        if(!File.Exists(backup))File.Copy(path,backup);
        var a=new HeritageReelDefinition.MusicCue{shot=1,resource="ReelMusic/"+first};
        reel.musicCues=second==null?new[]{a}:new[]{a,new HeritageReelDefinition.MusicCue{shot=shot,resource="ReelMusic/"+second}};
        reel.musicVolume=.16f;
        EditorUtility.SetDirty(reel);
        float time=0;for(int i=0;i<shot-1;i++)time+=reel.shots[i].duration;
        Debug.Log(name+": "+first+(second==null?"":" -> "+second+" at shot "+shot+" ("+time+"s)"));
    }
}
#endif




