using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Loads the gameplay scene in the background while the main menu is up, so tapping Start doesn't sit frozen
/// while the whole city (one 15 MB scene, ~2,400 placed objects) loads. Tapping Start then only has to switch over.
///
/// If Start is tapped before the background load is done, a loading screen with a progress bar shows until it is.
/// The same screen also covers the stutter of the new scene's first frames, then fades out.
///
/// Activating a preloaded scene replaces the previous scene completely. Unity owns unloading, so old players,
/// HUDs and game-over state cannot be carried into a new run by the transition.
///
/// Lives on its own object that survives the scene change, so the loading screen stays up across the switch.
/// </summary>
public class SceneLoader : MonoBehaviour
{
    static SceneLoader instance;
    /// <summary>Test switch: skip the background preload (MenuLoadTest's old-load baseline).</summary>
    public static bool PreloadDisabled;

    AsyncOperation op;
    string opScene;
    CanvasGroup overlay;
    RectTransform fill;
    bool going;
    string pendingPreload;

    static SceneLoader Instance
    {
        get
        {
            if (instance != null) return instance;
            var go = new GameObject("SceneLoader");
            DontDestroyOnLoad(go);
            return instance = go.AddComponent<SceneLoader>();
        }
    }

    /// <summary>Starts loading the scene in the background, held just before switching to it. Low priority, so the
    /// menu keeps running smoothly; Go raises it.</summary>
    public static void Preload(string scene)
    {
        if (PreloadDisabled) return;
        var l = Instance;
        if (l.going) { l.pendingPreload = scene; return; }   // still fading out of the last switch: start it after
        if (l.op != null) return;
        Application.backgroundLoadingPriority = ThreadPriority.Low;
        l.op = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
        if (l.op == null) return;   // not in Build Settings - Go falls back to a normal load
        l.op.allowSceneActivation = false;
        l.opScene = scene;
    }

    static bool startupDone;

    /// <summary>The first time the app opens: show the loading screen right away and load the city at full speed
    /// behind it, then reveal the menu. By the time Play can be tapped, only the scene switch itself is left.
    /// Later visits to the menu (after a run) just preload in the background.</summary>
    public static void PreloadOnFirstLaunch(string scene)
    {
        if (startupDone || PreloadDisabled) { Preload(scene); return; }
        startupDone = true;
        Preload(scene);
        var l = Instance;
        if (l.op == null) return;
        Application.backgroundLoadingPriority = ThreadPriority.High;
        l.StartCoroutine(l.StartupRoutine());
    }

    IEnumerator StartupRoutine()
    {
        ShowOverlay();
        while (op != null && op.progress < 0.9f && !going)
        {
            SetProgress(op.progress / 0.9f);
            yield return null;
        }
        if (going) yield break;   // Play was somehow tapped first: GoRoutine owns the screen now
        SetProgress(1f);
        Application.backgroundLoadingPriority = ThreadPriority.Normal;
        yield return null;
        for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
        {
            if (going) yield break;
            overlay.alpha = 1f - t / 0.25f;
            yield return null;
        }
        Destroy(overlay.gameObject);
        overlay = null;
    }

    /// <summary>Switches to the scene: at once if the preload is done, otherwise behind the loading bar.</summary>
    public static void Go(string scene)
    {
        var l = Instance;
        if (l.going) return;
        l.StartCoroutine(l.GoRoutine(scene));
    }

    IEnumerator GoRoutine(string scene)
    {
        going = true;
        Time.timeScale = 0f;   // the old scene stands still behind the loading screen
        Application.backgroundLoadingPriority = ThreadPriority.High;
        if (op == null || opScene != scene)
        {
            op = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            if (op == null) { Time.timeScale = 1f; SceneManager.LoadScene(scene); going = false; yield break; }
            op.allowSceneActivation = false;
            opScene = scene;
        }

        ShowOverlay();
        overlay.alpha = 1f;   // the startup screen may have been part-way through fading out
        // Unity reports 0.9 when a held load is ready to switch
        while (op.progress < 0.9f)
        {
            SetProgress(op.progress / 0.9f * 0.9f);
            yield return null;
        }
        SetProgress(0.95f);
        yield return null;   // let the near-full bar draw before the switch freezes the frame

        // Keep a camera and the loading overlay alive while Unity replaces the entire outgoing scene.
        // Single mode destroys all outgoing scene objects before the next scene's Awake/Start,
        // including runtime characters and UI. Do not migrate old-scene roots into the fresh run.
        var standIn = new GameObject("LoaderCamera", typeof(Camera)).GetComponent<Camera>();
        standIn.transform.SetParent(transform, false);
        standIn.clearFlags = CameraClearFlags.SolidColor;
        standIn.backgroundColor = MalolosUI.SkyDark;
        standIn.cullingMask = 0;
        standIn.depth = -100;

        op.allowSceneActivation = true;
        while (!op.isDone) yield return null;
        Time.timeScale = 1f;
        SetProgress(1f);
        Destroy(standIn.gameObject);
        // the new scene's first frames are the slow ones (Start on every object, first draws)
        for (int i = 0; i < 3; i++) yield return null;

        op = null;
        opScene = null;
        Application.backgroundLoadingPriority = ThreadPriority.Normal;

        for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
        {
            overlay.alpha = 1f - t / 0.25f;
            yield return null;
        }
        Destroy(overlay.gameObject);
        overlay = null;
        going = false;
        if (pendingPreload != null)
        {
            string next = pendingPreload;
            pendingPreload = null;
            Preload(next);
        }
    }

    // ---------------------------------------------------------------- loading screen

    void ShowOverlay()
    {
        if (overlay != null) return;
        var root = new GameObject("LoadingScreen", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;   // above every game and menu canvas
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(760f, 1350f);
        scaler.matchWidthOrHeight = 0f;
        overlay = root.GetComponent<CanvasGroup>();   // also blocks taps on whatever is underneath

        var bg = Box(root.transform, "Background", MalolosUI.SkyDark, false);
        Stretch(bg.rectTransform);

        var title = Text(root.transform, "Title", "MALOLOS RUSH", 76f, MalolosUI.Yellow, MalolosUI.TitleFont);
        Place(title.rectTransform, new Vector2(0f, 110f), new Vector2(700f, 110f));
        title.outlineWidth = 0.25f;
        title.outlineColor = MalolosUI.Ink;

        var sub = Text(root.transform, "Subtitle", "Papunta na sa Malolos...", 34f, MalolosUI.Cream, MalolosUI.BodyFont);
        Place(sub.rectTransform, new Vector2(0f, 30f), new Vector2(700f, 60f));

        var track = Box(root.transform, "BarTrack", MalolosUI.Ink, true);
        Place(track.rectTransform, new Vector2(0f, -60f), new Vector2(520f, 44f));
        var bar = Box(track.transform, "Bar", MalolosUI.Yellow, true);
        fill = bar.rectTransform;
        fill.anchorMin = new Vector2(0f, 0f);
        fill.anchorMax = new Vector2(0f, 1f);
        fill.pivot = new Vector2(0f, 0.5f);
        fill.offsetMin = new Vector2(6f, 6f);
        fill.offsetMax = new Vector2(6f, -6f);
        SetProgress(0f);
    }

    void SetProgress(float p)
    {
        if (fill == null) return;
        float inner = 520f - 12f;
        fill.sizeDelta = new Vector2(Mathf.Max(24f, inner * Mathf.Clamp01(p)), fill.sizeDelta.y);
    }

    static Image Box(Transform parent, string name, Color color, bool rounded)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        if (rounded) { img.sprite = MalolosUI.Rounded; img.type = Image.Type.Sliced; }
        return img;
    }

    static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color, TMP_FontAsset font)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    static void Place(RectTransform r, Vector2 pos, Vector2 size)
    {
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = pos;
        r.sizeDelta = size;
    }
}
