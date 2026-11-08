using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Initialize the city once, retain both scenes, and explicitly reset only run state.</summary>
public class SceneLoader : MonoBehaviour
{
    static SceneLoader instance;
    public static bool PreloadDisabled;
    public static bool PreparingGameplay { get; private set; }
    public static bool IsGameplaySuspended => PreparingGameplay || OpeningCutscene.Active || (instance != null && (!instance.gameplayRunning || instance.going));
    public static bool IsRetainedScene(Scene scene) => instance != null && instance.gameplay.IsValid() && instance.gameplay == scene;
    public static bool IsReady => instance != null && instance.ready && !instance.going;
    Scene gameplay, menu;
    RetainedRunState run;
    bool going, ready, gameplayRunning;
    CanvasGroup overlay;
    MRLoadingBarView loadingBar;
    static Sprite trackSprite, fillSprite, frameSprite;
    float displayedProgress;
    float loadingShownAt;
    const float MinimumLoadingDisplaySeconds = 3f;
    const string LoadingVariantKey = "LoadingScreenNextVariant_v1";
    int startupVariant = -1;
    bool startupArtwork;
    Camera loaderCamera;
    static float captureAspectOverride;   // Editor capture tool only (LoadingScreenCapture); 0 = use the real screen
    readonly Dictionary<int, List<GameObject>> hidden = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { instance = null; PreparingGameplay = false; PreloadDisabled = false; menuPlayRequested = false; }
    static SceneLoader Instance
    {
        get
        {
            if (instance != null) return instance;
            return instance = new GameObject("SceneLoader").AddComponent<SceneLoader>();
        }
    }
    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this; DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += SceneLoaded;
    }
    void OnDestroy() { SceneManager.sceneLoaded -= SceneLoaded; if (instance == this) instance = null; }
    void SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene == gameplay) SceneManager.SetActiveScene(scene); // before Start creates runtime UI/pools
    }
    public static void RegisterGameplay(GameManager manager)
    {
        var loader = Instance;
        if (loader.gameplay.IsValid() && loader.gameplay != manager.gameObject.scene)
        { Debug.LogError("A second gameplay scene was loaded outside SceneLoader."); return; }
        loader.gameplay = manager.gameObject.scene;
        loader.run = new RetainedRunState(loader.gameplay, manager);
        loader.gameplayRunning = !PreparingGameplay;
    }
    static Scene FindScene(string name)
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        { var scene = SceneManager.GetSceneAt(i); if (string.Equals(scene.name, name, StringComparison.OrdinalIgnoreCase)) return scene; }
        return default;
    }
    public static void Preload(string scene)
    {
        var loader = Instance;
        if (PreloadDisabled || loader.going || loader.ready || loader.gameplay.IsValid()) return;
        loader.StartCoroutine(loader.PrepareAtStartup(scene));
    }
    public static void PreloadOnFirstLaunch(string scene) => Preload(scene);
    IEnumerator PrepareAtStartup(string scene)
    {
        going = true; PreparingGameplay = true; gameplayRunning = false;
        menu = SceneManager.GetActiveScene();
        startupArtwork = true;
        ShowLoading(); yield return null;
        Hide(menu);
        yield return LoadGameplay(scene);
        if (!gameplay.IsValid() || run == null) { Show(menu); FinishLoading(); yield break; }
        yield return PrepareRun(true);
        yield return WarmOutfitPreviews();   // 28 Oct: load the outfit previews here, behind the loading screen, not when the player opens Outfits
        Hide(gameplay); SceneManager.SetActiveScene(menu); Show(menu);
        PreparingGameplay = false;
        RefreshMenu();
        yield return FadeLoading();
    }
    /// <summary>Loads and uploads the high-definition outfit preview models while the startup loading screen is still up.
    /// Never waits longer than a few seconds, so a slow device cannot get stuck here.</summary>
    IEnumerator WarmOutfitPreviews()
    {
        List<SkinDefinition> skins = null;
        foreach (var manager in FindObjectsByType<MainMenuManager>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { skins = manager.CatalogSkins; break; }
        if (skins == null || skins.Count == 0) yield break;
        SkinPreviewPreload.Begin(skins, true);
        float waited = 0f;
        while (!SkinPreviewPreload.Warm && waited < 45f) { waited += Time.unscaledDeltaTime; yield return null; }
        SetProgress(.95f);
    }
    IEnumerator LoadGameplay(string scene)
    {
        Application.backgroundLoadingPriority = UnityEngine.ThreadPriority.Normal;
        AsyncOperation op;
#if UNITY_EDITOR
        // Editor test hook (World Bend test): load a different gameplay scene by path, through the normal flow.
        string overridePath = UnityEditor.SessionState.GetString("MR_GameplayScenePath", "");
        op = string.IsNullOrEmpty(overridePath) ? SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive)
            : UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(overridePath, new LoadSceneParameters(LoadSceneMode.Additive));
#else
        op = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive);
#endif
        if (op == null) yield break;
        // Allow full activation now: 0.9 is not a ready-to-play environment.
        while (!op.isDone) { SetProgress(op.progress * .75f); yield return null; }
        SceneManager.SetActiveScene(gameplay);
        yield return null; // finish Start while player/spawner are gated and physics is frozen
    }
    IEnumerator PrepareRun(bool warm)
    {
        yield return run.Reset();
        if (warm)
        {
            var spawner = run.Find<RoadSpawner>();
            if (spawner != null) yield return spawner.WarmPools();
            yield return SingkabanParade.Prepare(run.Find<PlayerController>());
            // Render the starting view and prepare the runtime HUD/fonts behind the overlay.
            var fonts = new HashSet<TMP_FontAsset>();
            foreach (var text in run.All<TMP_Text>())
            {
                if (text.font != null && text.font.atlasPopulationMode == AtlasPopulationMode.Dynamic && fonts.Add(text.font))
                    text.font.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 /:!?.,'-+()ÁÉÍÓÚáéíóúÑñ", out string missing);
                text.ForceMeshUpdate(true); yield return null;
            }
        }
        ready = true; SetProgress(warm ? .8f : .95f);
        for (int i = 0; i < 3; i++) yield return null;
    }
    static bool menuPlayRequested;
    public static void PlayFromMenu(string scene) { if (Instance.going || OpeningCutscene.Active) return; menuPlayRequested = true; Go(scene); }
    public static void Go(string scene)
    {
        var loader = Instance;
        if (!loader.going && !OpeningCutscene.Active) loader.StartCoroutine(loader.Switch(scene));
    }
    /// <summary>Replay Intro: plays the opening cutscene on the preloaded gameplay stage, then returns to the menu. Never starts a run.</summary>
    public static void ReplayIntro(string gameplayScene)
    {
        var loader = Instance;
        if (loader.going || OpeningCutscene.Active || OpeningCutscene.Config == null) return;
        loader.replayIntro = true;
        loader.StartCoroutine(loader.Switch(gameplayScene));
    }
    bool replayIntro;
    /// <summary>Builds the intro stage (behind the loading screen). Null = could not build; the caller falls back to the normal start.</summary>
    OpeningCutscene PrepareIntro()
    {
        var follow = run.Find<CameraFollow>(); var player = run.Find<PlayerController>();
        return OpeningCutscene.Create(transform, player, follow);
    }
    IEnumerator FinishIntro(OpeningCutscene cut, bool replay)
    {
        while (cut != null && !cut.Done) yield return null;
        if (replay)
        {
            // Back to the menu exactly like leaving a run, but no run was ever begun: nothing to record or reset beyond the camera.
            Go(menu.IsValid() ? menu.name : "MainMenu");
        }
        else { gameplayRunning = true; run.Begin(); }   // same hand-off as a normal start; the camera is already on the follow pose
    }
    IEnumerator Switch(string scene)
    {
        going = true; PreparingGameplay = true;
        bool toGame = string.Equals(scene, "GamePlay", StringComparison.OrdinalIgnoreCase)
            || (gameplay.IsValid() && string.Equals(scene, gameplay.name, StringComparison.OrdinalIgnoreCase));
        bool resetExisting = gameplayRunning;
        if (gameplayRunning && run != null) run.Find<GameManager>()?.LeaveRetainedRun();
        gameplayRunning = false;
        startupArtwork = false;
        // Starting a preloaded run does not need another loading screen.
        if (!(toGame && menuPlayRequested && ready && gameplay.IsValid())) { ShowLoading(); yield return null; }
        if (toGame)
        {
            if (!gameplay.IsValid())
            {
                menu = SceneManager.GetActiveScene(); Hide(menu);
                yield return LoadGameplay(scene); yield return PrepareRun(true);
            }
            else
            {
                if (menu.IsValid()) Hide(menu);
                Show(gameplay); SceneManager.SetActiveScene(gameplay);
                if (!ready) yield return PrepareRun(true);
                // A currently running scene (Retry) needs a fresh run. A returned scene is already reset.
                else if (resetExisting) yield return PrepareRun(false);
            }
            bool replay = replayIntro; replayIntro = false;
            OpeningCutscene intro = null;
            bool playStory = menuPlayRequested; menuPlayRequested = false;
            if (replay || (playStory && OpeningCutscene.AutoPlayDue)) intro = PrepareIntro();   // null on any failure -> plain start / back to menu
            if (intro != null)
            {
                gameplayRunning = false; PreparingGameplay = false;   // the run starts only when the intro finishes (or is skipped)
                yield return FadeLoading();
                StartCoroutine(FinishIntro(intro, replay));
                yield break;
            }
            if (replay)
            {   // could not build the stage: leave straight back to the menu without starting anything
                PreparingGameplay = false; gameplayRunning = false;
                yield return FadeLoading();
                Go(menu.IsValid() ? menu.name : "MainMenu");
                yield break;
            }
            run.Begin(); gameplayRunning = true; PreparingGameplay = false;
        }
        else
        {
            // Reset the run before revealing the menu. No scene unload or new city preload follows.
            if (gameplay.IsValid()) { Show(gameplay); yield return PrepareRun(!ready); Hide(gameplay); }
            menu = FindScene(scene);
            if (!menu.IsValid())
            {
                var op = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive);
                while (op != null && !op.isDone) { SetProgress(op.progress * .9f); yield return null; }
                menu = FindScene(scene);
            }
            SceneManager.SetActiveScene(menu); Show(menu); PreparingGameplay = false;
            RefreshMenu();
        }
        yield return FadeLoading();
    }
    void RefreshMenu()
    {
        if (!menu.IsValid()) return;
        foreach (var root in menu.GetRootGameObjects())
            foreach (var manager in root.GetComponentsInChildren<MainMenuManager>(true)) manager.RefreshRetainedMenu();
    }
    void Hide(Scene scene)
    {
        if (!scene.IsValid() || hidden.ContainsKey(scene.handle)) return;
        var enabled = new List<GameObject>();
        foreach (var root in scene.GetRootGameObjects()) if (root.activeSelf) { enabled.Add(root); root.SetActive(false); }
        hidden[scene.handle] = enabled;
    }
    void Show(Scene scene)
    {
        if (!scene.IsValid() || !hidden.TryGetValue(scene.handle, out var enabled)) return;
        foreach (var root in enabled) if (root != null) root.SetActive(true);
        hidden.Remove(scene.handle);
    }
    void ShowLoading()
    {
        if (startupVariant < 0)
        {
            startupVariant = PlayerPrefs.GetInt(LoadingVariantKey, 0) == 1 ? 1 : 0;
            PlayerPrefs.SetInt(LoadingVariantKey, 1 - startupVariant);
            PlayerPrefs.Save();
        }
        loadingShownAt = Time.realtimeSinceStartup;
        ShowOverlay(); overlay.alpha = 1; Time.timeScale = 0;
        if (AudioManager.Instance != null) AudioManager.Instance.SetLoadingSilent(true);
        var cameraObject = new GameObject("LoaderCamera", typeof(Camera));
        cameraObject.transform.SetParent(transform, false);
        loaderCamera = cameraObject.GetComponent<Camera>(); loaderCamera.cullingMask = 0; loaderCamera.depth = -100;
        loaderCamera.clearFlags = CameraClearFlags.SolidColor; loaderCamera.backgroundColor = MalolosUI.SkyDark;
    }
    void LateUpdate() { if (going) Time.timeScale = 0; }
    IEnumerator FadeLoading()
    {
        if (overlay == null) { FinishLoading(); yield break; }
        SetProgress(1);
        while (Time.realtimeSinceStartup - loadingShownAt < MinimumLoadingDisplaySeconds)
            yield return null;
        for (float t = 0; t < .15f; t += Time.unscaledDeltaTime)
        { overlay.alpha = 1 - t / .15f; yield return null; }
        FinishLoading();
    }
    void FinishLoading()
    {
        if (loaderCamera != null) Destroy(loaderCamera.gameObject);
        if (overlay != null) Destroy(overlay.gameObject);
        overlay = null; loadingBar = null; loaderCamera = null; going = false; PreparingGameplay = false;
        if (AudioManager.Instance != null) AudioManager.Instance.SetLoadingSilent(false);
        Time.timeScale = 1; Application.backgroundLoadingPriority = UnityEngine.ThreadPriority.Normal;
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
        displayedProgress = 0f;

        var bg = Box(root.transform, "Background", MalolosUI.SkyDark, false);
        Stretch(bg.rectTransform);

        int variant = startupArtwork ? startupVariant : 1 - startupVariant;
        float deviceAspect = captureAspectOverride > 0f ? captureAspectOverride
            : Screen.width > 0 ? (float)Screen.height / Screen.width : 16f / 9f;
        string size = deviceAspect >= 2.18f ? "Tall" : deviceAspect >= 2f ? "Medium" : "Classic";
        string artworkName = (variant == 0 ? "Student_" : "Heritage_") + size;
        var texture = Resources.Load<Texture2D>("LoadingScreens/" + artworkName);
        float imageAspect = texture != null ? (float)texture.width / texture.height : 941f / 1672f;
        // Cover the screen with a dimmed, aspect-preserving copy of the existing artwork.
        var extension = new GameObject("ArtworkExtension", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        extension.transform.SetParent(root.transform, false);
        Stretch((RectTransform)extension.transform);
        var extensionImage = extension.GetComponent<RawImage>();
        extensionImage.texture = texture;
        extensionImage.color = new Color(.48f, .48f, .48f, 1f);
        extensionImage.raycastTarget = false;
        var cover = extension.GetComponent<AspectRatioFitter>();
        cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        cover.aspectRatio = imageAspect;

        // Keep the original, including its baked logo and tip, within the safe area.
        var safe = new GameObject("ArtworkSafeArea", typeof(RectTransform), typeof(LoadingArtworkSafeArea));
        safe.transform.SetParent(root.transform, false);
        safe.GetComponent<LoadingArtworkSafeArea>().Refresh();
        var art = new GameObject("Artwork", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        art.transform.SetParent(safe.transform, false);
        var artRect = (RectTransform)art.transform;
        Stretch(artRect);
        var artwork = art.GetComponent<RawImage>();
        artwork.texture = texture;
        artwork.raycastTarget = false;
        var aspect = art.GetComponent<AspectRatioFitter>();
        aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        aspect.aspectRatio = imageAspect;

        // 7 Nov: the live bar now sits exactly on the printed bar (measured per artwork) and
        // its sliced track covers it, so no extra dark cover box hides the background design.
        var holder = MalolosUI.Rect(art.transform, "LoadingBar");
        var printed = PrintedBarRect(artworkName);   // art pixels, top-left origin, outer outline
        float artW = texture != null ? texture.width : 852f, artH = texture != null ? texture.height : 1846f;
        const float pad = 3f;                         // art pixels of overlap so no printed edge peeks out
        holder.anchorMin = new Vector2((printed.xMin - pad) / artW, (artH - printed.yMax - pad) / artH);
        holder.anchorMax = new Vector2((printed.xMax + pad) / artW, (artH - printed.yMin + pad) / artH);
        holder.offsetMin = holder.offsetMax = Vector2.zero;
        // Opaque backing inside the capsule: the track's glossy stripe is semi-transparent and
        // would let the printed 62% yellow show through. Its corners stay hidden behind the track ring.
        var backing = Box(holder, "PrintedBarBacking", new Color32(22, 72, 134, 255), false);
        backing.raycastTarget = false;
        var track = BarImage(holder, "Track", BarSprite(ref trackSprite, "LoadingBar_Track", 100f));
        var viewport = MalolosUI.Rect(holder, "FillViewport");
        viewport.gameObject.AddComponent<RectMask2D>();
        var yellow = BarImage(viewport, "YellowFill", BarSprite(ref fillSprite, "LoadingBar_YellowFill_Solid", 58f));
        var frame = BarImage(holder, "FrameOverlay", BarSprite(ref frameSprite, "LoadingBar_FrameOverlay", 100f));
        var progressText = Text(holder, "Progress", "0%", 40f, Color.white, MalolosUI.TitleFont);
        Stretch(progressText.rectTransform); progressText.enableAutoSizing = true; progressText.fontSizeMin = 16; progressText.fontSizeMax = 40;
        progressText.outlineWidth = .25f; progressText.outlineColor = MalolosUI.Ink;
        loadingBar = holder.gameObject.AddComponent<MRLoadingBarView>();
        loadingBar.Configure(holder, track, frame, viewport, yellow, progressText, backing.rectTransform);
        SetProgress(0f);
    }

    void SetProgress(float p)
    {
        if (loadingBar == null) return;
        p = displayedProgress = Mathf.Max(displayedProgress, Mathf.Clamp01(p));
        loadingBar.SetProgress(p);
    }

    /// <summary>Outer outline of the bar printed in each supplied artwork, in art pixels
    /// (top-left origin, inclusive). Measured from the PNGs on 7 Nov 2026.</summary>
    static Rect PrintedBarRect(string artwork) => artwork switch
    {
        "Student_Tall" => Rect.MinMaxRect(118, 1517, 721, 1578),
        "Student_Medium" => Rect.MinMaxRect(122, 1531, 729, 1592),
        "Student_Classic" => Rect.MinMaxRect(160, 1490, 779, 1554),
        "Heritage_Tall" => Rect.MinMaxRect(162, 1518, 679, 1578),
        "Heritage_Medium" => Rect.MinMaxRect(160, 1516, 692, 1576),
        "Heritage_Classic" => Rect.MinMaxRect(166, 1480, 772, 1550),
        _ => Rect.MinMaxRect(122, 1531, 729, 1592),
    };

    // Left/right borders keep the round caps intact when the bar is stretched (9-slice).
    static Sprite BarSprite(ref Sprite cached, string name, float capBorder)
    {
        if (cached != null) return cached;
        var texture = Resources.Load<Texture2D>("LoadingBarPack/" + name);
        if (texture != null) cached = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f),
            100f, 0, SpriteMeshType.FullRect, new Vector4(capBorder, 0f, capBorder, 0f));
        return cached;
    }

    static Image BarImage(Transform parent, string name, Sprite sprite)
    {
        var img = Box(parent, name, Color.white, false);
        img.sprite = sprite; img.type = Image.Type.Sliced; img.fillCenter = true;
        img.preserveAspect = false; img.raycastTarget = false;
        return img;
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

/// <summary>Fit intact loading artwork into the safe area while the background stays full bleed.</summary>
public sealed class LoadingArtworkSafeArea : MonoBehaviour
{
    Rect lastSafe;
    int lastWidth, lastHeight;
    public void Refresh()
    {
        int width = Screen.width, height = Screen.height;
        if (width <= 0 || height <= 0) return;
        Rect safe = Screen.safeArea;
        var rect = (RectTransform)transform;
        rect.anchorMin = new Vector2(safe.xMin / width, safe.yMin / height);
        rect.anchorMax = new Vector2(safe.xMax / width, safe.yMax / height);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        lastSafe = safe; lastWidth = width; lastHeight = height;
    }
    void Update()
    {
        if (lastWidth != Screen.width || lastHeight != Screen.height || lastSafe != Screen.safeArea) Refresh();
    }
}
