#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Turns the exported Lucero St market kit (Blender: Town_Assets/LuceroMarket_v01_claude_version) into prefabs,
    /// the same way as the rest of the Rounded Style 03 kit: root -> Visual (LODGroup) -> LOD0/LOD1/LOD2, one URP Lit
    /// material per piece using its palette atlas (BaseColor, MetallicSmoothness, Emission).
    /// Copy each piece's Models/*.fbx and Textures/*.png under Art/RoadKit/Market/&lt;Piece&gt;/ first. The flyover
    /// worksite kit (Art/Construction/FlyoverWorksite_v05) is installed the same way.
    /// Menu: Tools/Malolos Rush/Install Market Kit.
    /// </summary>
    public static class MarketKitInstaller
    {
        public const string Root = "Assets/MalolosRush/Art/RoadKit/Market/";

        [MenuItem("Tools/Malolos Rush/Install Market Kit")]
        public static void Install() => InstallFrom(Root);

        [MenuItem("Tools/Malolos Rush/Install Worksite Kit")]
        public static void InstallWorksite() => InstallFrom(WorksiteDresser.Root);

        /// <summary>Every piece folder under root (Models/*.fbx + Textures/*.png) becomes Materials + Prefabs.</summary>
        public static void InstallFrom(string Root, params string[] only)
        {
            foreach (var dir in Directory.GetDirectories(Root))
            {
                string key = Path.GetFileName(dir);
                if (only.Length > 0 && System.Array.IndexOf(only, key) < 0) continue;   // just the named pieces
                string models = $"{Root}{key}/Models/", tex = $"{Root}{key}/Textures/";
                if (!File.Exists(models + key + ".fbx")) continue;
                for (int lod = 0; lod < 3; lod++)
                {
                    string path = models + key + (lod == 0 ? "" : $"_LOD{lod}") + ".fbx";
                    if (AssetImporter.GetAtPath(path) is ModelImporter mi)
                    {
                        mi.materialImportMode = ModelImporterMaterialImportMode.None;
                        mi.importCameras = mi.importLights = mi.importAnimation = false;
                        mi.SaveAndReimport();
                    }
                }
                foreach (var t in new[] { "BaseColor", "Emission", "MetallicSmoothness" })
                    if (AssetImporter.GetAtPath($"{tex}{key}_{t}.png") is TextureImporter ti)
                    {
                        ti.sRGBTexture = t != "MetallicSmoothness";
                        ti.filterMode = FilterMode.Point;                  // palette atlas: no colour bleeding
                        ti.mipmapEnabled = false;
                        ti.SaveAndReimport();
                    }

                Directory.CreateDirectory($"{Root}{key}/Materials");
                string matPath = $"{Root}{key}/Materials/M_{key}_Rounded.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, matPath); }
                mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{tex}{key}_BaseColor.png"));
                mat.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{tex}{key}_MetallicSmoothness.png"));
                mat.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{tex}{key}_Emission.png"));
                mat.SetColor("_EmissionColor", Color.white);
                mat.SetFloat("_Smoothness", 1f);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                EditorUtility.SetDirty(mat);

                var root = new GameObject(key);
                var visual = new GameObject("Visual");
                visual.transform.SetParent(root.transform, false);
                var lods = new LOD[3];
                // signs must be readable from the approach, so they keep full detail until tiny (user, 19 Oct)
                bool sign = key == "Con_ProjectBillboard" || key == "Con_ArrowBoard" || key == "Con_TarpBoard" || key == "NSCR_DetourSign" || key == "NSCR_Gantry";
                float[] heights = sign ? new[] { .04f, .015f, .003f } : new[] { .55f, .25f, .02f };
                for (int lod = 0; lod < 3; lod++)
                {
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(models + key + (lod == 0 ? "" : $"_LOD{lod}") + ".fbx");
                    var mf = model.GetComponentInChildren<MeshFilter>();
                    var go = new GameObject($"LOD{lod}");
                    go.transform.SetParent(visual.transform, false);
                    go.transform.localRotation = mf.transform.localRotation;   // the FBX node's axis turn (-90 X)
                    go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = mat;
                    lods[lod] = new LOD(heights[lod], new Renderer[] { mr });
                }
                var group = visual.AddComponent<LODGroup>();
                group.SetLODs(lods);
                group.RecalculateBounds();
                Directory.CreateDirectory($"{Root}{key}/Prefabs");
                PrefabUtility.SaveAsPrefabAsset(root, $"{Root}{key}/Prefabs/{key}.prefab");
                Object.DestroyImmediate(root);
                Debug.Log($"Market kit: {key} installed");
            }
            AssetDatabase.SaveAssets();
        }
    }
}
#endif
