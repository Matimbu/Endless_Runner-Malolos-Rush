#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Road-work obstacles (DON's "Modern Malolos Road Work Obstacles" sheet, 26 Oct 2026): road roller, barricade + cones,
    /// excavation pit, utility scaffolding (slide under) and DPWH signage. Models are built by the Blender scripts in
    /// Town_Assets/RoadWorkObstacles_v01_claude_version/source and share one painted palette + sign atlas.
    /// Builds the game prefabs only (tag/layer Obstacle, BoxCollider, visual as child). Nothing is added to a spawner or zone profile:
    /// DON places them, or says which zones should spawn them.
    /// </summary>
    public static class RoadWorkObstacleBuilder
    {
        const string Dir = "Assets/MalolosRush/Art/Obstacles/RoadWork_v01/";
        const string PrefabDir = "Assets/MalolosRush/Prefabs/Obstacles/Static/";

        enum Kind { Bounds, Pit, SlideUnder }
        struct Spec { public string key; public Kind kind; }

        static readonly Spec[] Specs =
        {
            new Spec { key = "OB_AsphaltRoller",      kind = Kind.Bounds },      // heavy: dodge only
            new Spec { key = "OB_RoadWorkBarrier",    kind = Kind.Bounds },      // low hurdle: jump
            new Spec { key = "OB_RoadExcavation",     kind = Kind.Pit },         // ground pit: jump
            new Spec { key = "OB_UtilityScaffolding", kind = Kind.SlideUnder },  // lowest face 1.2 m: slide under
            new Spec { key = "OB_DPWH_Signage",       kind = Kind.Bounds },      // tall: dodge
        };

        static string PrefabPath(string key) => $"{PrefabDir}Obs_{key}_Game.prefab";

        [MenuItem("Tools/Malolos Rush/Road Work Obstacles: Build")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            var log = new System.Text.StringBuilder();
            Directory.CreateDirectory(PrefabDir);
            string png = Dir + "RoadWork_BaseColor.png";
            if (AssetImporter.GetAtPath(png) is TextureImporter ti)
            {
                ti.sRGBTexture = true; ti.mipmapEnabled = false; ti.filterMode = FilterMode.Bilinear; ti.wrapMode = TextureWrapMode.Clamp;
                ti.maxTextureSize = 512; ti.SaveAndReimport();
            }
            string matPath = Dir + "M_RoadWork.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, matPath); }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(png));
            mat.SetFloat("_Smoothness", .2f); mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);

            foreach (var s in Specs)
            {
                string fbx = Dir + s.key + ".fbx";
                if (AssetImporter.GetAtPath(fbx) is ModelImporter mi)
                {
                    mi.materialImportMode = ModelImporterMaterialImportMode.None;
                    mi.importCameras = mi.importLights = mi.importAnimation = false;
                    mi.SaveAndReimport();
                }
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                if (model == null) { log.AppendLine("MISSING " + fbx); continue; }
                var root = new GameObject($"Obs_{s.key}_Game");
                root.tag = "Obstacle";
                root.layer = LayerMask.NameToLayer("Obstacle");
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                vis.name = "Visual";
                vis.transform.localPosition = Vector3.zero;
                // the exporter keeps the model's front (-Y in Blender) toward +Z; turn it to face the runner
                vis.transform.localRotation = Quaternion.Euler(0, 180, 0);
                foreach (var r in vis.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }

                var b = Bounds(vis.transform);
                var bc = root.AddComponent<BoxCollider>();
                switch (s.kind)
                {
                    case Kind.Pit:   // flat hazard: jumpable, capped at 0.85 m
                        bc.size = new Vector3(b.size.x * .96f, .85f, b.size.z * .96f); bc.center = new Vector3(b.center.x, .425f, b.center.z); break;
                    case Kind.SlideUnder:   // only the hazard bar and the top frame block: lowest face 1.2 m
                        float lo = 1.2f, hi = b.max.y;
                        // the gate's width is 2.2 m; the side signs stick out past it
                        bc.size = new Vector3(2.2f, hi - lo, b.size.z);
                        bc.center =new Vector3(b.center.x, (lo + hi) / 2f, b.center.z); break;
                    default:
                        bc.size = new Vector3(b.size.x * .96f, b.size.y, b.size.z * .96f); bc.center = new Vector3(b.center.x, b.size.y / 2f + b.min.y, b.center.z); break;
                }
                log.AppendLine($"{s.key}: visual {b.size:F2} centre {b.center:F2} min.y {b.min.y:F2}; box {bc.size:F2} at {bc.center:F2}");
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(s.key));
                Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();
            return log.ToString();
        }

        static Bounds Bounds(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
#endif
