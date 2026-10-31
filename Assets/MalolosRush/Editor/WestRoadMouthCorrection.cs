#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Unity.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
namespace MalolosRush.EditorTools {
public static class WestRoadMouthCorrection {
const string Folder="Assets/MalolosRush/Art/RoadKit/WestRoadMouthCorrection_v02";
struct V {public Vector3 p;public Vector2 uv;public V(Vector3 p,Vector2 uv){this.p=p;this.uv=uv;}}
static List<V> Clip(List<V> a,int axis,float value,bool greater){var b=new List<V>();if(a.Count==0)return b;for(int i=0;i<a.Count;i++){var p=a[i];var q=a[(i+1)%a.Count];float dp=p.p[axis]-value,dq=q.p[axis]-value;bool ip=greater?dp>=0:dp<=0,iq=greater?dq>=0:dq<=0;if(ip)b.Add(p);if(ip!=iq){float t=dp/(dp-dq);b.Add(new V(Vector3.Lerp(p.p,q.p,t),Vector2.Lerp(p.uv,q.uv,t)));}}return b;}
static void Emit(List<V> p,Transform tr,List<Vector3> vs,List<Vector2> uv,List<int> ii){for(int j=1;j+1<p.Count;j++){int n=vs.Count;foreach(var v in new[]{p[0],p[j],p[j+1]}){vs.Add(tr.InverseTransformPoint(v.p));uv.Add(v.uv);}ii.Add(n);ii.Add(n+1);ii.Add(n+2);}}
[MenuItem("Tools/Malolos Rush/Paseo/Correct Adjusted West Road Mouth")]
public static void Apply(){var scene=SceneManager.GetActiveScene();if(!scene.path.EndsWith("GamePlay.unity")&&!scene.path.EndsWith("GamePlay_TEST_Bend_Copy.unity"))throw new System.Exception("Use the marked BendTest scene");Directory.CreateDirectory("_Backups/WestRoadMouthCorrection");EditorSceneManager.SaveScene(scene,"_Backups/WestRoadMouthCorrection/Before_"+System.DateTime.UtcNow.Ticks+".unity",true);Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();var church=all.First(t=>t.name=="Paseo_CornerChurch"&&t.gameObject.activeInHierarchy);int count=0;bool fixOnly=all.Any(t=>t.name=="WestRoad_MouthCorrection_v02");
foreach(var mf in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshFilter>(true)).ToArray()){
if(!mf.gameObject.activeInHierarchy||mf.sharedMesh==null||AssetDatabase.GetAssetPath(mf.sharedMesh).StartsWith(Folder))continue;
var r=mf.GetComponent<Renderer>();if(r==null)continue;bool fence=false;var b=r.bounds;if(fixOnly&&!fence)continue;
bool road=b.size.y<1&&b.max.x>-604.08f&&b.min.x<-597.68f&&b.max.z>655.5f&&b.min.z<663.65f;
if(!fence&&!road)continue;
using(var data=MeshUtility.AcquireReadOnlyMeshData(mf.sharedMesh)){var d=data[0];Vector3[] points;Vector2[] uvs;using(var v=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp)){d.GetVertices(v);points=v.ToArray();}using(var u=new NativeArray<Vector2>(d.vertexCount,Allocator.Temp)){d.GetUVs(0,u);uvs=u.ToArray();}
var mesh=new UnityEngine.Mesh{name="Paseo_Junction_"+count,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
if(fence){
var parent=Enumerable.Range(0,points.Length).ToArray();
System.Func<int,int> find=null;find=i=>{while(parent[i]!=i){parent[i]=parent[parent[i]];i=parent[i];}return i;};
System.Action<int,int> join=(a,c)=>{a=find(a);c=find(c);if(a!=c)parent[c]=a;};
var weld=new Dictionary<Vector3,int>();for(int i=0;i<points.Length;i++){int old;if(weld.TryGetValue(points[i],out old))join(i,old);else weld[points[i]]=i;}
for(int sm=0;sm<d.subMeshCount;sm++){var ids=Indices(d,sm);for(int k=0;k<ids.Length;k+=3){join(ids[k],ids[k+1]);join(ids[k],ids[k+2]);}}
var bounds=new Dictionary<int,Bounds>();for(int i=0;i<points.Length;i++){int id=find(i);Bounds bb;if(bounds.TryGetValue(id,out bb)){bb.Encapsulate(points[i]);bounds[id]=bb;}else bounds[id]=new Bounds(points[i],Vector3.zero);}
for(int i=0;i<points.Length;i++){var p=points[i];var bb=bounds[find(i)];bool front=bb.min.y>=-.31f&&bb.max.y<=.31f&&bb.max.z<2.61f&&bb.min.z>=-.1f&&bb.min.x>-8.4f&&bb.max.x<8.4f;bool side=Mathf.Abs(Mathf.Abs(p.x)-8f)<.2f&&p.y>=-.05f&&p.y<=19.2f&&p.z<2.1f&&p.z>=-.1f;if(!front&&!side)continue;var w=mf.transform.TransformPoint(p);w.x=-370.55f-p.y;w.z=630.95f+p.x*1.3375f;if(side)w.z=641.65f+(Mathf.Abs(p.x)-8f);points[i]=mf.transform.InverseTransformPoint(w);}mesh.vertices=points;mesh.uv=uvs;mesh.subMeshCount=d.subMeshCount;for(int s=0;s<d.subMeshCount;s++)mesh.SetTriangles(Indices(d,s),s);}
else{var vs=new List<Vector3>();var uv=new List<Vector2>();var subs=new List<int[]>();for(int s=0;s<d.subMeshCount;s++){var ii=Indices(d,s);var output=new List<int>();for(int k=0;k<ii.Length;k+=3){var poly=new List<V>();for(int j=0;j<3;j++){int n=ii[k+j];poly.Add(new V(mf.transform.TransformPoint(points[n]),uvs[n]));}
// Remove only the road-mouth rectangle outside the existing main asphalt.
foreach(var range in new[]{new Vector2(655.5f,663.65f),new Vector2(655.5f,663.65f)}){var inside=poly;var outside=new List<List<V>>();int[] axes={0,0,2,2};float[] values={-604.08f,-597.68f,range.x,range.y};bool[] greater={true,false,true,false};for(int e=0;e<4;e++){outside.Add(Clip(inside,axes[e],values[e],!greater[e]));inside=Clip(inside,axes[e],values[e],greater[e]);}if(range.x<700){foreach(var p in outside){var remaining=p;var out2=new List<List<V>>();float[] vv={-604.08f,-597.68f,655.5f,663.65f};for(int e=0;e<4;e++){out2.Add(Clip(remaining,axes[e],vv[e],!greater[e]));remaining=Clip(remaining,axes[e],vv[e],greater[e]);}foreach(var q in out2)Emit(q,mf.transform,vs,uv,output);}break;}}
}subs.Add(output.ToArray());}mesh.SetVertices(vs);mesh.SetUVs(0,uv);mesh.subMeshCount=subs.Count;for(int s=0;s<subs.Count;s++)mesh.SetTriangles(subs[s],s);}
mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Folder+"/Part_"+count+"_"+System.DateTime.UtcNow.Ticks+".asset");Undo.RecordObject(mf,"Fit church junction");mf.sharedMesh=mesh;var mc=mf.GetComponent<MeshCollider>();if(mc!=null){Undo.RecordObject(mc,"Match junction collision");mc.sharedMesh=mesh;}count++;}}
if(fixOnly){AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return;}var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.name="Junction_Asphalt";mat.SetColor("_BaseColor",new Color(.24f,.25f,.26f));mat.SetFloat("_Smoothness",.05f);AssetDatabase.CreateAsset(mat,Folder+"/Asphalt.mat");var holder=new GameObject("WestRoad_MouthCorrection_v02");Undo.RegisterCreatedObjectUndo(holder,"Open marked side streets");holder.transform.SetParent(all.First(t=>t.name=="_Environment"),false);foreach(float z in new[]{659.575f}){var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name="Flush_Asphalt_RoadMouth";go.transform.SetParent(holder.transform,false);go.transform.position=new Vector3(-600.88f,.015f,z);go.transform.localScale=new Vector3(6.4f,.09f,8.15f);go.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/MalolosRush/Art/RoadKit/PaseoChurchJunction_v01/Asphalt.mat");go.GetComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>("Assets/MalolosRush/Art/RoadKit/PaseoChurchJunction_v01/MatchedSurface_0.asset");}
AssetDatabase.SaveAssets();Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Debug.Log("Church fence/junction saved; copied meshes="+count);}
static int[] Indices(UnityEngine.Mesh.MeshData d,int s){var sub=d.GetSubMesh(s);var ii=new int[sub.indexCount];for(int j=0;j<ii.Length;j++)ii[j]=d.indexFormat==UnityEngine.Rendering.IndexFormat.UInt16?d.GetIndexData<ushort>()[sub.indexStart+j]+sub.baseVertex:d.GetIndexData<int>()[sub.indexStart+j]+sub.baseVertex;return ii;}
}}
#endif
