#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;

/// <summary>Editor-only check tool: plays a reel in Play mode and saves a frame at each given time (with captions,
/// letterbox and v2 effects) to Logs/ReelCapture/. Not part of player builds.</summary>
public sealed class HeritageReelCapture : MonoBehaviour
{
    public static string LastResult = "";

    public static void Run(HeritageReelDefinition reel, float[] times, string prefix, int width = 960, int height = 540)
    {
        var go = new GameObject("HeritageReelCapture");
        go.AddComponent<HeritageReelCapture>().StartCoroutine(Capture(go, reel, times, prefix, width, height));
    }

    /// <summary>Several reels one after another: (Resources path under HeritageReels/, times, prefix).</summary>
    public static void RunMany(string[] reels, float[][] times, string[] prefixes)
    {
        var go = new GameObject("HeritageReelCaptureBatch");
        go.AddComponent<HeritageReelCapture>().StartCoroutine(Batch(go, reels, times, prefixes));
    }

    static IEnumerator Batch(GameObject self, string[] reels, float[][] times, string[] prefixes)
    {
        for (int i = 0; i < reels.Length; i++)
        {
            var d = Resources.Load<HeritageReelDefinition>("HeritageReels/" + reels[i]);
            if (d == null) continue;
            var host = new GameObject("CaptureStep");
            yield return host.AddComponent<HeritageReelCapture>().StartCoroutine(Capture(host, d, times[i], prefixes[i], 960, 540));
        }
        LastResult = "batch done " + reels.Length;
        Destroy(self);
    }

    static IEnumerator Capture(GameObject self, HeritageReelDefinition reel, float[] times, string prefix, int w, int h)
    {
        LastResult = "running";
        var target = new RenderTexture(w, h, 24);
        HeritageReelPlayer.TestSize = new Vector2Int(w, h);
        HeritageReelPlayer.TestTarget = target;
        var p = HeritageReelPlayer.Play(reel);
        Directory.CreateDirectory("Logs/ReelCapture");
        if (p == null) { LastResult = "not playable"; yield break; }
        p.Paused = true;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        for (int i = 0; i < times.Length; i++)
        {
            p.Seek(times[i]);
            for (int f = 0; f < 3; f++) yield return new WaitForEndOfFrame();
            RenderTexture.active = target;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes($"Logs/ReelCapture/{prefix}_{i + 1:00}.png", tex.EncodeToPNG());
        }
        Destroy(tex);
        p.Close();
        HeritageReelPlayer.TestTarget = null; HeritageReelPlayer.TestSize = Vector2Int.zero;
        target.Release(); Destroy(target);
        LastResult = "done " + times.Length;
        Destroy(self);
    }
}
#endif
