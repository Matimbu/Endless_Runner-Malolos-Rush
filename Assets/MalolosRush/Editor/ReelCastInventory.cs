#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
using System.Text;
[InitializeOnLoad]
public static class ReelCastInventory
{
 static ReelCastInventory(){EditorApplication.delayCall+=Inspect;}
 static void Inspect(){if(!File.Exists("Library/ReelCastInventory.request"))return;File.Delete("Library/ReelCastInventory.request");var s=new StringBuilder();foreach(var name in new[]{"female","bautista","rizal","luna","pedro"}){var path="Assets/MalolosRush/Art/Reels/Resources/ReelModels/_cast/Mixamo_20261104/"+name+"/"+name+".fbx";var imp=(ModelImporter)AssetImporter.GetAtPath(path);s.AppendLine(name+" takes="+string.Join(",",imp.defaultClipAnimations.Select(c=>c.name+":"+c.firstFrame+"-"+c.lastFrame)));foreach(var c in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")))s.AppendLine("clip="+c.name+" length="+c.length+" human="+c.humanMotion+" speed="+c.averageSpeed);}
 File.WriteAllText("Logs/ReelCastInspection/inventory.txt",s.ToString());Debug.Log(s.ToString());}
}
#endif
