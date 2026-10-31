using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Renders one front-facing display photo (DP) per outfit into Resources/MenuRefresh_v01/DP/ so the ME page can show the equipped
/// outfit as a plain image. Re-run after adding or changing a skin. Existing files are replaced (they are generated).
/// </summary>
public static class ProfilePhotoGenerator
{
    const string Folder = "Assets/MalolosRush/UI/Resources/MenuRefresh_v01/DP";

    [MenuItem("Tools/Malolos Rush/Generate Profile Photos")]
    static void Menu() { Debug.Log("Profile photos: " + Generate()); }

    public static string Generate()
    {
        var cat = AssetDatabase.LoadAssetAtPath<SkinCatalog>("Assets/MalolosRush/Data/Skins/SkinCatalog.asset");
        if (cat == null) return "no SkinCatalog";
        Directory.CreateDirectory(Folder);
        int made = 0, skipped = 0;
        foreach (var skin in cat.skins)
        {
            if (skin == null || skin.visualPrefab == null) { skipped++; continue; }
            if (Render(skin, cat, false)) made++;
            if (HeadwearSelection.Supports(skin.skinId) && Render(skin, cat, true)) made++;
        }
        ProfileCharacterPreview.ReleaseSharedTexture();
        AssetDatabase.Refresh();
        return $"rendered {made} photo(s), skipped {skipped} skin(s) without a model";
    }

    static bool Render(SkinDefinition skin, SkinCatalog cat, bool flowers)
    {
        var go = new GameObject("DPRender", typeof(RectTransform), typeof(RawImage));
        try
        {
            ((RectTransform)go.transform).sizeDelta = new Vector2(940, 1000);   // same shape as the ME photo window
            var pv = go.AddComponent<ProfileCharacterPreview>();
            pv.CloseUp = true;
            pv.Initialize(skin, cat, flowers, 20f);
            pv.RenderPreview();
            var rt = (RenderTexture)go.GetComponent<RawImage>().texture;
            if (rt == null) return false;
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply(); RenderTexture.active = prev;
            string path = $"{Folder}/DP_{skin.skinId}{(flowers ? "_Flowers" : "")}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            pv.DisposePreview();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.maxTextureSize = 1024;
            ti.SaveAndReimport();
            return true;
        }
        finally { Object.DestroyImmediate(go); }
    }
}
