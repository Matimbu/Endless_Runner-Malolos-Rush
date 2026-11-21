using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 21 Nov 2026: builds the Baha (flood) water material: Resources/Baha/M_BahaWater.mat on the MalolosRush/BentLit shader (so the flood
/// curves with the world and the variant is kept in builds) with a tiling ripple normal map, murky brown like a real Malolos baha.
/// Re-running keeps the asset GUIDs.
/// </summary>
public static class BahaBuilder
{
    const string Dir = "Assets/MalolosRush/Resources/Baha";
    const string TexPath = Dir + "/T_BahaRipple.png";
    const string MatPath = Dir + "/M_BahaWater.mat";

    [MenuItem("Malolos Rush/Gameplay/Build Baha Water")]
    public static void Build()
    {
        Directory.CreateDirectory(Dir);
        // a tiling height field (integer frequencies wrap seamlessly), turned into a normal map
        const int n = 256;
        var h = new float[n * n];
        var waves = new[] { (3, 1, .5f, .3f), (-2, 4, .35f, 1.7f), (5, -3, .22f, 2.9f), (7, 6, .14f, .8f), (-9, 4, .1f, 4.1f), (11, -10, .07f, 5.3f), (1, -7, .18f, 3.3f) };
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float u = (float)x / n, v = (float)y / n, s = 0f;
            foreach (var w in waves) s += w.Item3 * Mathf.Sin(2f * Mathf.PI * (w.Item1 * u + w.Item2 * v) + w.Item4);
            h[y * n + x] = s;
        }
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        var px = new Color[n * n];
        const float strength = 2.2f;
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float dx = h[y * n + (x + 1) % n] - h[y * n + (x + n - 1) % n];
            float dy = h[((y + 1) % n) * n + x] - h[((y + n - 1) % n) * n + x];
            var nrm = new Vector3(-dx * strength, -dy * strength, 1f).normalized;
            px[y * n + x] = new Color(nrm.x * .5f + .5f, nrm.y * .5f + .5f, nrm.z * .5f + .5f, 1f);
        }
        tex.SetPixels(px); tex.Apply();
        File.WriteAllBytes(TexPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(TexPath, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(TexPath);
        imp.textureType = TextureImporterType.NormalMap; imp.wrapMode = TextureWrapMode.Repeat; imp.mipmapEnabled = true; imp.maxTextureSize = 256;
        imp.SaveAndReimport();
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);

        var shader = Shader.Find("MalolosRush/BentLit");
        if (shader == null) { Debug.LogError("[Baha] MalolosRush/BentLit shader not found"); return; }
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        bool fresh = mat == null;
        if (fresh) mat = new Material(shader);
        mat.shader = shader;
        mat.SetColor("_BaseColor", new Color(.40f, .33f, .22f, 1f));   // chocolate-brown flood water
        mat.SetFloat("_Smoothness", .9f);
        mat.SetFloat("_Metallic", 0f);
        mat.SetTexture("_BumpMap", normal);
        mat.SetFloat("_BumpScale", .55f);
        mat.EnableKeyword("_NORMALMAP");
        mat.SetFloat("_Surface", 0f);
        mat.renderQueue = -1;
        if (fresh) AssetDatabase.CreateAsset(mat, MatPath);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        Debug.Log("[Baha] water material built: " + MatPath);
    }
}
