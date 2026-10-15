#if UNITY_EDITOR
using System.IO; using System.Linq; using System.Text; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class RouteAudit { public static void Run(){
 EditorSceneManager.OpenScene("Assets/Scenes/GamePlay.unity"); Physics.SyncTransforms(); var sb=new StringBuilder();
 Vector3[] C={new(0,0,-120),new(0,0,455),new(-300,0,455),new(-300,0,295),new(-172.721f,0,167.721f),new(-172.721f,0,-120),new(0,0,-120)};
 int holes=0, blocks=0;
 for(int i=0;i<C.Length-1;i++){ var a=C[i]; var b=C[i+1]; var d=(b-a).normalized; var r=new Vector3(d.z,0,-d.x); float L=Vector3.Distance(a,b);
   for(float s=0;s<=L;s+=2f) foreach(float x in new[]{-2.7f,0f,2.7f}){ var p=a+d*s+r*x;
     if(!Physics.Raycast(p+Vector3.up*5,Vector3.down,out var hit,8f,~0,QueryTriggerInteraction.Ignore)){ holes++; if(holes<40) sb.AppendLine($"HOLE leg{i} s={s:F0} lane={x} at {p:F1}");}
     foreach(var c in Physics.OverlapBox(p+Vector3.up*1.2f,new Vector3(.3f,.8f,.3f),Quaternion.identity,~0,QueryTriggerInteraction.Ignore)){
       if(c.transform.position.y< -0.05f && c.bounds.max.y<.2f) continue; if(c.bounds.max.y<.25f) continue;
       blocks++; if(blocks<60) sb.AppendLine($"SOLID leg{i} s={s:F0} lane={x} {c.name} tag={c.tag} parent={(c.transform.parent?c.transform.parent.name:"")}");}}}
 sb.Insert(0,$"holes={holes} solids={blocks}\n");
 var cam=new GameObject("c").AddComponent<Camera>(); cam.fieldOfView=58; cam.farClipPlane=2500;
 void S(Vector3 p,Vector3 t,string f){cam.transform.position=p;cam.transform.LookAt(t);var rt=new RenderTexture(1200,700,24);cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var tx=new Texture2D(1200,700,TextureFormat.RGB24,false);tx.ReadPixels(new Rect(0,0,1200,700),0,0);File.WriteAllBytes("Logs/route_"+f+".png",tx.EncodeToPNG());}
 void R(Vector3 p,Vector3 d,string f){d.Normalize();S(p+Vector3.up*4.2f,p+d*50+Vector3.up*2f,f);}
 R(new Vector3(0,0,-100),Vector3.forward,"01_start_ski"); R(new Vector3(-4,0,452),Vector3.left,"02_paseo_turn"); R(new Vector3(-150,0,455),Vector3.left,"03_paseo_barasoain");
 R(new Vector3(-300,0,452),Vector3.back,"04_oldtown"); R(new Vector3(-300,0,395),Vector3.back,"05_oldtown_mid"); R(new Vector3(-297,0,292),new Vector3(.707f,0,-.707f),"06_diagonal");
 R(new Vector3(-172.7f,0,150),Vector3.back,"07_lucero"); R(new Vector3(-172.7f,0,-20),Vector3.back,"08_lucero_church"); R(new Vector3(-160,0,-120),Vector3.right,"09_schoolrd");
 S(new Vector3(-275,25,480),new Vector3(-280,0,400),"10_oldtown_air"); S(new Vector3(-320,45,520),new Vector3(-230,0,470),"11_barasoain_air");
 cam.orthographic=true; cam.orthographicSize=360; cam.transform.position=new Vector3(-140,500,215); cam.transform.rotation=Quaternion.Euler(90,0,0);
 var rt2=new RenderTexture(1100,1400,24);cam.targetTexture=rt2;cam.Render();RenderTexture.active=rt2;var t2=new Texture2D(1100,1400,TextureFormat.RGB24,false);t2.ReadPixels(new Rect(0,0,1100,1400),0,0);File.WriteAllBytes("Logs/route_00_top.png",t2.EncodeToPNG());
 File.WriteAllText("Logs/route_audit.txt",sb.ToString()); EditorApplication.Exit(0);}}
#endif
