#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
namespace MalolosRush.EditorTools {
public static class BarasoainWestHouseBuilder {
const string Folder="Assets/MalolosRush/Art/Buildings/Rebranded/Barasoain_LeftHouse_v01";
[MenuItem("Tools/Malolos Rush/Barasoain/Add West House And Lane")]
public static void Install(){
var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/GamePlay.unity"||EditorApplication.isPlaying)throw new InvalidOperationException("Open GamePlay in edit mode");
var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();if(all.Any(t=>t.name=="Barasoain_LeftHouse_v01"))throw new InvalidOperationException("House already exists; preserve placement");
Directory.CreateDirectory("_Backups/BarasoainWestHouse_20261031");EditorSceneManager.SaveScene(scene,"_Backups/BarasoainWestHouse_20261031/Before_"+DateTime.UtcNow.Ticks+".unity",true);
var importer=(TextureImporter)AssetImporter.GetAtPath(Folder+"/Textures/House_Palette.png");importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="M_Barasoain_House_Palette"};mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Textures/House_Palette.png"));mat.SetFloat("_Smoothness",.1f);AssetDatabase.CreateAsset(mat,Folder+"/M_Barasoain_House_Palette.mat");
var root=new GameObject("Barasoain_LeftHouse_v01");Undo.RegisterCreatedObjectUndo(root,"Add requested balcony house");root.transform.SetParent(all.First(t=>t.name=="_Environment"),false);var group=root.AddComponent<LODGroup>();var lods=new LOD[3];
for(int i=0;i<3;i++){string path=Folder+"/Models/Barasoain_Balcony_House_LOD"+i+".fbx";var imp=(ModelImporter)AssetImporter.GetAtPath(path);imp.materialImportMode=ModelImporterMaterialImportMode.None;imp.importAnimation=false;imp.SaveAndReimport();var child=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),root.transform);child.name="LOD"+i;var rr=child.GetComponentsInChildren<Renderer>();foreach(var r in rr){r.sharedMaterials=new[]{mat};r.gameObject.isStatic=true;}lods[i]=new LOD(i==0?.2f:i==1?.07f:.008f,rr);}
group.SetLODs(lods);group.RecalculateBounds();Directory.CreateDirectory(Folder+"/Prefabs");AssetDatabase.Refresh();PrefabUtility.SaveAsPrefabAsset(root,Folder+"/Prefabs/Barasoain_LeftHouse_v01.prefab");root.transform.SetPositionAndRotation(new Vector3(-620,0,666.9f),Quaternion.Euler(0,180,0));
var road=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).First(t=>t.name=="Barasoain_WestRoad_v01");var asphalt=AssetDatabase.LoadAssetAtPath<Material>("Assets/MalolosRush/Art/RoadKit/PaseoChurchJunction_v01/Asphalt.mat");var asphaltMesh=AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>("Assets/MalolosRush/Art/RoadKit/PaseoChurchJunction_v01/MatchedSurface_0.asset");
Surface("West_Lane_Asphalt",road,new Vector3(-607.2f,.015f,670.5f),new Vector3(6.4f,.09f,30),asphaltMesh,asphalt);
var retained=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).First(t=>t.name=="Retained_Sidewalk_Edge_0");var walkMesh=retained.GetComponent<MeshFilter>().sharedMesh;var walkMat=retained.GetComponent<Renderer>().sharedMaterial;
foreach(float x in new[]{-611.05f,-603.35f})Surface("West_Lane_Sidewalk",road,new Vector3(x,.085f,670.5f),new Vector3(1.3f,.17f,30),walkMesh,walkMat);
AssetDatabase.SaveAssets();Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Selection.activeGameObject=root;Debug.Log("Added house west of new lane, with side sidewalks. Church and pole transforms preserved.");}
static void Surface(string name,Transform parent,Vector3 p,Vector3 scale,UnityEngine.Mesh mesh,Material mat){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.position=p;g.transform.localScale=scale;g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<Renderer>().sharedMaterial=mat;}
}}
#endif
