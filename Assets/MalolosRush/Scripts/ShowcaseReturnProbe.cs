#if UNITY_EDITOR
using UnityEngine;
using System.Collections;
using System.IO;
using System.Text;
public sealed class ShowcaseReturnProbe : MonoBehaviour
{
 public static void Run() { new GameObject("ReturnProbe").AddComponent<ShowcaseReturnProbe>().StartCoroutine(Check()); }
 static IEnumerator Check() {
  var camera=FindFirstObjectByType<CameraFollow>(); if(camera==null){Debug.LogError("probe missing camera");yield break;}
  var view=new GameObject("ReturnProbeView").transform; view.SetPositionAndRotation(camera.transform.position+camera.transform.right*8+Vector3.up*3, camera.transform.rotation*Quaternion.Euler(0,25,0));
  camera.SetViewPoint(view,0); yield return new WaitForEndOfFrame(); camera.ClearViewPoint(true);
  var b=new StringBuilder("frame,time,dt,returning,x,y,z,angle,fov\n"); var prev=camera.transform.rotation; float time=0;
  for(int i=0;i<110;i++){yield return new WaitForEndOfFrame();time+=Time.unscaledDeltaTime;var p=camera.transform.position;var q=camera.transform.rotation;var c=camera.GetComponent<Camera>();b.AppendLine($"{i},{time:F5},{Time.unscaledDeltaTime:F5},{camera.IsReturningFromShowcase},{p.x:F5},{p.y:F5},{p.z:F5},{Quaternion.Angle(prev,q):F5},{(c?c.fieldOfView:0):F3}");prev=q;}
  Directory.CreateDirectory("Logs/ShowcaseReturn");File.WriteAllText("Logs/ShowcaseReturn/frames.csv",b.ToString());Destroy(view.gameObject);Debug.Log("Return probe complete");
 }
}
#endif
