#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UObject = UnityEngine.Object;

namespace MalolosRush.EditorTools
{
    // Fixed-purpose project-local installation helper. No network or arbitrary code execution.
    [InitializeOnLoad]
    public static class CodexConstructionIntegration
    {
        const string Base = "Assets/MalolosRush/Art/Construction/TownConstruction_v04";
        const string Request = "Temp/CodexVisibleIntegration.request";
        static double nextPoll;
        static bool running;
        static CodexConstructionIntegration() { EditorApplication.update += Poll; }
        static void Poll()
        {
            if (running || EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + .5;
            if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            string command = File.ReadAllText(Request).Trim();
            if (command != "probe" && command != "swipe_status" && EditorApplication.isPlayingOrWillChangePlaymode) return;
            running = true;
            try
            {
                File.Move(Request, Request + ".running." + DateTime.UtcNow.Ticks);
                if (command == "probe") Probe();
                else if(command == "install") Install();
                else if(command == "capture") Capture();
                else if(command == "swipe_status") SwipeStatus();
                else throw new InvalidOperationException("Unsupported fixed-purpose command: " + command);
            }
            catch (Exception ex) { Directory.CreateDirectory("Logs/Codex");File.WriteAllText("Logs/Codex/integration_error.txt",ex.ToString());Debug.LogException(ex); }
            finally { running = false; }
        }
        const string HolderName="Flyover_Construction_v04";
        const string Generated=Base+"/Generated";
        static readonly float C=Mathf.Cos(20*Mathf.Deg2Rad), S=Mathf.Sin(20*Mathf.Deg2Rad);
        static readonly Vector2 SourceTip=new Vector2(-5.8f*Mathf.Cos(20*Mathf.Deg2Rad)+Mathf.Sin(20*Mathf.Deg2Rad),5.8f*Mathf.Sin(20*Mathf.Deg2Rad)+Mathf.Cos(20*Mathf.Deg2Rad));
        static float KneeSource=>31*C+5.8f*Mathf.Tan(10*Mathf.Deg2Rad);
        static float KneeActual=>MalolosRoute.JogZ+MalolosRoute.NorthX/Mathf.Tan(20*Mathf.Deg2Rad)+5.8f*Mathf.Tan(10*Mathf.Deg2Rad);
        static float SignZ=>MalolosRoute.FlyoverZ-7;
        static float RearZ=>SignZ-.9f;
        static float MapZ(float y)=>y<=KneeSource?MalolosRoute.JogZ+y:Mathf.LerpUnclamped(KneeActual,RearZ,(y-KneeSource)/(42.1f-KneeSource));
        static Vector2 SourceWorld(Vector3 p)=>new Vector2(C*p.x+S*p.y+SourceTip.x,-S*p.x+C*p.y+SourceTip.y);
        static Vector2[] Footprint()=>new[]{new Vector2(SourceTip.x,MalolosRoute.JogZ+SourceTip.y),new Vector2(-4,RearZ),new Vector2(MalolosRoute.NorthX-5.8f,RearZ),new Vector2(MalolosRoute.NorthX-5.8f,KneeActual)};

        [MenuItem("Tools/Malolos Rush/Codex/Install Approved Construction v04")]
        public static void Install()
        {
            ApplyToCurrentScene(true);
            Capture();
        }
        // Called at the end of Build Route too, so the approved addition survives a route rebuild.
        public static void ApplyToCurrentScene(bool save)
        {
            if(!Directory.Exists(Base))return;
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode before editing the construction site");
            var scene=EditorSceneManager.GetActiveScene();
            if(scene.path!="Assets/Scenes/GamePlay.unity")throw new InvalidOperationException("Open GamePlay before installing construction");
            Directory.CreateDirectory("_Backups/CodexVisibleIntegration_20261016_v01");
            EditorSceneManager.SaveScene(scene,"_Backups/CodexVisibleIntegration_20261016_v01/GamePlay_before_scene_install_"+DateTime.UtcNow.Ticks+".unity",true);
            string[] folders={Base+"/Materials",Base+"/Prefabs",Generated,Generated+"/TrimmedMeshes"};
            foreach(string f in folders)Directory.CreateDirectory(f);
            AssetDatabase.Refresh();
            var shader=Shader.Find("Universal Render Pipeline/Lit");if(shader==null)throw new InvalidOperationException("URP Lit shader unavailable");
            string matPath=Base+"/Materials/M_MR_ConstructionStyle03.mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if(mat==null){mat=new Material(shader);AssetDatabase.CreateAsset(mat,matPath);}
            mat.shader=shader;mat.name="M_MR_ConstructionStyle03";
            var baseTex=Texture("MR_ConstructionStyle03_BaseColor",true);var msTex=Texture("MR_ConstructionStyle03_MetallicSmoothness",false);
            mat.SetTexture("_BaseMap",baseTex);mat.SetColor("_BaseColor",Color.white);mat.SetTexture("_MetallicGlossMap",msTex);mat.SetFloat("_Metallic",1);mat.SetFloat("_Smoothness",1);mat.SetFloat("_SmoothnessTextureChannel",0);mat.EnableKeyword("_METALLICSPECGLOSSMAP");mat.DisableKeyword("_EMISSION");
            EditorUtility.SetDirty(mat);
            var data=JsonUtility.FromJson<LayoutData>(File.ReadAllText(Base+"/ApprovedLayout.json"));
            var prefabs=new Dictionary<string,GameObject>();
            foreach(string asset in data.rows.Select(r=>r.asset).Where(a=>a!="TaperedEarthIsland").Distinct())prefabs[asset]=MakeProp(asset,mat);
            var route=Resources.FindObjectsOfTypeAll<Transform>().First(t=>t.gameObject.scene==scene && t.name=="Route_Generated");
            var previous=route.Find(HolderName);if(previous!=null)Undo.DestroyObjectImmediate(previous.gameObject);
            var root=new GameObject(HolderName).transform;Undo.RegisterCreatedObjectUndo(root.gameObject,"Install approved construction");root.SetParent(route,false);root.position=new Vector3(SourceTip.x,0,MalolosRoute.JogZ+SourceTip.y);
            int props=0;
            foreach(var row in data.rows)
            {
                if(row.asset=="TaperedEarthIsland")continue;
                Vector2 p=SourceWorld(row.positionLocal);float worldAngle=row.rotationZ-20;
                // This straight portion is longer in the actual scene: fill it with unscaled barriers below.
                if(row.asset=="PlasticBarrier_2m" && p.y>KneeSource && Mathf.Abs(Mathf.DeltaAngle(worldAngle,90))<1)continue;
                float z=p.y>=37?RearZ-(42.1f-p.y):MapZ(p.y);
                var go=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[row.asset],root);
                go.name=row.asset+"_"+props++;go.transform.SetPositionAndRotation(new Vector3(p.x,row.positionLocal.z,z),Quaternion.Euler(0,20-row.rotationZ,0));
            }
            for(float z=KneeActual+1;z<RearZ-1.2f;z+=2.2f)
            {
                var go=(GameObject)PrefabUtility.InstantiatePrefab(prefabs["PlasticBarrier_2m"],root);go.name="PlasticBarrier_2m_Extended_"+props++;go.transform.SetPositionAndRotation(new Vector3(MalolosRoute.NorthX-5.8f-.41f,.005f,z),Quaternion.Euler(0,-90,0));
            }
            var footprint=Footprint();var earth=new GameObject("TaperedEarthIsland_Replacement");earth.transform.SetParent(root,false);
            var em=new Mesh{name="ConstructionFootprint_ActualRoute"};var v=new List<Vector3>();
            foreach(float y in new[]{-.1f,0f})foreach(var p in footprint)v.Add(new Vector3(p.x-root.position.x,y,p.y-root.position.z));
            em.SetVertices(v);em.SetTriangles(new[]{3,2,1,3,1,0,4,5,6,4,6,7,0,1,5,0,5,4,1,2,6,1,6,5,2,3,7,2,7,6,3,0,4,3,4,7},0);
            // Read the soil swatch from the atlas document, not a new colour/material.
            var palette=JsonUtility.FromJson<PaletteInfo>(File.ReadAllText(Base+"/Models/Props/TaperedEarthIsland_info.json"));
            Vector2 soilUv=new Vector2((palette.palette.Soil.cell[0]+.5f)/8,(palette.palette.Soil.cell[1]+.5f)/8);em.SetUVs(0,Enumerable.Repeat(soilUv,8).ToList());em.RecalculateNormals();em.RecalculateBounds();
            em=SaveMesh(em,Generated+"/ConstructionFootprint_ActualRoute.asset");earth.AddComponent<MeshFilter>().sharedMesh=em;earth.AddComponent<MeshRenderer>().sharedMaterial=mat;earth.AddComponent<MeshCollider>().sharedMesh=em;
            var baseline=GroundSamples(route,root);
            int trimmed=TrimRoads(route,root,footprint);
            Physics.SyncTransforms();var after=GroundSamples(route,root);
            if(baseline.Count!=after.Count || baseline.Where((h,i)=>Mathf.Abs(h-after[i])>.01f).Any())throw new InvalidOperationException("Road ground checks changed after the sidewalk replacement");
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
            if(save)EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject=root.gameObject;
            var view=SceneView.lastActiveSceneView;if(view!=null)view.LookAt(new Vector3(0,0,MalolosRoute.JogZ+30),Quaternion.Euler(48,-35,0),65,false,true);
            var report=new InstallReport{scene=scene.path,holder=PathOf(root),props=props,lodGroups=root.GetComponentsInChildren<LODGroup>().Length,trimmedMeshInstances=trimmed,groundSamples=after.Count,roadGroundPreserved=true,rootPosition=root.position,footprint=footprint,signGap=.9f,rearZ=RearZ,signZ=SignZ,scalePolicy="Individual props retain unit scale. Straight section extended to actual signboard; original Blender footprint unchanged."};
            Directory.CreateDirectory("Logs/Codex");File.WriteAllText("Logs/Codex/construction_install.json",JsonUtility.ToJson(report,true));
            Debug.Log("CODEX_CONSTRUCTION_INSTALLED: "+props+" props; sidewalk replaced; road ground audit passed");
        }
        static Texture2D Texture(string name,bool srgb)
        {
            string p=Base+"/Textures/"+name+".png";var imp=(TextureImporter)AssetImporter.GetAtPath(p);
            if(imp.sRGBTexture!=srgb || imp.filterMode!=FilterMode.Point || imp.mipmapEnabled){imp.sRGBTexture=srgb;imp.filterMode=FilterMode.Point;imp.mipmapEnabled=false;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.SaveAndReimport();}
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        static GameObject MakeProp(string asset,Material mat)
        {
            var root=new GameObject(asset);var correction=new GameObject("CanonicalAxes").transform;correction.SetParent(root.transform,false);correction.localRotation=Quaternion.Euler(0,180,0);
            var levels=new LOD[3];float[] screen={.25f,.08f,.012f};
            for(int lod=0;lod<3;lod++)
            {
                string p=Base+"/Models/Props/"+asset+(lod==0?"":"_LOD"+lod)+".fbx";
                var imp=(ModelImporter)AssetImporter.GetAtPath(p);
                if(imp.materialImportMode!=ModelImporterMaterialImportMode.None || imp.importAnimation){imp.materialImportMode=ModelImporterMaterialImportMode.None;imp.importAnimation=false;imp.SaveAndReimport();}
                var raw=AssetDatabase.LoadAssetAtPath<GameObject>(p);var go=(GameObject)PrefabUtility.InstantiatePrefab(raw,correction);go.name="LOD"+lod;
                foreach(var r in go.GetComponentsInChildren<Renderer>())r.sharedMaterials=Enumerable.Repeat(mat,r.sharedMaterials.Length).ToArray();
                levels[lod]=new LOD(screen[lod],go.GetComponentsInChildren<Renderer>());
            }
            root.AddComponent<LODGroup>().SetLODs(levels);root.GetComponent<LODGroup>().RecalculateBounds();
            var result=PrefabUtility.SaveAsPrefabAsset(root,Base+"/Prefabs/"+asset+".prefab");UObject.DestroyImmediate(root);return result;
        }
        static Mesh SaveMesh(Mesh mesh,string path)
        {
            mesh.name=Path.GetFileNameWithoutExtension(path);var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old==null){AssetDatabase.CreateAsset(mesh,path);return mesh;}
            EditorUtility.CopySerialized(mesh,old);UObject.DestroyImmediate(mesh);EditorUtility.SetDirty(old);return old;
        }
        static List<float> GroundSamples(Transform route,Transform root)
        {
            Physics.SyncTransforms();var result=new List<float>();
            for(float z=MalolosRoute.JogZ+3;z<SignZ+2;z+=1)
            {
                bool diagonal=z<MalolosRoute.JogZ+MalolosRoute.NorthX/Mathf.Tan(20*Mathf.Deg2Rad);
                Vector3 centre=new Vector3(diagonal?(z-MalolosRoute.JogZ)*Mathf.Tan(20*Mathf.Deg2Rad):MalolosRoute.NorthX,0,z);
                Vector3 right=diagonal?new Vector3(C,0,-S):Vector3.right;
                foreach(float lane in new[]{-2.7f,0,2.7f})
                {
                    var hits=Physics.RaycastAll(centre+right*lane+Vector3.up*2,Vector3.down,4).Where(h=>h.transform.IsChildOf(route)&&!h.transform.IsChildOf(root)&&h.normal.y>.5f&&h.point.y<.6f).ToArray();
                    if(hits.Length>0)result.Add(hits.Max(h=>h.point.y));
                }
            }
            return result;
        }
        struct CV
        {
            public Vector3 p,n;public Vector2 uv,uv1;public Color colour;
            public static CV Lerp(CV a,CV b,float t)=>new CV{p=Vector3.LerpUnclamped(a.p,b.p,t),n=Vector3.LerpUnclamped(a.n,b.n,t),uv=Vector2.LerpUnclamped(a.uv,b.uv,t),uv1=Vector2.LerpUnclamped(a.uv1,b.uv1,t),colour=Color.LerpUnclamped(a.colour,b.colour,t)};
        }
        static List<CV> Clip(List<CV> input,Vector2 a,Vector2 b,bool inside)
        {
            var output=new List<CV>();if(input.Count==0)return output;
            float Dist(Vector3 p)=>-((b.x-a.x)*(p.z-a.y)-(b.y-a.y)*(p.x-a.x));
            for(int i=0;i<input.Count;i++)
            {
                var p=input[i];var q=input[(i+1)%input.Count];float dp=Dist(p.p),dq=Dist(q.p);
                bool ip=inside?dp>=-1e-5f:dp<=1e-5f,iq=inside?dq>=-1e-5f:dq<=1e-5f;
                if(ip)output.Add(p);if(ip!=iq)output.Add(CV.Lerp(p,q,dp/(dp-dq)));
            }
            return output;
        }
        [Serializable] class CutEntry{public string generatedPath,sourceGuid;public long sourceId;}
        [Serializable] class CutManifest{public List<CutEntry> entries=new List<CutEntry>();}
        static int TrimRoads(Transform route,Transform site,Vector2[] footprint)
        {
            string manifestPath=Generated+"/TrimManifest.json";var prior=File.Exists(manifestPath)?JsonUtility.FromJson<CutManifest>(File.ReadAllText(manifestPath)):new CutManifest();var manifest=new CutManifest();int changed=0;
            float minX=footprint.Min(p=>p.x),maxX=footprint.Max(p=>p.x),minZ=footprint.Min(p=>p.y),maxZ=footprint.Max(p=>p.y);
            foreach(var mf in route.GetComponentsInChildren<MeshFilter>(true))
            {
                if(mf.transform.IsChildOf(site)||mf.sharedMesh==null)continue;
                var source=mf.sharedMesh;string oldPath=AssetDatabase.GetAssetPath(source);var prev=prior.entries.FirstOrDefault(e=>e.generatedPath==oldPath);
                if(prev!=null)
                {
                    source=AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(prev.sourceGuid)).OfType<Mesh>().First(m=>AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m,out string g,out long id)&&id==prev.sourceId);
                }
                var bounds=mf.GetComponent<Renderer>()?.bounds;if(bounds.HasValue && (bounds.Value.max.x<minX||bounds.Value.min.x>maxX||bounds.Value.max.z<minZ||bounds.Value.min.z>maxZ))continue;
                Vector3[] vertices=source.vertices,normals=source.normals;Vector2[] uv=source.uv,uv1=source.uv2;Color[] colours=source.colors;var matrix=mf.transform.localToWorldMatrix;var inverse=matrix.inverse;var normalMatrix=matrix.inverse.transpose;var inverseNormal=matrix.transpose;
                var vv=new List<Vector3>();var nn=new List<Vector3>();var uu=new List<Vector2>();var u1=new List<Vector2>();var cc=new List<Color>();var sub=new List<int[]>();int removed=0;
                var dedup=new Dictionary<(Vector3,Vector3,Vector2,Vector2,Color),int>();
                int Add(CV p)
                {
                    var pos=inverse.MultiplyPoint3x4(p.p);var normal=inverseNormal.MultiplyVector(p.n).normalized;var key=(pos,normal,p.uv,p.uv1,p.colour);
                    if(dedup.TryGetValue(key,out int id))return id;id=vv.Count;dedup[key]=id;vv.Add(pos);nn.Add(normal);uu.Add(p.uv);u1.Add(p.uv1);cc.Add(p.colour);return id;
                }
                CV At(int id)=>new CV{p=matrix.MultiplyPoint3x4(vertices[id]),n=normalMatrix.MultiplyVector(normals.Length==vertices.Length?normals[id]:Vector3.up).normalized,uv=uv.Length==vertices.Length?uv[id]:Vector2.zero,uv1=uv1.Length==vertices.Length?uv1[id]:Vector2.zero,colour=colours.Length==vertices.Length?colours[id]:Color.white};
                for(int sm=0;sm<source.subMeshCount;sm++)
                {
                    var indices=source.GetTriangles(sm);var output=new List<int>();
                    for(int i=0;i<indices.Length;i+=3)
                    {
                        var tri=new List<CV>{At(indices[i]),At(indices[i+1]),At(indices[i+2])};var pieces=new List<List<CV>>();
                        if(tri.Min(p=>p.p.y)>1.05f)pieces.Add(tri);
                        else
                        {
                            var remain=tri;
                            for(int k=0;k<footprint.Length;k++)
                            {
                                var outside=Clip(remain,footprint[k],footprint[(k+1)%footprint.Length],false);if(outside.Count>=3)pieces.Add(outside);
                                remain=Clip(remain,footprint[k],footprint[(k+1)%footprint.Length],true);if(remain.Count==0)break;
                            }
                            if(remain.Count>=3 && Vector3.Cross(remain[1].p-remain[0].p,remain[2].p-remain[0].p).sqrMagnitude>1e-12f)removed++;
                        }
                        foreach(var piece in pieces)for(int k=1;k<piece.Count-1;k++)
                        {
                            if(Vector3.Cross(piece[k].p-piece[0].p,piece[k+1].p-piece[0].p).sqrMagnitude<1e-12f)continue;
                            output.Add(Add(piece[0]));output.Add(Add(piece[k]));output.Add(Add(piece[k+1]));
                        }
                    }
                    sub.Add(output.ToArray());
                }
                if(removed==0)continue;
                var mesh=new Mesh{name=source.name+"_ConstructionCut",indexFormat=vv.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};mesh.SetVertices(vv);mesh.SetNormals(nn);mesh.SetUVs(0,uu);if(uv1.Length==vertices.Length)mesh.SetUVs(1,u1);if(colours.Length==vertices.Length)mesh.SetColors(cc);mesh.subMeshCount=sub.Count;for(int sm=0;sm<sub.Count;sm++)mesh.SetTriangles(sub[sm],sm);mesh.RecalculateBounds();
                string path=Generated+"/TrimmedMeshes/"+Hash128.Compute(PathOf(mf.transform))+".asset";var saved=SaveMesh(mesh,path);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source,out string guid,out long fid);manifest.entries.Add(new CutEntry{generatedPath=path,sourceGuid=guid,sourceId=fid});
                var old=mf.sharedMesh;mf.sharedMesh=saved;EditorUtility.SetDirty(mf);
                foreach(var mc in mf.GetComponents<MeshCollider>())if(mc.sharedMesh==old||mc.sharedMesh==source){mc.sharedMesh=saved;EditorUtility.SetDirty(mc);}
                changed++;
            }
            File.WriteAllText(manifestPath,JsonUtility.ToJson(manifest,true));return changed;
        }
        [MenuItem("Tools/Malolos Rush/Codex/Show Construction Area")]
        public static void Capture()
        {
            var scene=EditorSceneManager.GetActiveScene();var site=Resources.FindObjectsOfTypeAll<Transform>().First(t=>t.gameObject.scene==scene && t.name==HolderName);
            Selection.activeGameObject=site.gameObject;
            var view=SceneView.lastActiveSceneView;if(view!=null)view.LookAt(new Vector3(0,0,MalolosRoute.JogZ+30),Quaternion.Euler(48,-35,0),65,false,true);
            foreach(var lod in site.GetComponentsInChildren<LODGroup>())lod.ForceLOD(0);
            Directory.CreateDirectory("Logs/Codex");var camera=new GameObject("CodexPreviewCamera").AddComponent<Camera>();camera.clearFlags=CameraClearFlags.Skybox;camera.nearClipPlane=.1f;camera.farClipPlane=800;
            void Render(string name,Vector3 pos,Vector3 target,bool overhead=false)
            {
                camera.transform.position=pos;camera.transform.rotation=Quaternion.LookRotation(target-pos,overhead?Vector3.forward:Vector3.up);camera.orthographic=true;camera.orthographicSize=overhead?42:42;
                var rt=new RenderTexture(1800,1200,24);camera.targetTexture=rt;camera.Render();var old=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(1800,1200,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1800,1200),0,0);tex.Apply();File.WriteAllBytes("Logs/Codex/"+name+".png",tex.EncodeToPNG());RenderTexture.active=old;camera.targetTexture=null;UObject.DestroyImmediate(tex);rt.Release();UObject.DestroyImmediate(rt);
            }
            Render("construction_in_unity",new Vector3(-55,60,MalolosRoute.JogZ-32),new Vector3(0,0,MalolosRoute.JogZ+33));
            Render("construction_overhead",new Vector3(0,100,MalolosRoute.JogZ+30),new Vector3(0,0,MalolosRoute.JogZ+30),true);
            UObject.DestroyImmediate(camera.gameObject);foreach(var lod in site.GetComponentsInChildren<LODGroup>())lod.ForceLOD(-1);
            Debug.Log("CODEX_CONSTRUCTION_CAPTURED");
        }
        [Serializable] class LayoutData{public LayoutRow[] rows;}
        [Serializable] class LayoutRow{public string asset;public Vector3 positionLocal;public float rotationZ;}
        [Serializable] class PaletteInfo{public Palette palette;}
        [Serializable] class Palette{public Swatch Soil;}
        [Serializable] class Swatch{public int[] cell;}
        [Serializable] class InstallReport{public string scene,holder,scalePolicy;public int props,lodGroups,trimmedMeshInstances,groundSamples;public bool roadGroundPreserved;public Vector3 rootPosition;public Vector2[] footprint;public float signGap,rearZ,signZ;}
        [MenuItem("Tools/Malolos Rush/Codex/Inspect Visible Integration")]
        public static void Probe()
        {
            Directory.CreateDirectory("Logs/Codex");
            var report = new ProbeReport();
            report.scene = EditorSceneManager.GetActiveScene().path;
            report.playing = EditorApplication.isPlaying;
            report.swipeTrackerCompiled = typeof(MalolosRush.Controls.SwipeGestureTracker).Assembly.GetName().Name;
            var pc = Resources.FindObjectsOfTypeAll<PlayerController>().FirstOrDefault(p=>p.gameObject.scene.IsValid());
            if(pc!=null)
            {
                report.playerPath=PathOf(pc.transform);
                var so=new SerializedObject(pc);
                report.rearm=so.FindProperty("swipeRearmDistance").floatValue;
                report.editorMouse=so.FindProperty("editorMouseSwipes")?.boolValue??false;
            }
            var fly=Resources.FindObjectsOfTypeAll<Transform>().FirstOrDefault(t=>t.gameObject.scene.IsValid() && t.name=="Flyover_MalolosCrossing");
            if(fly!=null){report.flyoverPath=PathOf(fly);report.flyoverPosition=fly.position;report.flyoverEuler=fly.eulerAngles;}
            string earthPath=Base+"/Models/Props/TaperedEarthIsland.fbx";
            var importer=AssetImporter.GetAtPath(earthPath) as ModelImporter;
            if(importer!=null && !importer.isReadable){importer.isReadable=true;importer.SaveAndReimport();}
            var pf=AssetDatabase.LoadAssetAtPath<GameObject>(earthPath);
            if(pf==null)throw new InvalidOperationException("Earth FBX has not imported");
            var temp=(GameObject)PrefabUtility.InstantiatePrefab(pf);temp.transform.position=Vector3.zero;
            report.fbxRootEuler=temp.transform.eulerAngles;report.fbxRootScale=temp.transform.localScale;
            var pts=new List<Vector3>();
            foreach(var mf in temp.GetComponentsInChildren<MeshFilter>())foreach(var v in mf.sharedMesh.vertices)pts.Add(mf.transform.TransformPoint(v));
            report.earthWorldPoints=pts.Distinct().ToArray();
            UObject.DestroyImmediate(temp);
            File.WriteAllText("Logs/Codex/probe.json",JsonUtility.ToJson(report,true));
            Debug.Log("CODEX_VISIBLE_PROBE_COMPLETE");
        }
        static string PathOf(Transform t){string p=t.name;while(t.parent!=null){t=t.parent;p=t.name+"/"+p;}return p;}
        static void SwipeStatus()
        {
            var pc=Resources.FindObjectsOfTypeAll<PlayerController>().First(p=>p.gameObject.scene.IsValid());
            Directory.CreateDirectory("Logs/Codex");
            File.WriteAllText("Logs/Codex/swipe_status.json",JsonUtility.ToJson(new SwipeReport{playing=EditorApplication.isPlaying,count=pc.RecognizedSwipeCount,last=pc.LastRecognizedSwipe.ToString(),lane=pc.CurrentLaneIndex,distance=pc.CurrentDistance,gameOver=pc.IsGameOver},true));
        }
        [Serializable] class SwipeReport{public bool playing,gameOver;public int count,lane;public float distance;public string last;}
        [Serializable] class ProbeReport
        {
            public string scene,swipeTrackerCompiled,playerPath,flyoverPath;
            public bool playing,editorMouse;
            public float rearm;
            public Vector3 flyoverPosition,flyoverEuler,fbxRootEuler,fbxRootScale;
            public Vector3[] earthWorldPoints;
        }
    }
}
#endif
