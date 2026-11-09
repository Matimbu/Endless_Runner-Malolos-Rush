using Unity.Profiling;
using UnityEngine;

/// <summary>Shows FPS, frame time and the worst recent frame at the top of the screen while Developer Mode (AdminMode.UnlockAll) is on,
/// so frame-rate screenshots can be shared. Nothing is drawn or saved when it is off.</summary>
public sealed class DevFpsOverlay : MonoBehaviour
{
    const float Window = .5f, WorstSpan = 3f;
    float timer, frames, worstNow, worstShown, worstTimer, fps, ms, nextCheck;
    bool visible;
    GUIStyle style;
    Texture2D back;
    // 9 Nov: where the frame time goes (CPU vs GPU) and how much is drawn; also logged to logcat every 5 s as "[Perf]".
    ProfilerRecorder drawCalls, setPass, triangles, vertices;
    readonly FrameTiming[] timings = new FrameTiming[1];
    double cpuMs, gpuMs, mainMs, renderMs;
    float nextPerfLog;
    void OnEnable()
    {
        drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
        setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
        triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
        vertices = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Vertices Count");
    }
    void OnDisable() { drawCalls.Dispose(); setPass.Dispose(); triangles.Dispose(); vertices.Dispose(); }
    string PerfLine() =>
        "CPU " + cpuMs.ToString("0.0") + " (main " + mainMs.ToString("0.0") + " render " + renderMs.ToString("0.0") + ")  GPU " + gpuMs.ToString("0.0") + " ms   DC " + drawCalls.LastValue
        + "  SP " + setPass.LastValue + "  tri " + (triangles.LastValue / 1000) + "k  vert " + (vertices.LastValue / 1000) + "k";

    const string HiddenKey = "DevHudHidden";
    /// <summary>Developer Mode's switch for the FPS counter and the bottom DEV status bar (saved).</summary>
    public static bool Hidden
    {
        get => PlayerPrefs.GetInt(HiddenKey, 0) == 1;
        set { PlayerPrefs.SetInt(HiddenKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        var go = new GameObject("DevFpsOverlay") { hideFlags = HideFlags.HideInHierarchy };
        DontDestroyOnLoad(go); go.AddComponent<DevFpsOverlay>();
    }

    void Update()
    {
        if (Time.unscaledTime >= nextCheck) { nextCheck = Time.unscaledTime + .5f; visible = AdminMode.UnlockAll && !Hidden; }
        if (!visible) return;
        float dt = Time.unscaledDeltaTime;
        timer += dt; frames++; worstNow = Mathf.Max(worstNow, dt); worstTimer += dt;
        if (timer >= Window) { fps = frames / timer; ms = timer / frames * 1000f; timer = 0; frames = 0; }
        if (worstTimer >= WorstSpan) { worstShown = worstNow; worstNow = 0; worstTimer = 0; }
        FrameTimingManager.CaptureFrameTimings();
        if (FrameTimingManager.GetLatestTimings(1, timings) > 0) { cpuMs = timings[0].cpuFrameTime; gpuMs = timings[0].gpuFrameTime; mainMs = timings[0].cpuMainThreadFrameTime; renderMs = timings[0].cpuRenderThreadFrameTime; }
        if (Time.unscaledTime >= nextPerfLog) { nextPerfLog = Time.unscaledTime + 5f; Debug.Log("[Perf] FPS " + fps.ToString("0.0") + " " + ms.ToString("0.0") + "ms worst " + (worstShown * 1000f).ToString("0") + " | " + PerfLine() + " | quality " + GraphicsQuality.Level); }
    }

    void OnGUI()
    {
        if (!visible) return;
        if (style == null)
        {
            back = new Texture2D(1, 1); back.SetPixel(0, 0, new Color(0, 0, 0, .6f)); back.Apply();
            style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            style.normal.textColor = Color.white; style.normal.background = back;
        }
        style.fontSize = Mathf.Max(14, Screen.height / 55);
        float w = Screen.width * .72f, h = style.fontSize * 1.9f;
        string worst = Mathf.Max(worstShown, worstNow) * 1000f > 0 ? "  worst " + (Mathf.Max(worstShown, worstNow) * 1000f).ToString("0") + " ms" : "";
        // Just under the phone's status bar / notch area, clear of the HUD's top row.
        GUI.Label(new Rect((Screen.width - w) / 2f, Screen.height - Screen.safeArea.yMax + Screen.height * .004f, w, h),
            "FPS " + fps.ToString("0") + "  " + ms.ToString("0.0") + " ms" + worst, style);
        var perfStyle = new GUIStyle(style) { fontSize = Mathf.Max(11, Screen.height / 90) };
        GUI.Label(new Rect((Screen.width - w) / 2f, Screen.height - Screen.safeArea.yMax + Screen.height * .004f + h, w, h * .8f), PerfLine(), perfStyle);
        if (RoadSpawner.Instance != null && RoadSpawner.Instance.TestStatus.Length > 0)
        {
            var testStyle = new GUIStyle(style) { fontSize = Mathf.Max(12, Screen.height / 70) };
            testStyle.normal.textColor = new Color(1f, .82f, .2f);
            GUI.Label(new Rect((Screen.width - w) / 2f, Screen.height - Screen.safeArea.yMin - h * .8f - Screen.height * .01f, w, h * .8f),   // bottom centre, clear of the top HUD
                "DEV  |  " + RoadSpawner.Instance.TestStatus, testStyle);
        }
    }
}
