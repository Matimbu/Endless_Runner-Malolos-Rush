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
        if (RoadSpawner.Instance != null && RoadSpawner.Instance.TestStatus.Length > 0)
        {
            var testStyle = new GUIStyle(style) { fontSize = Mathf.Max(12, Screen.height / 70) };
            testStyle.normal.textColor = new Color(1f, .82f, .2f);
            GUI.Label(new Rect((Screen.width - w) / 2f, Screen.height - Screen.safeArea.yMin - h * .8f - Screen.height * .01f, w, h * .8f),   // bottom centre, clear of the top HUD
                "DEV  |  " + RoadSpawner.Instance.TestStatus, testStyle);
        }
    }
}
