using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public sealed class MuseumStampImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/MuseumStamps_v01/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
    }
}

/// <summary>Reproducible ledger previews, without entering Play mode or changing saves.</summary>
public static class LedgerLayoutCapture
{
    public static int ImportStampIcons()
    {
        int count = 0;
        AssetDatabase.Refresh();
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/MalolosRush/UI/Resources/MuseumStamps_v01" }))
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport(); count++;
        }
        return count;
    }

    public static string Capture(string file, int width, int height, int tab)
    {
        var cameraGo = new GameObject("LedgerPreviewCamera") { hideFlags = HideFlags.HideAndDontSave };
        var canvasGo = new GameObject("LedgerPreviewCanvas", typeof(Canvas)) { hideFlags = HideFlags.HideAndDontSave };
        var rt = new RenderTexture(width, height, 24);
        try
        {
            var camera = cameraGo.AddComponent<Camera>(); camera.enabled = false;
            camera.targetTexture = rt; camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black; camera.cullingMask = 1 << 5;
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 10;
            Canvas.ForceUpdateCanvases();
            var screen = MenuScreen.Open<LedgerScreen>(canvas, s => s.ShowMuseumPass = true);
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(LedgerScreen).GetField("ledgerTab", flags).SetValue(screen, tab);
            typeof(LedgerScreen).GetMethod("BuildMuseumLedger", flags).Invoke(screen, null);
            foreach (var group in screen.GetComponentsInChildren<CanvasGroup>(true)) group.alpha = 1;
            foreach (var tr in canvasGo.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = 5;
            Canvas.ForceUpdateCanvases(); camera.Render();
            var previous = RenderTexture.active;
            Texture2D tex = null;
            try
            {
                RenderTexture.active = rt;
                tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0); tex.Apply();
                Directory.CreateDirectory("Library/LedgerCaptures");
                string path = Path.GetFullPath("Library/LedgerCaptures/" + file);
                File.WriteAllBytes(path, tex.EncodeToPNG()); return path;
            }
            finally { RenderTexture.active = previous; if (tex != null) Object.DestroyImmediate(tex); }
        }
        finally
        {
            Object.DestroyImmediate(canvasGo); Object.DestroyImmediate(cameraGo);
            rt.Release(); Object.DestroyImmediate(rt);
        }
    }
}
