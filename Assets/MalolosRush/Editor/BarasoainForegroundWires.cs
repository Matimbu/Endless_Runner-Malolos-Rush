#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Unity.Collections;
using System.IO;
using System.Linq;
namespace MalolosRush.EditorTools
{
    public static class BarasoainForegroundWires
    {
        [MenuItem("Tools/Malolos Rush/Paseo/Connect Barasoain Foreground Wires")]
        public static void Connect()
        {
            var scene=SceneManager.GetSceneByPath("Assets/Scenes/GamePlay.unity");
            var poles=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Where(t=>t.name=="Market_WirePoleR"&&t.gameObject.activeInHierarchy).ToArray();
            var from=poles.OrderBy(t=>Vector3.Distance(t.position,new Vector3(-474.4f,0,642.1f))).First();
            var target=poles.OrderBy(t=>Vector3.Distance(t.position,new Vector3(-344.2011f,0,657.3f))).First();
            var to=target;
            string folder="Assets/MalolosRush/Art/RoadKit/BarasoainForegroundWires_v01";
            Directory.CreateDirectory(folder);Directory.CreateDirectory("_Backups/BarasoainForegroundWires");
            EditorSceneManager.SaveScene(scene,"_Backups/BarasoainForegroundWires/GamePlay_before.unity",true);AssetDatabase.Refresh();
            int count=0;
            foreach(var mf in from.GetComponentsInChildren<MeshFilter>())
            {
                if(AssetDatabase.GetAssetPath(mf.sharedMesh).StartsWith(folder))continue;
                using(var data=MeshUtility.AcquireReadOnlyMeshData(mf.sharedMesh))
                {
                    var d=data[0];var mesh=new UnityEngine.Mesh{name="CornerWire_LOD"+count,indexFormat=mf.sharedMesh.indexFormat};
                    using(var vertices=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp))
                    using(var normals=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp))
                    using(var uv=new NativeArray<Vector2>(d.vertexCount,Allocator.Temp))
                    {
                        d.GetVertices(vertices);d.GetNormals(normals);d.GetUVs(0,uv);
                        var bent=vertices.ToArray();
                        for(int i=0;i<vertices.Length;i++){
var p=mf.transform.TransformPoint(vertices[i]);float dx=p.x-from.position.x;
if(Mathf.Abs(dx)<=1.5f||p.y<4)continue;
float t=Mathf.Clamp01(Mathf.Abs(dx)/10f);
float endpointX=dx<0?-483.25f:-465.47f;
p.x=from.position.x+(endpointX-from.position.x)*t;
p.z+=(657.3f-641.9f)*t*t;
bent[i]=mf.transform.InverseTransformPoint(p);
}mesh.vertices=bent;mesh.SetNormals(normals);mesh.SetUVs(0,uv);
                    }
                    mesh.subMeshCount=d.subMeshCount;
                    for(int s=0;s<d.subMeshCount;s++)
                    {
                        var sub=d.GetSubMesh(s);var indices=new int[sub.indexCount];
                        for(int j=0;j<indices.Length;j++)indices[j]=d.indexFormat==UnityEngine.Rendering.IndexFormat.UInt16?d.GetIndexData<ushort>()[sub.indexStart+j]+sub.baseVertex:d.GetIndexData<int>()[sub.indexStart+j]+sub.baseVertex;
                        mesh.SetTriangles(indices,s);
                    }
                    mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,folder+"/Corner_LOD"+count+".asset");Undo.RecordObject(mf,"Curve corner cables to adjacent pole");mf.sharedMesh=mesh;count++;
                }
            }
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Debug.Log("Connected corner wires on "+count+" LODs");
        }
    }
}
#endif
