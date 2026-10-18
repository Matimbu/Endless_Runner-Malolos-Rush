#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MalolosRush.EditorTools
{
    // Editor-only authoring preview. No runtime spawner, collision or build pipeline calls.
    [InitializeOnLoad]
    public static class CodexBusParkingPreview
    {
        const string RootName="BusParkingZone_EDITOR_PREVIEW";
        const string Request="Temp/CodexBusParkingPreview.request";
        const string Output="Logs/Codex/BusParkingPreview";
        static double nextPoll;
        static CodexBusParkingPreview()
        {
            EditorApplication.update+=Poll;
            EditorApplication.playModeStateChanged+=OnPlayMode;
        }
        static void OnPlayMode(PlayModeStateChange state)
        {
            var root=FindRoot();if(root==null)return;
            if(state==PlayModeStateChange.ExitingEditMode)root.SetActive(false);
            if(state==PlayModeStateChange.EnteredEditMode)root.SetActive(true);
        }
        static GameObject FindRoot()=>Resources.FindObjectsOfTypeAll<Transform>()
            .FirstOrDefault(t=>t.gameObject.scene==EditorSceneManager.GetActiveScene() && t.name==RootName)?.gameObject;
        static void Poll()
        {
            if(EditorApplication.timeSinceStartup<nextPoll)return;nextPoll=EditorApplication.timeSinceStartup+1;
            if(!File.Exists(Request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
            var command=File.ReadAllText(Request).Trim();File.Move(Request,Request+".processed."+DateTime.UtcNow.Ticks);
            try{if(command=="install")Install();else if(command=="capture")Capture();else throw new InvalidOperationException("Only fixed install/capture preview commands are supported.");}
            catch(Exception ex){Directory.CreateDirectory(Output);File.WriteAllText(Output+"/error.txt",ex.ToString());Debug.LogException(ex);}
        }
        [MenuItem("Tools/Malolos Rush/Codex/Place Two Parked Buses - Editor Preview Only")]
        public static void Install()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode first.");
            var scene=EditorSceneManager.GetActiveScene();
            if(scene.path!="Assets/Scenes/GamePlay.unity")throw new InvalidOperationException("Open GamePlay before placing the preview.");
            if(FindRoot()!=null){Capture();return;}
            string backup="_Backups/CodexBusParkingPreview_20261017";Directory.CreateDirectory(backup);
            File.Copy(scene.path,backup+"/GamePlay_disk_before_"+DateTime.UtcNow.Ticks+".unity");
            EditorSceneManager.SaveScene(scene,backup+"/GamePlay_with_unsaved_edits_before_"+DateTime.UtcNow.Ticks+".unity",true);
            var root=new GameObject(RootName);Undo.RegisterCreatedObjectUndo(root,"Place bus parking editor preview");root.tag="EditorOnly";
            root.transform.position=new Vector3(-4,0,459.5f);
            var zone=root.AddComponent<BoxCollider>();zone.center=new Vector3(0,2.2f,0);zone.size=new Vector3(3.6f,4.4f,39);zone.enabled=false;
            var report=new Report{scene=scene.path,previewRoot=RootName,editorOnly=true,randomSpawningInstalled=false,gameplayCollidersEnabled=false,buildProduced=false};
            string[] names={"04_PiTUPI_G_Bus","08_Biliwak_Transit"};float[] centres={449,470};
            report.buses=new Bus[2];
            for(int i=0;i<2;i++)
            {
                string path="Assets/MalolosRush/RoundedStyle03/Rebranded/Vehicles/"+names[i]+"/Prefabs/"+names[i]+".prefab";
                var pf=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(pf==null)throw new InvalidOperationException("Missing latest rebranded vehicle: "+path);
                var anchor=new GameObject("Bay_"+(i+1)+"_Northbound").transform;anchor.SetParent(root.transform,false);anchor.position=new Vector3(-4,0,centres[i]);
                var bus=(GameObject)PrefabUtility.InstantiatePrefab(pf,anchor);bus.name="ParkedBus_"+(i+1)+"_VISUAL_ONLY";bus.transform.localPosition=Vector3.zero;bus.transform.localRotation=Quaternion.identity;bus.transform.localScale=Vector3.one;
                // Use the visual asset, not the game prefab. Explicitly disable any inherited collisions/movement.
                foreach(var c in bus.GetComponentsInChildren<Collider>(true))c.enabled=false;
                foreach(var c in bus.GetComponentsInChildren<MonoBehaviour>(true))c.enabled=false;
                var renderers=bus.GetComponentsInChildren<Renderer>();Bounds b=renderers[0].bounds;foreach(var renderer in renderers)b.Encapsulate(renderer.bounds);
                bus.transform.position+=new Vector3(-4-b.center.x,.015f-b.min.y,centres[i]-b.center.z);
                b=renderers[0].bounds;foreach(var renderer in renderers)b.Encapsulate(renderer.bounds);
                if(b.min.x< -5.8f || b.max.x> -2.1f)throw new InvalidOperationException("Bus must stay beside the left curb and clear of the centre lane: "+b);
                if(i==1 && b.max.z>MalolosRoute.CatmonZ-7.5f-3)throw new InvalidOperationException("Bus is too near Catmon Bridge.");
                report.buses[i]=new Bus{name=bus.name,prefab=path,centre=b.center,size=b.size,front="+Z north, same as character",unitScale=true};
            }
            foreach(var t in root.GetComponentsInChildren<Transform>(true)){t.gameObject.tag="EditorOnly";t.gameObject.layer=0;}
            Directory.CreateDirectory(Output);File.WriteAllText(Output+"/placement.json",JsonUtility.ToJson(report,true));
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            Capture();Debug.Log("CODEX_BUS_PARKING_EDITOR_PREVIEW_PLACED");
        }
        [MenuItem("Tools/Malolos Rush/Codex/Show Parked Bus Preview")]
        public static void Capture()
        {
            var root=FindRoot();if(root==null)throw new InvalidOperationException("Preview is not placed yet.");
            Selection.activeGameObject=root;var view=SceneView.lastActiveSceneView;
            if(view!=null)view.LookAt(new Vector3(-2,0,459.5f),Quaternion.Euler(24,14,0),33,false,true);
            Directory.CreateDirectory(Output);var camera=new GameObject("BusParking_Capture_Temporary").AddComponent<Camera>();
            try
            {
                camera.clearFlags=CameraClearFlags.Skybox;camera.nearClipPlane=.1f;camera.farClipPlane=700;
                void Render(string name,Vector3 pos,Vector3 target,bool overhead)
                {
                    camera.transform.position=pos;camera.transform.rotation=Quaternion.LookRotation(target-pos,overhead?Vector3.forward:Vector3.up);camera.orthographic=overhead;camera.orthographicSize=30;camera.fieldOfView=60;
                    var rt=new RenderTexture(1600,1000,24);camera.targetTexture=rt;var previous=RenderTexture.active;
                    try{camera.Render();RenderTexture.active=rt;var image=new Texture2D(1600,1000,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1600,1000),0,0);image.Apply();File.WriteAllBytes(Output+"/"+name+".png",image.EncodeToPNG());Object.DestroyImmediate(image);}
                    finally{RenderTexture.active=previous;camera.targetTexture=null;rt.Release();Object.DestroyImmediate(rt);}
                }
                Render("bus_parking_scene",new Vector3(10,22,427),new Vector3(-2,1,463),false);
                Render("bus_parking_overhead",new Vector3(0,65,460),new Vector3(0,0,460),true);
            }
            finally{Object.DestroyImmediate(camera.gameObject);}
            SceneView.RepaintAll();
        }
        [Serializable]class Report{public string scene,previewRoot;public bool editorOnly,randomSpawningInstalled,gameplayCollidersEnabled,buildProduced;public Bus[] buses;}
        [Serializable]class Bus{public string name,prefab,front;public Vector3 centre,size;public bool unitScale;}
    }
}
#endif
