#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Flat "illusion" houses for the Old Malolos street (DON, 26 Oct): a transparent front-view picture of each real house on a
    /// single quad (2 triangles, unlit, alpha-cut), stood behind the gaps so the runner camera sees a building there.
    /// Pictures: Assets/MalolosRush/Art/Illusion/OldMalolos (rendered in Blender from the house models).
    /// Prefab local +Z faces the road, like the real houses.
    /// </summary>
    public static class OldMalolosFlatBuilder
    {
        public const string Dir = "Assets/MalolosRush/Art/Illusion/OldMalolos/";
        public const string PrefabDir = "Assets/MalolosRush/Prefabs/Illusion/";

        // key, width, height (metres of the house in the picture)
        public static readonly (string key, float w, float h)[] Flats =
        {
            ("Old2_HouseA", 10.83f, 8.45f), ("Old2_HouseA_Cream", 10.83f, 8.45f), ("Old2_HouseB", 13.68f, 9.45f),
            ("Old2_HouseB_Cream", 13.68f, 9.45f), ("Old2_HouseC", 15.02f, 10.2f), ("Old2_HouseD", 11.94f, 8.17f),
            ("Old_BahayNaBato", 15.0f, 9.3f), ("Old_StoneMansion", 13.0f, 9.4f), ("Old_ShopHouse", 11.9f, 9.0f),
        };

        public static string PrefabPath(string key) => $"{PrefabDir}Flat_{key}.prefab";

        [MenuItem("Tools/Malolos Rush/Old Malolos: Build Flat Houses")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            Directory.CreateDirectory(PrefabDir);
            int n = 0;
            foreach (var f in Flats)
            {
                string png = $"{Dir}Flat_{f.key}.png";
                if (AssetImporter.GetAtPath(png) is TextureImporter ti)
                {
                    ti.sRGBTexture = true; ti.alphaIsTransparency = true; ti.mipmapEnabled = true; ti.maxTextureSize = 512;
                    ti.wrapMode = TextureWrapMode.Clamp;
                    ti.SaveAndReimport();
                }
                string matPath = $"{Dir}M_Flat_{f.key}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(mat, matPath); }
                mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(png));
                mat.SetColor("_BaseColor", new Color(.93f, .93f, .96f, 1f));   // a touch dimmer: it stands further back
                mat.SetFloat("_AlphaClip", 1f); mat.SetFloat("_Cutoff", .5f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                EditorUtility.SetDirty(mat);

                var root = new GameObject("Flat_" + f.key);
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = "Picture";
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.transform.SetParent(root.transform, false);
                q.transform.localScale = new Vector3(f.w, f.h, 1f);
                q.transform.localPosition = new Vector3(0f, f.h / 2f, 0f);
                q.transform.localRotation = Quaternion.Euler(0, 180, 0);   // the picture faces local +Z
                var r = q.GetComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(f.key));
                Object.DestroyImmediate(root);
                n++;
            }
            AssetDatabase.SaveAssets();
            return $"Old Malolos flats: {n} prefabs\n";
        }
    }
}
#endif
