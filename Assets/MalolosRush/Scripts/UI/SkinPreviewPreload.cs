using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Loads the high-definition outfit preview models in the background (starting when the ME page opens) so the first
/// tap in Runner Outfits is not a hitch. Released when the player leaves the ME/Outfits pages.</summary>
public static class SkinPreviewPreload
{
    sealed class Runner : MonoBehaviour { }
    static readonly List<Object> held = new List<Object>();
    static Runner runner;
    static Coroutine running;

    /// <summary>True once every HD preview model is loaded and its textures/shaders have been uploaded.</summary>
    public static bool Warm { get; private set; }
    static bool lowMemoryHooked;

    public static void Begin(IEnumerable<SkinDefinition> skins, bool urgent = false)
    {
        if (!Application.isPlaying || skins == null) return;
        if (!lowMemoryHooked) { lowMemoryHooked = true; Application.lowMemory += Release; }   // give the models back only if the device runs low on memory
        if (Warm && running == null) return;                                                  // already loaded and uploaded
        var paths = new List<string>();
        foreach (var s in skins) if (s != null && !string.IsNullOrEmpty(s.previewResourcePath) && !paths.Contains(s.previewResourcePath)) paths.Add(s.previewResourcePath);
        if (paths.Count == 0) { Warm = true; return; }
        if (runner == null)
        {
            var go = new GameObject("SkinPreviewPreload") { hideFlags = HideFlags.HideAndDontSave };
            Object.DontDestroyOnLoad(go);
            runner = go.AddComponent<Runner>();
        }
        if (running != null) runner.StopCoroutine(running);
        running = runner.StartCoroutine(Load(paths, urgent));
    }

    static IEnumerator Load(List<string> paths, bool urgent)
    {
        Warm = false;
        int settle = urgent ? 1 : 20, gap = urgent ? 1 : 10;
        foreach (var path in paths)
        {
            var request = Resources.LoadAsync<GameObject>(path);
            yield return request;
            if (request.asset == null) continue;
            if (!held.Contains(request.asset)) held.Add(request.asset);
            for (int i = 0; i < settle; i++) yield return null;          // let the page settle first
            WarmGpu((GameObject)request.asset);   // upload textures/meshes and compile shaders now, not on the first tap
            for (int i = 0; i < gap; i++) yield return null;
        }
        Warm = true;
        running = null;
    }

    // One tiny off-screen render per model, on a private layer far from everything else.
    static void WarmGpu(GameObject prefab)
    {
        const int layer = 31;
        var root = new GameObject("PreviewWarm") { hideFlags = HideFlags.HideAndDontSave };
        root.transform.position = new Vector3(-20000f, 0f, 0f);
        var inst = Object.Instantiate(prefab, root.transform, false);
        foreach (var mb in inst.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        var rt = new RenderTexture(32, 64, 16);
        var camGo = new GameObject("PreviewWarmCam", typeof(Camera)) { hideFlags = HideFlags.HideAndDontSave };
        camGo.transform.SetParent(root.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 1f, 4f);
        camGo.transform.LookAt(root.transform.position + Vector3.up);
        var cam = camGo.GetComponent<Camera>();
        cam.cullingMask = 1 << layer; cam.targetTexture = rt; cam.enabled = false; cam.farClipPlane = 30f;
        cam.Render();
        cam.targetTexture = null; rt.Release(); Object.Destroy(rt);
        Object.Destroy(root);
    }

    public static void Release()
    {
        if (runner != null && running != null) runner.StopCoroutine(running);
        running = null; Warm = false;
        if (held.Count == 0) return;
        held.Clear();
        Resources.UnloadUnusedAssets();
    }
}
