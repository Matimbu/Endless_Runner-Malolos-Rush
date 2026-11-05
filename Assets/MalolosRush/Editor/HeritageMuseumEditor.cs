using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>Imports the Museum art as UI sprites without any manual step.</summary>
public sealed class HeritageMuseumImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/HeritageMuseum_v01/") && !assetPath.Contains("/MainMenuButtons_v03/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        if (assetPath.Contains("/Featured/")) importer.maxTextureSize = 1024;   // shown about 480 px wide on a phone
        if (assetPath.Contains("/Grid/Outfit_")) importer.maxTextureSize = 512;   // shown about 310 px wide on a phone
    }
}

/// <summary>Renders the Museum to PNG at any device shape, without Play mode or touching saves. Output goes to Library/WardrobeCaptures.</summary>
public static class HeritageMuseumCapture
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>tab: 0 All, 1 Landmarks, 2 Culture, 3 Outfits. selected = catalog id (null keeps the default).</summary>
    public static string Capture(string file, int width, int height, int safeTop, int safeBottom, int tab, string selected = null)
    {
        var cameraObject = new GameObject("MuseumCaptureCamera") { hideFlags = HideFlags.HideAndDontSave };
        var canvasObject = new GameObject("MuseumCaptureCanvas", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler)) { hideFlags = HideFlags.HideAndDontSave };
        var rt = new RenderTexture(width, height, 24) { hideFlags = HideFlags.HideAndDontSave };
        HeritageReelsScreen screen = null;
        try
        {
            var camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false; camera.targetTexture = rt; camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black; camera.cullingMask = 1 << 5;
            canvasObject.layer = 5;
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 10;
            Canvas.ForceUpdateCanvases();
            HeritageReelsScreen.PreviewSafe = new Vector2((float)safeTop / height, (float)safeBottom / height);
            screen = MenuScreen.Open<HeritageReelsScreen>(canvas);
            var type = typeof(HeritageReelsScreen);
            float scale = screen.transform.Find("Screen/Design").localScale.x;
            typeof(MenuScreen).GetField("Top", Any).SetValue(screen, safeTop / scale);
            typeof(MenuScreen).GetField("Bottom", Any).SetValue(screen, safeBottom / scale);
            var tabField = type.GetField("tab", Any);
            tabField.SetValue(screen, System.Enum.ToObject(tabField.FieldType, tab));
            if (!string.IsNullOrEmpty(selected)) type.GetField("selectedId", Any).SetValue(screen, selected);
            type.GetMethod("ConfigureChrome", Any).Invoke(screen, null);
            type.GetMethod("Draw", Any).Invoke(screen, null);
            foreach (var group in screen.GetComponentsInChildren<CanvasGroup>(true)) group.alpha = 1f;
            foreach (var t in screen.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 5;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            var active = RenderTexture.active;
            RenderTexture.active = rt;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0); texture.Apply();
            RenderTexture.active = active;
            Directory.CreateDirectory("Library/WardrobeCaptures");
            string path = Path.GetFullPath("Library/WardrobeCaptures/" + file);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            return path;
        }
        finally
        {
            HeritageReelsScreen.PreviewSafe = null;
            if (screen != null) Object.DestroyImmediate(screen.gameObject);
            Object.DestroyImmediate(canvasObject); Object.DestroyImmediate(cameraObject);
            rt.Release(); Object.DestroyImmediate(rt);
        }
    }
}
