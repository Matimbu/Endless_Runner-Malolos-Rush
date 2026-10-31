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
    public static class MCronaldsCornerWires
    {
        [MenuItem("Tools/Malolos Rush/MCronalds/Connect Corner Wires")]
        public static void Connect()
        {
            var scene=SceneManager.GetSceneByPath("Assets/Scenes/GamePlay.unity");
            var poles=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Where(t=>t.name=="Side_ElectricPost"&&t.gameObject.activeInHierarchy).ToArray();
            var from=poles.OrderBy(t=>Vector3.Distance(t.position,new Vector3(-908.47f,0,472.7f))).First();
            var target=poles.OrderBy(t=>Vector3.Distance(t.position,new Vector3(-900.3f,0,463.9f))).First();
            var to=from;from=target;
            string folder="Assets/MalolosRush/Art/RoadKit/MCronaldsCornerWires_v01";
            Directory.CreateDirectory(folder);Directory.CreateDirectory("_Backups/MCronaldsCornerWires");
            EditorSceneManager.SaveScene(scene,"_Backups/MCronaldsCornerWires/GamePlay_before.unity",true);AssetDatabase.Refresh();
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
                        float length=0;for(int i=0;i<vertices.Length;i++)length=Mathf.Max(length,mf.transform.TransformPoint(vertices[i]).z-from.position.z);
                        if(length<10)throw new System.Exception("Unexpected cable direction; no changes applied to this LOD.");
                        for(int i=0;i<vertices.Length;i++)
                        {
                            var p=mf.transform.TransformPoint(vertices[i]);float distance=p.z-from.position.z;
                            if(distance<=.3f||p.y<4)continue;
                            float t=Mathf.Clamp01(distance/length);var start=from.position;var end=to.position;
                            var control=new Vector3(start.x,start.y,end.z);
                            var bend=(1-t)*(1-t)*start+2*(1-t)*t*control+t*t*end;
                            p.z=bend.z;p.x+=bend.x-start.x;
                            bent[i]=mf.transform.InverseTransformPoint(p);
                        }
                        mesh.vertices=bent;mesh.SetNormals(normals);mesh.SetUVs(0,uv);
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
