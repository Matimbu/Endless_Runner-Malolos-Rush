#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Extra Karatig jeepney skins (DON's photos, 26 Oct 2026): Pale Blue, Festive, Silver-Red.
    /// The original 05_Malolos_Karatig is untouched. Karatig_Skins*.fbx is the same mesh with the UVs of the roof, hood, bumper,
    /// side steps and side panel moved to their own texture cells, so each skin is only a texture + material swap.
    /// Prefabs are variants of 05_Malolos_Karatig_Incoming_Game_v01 with the meshes/materials replaced.
    /// Blender scripts: Town_Assets/RoadWorkObstacles_v01_claude_version/source.
    /// </summary>
    public static class KaratigSkinBuilder
    {
        const string Dir = "Assets/MalolosRush/Art/Vehicles/KaratigSkins_v01/";
        const string Src = "Assets/MalolosRush/Art/Vehicles/GamePrefabs/05_Malolos_Karatig_Incoming_Game_v01.prefab";
        static readonly string[] Skins = { "PaleBlue", "Festive", "SilverRed" };

        [MenuItem("Tools/Malolos Rush/Karatig Skins: Build")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            var log = new System.Text.StringBuilder();
            foreach (var f in new[] { "Karatig_Skins.fbx", "Karatig_Skins_LOD1.fbx", "Karatig_Skins_LOD2.fbx" })
                if (AssetImporter.GetAtPath(Dir + f) is ModelImporter mi)
                {
                    mi.materialImportMode = ModelImporterMaterialImportMode.None;
                    mi.importCameras = mi.importLights = mi.importAnimation = false;
                    mi.SaveAndReimport();
                }
            var meshes = new Mesh[3];
            string[] fbx = { "Karatig_Skins.fbx", "Karatig_Skins_LOD1.fbx", "Karatig_Skins_LOD2.fbx" };
            for (int i = 0; i < 3; i++)
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(Dir + fbx[i]))
                    if (o is UnityEngine.Mesh m) meshes[i] = m;

            // glass: reuse the original Karatig glass material
            var glass = AssetDatabase.LoadAssetAtPath<Material>("Assets/MalolosRush/Art/Vehicles/FleetMobile/Vehicles/05_Malolos_Karatig/Materials/05_Malolos_Karatig_Glass.mat");
            foreach (var skin in Skins)
            {
                string png = Dir + "Textures/Karatig_" + skin + "_BaseColor.png";
                if (AssetImporter.GetAtPath(png) is TextureImporter ti)
                {
                    ti.sRGBTexture = true; ti.mipmapEnabled = false; ti.filterMode = FilterMode.Point; ti.wrapMode = TextureWrapMode.Clamp;
                    ti.maxTextureSize = 256; ti.SaveAndReimport();
                }
                string matPath = Dir + "Karatig_" + skin + "_Body.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, matPath); }
                mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(png));
                mat.SetFloat("_Smoothness", .3f); mat.SetFloat("_Metallic", .05f);
                EditorUtility.SetDirty(mat);

                var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Src));
                inst.name = "05_Malolos_Karatig_Incoming_" + skin + "_Game_v01";
                foreach (var mf in inst.GetComponentsInChildren<MeshFilter>(true))
                {
                    int lod = mf.name.Contains("LOD2") ? 2 : mf.name.Contains("LOD1") ? 1 : 0;
                    if (meshes[lod] == null) { log.AppendLine("no mesh for " + mf.name); continue; }
                    mf.sharedMesh = meshes[lod];
                    var r = mf.GetComponent<MeshRenderer>();
                    var mats = r.sharedMaterials;
                    for (int k = 0; k < mats.Length; k++)
                        mats[k] = (mats[k] != null && mats[k].name.EndsWith("Glass")) ? (glass != null ? glass : mats[k]) : mat;
                    r.sharedMaterials = mats;
                    log.AppendLine(skin + ": " + mf.name + " -> LOD" + lod + " mats " + mats.Length);
                }
                PrefabUtility.SaveAsPrefabAsset(inst, "Assets/MalolosRush/Art/Vehicles/GamePrefabs/" + inst.name + ".prefab");
                Object.DestroyImmediate(inst);
            }
            AssetDatabase.SaveAssets();
            return log.ToString();
        }
    }
}
#endif
