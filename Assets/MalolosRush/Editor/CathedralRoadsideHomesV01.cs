#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace MalolosRush.EditorTools
{
 public static class CathedralRoadsideHomesV01
 {
  const string Holder="Cathedral_Roadside_Homes_v01";
  static Bounds BoundsOf(GameObject g) { var rr=g.GetComponentsInChildren<Renderer>(); var b=rr[0].bounds; foreach(var r in rr)b.Encapsulate(r.bounds); return b; }
  static bool Overlap(Bounds a,Bounds b) { return a.min.x<b.max.x && a.max.x>b.min.x && a.min.z<b.max.z && a.max.z>b.min.z; }
  static float Distance(Vector3 p,Vector3 a,Vector3 b) {p.y=a.y=b.y=0;var d=b-a;return Vector3.Distance(p,a+d*Mathf.Clamp01(Vector3.Dot(p-a,d)/d.sqrMagnitude));}
  [MenuItem("Tools/Malolos Rush/Add Cathedral Roadside Homes v01")]
  public static void Build()
  {
   if(EditorApplication.isPlaying)throw new Exception("Stop Play before placing houses.");
   var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
   if(scene.path!="Assets/Scenes/GamePlay.unity")throw new Exception("Open GamePlay first.");
   if(GameObject.Find(Holder)!=null){Debug.Log("Roadside homes already exist; preserving hand edits.");return;}
   string backup="_Backups/CathedralRoadsideHomes_20261109";Directory.CreateDirectory(backup);
   EditorSceneManager.SaveScene(scene);
   File.Copy(scene.path,backup+"/GamePlay_before.unity",false);
   var blocked=new List<Bounds>();
   foreach(var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
   {
    var b=r.bounds;
    if(b.size.y<.65f||b.size.x<2.5f||b.size.z<2.5f||b.size.x>180||b.size.z>180)continue;
    if(b.max.x< -1055||b.min.x> -780||b.max.z<390||b.min.z>580)continue;
    b.Expand(new Vector3(1.6f,0,1.6f));blocked.Add(b);
   }
   string[] variants={"Regular_Bungalow","Regular_Balcony","Regular_FlatRoof","Regular_Carport"};
   var rng=new System.Random(11092026);var holder=new GameObject(Holder);Undo.RegisterCreatedObjectUndo(holder,"Add roadside homes");
   var env=GameObject.Find("_Environment");if(env!=null)holder.transform.SetParent(env.transform,false);
   // Exact existing road centrelines in the supplied Cathedral neighbourhood.
   var starts=new[]{new Vector3(-1010,0,480),new Vector3(-1010,0,540),new Vector3(-1010,0,480),new Vector3(-893,0,416.6f)};
   var ends=new[]{new Vector3(-893,0,480),new Vector3(-830,0,540),new Vector3(-1010,0,540),new Vector3(-893,0,480)};
   int count=0;var lines=new List<string>();
   for(int road=0;road<starts.Length;road++)
   {
    var a=starts[road];var d=(ends[road]-a).normalized;float len=Vector3.Distance(a,ends[road]);var right=new Vector3(d.z,0,-d.x);
    foreach(int side in new[]{-1,1})
    {
     // Cathedral's east side of the west road belongs to the church and plaza.
     if(road==3&&side==1)continue;
     for(float along=19;along<len-16;along+=14.5f)
     {
      string key=variants[rng.Next(variants.Length)];
      var pf=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MalolosRush/Art/Buildings/RegularHomes_v01/Prefabs/"+key+".prefab");
      var g=(GameObject)PrefabUtility.InstantiatePrefab(pf,holder.transform);
      var n=right*side;g.transform.rotation=Quaternion.LookRotation(-n);
      float scale=.88f+(float)rng.NextDouble()*.18f;g.transform.localScale=Vector3.one*scale;
      g.transform.position=a+d*(along+(float)rng.NextDouble()*1.6f- .8f);
      var b=BoundsOf(g);float nearest=Vector3.Dot(b.center-g.transform.position,n)-Mathf.Abs(n.x)*b.extents.x-Mathf.Abs(n.z)*b.extents.z;
      g.transform.position+=n*(10.7f-nearest+(float)rng.NextDouble()*.7f);
      b=BoundsOf(g);g.transform.position-=Vector3.up*b.min.y;b=BoundsOf(g);
      bool clear=true;var test=b;test.Expand(new Vector3(1.1f,0,1.1f));
      foreach(var old in blocked)if(Overlap(test,old)){clear=false;break;}
      if(clear)
      {
       foreach(var q in new[]{new Vector3(b.min.x,0,b.min.z),new Vector3(b.min.x,0,b.max.z),new Vector3(b.max.x,0,b.min.z),new Vector3(b.max.x,0,b.max.z)})
       {
        for(int j=0;j<MalolosRoute.Corners.Length;j++)if(Distance(q,MalolosRoute.Corners[j].p,MalolosRoute.Corners[(j+1)%MalolosRoute.Corners.Length].p)<10.5f){clear=false;break;}
        if(!clear)break;
       }
      }
      if(!clear){UnityEngine.Object.DestroyImmediate(g);continue;}
      count++;g.name="Roadside_Home_"+count.ToString("00")+"_"+key;
      foreach(var t in g.GetComponentsInChildren<Transform>())t.gameObject.isStatic=true;
      blocked.Add(test);lines.Add(g.name+" "+g.transform.position+" yaw="+g.transform.eulerAngles.y+" scale="+scale);
     }
    }
   }
   Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
   Directory.CreateDirectory("Logs/CathedralRoadsideHomes");File.WriteAllLines("Logs/CathedralRoadsideHomes/placements.txt",lines);
   Debug.Log("Added "+count+" roadside homes under "+Holder+"; existing placements preserved.");
  }
 }
}
#endif
