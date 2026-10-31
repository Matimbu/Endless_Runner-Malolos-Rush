#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
namespace MalolosRush.EditorTools
{
    public static class BarasoainLCUPBuilder
    {
        const string Folder="Assets/MalolosRush/Art/Buildings/Landmarks/Barasoain_LCUP_v01";
        const string Name="Barasoain_LCUP_Frontage_v01";
        static Material palette;
        [MenuItem("Tools/Malolos Rush/Barasoain/Add LCUP Trees Pillars And Pilfust")]
        public static void Install()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.path!="Assets/Scenes/GamePlay.unity"||EditorApplication.isPlaying)throw new InvalidOperationException("Open GamePlay in edit mode");
            var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
            if(all.Any(t=>t.name==Name))throw new InvalidOperationException("Frontage already installed; preserve live placement");
            Directory.CreateDirectory("_Backups/BarasoainLCUP_20261031");
            EditorSceneManager.SaveScene(scene,"_Backups/BarasoainLCUP_20261031/Before_"+DateTime.UtcNow.Ticks+".unity",true);
            var textureImporter=(TextureImporter)AssetImporter.GetAtPath(Folder+"/Textures/LCUP_Palette.png");
            textureImporter.filterMode=FilterMode.Point;textureImporter.mipmapEnabled=false;textureImporter.textureCompression=TextureImporterCompression.Uncompressed;textureImporter.wrapMode=TextureWrapMode.Clamp;textureImporter.SaveAndReimport();
            palette=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="M_LCUP_Pilfust_Palette"};
            palette.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Textures/LCUP_Palette.png"));palette.SetFloat("_Smoothness",.12f);AssetDatabase.CreateAsset(palette,Folder+"/M_LCUP_Pilfust_Palette.mat");
            Directory.CreateDirectory(Folder+"/Prefabs");AssetDatabase.Refresh();
            var root=new GameObject(Name);Undo.RegisterCreatedObjectUndo(root,"Add requested Barasoain frontage");root.transform.SetParent(all.First(t=>t.name=="_Environment"),false);
            PlaceModel("LCUP_Blue_Gate",root.transform,new Vector3(-519.6f,0,657.3f));
            PlaceModel("Pilfust_Bank",root.transform,new Vector3(-506.7f,0,666.5f));
            var bollardSource=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/Models/LCUP_Stone_Bollard.fbx");
            for(int i=0;i<7;i++)
            {
                var b=(GameObject)PrefabUtility.InstantiatePrefab(bollardSource,root.transform);b.name="LCUP_Stone_Pillar_"+(i+1);b.transform.position=new Vector3(-542.5f+i*2.7f,0,656.45f);
                foreach(var r in b.GetComponentsInChildren<Renderer>())r.sharedMaterial=palette;
            }
            string kit="Assets/MalolosRush/Art/RoadKit/OldMalolos2/";
            Tree(kit+"Old2_TreePalm/Prefabs/Old2_TreePalm.prefab",root.transform,new Vector3(-544,0,661.5f),9.8f,17);
            Tree(kit+"Old2_TreePalm/Prefabs/Old2_TreePalm.prefab",root.transform,new Vector3(-537.8f,0,662),10.6f,68);
            Tree(kit+"Old2_TreePalm/Prefabs/Old2_TreePalm.prefab",root.transform,new Vector3(-531.7f,0,661),9.3f,128);
            Tree(kit+"Old2_TreePalm/Prefabs/Old2_TreePalm.prefab",root.transform,new Vector3(-526,0,663),10.1f,209);
            Tree(kit+"Old2_TreeMango/Prefabs/Old2_TreeMango.prefab",root.transform,new Vector3(-533.5f,0,670),13.2f,50);
            Tree(kit+"Old2_TreeMangoB/Prefabs/Old2_TreeMangoB.prefab",root.transform,new Vector3(-525.5f,0,673),12.2f,115);
            AssetDatabase.SaveAssets();Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject=root;Debug.Log("Installed LCUP gate, seven stone pillars, four palms, two broadleaf trees and Pilfust Bank; church untouched.");
        }
        static void PlaceModel(string name,Transform parent,Vector3 position)
        {
            var root=new GameObject(name);root.transform.SetParent(parent,false);var group=root.AddComponent<LODGroup>();var lods=new LOD[3];
            for(int i=0;i<3;i++)
            {
                string path=Folder+"/Models/"+name+"_LOD"+i+".fbx";var imp=(ModelImporter)AssetImporter.GetAtPath(path);imp.materialImportMode=ModelImporterMaterialImportMode.None;imp.importAnimation=false;imp.SaveAndReimport();
                var child=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),root.transform);child.name="LOD"+i;
                var rr=child.GetComponentsInChildren<Renderer>();foreach(var r in rr){r.sharedMaterials=new[]{palette};r.gameObject.isStatic=true;}lods[i]=new LOD(i==0?.15f:i==1?.06f:.008f,rr);
            }
            group.SetLODs(lods);group.RecalculateBounds();PrefabUtility.SaveAsPrefabAsset(root,Folder+"/Prefabs/"+name+".prefab");root.transform.SetPositionAndRotation(position,Quaternion.Euler(0,180,0));
        }
        static void Tree(string path,Transform parent,Vector3 position,float height,float yaw)
        {
            var tree=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),parent);tree.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
            var rr=tree.GetComponentsInChildren<Renderer>();var b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);tree.transform.localScale*=height/b.size.y;
            b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);tree.transform.position+=Vector3.up*(-b.min.y);
            foreach(var c in tree.GetComponentsInChildren<Collider>())c.enabled=false;
        }
    }
}
#endif
