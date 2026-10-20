#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
namespace MalolosRush.EditorTools
{
    [InitializeOnLoad]
    public static class CodexRoadworksExtensionPreview
    {
        const string Name="RoadworksExtension_EDITOR_PREVIEW";
        const string Base="Assets/MalolosRush/Art/Construction/RoadworksExtension_v01";
        const string Kit="Assets/MalolosRush/Art/Construction/TownConstruction_v04/Prefabs/";
        const string Request="Temp/CodexRoadworksExtensionPreview_v2.request";
        const string Logs="Logs/Codex/RoadworksExtensionPreview";
        static double next;
        static GameObject Root()=>Resources.FindObjectsOfTypeAll<Transform>().FirstOrDefault(t=>t.gameObject.scene==EditorSceneManager.GetActiveScene()&&t.name==Name)?.gameObject;
        static CodexRoadworksExtensionPreview()
        {
            EditorApplication.update+=Poll;
            EditorApplication.playModeStateChanged+=state=>{var r=Root();if(r!=null){if(state==PlayModeStateChange.ExitingEditMode)r.SetActive(false);if(state==PlayModeStateChange.EnteredEditMode)r.SetActive(true);}};
        }
        static void Poll()
        {
            if(EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+1;
            if(!File.Exists(Request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
            string command=File.ReadAllText(Request).Trim();File.Move(Request,Request+".processed."+DateTime.UtcNow.Ticks);
            try{if(command=="install")Install();else if(command=="capture")Capture();else throw new InvalidOperationException("Unsupported preview command");}
            catch(Exception ex){Directory.CreateDirectory(Logs);File.WriteAllText(Logs+"/error.txt",ex.ToString());Debug.LogException(ex);}
        }
        static Bounds BoundsOf(GameObject go)
        {var rr=go.GetComponentsInChildren<Renderer>();Bounds b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);return b;}
        static GameObject Prop(string asset,float x,float z,float turn,Transform parent,float ground=.035f)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Kit+asset+".prefab");if(prefab==null)throw new InvalidOperationException("Missing "+asset);
            var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);go.name=asset+"_WorksitePreview";go.transform.SetPositionAndRotation(new Vector3(x,ground,z),Quaternion.Euler(0,turn,0));return go;
        }
        static Material Matte(string name,Color color)
        {
            string path=Base+"/Generated/"+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,path);}
            material.SetColor("_BaseColor",color);material.SetFloat("_Smoothness",.12f);EditorUtility.SetDirty(material);return material;
        }
        static void Patch(string name,float x,float z,float width,float length,Material mat,Transform parent)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);go.transform.position=new Vector3(x,.016f,z);go.transform.localScale=new Vector3(width,.032f,length);Object.DestroyImmediate(go.GetComponent<Collider>());go.GetComponent<Renderer>().sharedMaterial=mat;
        }
        [MenuItem("Tools/Malolos Rush/Codex/Place Roadworks Extension - Editor Preview Only")]
        public static void Install()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode first");
            var scene=EditorSceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/GamePlay.unity")throw new InvalidOperationException("Open GamePlay first");
            if(Root()!=null){if(File.Exists(Logs+"/placement.json")){Capture();return;}Undo.DestroyObjectImmediate(Root());}
            string backup="_Backups/CodexRoadworksExtensionPreview_20261018";Directory.CreateDirectory(backup);
            File.Copy(scene.path,backup+"/GamePlay_disk_before_"+DateTime.UtcNow.Ticks+".unity");EditorSceneManager.SaveScene(scene,backup+"/GamePlay_with_unsaved_edits_before_"+DateTime.UtcNow.Ticks+".unity",true);
            Directory.CreateDirectory(Base+"/Generated");AssetDatabase.Refresh();
            var root=new GameObject(Name);Undo.RegisterCreatedObjectUndo(root,"Place roadworks extension editor preview");root.transform.position=new Vector3(-7.8f,0,566);
            var soil=Matte("M_Preview_ExcavatedSoil",new Color(.45f,.31f,.19f));var concrete=Matte("M_Preview_FreshConcrete",new Color(.56f,.58f,.55f));
            // Thin authoring surfaces cover grass only; original road/sidewalk meshes are never cut or overwritten.
            Patch("WorkPatch_South",-7.8f,529,4.4f,22,soil,root.transform);
            Patch("WorkPatch_Mixer",-7.8f,555,4.4f,21,soil,root.transform);
            Patch("WorkPatch_North",-7.8f,584,4.4f,21,soil,root.transform);
            Patch("WorkPatch_RampSide",-7.8f,606,4.4f,19,soil,root.transform);
            Patch("FreshConcrete_PourBed",-7.6f,544,2.3f,5,concrete,root.transform);
            // Blue sheet fencing in three groups, with access gaps. All repeated props retain their original scale.
            foreach(var range in new[]{new Vector2(520,536),new Vector2(548,568),new Vector2(582,613)})
                for(float z=range.x;z<range.y;z+=2.7f)Prop("BlueHoarding_2p4m",-10.25f,z,90,root.transform);
            foreach(var range in new[]{new Vector2(518,539),new Vector2(548,567),new Vector2(579,614)})
                for(float z=range.x;z<range.y;z+=2.3f)Prop("PlasticBarrier_2m",-5.3f,z,90,root.transform);
            foreach(float z in new[]{518f,541f,571f,596f,615f}){Prop("RoadWorksSign",-5.8f,z,0,root.transform);Prop("WarningLamp",-5.7f,z+.9f,0,root.transform);}
            foreach(float z in new[]{520f,537f,546f,569f,577f,595f,613f})Prop("TrafficCone",-5.15f,z,0,root.transform);
            Prop("KeepRightSign",-5.8f,517,0,root.transform);
            Prop("ShallowExcavation",-7.5f,526,0,root.transform);Prop("CompactExcavator",-7.8f,531,15,root.transform);
            Prop("ShallowExcavation",-7.5f,580,0,root.transform);Prop("SoilPile",-8,585,0,root.transform);
            Prop("PipeBundle",-7.8f,590,0,root.transform);Prop("CementPallet",-8.1f,602,10,root.transform);Prop("CementPallet",-8.1f,604,0,root.transform);
            // Read-only copy of the protected approved mixer; never change its meshes or source files.
            string mixerPath=Base+"/Models/ApprovedMixer_Copy.fbx";var mixerAsset=AssetDatabase.LoadAssetAtPath<GameObject>(mixerPath);if(mixerAsset==null)throw new InvalidOperationException("Approved mixer copy is not imported yet");
            var mixer=(GameObject)PrefabUtility.InstantiatePrefab(mixerAsset,root.transform);mixer.name="Approved_CementMixer_Parked_VISUAL_ONLY";mixer.transform.SetPositionAndRotation(new Vector3(-7.8f,.04f,556),Quaternion.Euler(-90,0,0));mixer.transform.localScale=Vector3.one;
            var mixerMaterial=Matte("M_ApprovedMixer_Palette",Color.white);mixerMaterial.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Base+"/Textures/09_Cement_Mixer_BaseColor.png"));
            foreach(var renderer in mixer.GetComponentsInChildren<Renderer>())renderer.sharedMaterial=mixerMaterial;
            Bounds mb=BoundsOf(mixer);mixer.transform.position+=new Vector3(-7.8f-mb.center.x,.04f-mb.min.y,556-mb.center.z);mb=BoundsOf(mixer);
            if(mb.size.x>3.3f||mb.size.z<9f||mb.size.z>10.5f)throw new InvalidOperationException("Mixer imported with unexpected dimensions: "+mb.size);
            foreach(var t in root.GetComponentsInChildren<Transform>(true)){t.gameObject.tag="EditorOnly";t.gameObject.layer=0;}
            foreach(var c in root.GetComponentsInChildren<Collider>(true))c.enabled=false;
            foreach(var c in root.GetComponentsInChildren<MonoBehaviour>(true))c.enabled=false;
            // Check each runner-lane centre through the existing jog and ramp approach against new prop bounds.
            int samples=0;var bounds=root.GetComponentsInChildren<Renderer>().Select(r=>r.bounds).ToArray();
            float tangent=Mathf.Tan(20*Mathf.Deg2Rad);var rightJog=new Vector3(Mathf.Cos(20*Mathf.Deg2Rad),0,-Mathf.Sin(20*Mathf.Deg2Rad));
            for(float z=515;z<=619;z+=1)
            {
                bool jog=z<MalolosRoute.JogEndZ;var centre=new Vector3(jog?(z-515)*tangent:MalolosRoute.NorthX,0,z);var right=jog?rightJog:Vector3.right;
                foreach(float lane in new[]{-2.7f,0,2.7f})
                {var p=centre+right*lane+Vector3.up*.7f;foreach(var b in bounds){var expanded=b;expanded.Expand(new Vector3(.7f,0,.7f));if(expanded.Contains(p))throw new InvalidOperationException("Preview intrudes into runner path at "+p);}samples++;}
            }
            Directory.CreateDirectory(Logs);var report=new Report{scene=scene.path,root=Name,editorOnly=true,runtimeRandomization=false,gameplayCollision=false,roadMeshesModified=false,laneSamples=samples,props=root.GetComponentsInChildren<LODGroup>().Length,mixerSize=mb.size,mixerCentre=mb.center,startZ=518,endZ=615.5f};
            File.WriteAllText(Logs+"/placement.json",JsonUtility.ToJson(report,true));AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Capture();
        }
        [MenuItem("Tools/Malolos Rush/Codex/Show Roadworks Extension Preview")]
        public static void Capture()
        {
            var root=Root();if(root==null)throw new InvalidOperationException("Preview is not placed yet");Selection.activeGameObject=root;
            SceneView.lastActiveSceneView?.LookAt(new Vector3(-1,0,562),Quaternion.Euler(38,-30,0),65,false,true);
            var camera=new GameObject("RoadworksPreview_TemporaryCamera").AddComponent<Camera>();Directory.CreateDirectory(Logs);
            try
            {
                camera.clearFlags=CameraClearFlags.Skybox;camera.nearClipPlane=.1f;camera.farClipPlane=900;
                void Render(string name,Vector3 pos,Vector3 target,float size)
                {
                    camera.transform.position=pos;camera.transform.rotation=Quaternion.LookRotation(target-pos);camera.orthographic=true;camera.orthographicSize=size;
                    var rt=new RenderTexture(1700,1100,24);camera.targetTexture=rt;var previous=RenderTexture.active;
                    try{camera.Render();RenderTexture.active=rt;var image=new Texture2D(1700,1100,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1700,1100),0,0);image.Apply();File.WriteAllBytes(Logs+"/"+name+".png",image.EncodeToPNG());Object.DestroyImmediate(image);}
                    finally{RenderTexture.active=previous;camera.targetTexture=null;rt.Release();Object.DestroyImmediate(rt);}
                }
                Render("roadworks_extension_aerial",new Vector3(43,70,499),new Vector3(-2,0,566),60);
                Render("mixer_and_work_patches",new Vector3(17,22,532),new Vector3(-7,1,552),22);
            }
            finally{Object.DestroyImmediate(camera.gameObject);}SceneView.RepaintAll();
        }
        [Serializable]class Report{public string scene,root;public bool editorOnly,runtimeRandomization,gameplayCollision,roadMeshesModified;public int laneSamples,props;public Vector3 mixerSize,mixerCentre;public float startZ,endZ;}
    }
}
#endif
