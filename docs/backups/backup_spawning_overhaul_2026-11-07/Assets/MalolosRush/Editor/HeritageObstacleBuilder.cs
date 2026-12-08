#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Malolos Bayan heritage obstacles (DON's "Cultural and Traditional Artisan Obstacles" sheet, 26 Oct 2026): Pabalat display stand
    /// (jump), Singkaban arch (slide), bakeshop stall (dodge), fiesta marching band (blocks two lanes, left and right versions).
    /// Models: Town_Assets/RoadWorkObstacles_v01_claude_version/source/heritage_build.py. Game prefabs only; the Old Town zone profile
    /// is the only one that lists them (see Tools > Malolos Rush > Heritage Obstacles: Add To Old Town).
    /// </summary>
    public static class HeritageObstacleBuilder
    {
        const string Dir = "Assets/MalolosRush/Art/Obstacles/Heritage_v01/";
        const string PrefabDir = "Assets/MalolosRush/Prefabs/Obstacles/Static/";

        enum Kind { Bounds, SlideUnder }
        struct Spec { public string model, prefab, ownTexture; public Kind kind; public float offsetX, boxWidth; }

        static readonly Spec[] Specs =
        {
            new Spec { model = "OB_PabalatStand",  prefab = "OB_PabalatStand",         kind = Kind.Bounds },
            new Spec { model = "OB_PabalatStand2", prefab = "OB_PabalatStand_V2",      kind = Kind.Bounds },   // v2: bamboo A-frame with papel picado panels
            new Spec { model = "OB_SingkabanArch", prefab = "OB_SingkabanArch",        kind = Kind.SlideUnder, boxWidth = 2.4f },
            new Spec { model = "OB_BakeshopStall", prefab = "OB_BakeshopStall",        kind = Kind.Bounds },
            // the band spans two lanes: spawned in a side lane, shifted half a lane gap toward the middle (lane gap = 2.7 m)
            new Spec { model = "OB_MarchingBand2", prefab = "OB_MarchingBand_Left",    kind = Kind.Bounds, offsetX = +1.35f, ownTexture = "MarchingBand2_BaseColor" },
            new Spec { model = "OB_MarchingBand2", prefab = "OB_MarchingBand_Right",   kind = Kind.Bounds, offsetX = -1.35f, ownTexture = "MarchingBand2_BaseColor" },
            // second costume: white camisa, checkered pants, bigger sun flags
            new Spec { model = "OB_MarchingBand3", prefab = "OB_MarchingBandSun_Left",  kind = Kind.Bounds, offsetX = +1.35f, ownTexture = "MarchingBand3_BaseColor" },
            new Spec { model = "OB_MarchingBand3", prefab = "OB_MarchingBandSun_Right", kind = Kind.Bounds, offsetX = -1.35f, ownTexture = "MarchingBand3_BaseColor" },
        };

        public static string PrefabPath(string name) => $"{PrefabDir}Obs_{name}_Game.prefab";

        [MenuItem("Tools/Malolos Rush/Heritage Obstacles: Build Prefabs")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            var log = new System.Text.StringBuilder();
            string png = Dir + "Heritage_BaseColor.png";
            if (AssetImporter.GetAtPath(png) is TextureImporter ti)
            {
                ti.sRGBTexture = true; ti.mipmapEnabled = false; ti.filterMode = FilterMode.Bilinear; ti.wrapMode = TextureWrapMode.Clamp;
                ti.maxTextureSize = 512; ti.SaveAndReimport();
            }
            string matPath = Dir + "M_Heritage.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, matPath); }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(png));
            mat.SetFloat("_Smoothness", .2f); mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);

            // the Tripo marching band (Oct 2026, decimated to ~4.8k tris) has its own 1024 colour maps, one per costume
            var ownMats = new System.Collections.Generic.Dictionary<string, Material>();
            foreach (var sp in Specs)
            {
                if (sp.ownTexture == null || ownMats.ContainsKey(sp.ownTexture)) continue;
                string bandPng = Dir + sp.ownTexture + ".png";
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(bandPng) == null) continue;
                if (AssetImporter.GetAtPath(bandPng) is TextureImporter bti) { bti.sRGBTexture = true; bti.mipmapEnabled = true; bti.filterMode = FilterMode.Bilinear; bti.wrapMode = TextureWrapMode.Clamp; bti.maxTextureSize = 1024; bti.textureCompression = TextureImporterCompression.Compressed; bti.SaveAndReimport(); }
                string bm = Dir + "M_" + sp.ownTexture.Replace("_BaseColor", "") + ".mat";
                var bandMat = AssetDatabase.LoadAssetAtPath<Material>(bm);
                if (bandMat == null) { bandMat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(bandMat, bm); }
                bandMat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(bandPng));
                bandMat.SetFloat("_Smoothness", .15f); bandMat.SetFloat("_Metallic", 0f);
                EditorUtility.SetDirty(bandMat);
                ownMats[sp.ownTexture] = bandMat;
            }
            foreach (var s in Specs)
            {
                string fbx = Dir + s.model + ".fbx";
                if (AssetImporter.GetAtPath(fbx) is ModelImporter mi)
                {
                    mi.materialImportMode = ModelImporterMaterialImportMode.None;
                    mi.importCameras = mi.importLights = mi.importAnimation = false;
                    mi.SaveAndReimport();
                }
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                if (model == null) { log.AppendLine("MISSING " + fbx); continue; }
                var root = new GameObject($"Obs_{s.prefab}_Game");
                root.tag = "Obstacle";
                root.layer = LayerMask.NameToLayer("Obstacle");
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                vis.name = "Visual";
                vis.transform.localPosition = new Vector3(s.offsetX, 0f, 0f);
                // front toward the runner (the Tripo band came out of the exporter facing the other way, so it keeps 0)
                vis.transform.localRotation = s.ownTexture != null ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
                var useMat = (s.ownTexture != null && ownMats.ContainsKey(s.ownTexture)) ? ownMats[s.ownTexture] : mat;
                foreach (var r in vis.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = useMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }

                var rs = vis.GetComponentsInChildren<Renderer>();
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                var bc = root.AddComponent<BoxCollider>();
                if (s.kind == Kind.SlideUnder)
                {
                    float lo = 1.25f, hi = b.max.y;     // lowest face (lantern tassels) is above 1.25 m
                    bc.size = new Vector3(s.boxWidth, hi - lo, b.size.z); bc.center = new Vector3(b.center.x, (lo + hi) / 2f, b.center.z);
                }
                else
                {
                    bc.size = new Vector3(b.size.x * .92f, b.size.y, b.size.z * .96f); bc.center = new Vector3(b.center.x, b.min.y + b.size.y / 2f, b.center.z);
                }
                log.AppendLine($"{s.prefab}: visual {b.size:F2} centre {b.center:F2}; box {bc.size:F2} at {bc.center:F2}");
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(s.prefab));
                Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();
            return log.ToString();
        }
    }
}
#endif
