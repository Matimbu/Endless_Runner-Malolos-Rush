using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Editor-only: renders the runtime loading screen to PNGs for layout checks (no scene changes).</summary>
public static class LoadingScreenCapture
{
    [MenuItem("Malolos/UI Preview/Capture Loading Screens")]
    public static void CaptureAll()
    {
        Directory.CreateDirectory("Library/WardrobeCaptures");
        foreach (var (w, h) in new[] { (1080, 1920), (1080, 2160), (1080, 2400), (1536, 2048) })
            for (int variant = 0; variant < 2; variant++)
                Capture(w, h, variant, $"Library/WardrobeCaptures/loading_{w}x{h}_{(variant == 0 ? "student" : "heritage")}.png");
    }

    public static void Capture(int W, int H, int variant, string path)
    {
        var go = new GameObject("TmpLoaderCapture") { hideFlags = HideFlags.DontSave };
        var camGo = new GameObject("TmpLoaderCam") { hideFlags = HideFlags.DontSave };
        var rt = new RenderTexture(W, H, 24);
        try
        {
            var sl = go.AddComponent<SceneLoader>();
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            typeof(SceneLoader).GetField("startupVariant", flags).SetValue(sl, variant);
            typeof(SceneLoader).GetField("startupArtwork", flags).SetValue(sl, true);
            typeof(SceneLoader).GetField("captureAspectOverride", BindingFlags.NonPublic | BindingFlags.Static)?.SetValue(null, (float)H / W);
            typeof(SceneLoader).GetMethod("ShowOverlay", flags).Invoke(sl, null);
            typeof(SceneLoader).GetField("captureAspectOverride", BindingFlags.NonPublic | BindingFlags.Static)?.SetValue(null, 0f);

            var canvas = go.GetComponentInChildren<Canvas>();
            var cam = camGo.AddComponent<Camera>();
            cam.targetTexture = rt; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.magenta;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 5;
            var safe = go.GetComponentInChildren<LoadingArtworkSafeArea>();
            safe.enabled = false;
            var sr = (RectTransform)safe.transform;
            sr.anchorMin = Vector2.zero; sr.anchorMax = Vector2.one; sr.offsetMin = sr.offsetMax = Vector2.zero;
            var bar = go.GetComponentInChildren<MRLoadingBarView>();
            for (int i = 0; i < 4; i++)
            {
                Canvas.ForceUpdateCanvases();
                foreach (var f in go.GetComponentsInChildren<AspectRatioFitter>()) { f.enabled = false; f.enabled = true; }
                bar.SetProgress(.45f);
            }
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Debug.Log("[LoadingScreenCapture] " + path);
        }
        finally
        {
            Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); rt.Release(); Object.DestroyImmediate(rt);
        }
    }
}
