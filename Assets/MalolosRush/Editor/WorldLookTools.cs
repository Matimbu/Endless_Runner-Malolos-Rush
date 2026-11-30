using UnityEditor;
using UnityEngine;

/// <summary>30 Nov 2026 (Claude Code): World Look sky material builder and the ON/OFF switch (see Scripts/WorldLook.cs).</summary>
static class WorldLookTools
{
    const string Tex = "Assets/MalolosRush/Art/WorldLook_v01/Textures/WL_Sky.png";
    const string Mat = "Assets/MalolosRush/Art/WorldLook_v01/Resources/WorldLook/WL_Sky.mat";

    [MenuItem("Tools/Malolos Rush/World Look: Build Sky")]
    public static void BuildSky()
    {
        var imp = AssetImporter.GetAtPath(Tex) as TextureImporter;
        if (imp == null) { Debug.LogError("[WorldLook] missing " + Tex); return; }
        imp.textureType = TextureImporterType.Default; imp.mipmapEnabled = false; imp.wrapModeU = TextureWrapMode.Repeat; imp.wrapModeV = TextureWrapMode.Clamp;
        imp.maxTextureSize = 4096; imp.textureCompression = TextureImporterCompression.Compressed; imp.sRGBTexture = true;
        imp.SaveAndReimport();
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Mat);
        if (mat == null) { mat = new Material(Shader.Find("Skybox/Panoramic")); AssetDatabase.CreateAsset(mat, Mat); }
        mat.shader = Shader.Find("Skybox/Panoramic");
        mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Tex));
        mat.SetFloat("_Mapping", 1f); mat.SetFloat("_ImageType", 0f); mat.SetFloat("_Exposure", 1f); mat.SetFloat("_Rotation", 0f);
        mat.SetColor("_Tint", new Color(.5f, .5f, .5f, .5f));
        EditorUtility.SetDirty(mat); AssetDatabase.SaveAssets();
        Debug.Log("[WorldLook] sky material ready");
    }

    [MenuItem("Tools/Malolos Rush/World Look: Toggle")]
    public static void Toggle()
    {
        bool on = !WorldLook.Enabled;
        PlayerPrefs.SetInt(WorldLook.PrefKey, on ? 1 : 0); PlayerPrefs.Save();
        Debug.Log("[WorldLook] " + (on ? "ON (new sky and light)" : "OFF (old look)") + " - applies on the next Play");
    }
}
