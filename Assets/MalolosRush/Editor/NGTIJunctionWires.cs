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
    public static class NGTIJunctionWires
    {
        [MenuItem("Tools/Malolos Rush/Paseo/Connect NGTI Junction Wires")]
        public static void Connect()
        {
            var scene=SceneManager.GetSceneByPath("Assets/Scenes/GamePlay.unity");
            var poles=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Where(t=>t.name=="Market_WirePoleR"&&t.gameObject.activeInHierarchy).ToArray();
            var from=poles.OrderBy(t=>Vector3.Distance(t.position,new Vector3(-194.4f,0,642.1f))).First();
            var target=poles.OrderBy(t=>Vector3.Distance(t.position,new Vector3(-154.4f,0,642.1f))).First();
            var to=target;
            string folder="Assets/MalolosRush/Art/RoadKit/NGTIJunctionWires_v01";
            Directory.CreateDirectory(folder);Directory.CreateDirectory("_Backups/NGTIJunctionWires");
            EditorSceneManager.SaveScene(scene,"_Backups/NGTIJunctionWires/GamePlay_before.unity",true);AssetDatabase.Refresh();
            int count=0;
            foreach(var mf in from.GetComponentsInChildren<MeshFilter>().Concat(to.GetComponentsInChildren<MeshFilter>()))
            {
                if(AssetDatabase.GetAssetPath(mf.sharedMesh).StartsWith(folder))continue;
                bool trim=mf.transform.IsChildOf(to);using(var data=MeshUtility.AcquireReadOnlyMeshData(mf.sharedMesh))
                {
                    var d=data[0];var mesh=new UnityEngine.Mesh{name="CornerWire_LOD"+count,indexFormat=mf.sharedMesh.indexFormat};
                    using(var vertices=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp))
                    using(var normals=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp))
                    using(var uv=new NativeArray<Vector2>(d.vertexCount,Allocator.Temp))
                    {
                        d.GetVertices(vertices);d.GetNormals(normals);d.GetUVs(0,uv);
                        var bent=vertices.ToArray();
                        float length=0;for(int i=0;i<vertices.Length;i++)length=Mathf.Max(length,mf.transform.TransformPoint(vertices[i]).x-from.position.x);
                        if(length<10)throw new System.Exception("Unexpected cable direction; no changes applied to this LOD.");
                        for(int i=0;i<vertices.Length;i++)
                        {
                            var p=mf.transform.TransformPoint(vertices[i]);float distance=p.x-from.position.x;
                            if(trim||distance<=.3f||p.y<4)continue;
                            float t=Mathf.Clamp01(distance/length);var start=from.position;var end=to.position;
                            var control=Vector3.Lerp(start,end,.5f);
                            var bend=(1-t)*(1-t)*start+2*(1-t)*t*control+t*t*end;
                            p.x=bend.x;p.z+=bend.z-start.z;p.y-=4*t*(1-t)*1.2f;
                            bent[i]=mf.transform.InverseTransformPoint(p);
                        }
                        mesh.vertices=bent;mesh.SetNormals(normals);mesh.SetUVs(0,uv);
                    }
                    mesh.subMeshCount=d.subMeshCount;
                    for(int s=0;s<d.subMeshCount;s++)
                    {
                        var sub=d.GetSubMesh(s);var indices=new int[sub.indexCount];
                        for(int j=0;j<indices.Length;j++)indices[j]=d.indexFormat==UnityEngine.Rendering.IndexFormat.UInt16?d.GetIndexData<ushort>()[sub.indexStart+j]+sub.baseVertex:d.GetIndexData<int>()[sub.indexStart+j]+sub.baseVertex;
                        if(trim){var verts=mesh.vertices;indices=Enumerable.Range(0,indices.Length/3).Where(k=>!Enumerable.Range(0,3).All(j=>{var wp=mf.transform.TransformPoint(verts[indices[k*3+j]]);return wp.x<to.position.x-1.5f&&wp.y>4;})).SelectMany(k=>new[]{indices[k*3],indices[k*3+1],indices[k*3+2]}).ToArray();}mesh.SetTriangles(indices,s);
                    }
                    mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,folder+"/Corner_LOD"+count+".asset");Undo.RecordObject(mf,"Curve corner cables to adjacent pole");mf.sharedMesh=mesh;count++;
                }
            }
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Debug.Log("Connected corner wires on "+count+" LODs");
        }
    }
}
#endif
