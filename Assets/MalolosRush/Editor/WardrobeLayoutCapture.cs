using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Renders Runner Outfits to PNG at several device shapes and safe areas, without Play mode or touching saves.
/// Output goes to Library/WardrobeCaptures (Library is never committed).</summary>
public static class WardrobeLayoutCapture
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>width/height are real pixels, safeTop/safeBottom are pixels; draft = skin id to preview (null = equipped).</summary>
    public static string Capture(string file, int width, int height, int safeTop, int safeBottom, string draft, bool details = false)
    {
        var catalog = AssetDatabase.LoadAssetAtPath<SkinCatalog>(SkinCatalogValidation.CatalogPath);
        var cameraObject = new GameObject("WardrobeCaptureCamera") { hideFlags = HideFlags.HideAndDontSave };
        var canvasObject = new GameObject("WardrobeCaptureCanvas", typeof(Canvas), typeof(CanvasScaler)) { hideFlags = HideFlags.HideAndDontSave };
        var rt = new RenderTexture(width, height, 24) { hideFlags = HideFlags.HideAndDontSave };
        WardrobeScreen screen = null;
        try
        {
            var camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false; camera.targetTexture = rt; camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black; camera.cullingMask = 1 << 5;
            canvasObject.layer = 5;
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 10;
            Canvas.ForceUpdateCanvases();
            WardrobeScreen.PreviewSafe = new Vector2((float)safeTop / height, (float)safeBottom / height);
            screen = MenuScreen.Open<WardrobeScreen>(canvas, s => { s.Catalog = catalog; s.Skins = catalog.skins; });
            var type = typeof(WardrobeScreen);
            float scale = screen.transform.Find("Screen/Design").localScale.x;
            Set(typeof(MenuScreen), screen, "Top", safeTop / scale);
            Set(typeof(MenuScreen), screen, "Bottom", safeBottom / scale);
            if (!string.IsNullOrEmpty(draft)) Set(type, screen, "draftSkin", draft);
            Set(type, screen, "showDetails", details);
            type.GetMethod("ConfigureChrome", Any).Invoke(screen, null);
            type.GetMethod("Draw", Any).Invoke(screen, null);
            foreach (var group in screen.GetComponentsInChildren<CanvasGroup>(true)) group.alpha = 1f;
            foreach (var t in screen.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 5;
            Canvas.ForceUpdateCanvases();
            var preview = screen.GetComponentInChildren<ProfileCharacterPreview>(true);
            if (preview != null) preview.RenderPreview();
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
            WardrobeScreen.PreviewSafe = null;
            if (screen != null) Object.DestroyImmediate(screen.gameObject);
            Object.DestroyImmediate(canvasObject); Object.DestroyImmediate(cameraObject);
            rt.Release(); Object.DestroyImmediate(rt);
        }
    }

    /// <summary>Settings as a guest, or as a linked account (simulated in memory only, then restored), optionally with the sign-out popup.</summary>
    public static string CaptureSettings(string file, int width, int height, bool linked, bool popup)
    {
        const string UserKey = "OnlineUserId_v1", NameKey = "OnlineUsername_v1";
        string user = PlayerPrefs.GetString(UserKey, ""), name = PlayerPrefs.GetString(NameKey, "");
        var cameraObject = new GameObject("SettingsCaptureCamera") { hideFlags = HideFlags.HideAndDontSave };
        var canvasObject = new GameObject("SettingsCaptureCanvas", typeof(Canvas), typeof(CanvasScaler)) { hideFlags = HideFlags.HideAndDontSave };
        var rt = new RenderTexture(width, height, 24) { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            if (linked) { PlayerPrefs.SetString(UserKey, "capture"); PlayerPrefs.SetString(NameKey, "Owel"); }
            else PlayerPrefs.SetString(UserKey, "");
            var camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false; camera.targetTexture = rt; camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black; camera.cullingMask = 1 << 5;
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 10;
            Canvas.ForceUpdateCanvases();
            MenuScreen.Open<SettingsScreen>(canvas);
            if (popup) SignOutPopup.Show(canvas, "Owel", null);
            foreach (var group in canvasObject.GetComponentsInChildren<CanvasGroup>(true)) group.alpha = 1f;
            foreach (var t in canvasObject.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 5;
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
            PlayerPrefs.SetString(UserKey, user); PlayerPrefs.SetString(NameKey, name);
            if (user.Length == 0) PlayerPrefs.DeleteKey(UserKey);
            if (name.Length == 0) PlayerPrefs.DeleteKey(NameKey);
            Object.DestroyImmediate(canvasObject); Object.DestroyImmediate(cameraObject);
            rt.Release(); Object.DestroyImmediate(rt);
        }
    }

    static void Set(System.Type type, object target, string field, object value) => type.GetField(field, Any).SetValue(target, value);

    /// <summary>Marks the generated chrome PNGs as UI sprites.</summary>
    [MenuItem("Malolos Rush/UI Preview/Wardrobe/Fix Chrome Import", false, 24)]
    public static void FixImports()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/MalolosRush/UI/Resources/WardrobeChrome_v01", "Assets/MalolosRush/UI/Resources/SettingsConnect_v01" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }
}
