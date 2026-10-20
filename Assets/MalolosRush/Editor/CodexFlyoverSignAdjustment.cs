#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.Collections;
using Object=UnityEngine.Object;
namespace MalolosRush.EditorTools
{
    [InitializeOnLoad]
    public static class CodexFlyoverSignAdjustment
    {
        const string RootName="Flyover_RightRoad_DirectionSign_v01";
        const string Base="Assets/MalolosRush/Art/Construction/FlyoverRightRoadSign_v01";
        const string Logs="Logs/Codex/FlyoverRightRoadSign";
        const string Request="Temp/CodexFlyoverSignAdjustment_v2.request";
        static double next;
        static CodexFlyoverSignAdjustment(){EditorApplication.update+=Poll;}
        static void Poll()
        {
            if(EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+1;
            if(!File.Exists(Request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
            var command=File.ReadAllText(Request).Trim();File.Move(Request,Request+".processed."+DateTime.UtcNow.Ticks);
            try{if(command=="install")Install();else if(command=="capture")Capture();else throw new InvalidOperationException("Unsupported sign action");}
            catch(Exception ex){Directory.CreateDirectory(Logs);File.WriteAllText(Logs+"/error.txt",ex.ToString());Debug.LogException(ex);}
        }
        static GameObject Find(string name)=>Resources.FindObjectsOfTypeAll<Transform>().FirstOrDefault(t=>t.gameObject.scene==EditorSceneManager.GetActiveScene()&&t.name==name&&t.gameObject.activeInHierarchy)?.gameObject;
        static Mesh CopyReadable(Mesh source)
        {
            using(var data=MeshUtility.AcquireReadOnlyMeshData(source))
            {
                var d=data[0];var mesh=new Mesh{name=source.name+"_SceneCopy",indexFormat=source.indexFormat};
                using(var v=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp)){d.GetVertices(v);mesh.SetVertices(v);}
                if(d.HasVertexAttribute(VertexAttribute.Normal))using(var n=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp)){d.GetNormals(n);mesh.SetNormals(n);}
                if(d.HasVertexAttribute(VertexAttribute.Tangent))using(var t=new NativeArray<Vector4>(d.vertexCount,Allocator.Temp)){d.GetTangents(t);mesh.SetTangents(t);}
                for(int channel=0;channel<2;channel++)if(d.HasVertexAttribute(channel==0?VertexAttribute.TexCoord0:VertexAttribute.TexCoord1))using(var uv=new NativeArray<Vector2>(d.vertexCount,Allocator.Temp)){d.GetUVs(channel,uv);mesh.SetUVs(channel,uv);}
                mesh.subMeshCount=d.subMeshCount;
                for(int s=0;s<d.subMeshCount;s++)
                {
                    var sub=d.GetSubMesh(s);var indices=new int[sub.indexCount];
                    if(d.indexFormat==IndexFormat.UInt16){var all=d.GetIndexData<ushort>();for(int i=0;i<indices.Length;i++)indices[i]=all[sub.indexStart+i]+sub.baseVertex;}
                    else{var all=d.GetIndexData<int>();for(int i=0;i<indices.Length;i++)indices[i]=all[sub.indexStart+i]+sub.baseVertex;}
                    mesh.SetTriangles(indices,s);
                }
                mesh.RecalculateBounds();return mesh;
            }
        }
        static int RemoveGantry(Mesh mesh,Transform transform,float signZ)
        {
            var vertices=mesh.vertices;var parent=Enumerable.Range(0,vertices.Length).ToArray();var positions=new Dictionary<Vector3Int,int>();
            int Root(int i){while(parent[i]!=i){parent[i]=parent[parent[i]];i=parent[i];}return i;}
            void Union(int a,int b){a=Root(a);b=Root(b);if(a!=b)parent[b]=a;}
            for(int i=0;i<vertices.Length;i++)
            {
                var v=vertices[i];var key=new Vector3Int(Mathf.RoundToInt(v.x*10000),Mathf.RoundToInt(v.y*10000),Mathf.RoundToInt(v.z*10000));
                if(positions.TryGetValue(key,out int previous))Union(i,previous);else positions.Add(key,i);
            }
            for(int s=0;s<mesh.subMeshCount;s++){var ii=mesh.GetTriangles(s);for(int i=0;i<ii.Length;i+=3){Union(ii[i],ii[i+1]);Union(ii[i],ii[i+2]);}}
            var bounds=new Dictionary<int,Bounds>();
            for(int i=0;i<vertices.Length;i++){int root=Root(i);var p=transform.TransformPoint(vertices[i]);if(bounds.TryGetValue(root,out var b)){b.Encapsulate(p);bounds[root]=b;}else bounds[root]=new Bounds(p,Vector3.zero);}
            var remove=new HashSet<int>(bounds.Where(k=>k.Value.min.z>=signZ-.56f && k.Value.max.z<=signZ+.56f && k.Value.max.y>.3f).Select(k=>k.Key));int removed=0;
            for(int s=0;s<mesh.subMeshCount;s++){var ii=mesh.GetTriangles(s);var keep=new List<int>();for(int i=0;i<ii.Length;i+=3){if(remove.Contains(Root(ii[i]))){removed++;continue;}keep.Add(ii[i]);keep.Add(ii[i+1]);keep.Add(ii[i+2]);}mesh.SetTriangles(keep,s);}
            return removed;
        }
        [MenuItem("Tools/Malolos Rush/Codex/Fix Direction Sign On Right Road")]
        public static void Install()
        {
            var scene=EditorSceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/GamePlay.unity"||EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Open GamePlay in Edit Mode");
            if(Find(RootName)!=null){FinishExisting();return;}
            var fly=Find("Flyover_MalolosCrossing");if(fly==null)throw new InvalidOperationException("Active flyover not found");
            string backup="_Backups/CodexFlyoverSign_20261018";Directory.CreateDirectory(backup);File.Copy(scene.path,backup+"/GamePlay_disk_before_"+DateTime.UtcNow.Ticks+".unity");EditorSceneManager.SaveScene(scene,backup+"/GamePlay_unsaved_before_"+DateTime.UtcNow.Ticks+".unity",true);
            Directory.CreateDirectory(Base+"/Generated");AssetDatabase.Refresh();var changed=new List<Row>();float signZ=MalolosRoute.FlyoverZ-7;
            foreach(var mf in fly.GetComponentsInChildren<MeshFilter>(true))
            {
                var source=mf.sharedMesh;if(source==null)continue;var mesh=CopyReadable(source);int removed=RemoveGantry(mesh,mf.transform,signZ);
                if(removed==0){Object.DestroyImmediate(mesh);continue;}
                var path=Base+"/Generated/Flyover_WithoutOldGantry_"+changed.Count+".asset";AssetDatabase.CreateAsset(mesh,path);Undo.RecordObject(mf,"Separate old direction gantry");mf.sharedMesh=mesh;
                foreach(var collider in fly.GetComponentsInChildren<MeshCollider>(true))if(collider.sharedMesh==source){Undo.RecordObject(collider,"Match copied flyover collision mesh");collider.sharedMesh=mesh;}
                changed.Add(new Row{name=mf.name,source=AssetDatabase.GetAssetPath(source),copy=path,removedTriangles=removed});
            }
            if(changed.Count!=3)throw new InvalidOperationException("Expected all three flyover LODs to contain the old gantry; found "+changed.Count);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MalolosRush/Art/RoadKit/Side_SignGantry/Prefabs/Side_SignGantry.prefab");if(prefab==null)throw new InvalidOperationException("Compact sign prefab missing");
            var root=(GameObject)PrefabUtility.InstantiatePrefab(prefab);Undo.RegisterCreatedObjectUndo(root,"Place right-road direction sign");root.name=RootName;root.transform.SetPositionAndRotation(new Vector3(15.2f,0,signZ),Quaternion.Euler(0,180,0));root.transform.localScale=Vector3.one;
            var rr=root.GetComponentsInChildren<Renderer>(true);Bounds sign=rr[0].bounds;foreach(var renderer in rr)sign.Encapsulate(renderer.bounds);
            // Roadside sign must hang over the right road, not remain stretched across the ramp and worksite.
            if(sign.center.x<8 || sign.center.x>17)throw new InvalidOperationException("Compact sign extends in the unexpected direction: "+sign);
            foreach(var collider in root.GetComponentsInChildren<Collider>(true))collider.enabled=false;
            var report=new Report{scene=scene.path,rightRoadCentreX=MalolosRoute.NorthX,signPivot=root.transform.position,signBoundsCentre=sign.center,signBoundsSize=sign.size,oldGantryLods=changed.ToArray(),originalSourceMeshesModified=false,roadSurfaceModified=false,gameBuild=false};
            Directory.CreateDirectory(Logs);File.WriteAllText(Logs+"/adjustment.json",JsonUtility.ToJson(report,true));AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Capture();
        }
        static void FinishExisting()
        {
            var root=Find(RootName);var scene=EditorSceneManager.GetActiveScene();
            Undo.RecordObject(root.transform,"Align right-road sign facing");root.transform.SetPositionAndRotation(new Vector3(15.2f,0,MalolosRoute.FlyoverZ-7),Quaternion.Euler(0,180,0));
            var rr=root.GetComponentsInChildren<Renderer>(true);Bounds sign=rr[0].bounds;foreach(var renderer in rr)sign.Encapsulate(renderer.bounds);
            if(sign.center.x<8||sign.center.x>17)throw new InvalidOperationException("Corrected sign is outside the right road");
            foreach(var collider in root.GetComponentsInChildren<Collider>(true))collider.enabled=false;
            var rows=new List<Row>();foreach(var mf in Find("Flyover_MalolosCrossing").GetComponentsInChildren<MeshFilter>(true))
            {
                string copy=AssetDatabase.GetAssetPath(mf.sharedMesh);if(!copy.StartsWith(Base+"/Generated/"))continue;
                var original=PrefabUtility.GetCorrespondingObjectFromSource(mf);int removed=0;string source="";
                if(original!=null){source=AssetDatabase.GetAssetPath(original.sharedMesh);var readable=CopyReadable(original.sharedMesh);removed=readable.triangles.Length/3-mf.sharedMesh.triangles.Length/3;Object.DestroyImmediate(readable);}
                rows.Add(new Row{name=mf.name,source=source,copy=copy,removedTriangles=removed});
            }
            if(rows.Count!=3||rows.Any(r=>r.removedTriangles<=0))throw new InvalidOperationException("All three original gantry LODs must be separated");
            var report=new Report{scene=scene.path,rightRoadCentreX=MalolosRoute.NorthX,signPivot=root.transform.position,signBoundsCentre=sign.center,signBoundsSize=sign.size,oldGantryLods=rows.ToArray(),originalSourceMeshesModified=false,roadSurfaceModified=false,gameBuild=false};
            File.WriteAllText(Logs+"/adjustment.json",JsonUtility.ToJson(report,true));AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Capture();
        }
        [MenuItem("Tools/Malolos Rush/Codex/Show Right Road Direction Sign")]
        public static void Capture()
        {
            var root=Find(RootName);if(root==null)throw new InvalidOperationException("New sign is not installed");Selection.activeGameObject=root;
            SceneView.lastActiveSceneView?.LookAt(new Vector3(10.6f,4,569),Quaternion.Euler(12,0,0),22,false,true);
            Directory.CreateDirectory(Logs);var camera=new GameObject("SignReviewCamera_Temporary").AddComponent<Camera>();
            try
            {
                camera.clearFlags=CameraClearFlags.Skybox;camera.nearClipPlane=.1f;camera.farClipPlane=800;camera.fieldOfView=55;
                void Render(string name,Vector3 position,Vector3 target)
                {
                    camera.transform.position=position;camera.transform.rotation=Quaternion.LookRotation(target-position);var rt=new RenderTexture(1600,1000,24);var previous=RenderTexture.active;camera.targetTexture=rt;
                    try{camera.Render();RenderTexture.active=rt;var image=new Texture2D(1600,1000,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1600,1000),0,0);image.Apply();File.WriteAllBytes(Logs+"/"+name+".png",image.EncodeToPNG());Object.DestroyImmediate(image);}
                    finally{RenderTexture.active=previous;camera.targetTexture=null;rt.Release();Object.DestroyImmediate(rt);}
                }
                Render("right_road_direction_sign",new Vector3(10.6f,2.1f,545),new Vector3(11,5.6f,569));
                Render("right_road_sign_context",new Vector3(29,20,537),new Vector3(8,2,574));
            }finally{Object.DestroyImmediate(camera.gameObject);}SceneView.RepaintAll();
        }
        [Serializable]class Row{public string name,source,copy;public int removedTriangles;}
        [Serializable]class Report{public string scene;public float rightRoadCentreX;public Vector3 signPivot,signBoundsCentre,signBoundsSize;public Row[] oldGantryLods;public bool originalSourceMeshesModified,roadSurfaceModified,gameBuild;}
    }
}
#endif
