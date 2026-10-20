#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using System.IO;
using System.Linq;
public static class MalolosFleetMobileDoorSetup {
 [MenuItem("Tools/Malolos/Mobile Fleet/Create LOD Prefabs")]
 static void Build() {
  var shader=Shader.Find("Universal Render Pipeline/Lit");
  if(shader==null) { Debug.LogError("Install/enable URP before building fleet materials."); return; }
  string[] ids={"01_Silaya_EJeep","02_Kalaya_White","03_Kalaya_Blue","04_Golden_Grace_Coach","05_Malolos_Karatig","Tricycle_Green_SideDoor"};
  foreach(string id in ids) {
   var path=AssetDatabase.FindAssets(id+" t:Model", new[]{"Assets/MalolosRush/Art/Vehicles/FleetMobile/Vehicles"}).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p=>Path.GetFileName(p)==id+".fbx");
   if(path==null){Debug.LogWarning("Missing "+id+".fbx");continue;}
   var folder=Path.GetDirectoryName(path).Replace("\\","/");
   var output=folder+"/Prefabs";Directory.CreateDirectory(output);AssetDatabase.Refresh();
   var textures=new Texture2D[2];
   for(int j=0;j<2;j++){
    string tp=folder+"/Textures/"+id+(j==0?"_BaseColor.png":"_MetallicSmoothness.png");
    var ti=AssetImporter.GetAtPath(tp) as TextureImporter;
    if(ti==null)throw new System.Exception("Missing texture: "+tp);
    ti.sRGBTexture=j==0;ti.alphaSource=TextureImporterAlphaSource.FromInput;ti.alphaIsTransparency=false;
    ti.mipmapEnabled=false;ti.filterMode=FilterMode.Point;ti.wrapMode=TextureWrapMode.Clamp;
    ti.textureCompression=TextureImporterCompression.Uncompressed;ti.maxTextureSize=128;ti.SaveAndReimport();
    textures[j]=AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
   }
   var materials=new Material[2];
   for(int j=0;j<2;j++){
    string mp=folder+"/Materials/"+id+(j==0?"_Body.mat":"_Glass.mat");
    var m=AssetDatabase.LoadAssetAtPath<Material>(mp);
    if(m==null){m=new Material(shader);AssetDatabase.CreateAsset(m,mp);}
    m.shader=shader;m.SetTexture("_BaseMap",textures[0]);m.SetColor("_BaseColor",Color.white);
    m.SetTexture("_MetallicGlossMap",textures[1]);m.SetFloat("_Metallic",1);m.SetFloat("_Smoothness",1);
    m.SetFloat("_SmoothnessTextureChannel",0);m.EnableKeyword("_METALLICSPECGLOSSMAP");
    m.SetFloat("_Cull",0);m.enableInstancing=true;
    m.SetFloat("_Surface",j);m.SetFloat("_ZWrite",j==0?1:0);
    m.SetFloat("_SrcBlend",(float)(j==0?BlendMode.One:BlendMode.SrcAlpha));
    m.SetFloat("_DstBlend",(float)(j==0?BlendMode.Zero:BlendMode.OneMinusSrcAlpha));
    m.SetOverrideTag("RenderType",j==0?"Opaque":"Transparent");
    m.renderQueue=j==0?2000:3000;
    if(j==1)m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");else m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
    m.SetShaderPassEnabled("ShadowCaster",j==0);EditorUtility.SetDirty(m);materials[j]=m;
   }
   var root=new GameObject(id+"_Mobile");var group=root.AddComponent<LODGroup>();var lods=new LOD[3];
   Bounds bounds=new Bounds();bool first=true;
   for(int level=0;level<3;level++){
    string fp=folder+"/"+id+(level==0?"":"_LOD"+level)+".fbx";
    var mi=AssetImporter.GetAtPath(fp) as ModelImporter;
    if(mi==null)throw new System.Exception("Missing LOD: "+fp);
    mi.importCameras=false;mi.importLights=false;mi.importAnimation=false;mi.isReadable=false;mi.SaveAndReimport();
    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(fp);
    var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab);go.transform.SetParent(root.transform,false);go.name="LOD"+level;
    var renderers=go.GetComponentsInChildren<Renderer>();
    foreach(var r in renderers){
     r.sharedMaterials=r.sharedMaterials.Select(m=>materials[m!=null&&m.name.Contains("_Glass")?1:0]).ToArray();
     if(level==0){if(first){bounds=r.bounds;first=false;}else bounds.Encapsulate(r.bounds);}
    }
    lods[level]=new LOD(new float[]{.28f,.12f,.025f}[level],renderers);
   }
   group.SetLODs(lods);group.RecalculateBounds();
   var collider=root.AddComponent<BoxCollider>();collider.center=bounds.center;
   collider.size=new Vector3(bounds.size.x*.85f,bounds.size.y*.93f,bounds.size.z*.92f);
   PrefabUtility.SaveAsPrefabAsset(root,output+"/"+id+"_Mobile.prefab");Object.DestroyImmediate(root);
  }
  AssetDatabase.SaveAssets();Debug.Log("Fleet prefabs created. Tune LODs/colliders for your camera and profile on your lowest target Android device.");
 }
}
#endif

