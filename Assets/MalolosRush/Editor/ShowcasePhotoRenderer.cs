#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 15 Nov 2026 (DON: the in-run showcase is PHOTOGRAPHY, not a reel). Renders each landmark's polaroid set from the open GamePlay scene into
/// PNG files that the in-game photo album shows: Assets/MalolosRush/UI/Resources/ShowcasePhotos/&lt;key&gt;_&lt;n&gt;.png.
/// Every shot is a level camera on a physical-camera shift lens (straight verticals, like an architecture photographer) at a real focal length.
/// Camera spots stand INSIDE the plazas: from the street the buildings sit behind fences, gates, poles and wires.
/// Menu: Tools > Malolos Rush > Showcase Photos > Render Barasoain.
/// </summary>
public static class ShowcasePhotoRenderer
{
    public struct Shot
    {
        public string label;             // polaroid label
        public Vector3 pos, lookAt;      // metres; the camera stays level (pitch 0) unless pitch is set
        public float focal, shiftY, pitch;
        public bool portrait;            // 2:3 tall frame
        public Shot(string label, Vector3 pos, Vector3 lookAt, float focal, float shiftY, float pitch = 0f, bool portrait = false)
        { this.label = label; this.pos = pos; this.lookAt = lookAt; this.focal = focal; this.shiftY = shiftY; this.pitch = pitch; this.portrait = portrait; }
    }

    public static readonly Shot[] Barasoain =
    {
        new Shot("The facade",        new Vector3(-566f, 1.5f, 664f), new Vector3(-566f, 12f, 694f), 24f, .28f),
        new Shot("From the plaza",    new Vector3(-548f, 1.2f, 666f), new Vector3(-570f, 12f, 694f), 24f, .24f),
        new Shot("The rose window",   new Vector3(-566f, 1.6f, 664f), new Vector3(-566f, 11f, 694f), 85f, .40f, -9f),
        new Shot("The convent arcade",new Vector3(-574f, 1.4f, 668f), new Vector3(-540f, 6f, 696f), 24f, .12f),
        new Shot("From above",        new Vector3(-566f, 70f, 628f),  new Vector3(-566f, 0f, 694f), 28f, 0f, 62f),
        new Shot("The bell tower",    new Vector3(-581f, 1.4f, 668f), new Vector3(-584f, 14f, 690f), 28f, .10f, -9f, true),
    };

    [MenuItem("Tools/Malolos Rush/Showcase Photos/Render Barasoain")]
    public static void RenderBarasoain() => Render("barasoain", Barasoain);

    public static void Render(string key, Shot[] shots)
    {
        string dir = "Assets/MalolosRush/UI/Resources/ShowcasePhotos";
        Directory.CreateDirectory(dir);
        var go = new GameObject("TEMP_ShowcasePhotoCam");
        var cam = go.AddComponent<Camera>();
        cam.usePhysicalProperties = true; cam.sensorSize = new Vector2(36f, 24f); cam.nearClipPlane = .3f; cam.farClipPlane = 1200f;
        cam.clearFlags = CameraClearFlags.Skybox;
        for (int i = 0; i < shots.Length; i++)
        {
            var s = shots[i];
            int w = s.portrait ? 800 : 1200, h = s.portrait ? 1200 : 800;
            // a portrait frame uses the same lens on a rotated sensor so the framing stays natural
            cam.sensorSize = s.portrait ? new Vector2(24f, 36f) : new Vector2(36f, 24f);
            cam.focalLength = s.focal; cam.lensShift = new Vector2(0f, s.shiftY);
            Vector3 flat = new Vector3(s.lookAt.x - s.pos.x, 0f, s.lookAt.z - s.pos.z);
            if (flat.sqrMagnitude < .01f) flat = Vector3.forward;
            go.transform.SetPositionAndRotation(s.pos, Quaternion.LookRotation(flat) * Quaternion.Euler(s.pitch, 0f, 0f));
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4;
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            string path = dir + "/" + key + "_" + (i + 1) + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        }
        Object.DestroyImmediate(go);
        AssetDatabase.Refresh();
        foreach (var p in Directory.GetFiles(dir, key + "_*.png"))
        {
            var imp = AssetImporter.GetAtPath(p.Replace('\\', '/')) as TextureImporter;
            if (imp == null) continue;
            imp.textureType = TextureImporterType.Sprite; imp.mipmapEnabled = false; imp.alphaIsTransparency = false;
            imp.maxTextureSize = 1024; imp.textureCompression = TextureImporterCompression.Compressed;
            imp.SaveAndReimport();
        }
        Debug.Log("[ShowcasePhotos] Rendered " + shots.Length + " photos for '" + key + "' into " + dir);
    }
}
#endif
