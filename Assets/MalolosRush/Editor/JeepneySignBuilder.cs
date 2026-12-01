using UnityEditor;
using UnityEngine;

/// <summary>1 Dec 2026 (Claude Code; DON: "use the jeepney font on the jeepney signboards"): a route board ("karatula") sits at the
/// top of each jeepney's windshield (front only) - MALOLOS - CROSSING, HAGONOY, CALUMPIT ... in the Jeepney Brush font. The lettering is
/// baked into PNGs (Art/Vehicles/JeepneySigns/Textures, made from UI/Fonts/JeepneyBrush.ttf), shown on plain quads with a lit cutout
/// material, so the boards bend with the world like the rest of the jeep (PooledObject swaps the materials on activation).
/// Roof edges were measured from side renders (the meshes are not readable). Re-running replaces the boards.</summary>
static class JeepneySignBuilder
{
    const string Prefabs = "Assets/MalolosRush/Art/Vehicles/GamePrefabs/";
    const string Root = "Assets/MalolosRush/Art/Vehicles/JeepneySigns/";
    // 1 Dec (DON: "not above the roof and not behind - just right above the windshield, front only"): one board at the top of the
    // windshield, its top edge under the roof lip. Measured from orthographic front/side renders (200 px per metre).
    // prefab, route, board centre y, board z (just in front of the glass), board width
    static readonly (string prefab, string route, float cy, float z, float width)[] Jeeps =
    {
        ("05_Malolos_Karatig_Incoming_Game_v01", "CROSSING", 1.92f, 1.0f, 1.28f),
        ("05_Malolos_Karatig_Incoming_BlueSilver_Game_v01", "HAGONOY", 1.92f, 1.0f, 1.28f),
        ("05_Malolos_Karatig_Incoming_Festive_Game_v01", "CALUMPIT", 1.92f, 1.0f, 1.28f),
        ("05_Malolos_Karatig_Incoming_PaleBlue_Game_v01", "PAOMBONG", 1.92f, 1.0f, 1.28f),
        ("05_Malolos_Karatig_Incoming_SilverRed_Game_v01", "BULAKAN", 1.92f, 1.0f, 1.28f),
        ("05_Malolos_Karatig_Incoming_WhiteBlue_Game_v01", "GUIGUINTO", 1.92f, 1.0f, 1.28f),
        ("12_Blue_Roof_Jeepney_Game", "PULILAN", 1.72f, 2.0f, 1.31f),
    };

    [MenuItem("Tools/Malolos Rush/Jeepney Signs: Build")]
    public static void Build()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        foreach (var j in Jeeps)
        {
            string texPath = Root + "Textures/JeepSign_" + j.route + ".png";
            var ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (ti != null) { ti.alphaIsTransparency = true; ti.mipmapEnabled = true; ti.maxTextureSize = 512; ti.textureCompression = TextureImporterCompression.Compressed; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport(); }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null) { Debug.LogError("[JeepSign] missing " + texPath); continue; }
            string matPath = Root + "Materials/JeepSign_" + j.route + ".mat";
            System.IO.Directory.CreateDirectory(Root + "Materials");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, matPath); }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", tex); mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_AlphaClip", 1f); mat.SetFloat("_Cutoff", .5f); mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetFloat("_Smoothness", .2f); mat.SetFloat("_Metallic", 0f); mat.SetFloat("_Cull", 2f);   // one-sided: the board on the far end never shows through mirrored
            mat.enableInstancing = true; EditorUtility.SetDirty(mat);

            string path = Prefabs + j.prefab + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                for (int i = root.transform.childCount - 1; i >= 0; i--) if (root.transform.GetChild(i).name.StartsWith("RouteSign")) Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
                float h = j.width * 224f / 1024f;
                Board(root.transform, "RouteSign_Front", quad, mat, new Vector3(0f, j.cy, j.z), 180f, j.width, h);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log("[JeepSign] " + j.prefab + " -> MALOLOS - " + j.route);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets();
    }

    static void Board(Transform parent, string name, Mesh quad, Material mat, Vector3 pos, float yaw, float w, float h)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f); go.transform.localScale = new Vector3(w, h, 1f);
        go.AddComponent<MeshFilter>().sharedMesh = quad;
        var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = true;
    }
}
