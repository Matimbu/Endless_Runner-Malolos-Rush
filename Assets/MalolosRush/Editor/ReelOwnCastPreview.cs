#if UNITY_EDITOR
using UnityEditor;
using System.IO;
[InitializeOnLoad]
public static class ReelOwnCastPreview
{
 const string Armed="ReelOwnCastPreview.Armed";
 static ReelOwnCastPreview(){EditorApplication.playModeStateChanged+=State;EditorApplication.update+=Poll;EditorApplication.delayCall+=Start;}
 static void Start(){if(!File.Exists("Library/ReelOwnCastPreview.request"))return;File.Delete("Library/ReelOwnCastPreview.request");SessionState.SetBool(Armed,true);EditorApplication.isPlaying=true;}
 static void State(PlayModeStateChange s){if(s!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Armed,false))return;EditorApplication.delayCall+=()=>{HeritageReelCapture.RunMany(new[]{"Reel_Barasoain","Reel_BautistaHouse","Reel_HeneralLuna","Reel_PedroPaterno","Reel_WomenOfMalolos"},new[]{new[]{11.6f,12.3f},new[]{13.2f,14.2f,15.2f},new[]{5f,7f},new[]{5f,7f},new[]{6.3f,6.8f}},new[]{"owncast_mabini","owncast_rizal","owncast_luna","owncast_pedro","owncast_female"});SessionState.SetBool("ReelOwnCastPreview.Capturing",true);};}
 static void Poll(){if(!EditorApplication.isPlaying||!SessionState.GetBool(Armed,false)||!SessionState.GetBool("ReelOwnCastPreview.Capturing",false))return;if(!HeritageReelCapture.LastResult.StartsWith("batch done"))return;File.WriteAllText("Logs/ReelCastInspection/preview.txt",HeritageReelCapture.LastResult);SessionState.SetBool(Armed,false);SessionState.SetBool("ReelOwnCastPreview.Capturing",false);EditorApplication.isPlaying=false;}
}
#endif
