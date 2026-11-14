using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One reusable real-time reel player. Builds an isolated stage far from the game world, renders it to a
/// RenderTexture shown on its own top canvas, and removes everything on exit. It never touches run state,
/// Time.timeScale, saves or currencies, so it is safe to open from the Album.
/// </summary>
public sealed partial class HeritageReelPlayer : MonoBehaviour
{
    static readonly Vector3 StageOrigin = new Vector3(6000f, -3000f, 6000f);
    const float FlashTime = .7f;
    public const float PlaybackRate = .8f;
    float ReelRate => def.musicTimeline != null ? 1f : PlaybackRate;
    bool seekingCamera;
    Vector3 endCameraPosition;
    Quaternion endCameraRotation;
    float endCameraTime;

    HeritageReelDefinition def;
    Action onClosed;
    List<HeritageReelDefinition> chain;   // Myth vs Fact reels still to play after this one
    string bumper;                         // title over the first shot of a chained reel
    bool closing, done, historic;
    bool ready;   // false while PlayWithLoading is still building the stage (see HeritageReelPlayerLoading.cs)
    float t, flash = -1f, flashShotApplied;
    int shotIndex = -1;

    Transform stage;
    HeritageReelSingkabanDance singkabanDance;
    Camera cam;
    RenderTexture rt;
    Light fill;
    readonly List<Material> mats = new List<Material>();
    readonly List<Figure> figures = new List<Figure>();
    GameObject churchInstance;

    Image sepia, flashImg;
    TMP_Text citeText, playbackHint;
    readonly HashSet<int> showcasedShots = new HashSet<int>();
    TMP_Text dateText, captionText, noticeText, endTitle, endCaption, endSources;
    RectTransform captionPill, skipButton, endPanel;
    CanvasGroup dateGroup, captionGroup;

    // 28 Oct: outfit reels hold a calm standing pose with breathing and a slow head sway instead of the game's run cycle.
    sealed class IdlePose
    {
        public Transform chest, head; public Vector3 chestScale; public Quaternion headRot; public float phase;
        public void Tick(float t)
        {
            float breath = Mathf.Sin(t * 1.7f + phase);
            if (chest != null) chest.localScale = Vector3.Scale(chestScale, new Vector3(1f, 1f + .007f * breath, 1f + .005f * breath));
            if (head != null) head.localRotation = headRot * Quaternion.Euler(.6f * Mathf.Sin(t * .9f + phase), 2.2f * Mathf.Sin(t * .45f + phase), .5f * Mathf.Sin(t * .8f + phase));
        }
    }
    readonly System.Collections.Generic.List<IdlePose> idles = new System.Collections.Generic.List<IdlePose>();
    float titleStart; Vector2 captionRest; bool captionRestSet;

    sealed class Figure
    {
        public Transform root; public Vector3 start; public Vector3 walk; public float phase; public bool historicOnly;
        // v2 (HeritageReelPlayerV2.cs)
        public HeritageReelDefinition.Actor actor; public string shots; public HeritageReelDefinition.ActorAction[] sortedActions;
        public Rig rig; public Transform model; public float modelBaseY; public bool walking; public float walkDist;
    }

    /// <summary>Validation only: renders the reel UI into TestTarget at TestSize (e.g. a portrait phone) instead of the screen.</summary>
    public static Vector2Int TestSize;
    public static RenderTexture TestTarget;

    public static HeritageReelPlayer Play(HeritageReelDefinition reel, Action closed = null)
    {
        if (reel == null || !reel.IsPlayable) return null;
        var go = new GameObject("HeritageReelPlayer");
        var p = go.AddComponent<HeritageReelPlayer>();
        p.def = reel; p.onClosed = closed;
        p.Build();
        return p;
    }

    // ------------------------------------------------------------------ build

    void Build()
    {
        ComputeShotStarts();
        BuildStage();
        BuildCamera();
        BuildUI();
        BuildReelMusic();
        BuildMasterTimeline();
        Restart();
        ready = true;
    }

    Material MakeMat(Shader shader, Color c, float smooth = .15f)
    {
        var m = new Material(shader);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        m.color = c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        mats.Add(m);
        return m;
    }

    GameObject Prim(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Material m)
    {
        var g = GameObject.CreatePrimitive(type);
        var col = g.GetComponent<Collider>(); if (col != null) Destroy(col);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos; g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g;
    }

    void BuildStage()
    {
        stage = new GameObject("ReelStage").transform;
        stage.SetParent(transform, false);
        stage.position = StageOrigin;

        Shader shader = null;
        var mainPrefab = Resolve(def.stagePrefab, def.stageResource);
        if (mainPrefab != null)
        {
            churchInstance = Instantiate(mainPrefab, stage);
            churchInstance.transform.localRotation = Quaternion.Euler(def.stageTilt, def.stageYaw, 0);
            churchInstance.transform.localPosition = Vector3.zero;
            Prepare(churchInstance);
            if (def.fitSize > 0f) FitAndPlace(churchInstance.transform, def.fitSize, def.stageOffset);
            else churchInstance.transform.localPosition = def.stageOffset;
            foreach (var r in churchInstance.GetComponentsInChildren<Renderer>(true))
                if (r.sharedMaterial != null) { shader = r.sharedMaterial.shader; break; }
        }
        foreach (var pr in def.props)
        {
            var propPrefab = pr == null ? null : Resolve(pr.prefab, pr.resource);
            if (propPrefab == null) continue;
            var inst = Instantiate(propPrefab, stage);
            inst.transform.localRotation = Quaternion.Euler(0, pr.yaw, 0) * propPrefab.transform.localRotation;   // keep the prefab's own upright rotation (e.g. FBX -90 X)
            inst.transform.localPosition = Vector3.zero;
            Prepare(inst);
            if (pr.fitSize > 0f) FitAndPlace(inst.transform, pr.fitSize, pr.pos); else inst.transform.localPosition = pr.pos;
            if (!string.IsNullOrEmpty(pr.shots)) shotVisibility.Add(new KeyValuePair<GameObject, string>(inst, pr.shots));
            if (shader == null) foreach (var r in inst.GetComponentsInChildren<Renderer>(true)) if (r.sharedMaterial != null) { shader = r.sharedMaterial.shader; break; }
        }
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");

        if (def.stageResource == "ReelModels/singkaban_release_v02/Reel_Singkaban_Release_v02" && churchInstance != null)
            singkabanDance = new HeritageReelSingkabanDance(stage, churchInstance);

        // ground stand-in (rounded matte colour, replaceable)
        if (def.bigGround) Prim(PrimitiveType.Cube, stage, new Vector3(0, -.05f, 70), new Vector3(400, .1f, 280), MakeMat(shader, def.groundColor));
        else
        {
            // The Singkaban set contains its own road with its top at y=0. Keep the
            // fallback ground below it so the two surfaces do not compete for depth.
            float groundY = def.stageResource == "ReelModels/singkaban_release_v02/Reel_Singkaban_Release_v02" ? -.30f : -.05f;
            Prim(PrimitiveType.Cube, stage, new Vector3(0, groundY, 0), new Vector3(60, .1f, 60), MakeMat(shader, def.groundColor));
        }

        foreach (var a in def.actors)
        {
            if (a == null) continue;
            var f = new Figure { root = new GameObject(a.label).transform, start = a.pos, walk = a.walk, phase = UnityEngine.Random.value * 6f, historicOnly = !def.actorsAlwaysVisible, actor = a, shots = a.shots };
            if (a.actions != null && a.actions.Length > 0)
            {
                f.sortedActions = (HeritageReelDefinition.ActorAction[])a.actions.Clone();
                Array.Sort(f.sortedActions, (x, y) => ActionStart(x).CompareTo(ActionStart(y)));
            }
            f.root.SetParent(stage, false);
            f.root.localPosition = a.pos; f.root.localRotation = Quaternion.Euler(0, a.yaw, 0);
            f.root.localScale = Vector3.one * a.scale;
            if (!string.IsNullOrEmpty(a.label) && !figureByLabel.ContainsKey(a.label)) figureByLabel[a.label] = f;
            if (a.seated) BuildChair(f, shader);
            if (BuildModelActor(f, a, shader)) { }
            else if (a.plate)
            {
                Prim(PrimitiveType.Cylinder, f.root, new Vector3(0, .015f, 0), new Vector3(.55f, .015f, .55f), MakeMat(shader, new Color(.95f, .93f, .88f), .4f));
                f.historicOnly = false;
            }
            else if (a.desk)
            {
                Prim(PrimitiveType.Cube, f.root, new Vector3(0, .75f, 0), new Vector3(1.8f, .12f, .9f), MakeMat(shader, new Color(.42f, .27f, .16f)));
                Prim(PrimitiveType.Cube, f.root, new Vector3(0, .82f, .05f), new Vector3(.6f, .02f, .42f), MakeMat(shader, new Color(.96f, .93f, .82f)));
            }
            else
            {
                Prim(PrimitiveType.Capsule, f.root, new Vector3(0, .45f, 0), new Vector3(.34f, .45f, .34f), MakeMat(shader, a.coat * .55f));
                Prim(PrimitiveType.Capsule, f.root, new Vector3(0, 1.12f, 0), new Vector3(.52f, .42f, .46f), MakeMat(shader, a.coat));
                Prim(PrimitiveType.Sphere, f.root, new Vector3(0, 1.62f, 0), new Vector3(.36f, .38f, .36f), MakeMat(shader, a.skin));
                Prim(PrimitiveType.Cylinder, f.root, new Vector3(0, 1.82f, 0), new Vector3(.26f, .035f, .26f), MakeMat(shader, a.accent));
                Prim(PrimitiveType.Cube, f.root, new Vector3(0, 1.18f, .22f), new Vector3(.1f, .5f, .02f), MakeMat(shader, a.accent));
            }
            figures.Add(f);
        }
        BuildAmbient(shader);

        var lg = new GameObject("ReelFill");
        lg.transform.SetParent(stage, false);
        lg.transform.rotation = Quaternion.Euler(42, 200, 0);
        fill = lg.AddComponent<Light>();
        fill.type = LightType.Directional; fill.intensity = .9f; fill.shadows = LightShadows.None;
        fill.color = new Color(1f, .96f, .88f);
    }

    void BuildCamera()
    {
        int sw = TestSize.x > 0 ? TestSize.x : Screen.width, sh = TestSize.y > 0 ? TestSize.y : Screen.height;
        float scale = Mathf.Min(1f, 1280f / Mathf.Max(sw, sh, 1));
        int w = Mathf.Max(256, Mathf.RoundToInt(sw * scale)), h = Mathf.Max(256, Mathf.RoundToInt(sh * scale));
        rt = new RenderTexture(w, h, 24) { name = "HeritageReelRT", antiAliasing = 1 };
        var go = new GameObject("ReelCamera");
        go.transform.SetParent(transform, false);
        cam = go.AddComponent<Camera>();
        cam.targetTexture = rt;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.nearClipPlane = def.nearClip > 0f ? def.nearClip : .3f; cam.farClipPlane = 600f;
        cam.depth = -50;
    }

    Texture2D vignetteTex;
    RectTransform barTop, barBottom;
    Color tintNow;
    const float BarHeight = .075f;   // fraction of screen height

    static RectTransform BarImg(RectTransform parent, string name, bool top)
    {
        var im = MalolosUI.Img(parent, name, null, Color.black);
        im.raycastTarget = false;
        var rtf = im.rectTransform;
        rtf.anchorMin = new Vector2(0, top ? 1f : 0f); rtf.anchorMax = new Vector2(1, top ? 1f : 0f);
        rtf.pivot = new Vector2(.5f, top ? 1f : 0f);
        rtf.offsetMin = rtf.offsetMax = Vector2.zero;
        return rtf;
    }

    void UpdateCinematic(HeritageReelDefinition.Shot shot, float timeSinceStart)
    {
        if (!def.cinematic) return;
        float open = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(timeSinceStart / .9f));
        float h = Screen.height * BarHeight * open;
        if (barTop != null) { barTop.sizeDelta = new Vector2(0, h); barBottom.sizeDelta = new Vector2(0, h); }
        var target = shot.tint;
        tintNow = Color.Lerp(tintNow, target, Mathf.Clamp01(Time.unscaledDeltaTime * 3f));
        if (historic) sepia.color = tintNow.a > .001f ? tintNow : new Color(.55f, .36f, .12f, .20f);
        else sepia.color = tintNow;
    }

    void BuildUI()
    {
        var cgo = new GameObject("ReelCanvas", typeof(RectTransform));
        cgo.transform.SetParent(transform, false);
        var canvas = cgo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 5000;
        if (TestTarget != null)
        {
            var ugo = new GameObject("ReelUICam"); ugo.transform.SetParent(transform, false);
            var uc = ugo.AddComponent<Camera>();
            uc.transform.position = StageOrigin + Vector3.up * 1000f; uc.cullingMask = 1 << 0;
            uc.orthographic = true; uc.clearFlags = CameraClearFlags.SolidColor; uc.backgroundColor = Color.black;
            uc.targetTexture = TestTarget; uc.depth = -40;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = uc; canvas.planeDistance = 1f;
        }
        cgo.AddComponent<CanvasScaler>();
        cgo.AddComponent<GraphicRaycaster>();
        var croot = (RectTransform)cgo.transform;

        var view = new GameObject("View", typeof(RectTransform), typeof(RawImage));
        view.transform.SetParent(croot, false);
        MalolosUI.Stretch((RectTransform)view.transform);
        var raw = view.GetComponent<RawImage>(); raw.texture = rt; raw.raycastTarget = true;
        var playbackButton = view.AddComponent<UnityEngine.UI.Button>();
        playbackButton.transition = UnityEngine.UI.Selectable.Transition.None;
        playbackButton.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
        playbackButton.onClick.AddListener(TogglePlayback);

        sepia = MalolosUI.Img(croot, "Sepia", null, new Color(.55f, .36f, .12f, 0f));
        MalolosUI.Stretch(sepia.rectTransform);
        sepia.raycastTarget = false;
        BuildOverlays(croot);

        if (def.cinematic)
        {
            // soft radial vignette (procedural) + letterbox bars that slide in at the start
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = (x + .5f) / n * 2f - 1f, dy = (y + .5f) / n * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy) / 1.414f;
                tex.SetPixel(x, y, new Color(0, 0, 0, Mathf.Clamp01((r - .38f) / .62f) * .62f));
            }
            tex.Apply(); vignetteTex = tex;
            var vgo = new GameObject("Vignette", typeof(RectTransform), typeof(RawImage));
            vgo.transform.SetParent(croot, false);
            MalolosUI.Stretch((RectTransform)vgo.transform);
            var vr = vgo.GetComponent<RawImage>(); vr.texture = tex; vr.raycastTarget = false;
            barTop = BarImg(croot, "BarTop", true); barBottom = BarImg(croot, "BarBottom", false);
        }

        var design = MalolosUI.DesignRoot(croot, "ReelUI", out float height);
        float top = Screen.height > 0 ? (Screen.height - Screen.safeArea.yMax) / Screen.height * height : 0;
        float bottom = Screen.height > 0 ? Screen.safeArea.yMin / Screen.height * height : 0;
        playbackHint = Lbl(design, "TAP TO PAUSE", 340, top + 132, 420, 50, 32, true);   // 12 Nov: bigger so testers notice it
        playbackHint.raycastTarget = false;

        MenuNavigation.Back(design, top, Close);

        skipButton = MalolosUI.Chunky(design, "Skip", MalolosUI.Orange, MalolosUI.OrangeDark, out var sf, 6, 4, Skip, false);
        MalolosUI.PlaceC(skipButton, 655, top + 54, 180, 66);
        MalolosUI.Stretch(MalolosUI.Img(skipButton, "TapArea", null, new Color(0, 0, 0, 0), true).rectTransform, -10f);
        Lbl(sf, "SKIP", 90, 33, 170, 56, 34, true);

        dateText = Lbl(design, "", 380, top + 215, 700, 120, 64, true);
        dateGroup = dateText.gameObject.AddComponent<CanvasGroup>();

        noticeText = Lbl(design, def.reconstructionNotice, 380, height - bottom - 255, 700, 36, 21, false);
        noticeText.color = new Color(1, 1, 1, .85f);
        MalolosUI.Outlined(noticeText, .2f, 0f);

        captionPill = MalolosUI.Card(design, "CaptionPill", MalolosUI.Cream, out var pf);
        MalolosUI.PlaceC(captionPill, 380, height - bottom - 130, 690, 190);
        captionText = MalolosUI.Text(pf, "", 31, MalolosUI.BodyFont, MalolosUI.Ink);
        MalolosUI.PlaceC(captionText.rectTransform, 345, 95, 640, 170);
        captionText.enableAutoSizing = true; captionText.fontSizeMin = 24; captionText.fontSizeMax = 31;
        captionText.textWrappingMode = TextWrappingModes.Normal;
        // per-shot source credit along the bottom of the caption card ("SOURCE: Executive Order No. 173 (1965)")
        citeText = MalolosUI.Text(pf, "", 19, MalolosUI.BodyFont, new Color(.35f, .3f, .25f, 1f));
        MalolosUI.PlaceC(citeText.rectTransform, 345, 172, 640, 28);
        citeText.enableAutoSizing = true; citeText.fontSizeMin = 13; citeText.fontSizeMax = 19;
        citeText.fontStyle = FontStyles.Italic;
        captionGroup = captionPill.gameObject.AddComponent<CanvasGroup>();
        BuildChipUI(design, top);

        endPanel = MalolosUI.Rect(design, "End");
        MalolosUI.Stretch(endPanel);
        var shade = MalolosUI.Img(endPanel, "Shade", null, new Color(.09f, .13f, .25f, .72f));
        MalolosUI.Stretch(shade.rectTransform);
        shade.rectTransform.anchorMin = new Vector2(-.5f, 0); shade.rectTransform.anchorMax = new Vector2(1.5f, .53f);
        endTitle = Lbl(endPanel, "", 380, height * .50f, 700, 100, 58, true);
        endCaption = Lbl(endPanel, "", 380, height * .50f + 135, 640, 170, 31, false);
        endCaption.color = Color.white; endCaption.textWrappingMode = TextWrappingModes.Normal;
        MalolosUI.Outlined(endCaption, .2f, 0f);

        endSources = Lbl(endPanel, "", 380, height * .50f + 245, 680, 40, 21, false);
        endSources.color = new Color(1, 1, 1, .8f);
        Btn(endPanel, "Replay", "REPLAY", MalolosUI.Green, MalolosUI.GreenDark, height * .50f + 320, Restart);
        Btn(endPanel, "ReadHistory", "READ HISTORY", MalolosUI.Sky, MalolosUI.SkyDark, height * .50f + 415, () => ShowHistory(design, top, bottom, height));   // 9 Nov: was Close
        Btn(endPanel, "BackAlbum", "BACK TO ALBUM", MalolosUI.Orange, MalolosUI.OrangeDark, height * .50f + 510, Close);

        flashImg = MalolosUI.Img(croot, "Flash", null, new Color(1f, .93f, .75f, 0f));
        MalolosUI.Stretch(flashImg.rectTransform);
    }

    static TMP_Text Lbl(Transform parent, string text, float x, float y, float w, float h, float size, bool outlined)
    {
        var t = MalolosUI.Text(parent, text, size, MalolosUI.TitleFont, Color.white);
        MalolosUI.PlaceC(t.rectTransform, x, y, w, h);
        t.enableAutoSizing = true; t.fontSizeMin = size * .6f; t.fontSizeMax = size;
        t.textWrappingMode = TextWrappingModes.Normal;
        if (outlined) MalolosUI.Outlined(t, .26f, 1f);
        return t;
    }

    static void Btn(Transform parent, string name, string label, Color face, Color edge, float y, Action click)
    {
        var b = MalolosUI.Chunky(parent, name, face, edge, out var f, 7, 4, click, false);
        MalolosUI.PlaceC(b, 380, y, 460, 76);
        MalolosUI.Stretch(MalolosUI.Img(b, "TapArea", null, new Color(0, 0, 0, 0), true).rectTransform, -10f);
        Lbl(f, label, 230, 38, 440, 64, 36, true);
    }

    /// <summary>Reel-only models load from Resources on demand; a direct reference is only a fallback.</summary>
    static GameObject Resolve(GameObject direct, string resource)
    {
        if (!string.IsNullOrEmpty(resource)) { var g = Resources.Load<GameObject>(resource); if (g != null) return g; }
        return direct;
    }

    void Prepare(GameObject inst)
    {
        if (def.stripScripts)
            foreach (var mb in inst.GetComponentsInChildren<MonoBehaviour>(true)) if (mb != null) Destroy(mb);
        foreach (var a in inst.GetComponentsInChildren<Animator>(true))
        {
            if (def.animatorController != null)
            {
                // outfit reel: stop the run cycle and hold a relaxed standing pose (arms down, breathing, slow head sway)
                if (a.isHuman && a.avatar != null && a.avatar.isValid && SetupIdle(a)) continue;
                a.runtimeAnimatorController = def.animatorController;
            }
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            a.updateMode = AnimatorUpdateMode.UnscaledTime;
        }
        foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Destroy(c);
        foreach (var rb in inst.GetComponentsInChildren<Rigidbody>(true)) Destroy(rb);
    }

    bool SetupIdle(Animator a)
    {
        a.runtimeAnimatorController = null;
        a.Rebind(); a.Update(0f);
        a.enabled = false;                                        // we pose the bones ourselves from here
        Transform T(HumanBodyBones b) => a.GetBoneTransform(b);
        RelaxArm(T(HumanBodyBones.LeftUpperArm), T(HumanBodyBones.LeftLowerArm), T(HumanBodyBones.LeftHand), true);
        RelaxArm(T(HumanBodyBones.RightUpperArm), T(HumanBodyBones.RightLowerArm), T(HumanBodyBones.RightHand), false);
        var chest = T(HumanBodyBones.UpperChest) != null ? T(HumanBodyBones.UpperChest) : T(HumanBodyBones.Chest);
        var head = T(HumanBodyBones.Head);
        idles.Add(new IdlePose { chest = chest, head = head, chestScale = chest != null ? chest.localScale : Vector3.one, headRot = head != null ? head.localRotation : Quaternion.identity, phase = idles.Count * 1.3f });
        return true;
    }

    static void RelaxArm(Transform upper, Transform forearm, Transform hand, bool left)
    {
        if (upper == null || forearm == null || hand == null) return;
        float side = left ? -1 : 1;
        upper.rotation = Quaternion.FromToRotation((forearm.position - upper.position).normalized, new Vector3(side * .28f, -1, .08f).normalized) * upper.rotation;
        forearm.rotation = Quaternion.FromToRotation((hand.position - forearm.position).normalized, new Vector3(-side * .06f, -1, .12f).normalized) * forearm.rotation;
    }

    static void FitAndPlace(Transform root, float size, Vector3 offset)
    {
        var rs = root.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return;
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        float m = Mathf.Max(b.size.x, b.size.y, b.size.z);
        if (m > .0001f) root.localScale *= size / m;
        b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        var parent = root.parent.position;
        root.position += new Vector3(parent.x + offset.x - b.center.x, parent.y + offset.y - b.min.y, parent.z + offset.z - b.center.z);
    }

    // ------------------------------------------------------------------ playback

    void Restart()
    {
        done = false; t = 0f; shotIndex = -1; flash = -1f;
        Paused = false;
        showcasedShots.Clear();
        UpdatePlaybackHint();
        ResetReelMusic();
        RestartMasterTimeline();
        foreach (var f in figures) f.root.localPosition = f.start;
        ResetTransitions();
        ApplyLook(false);
        endPanel.gameObject.SetActive(false);
        skipButton.gameObject.SetActive(true);
        captionGroup.alpha = 0; dateGroup.alpha = 0;
        Evaluate(0f);
    }

    /// <summary>Validation helper: freezes playback so a frame can be captured.</summary>
    public bool Paused;
    // 12 Nov (DON, tester report "reels keep pausing"): Museum reels no longer stop by themselves at the authored reading
    // holds (showcaseAt still shapes the camera). Tap to pause stays. The in-run landmark showcase (LandmarkShowcaseManager) is separate.
    const bool AutoReadingPauses = false;

    public void TogglePlayback()
    {
        if (!ready || done) return;
        Paused = !Paused;
        UpdateMasterTimelinePause();
        TickReelMusic(false);
        TickStampSound(false);
        UpdatePlaybackHint();
    }

    void UpdatePlaybackHint()
    {
        if (playbackHint == null) return;
        playbackHint.gameObject.SetActive(!done);
        playbackHint.text = Paused ? "TAP TO CONTINUE" : "TAP TO PAUSE";
    }

    float HoldAtShowcase(float previous, float next)
    {
        float start = 0f;
        for (int i = 0; i < def.shots.Length; i++)
        {
            var shot = def.shots[i];
            float hold = start + shot.showcaseAt;
            if (shot.showcaseAt >= 0f && shot.showcaseAt < shot.duration &&
                !showcasedShots.Contains(i) && previous <= hold && next >= hold)
            {
                showcasedShots.Add(i);
                if (!AutoReadingPauses) return next;   // 12 Nov (DON): reels play straight through; pausing is the viewer's tap only
                Paused = true;
                SeekMasterTimeline(hold);
                UpdateMasterTimelinePause();
                return hold;
            }
            start += shot.duration;
        }
        return next;
    }

    /// <summary>Validation helper: jump to a time and apply that shot's look immediately.</summary>
    public void Seek(float time)
    {
        if (done) Restart();
        t = Mathf.Clamp(time, 0f, def.TotalDuration - .01f);
        // Seeking past a hold consumes it; seeking before it arms it again.
        showcasedShots.Clear();
        float start = 0f;
        for (int i = 0; i < def.shots.Length; i++)
        {
            if (def.shots[i].showcaseAt >= 0f && start + def.shots[i].showcaseAt <= t) showcasedShots.Add(i);
            start += def.shots[i].duration;
        }
        SeekMasterTimeline(t);
        seekingCamera = true;
        flash = -1f; Evaluate(t);
        seekingCamera = false;
        var s = def.shots[Mathf.Max(0, shotIndex)];
        if (s.historic != historic) ApplyLook(s.historic);
        flash = -1f; flashImg.color = new Color(1f, .93f, .75f, 0f);   // a seek never shows the time-shift flash
        ResetTransitions();
        if (stampT >= 0f) stampT = 1f;   // a seek shows the stamp already landed
        TickFigures(t);
        TickAmbient(t);   // cooking pieces show their state at this time in the same frame
        if (singkabanDance != null) singkabanDance.Tick(t);
        TickReelMusic(true);
        TickStampSound(true);
    }

    void Skip()
    {
        if (done) return;
        t = def.TotalDuration; Evaluate(t);
        Finish();
    }

    void Finish()
    {
        // landmark reel finished: its Myth vs Fact reel(s) play straight after, then their end card
        var queue = new List<HeritageReelDefinition>(chain ?? new List<HeritageReelDefinition>());
        if (chain == null && def.followUpReelIds != null)
            foreach (var id in def.followUpReelIds) { var r = HeritageReelLibrary.ById(id); if (r != null && r.IsPlayable) queue.Add(r); }
        if (queue.Count > 0 && TestTarget == null)
        {
            var next = queue[0]; queue.RemoveAt(0);
            var p = Play(next, onClosed);
            if (p != null) { p.chain = queue; p.bumper = "PLOT TWIST: MYTH vs FACT"; p.Restart(); }
            closing = true;   // hand the close callback over to the next reel
            Destroy(gameObject);
            return;
        }
        done = true;
        UpdatePlaybackHint();
        PauseMasterTimeline();
        endCameraPosition = cam.transform.position;
        endCameraRotation = cam.transform.rotation;
        endCameraTime = 0f;
        var last = def.shots[def.shots.Length - 1];
        ApplyLook(last.historic);
        endTitle.text = def.endTitle; endCaption.text = def.endCaption;
        endSources.text = string.IsNullOrEmpty(def.sourceLine) ? "" : def.sourceLine;
        endPanel.gameObject.SetActive(true);
        skipButton.gameObject.SetActive(false);
        ShowStamp(HeritageReelDefinition.Shot.Stamp.None);
        captionGroup.alpha = 0; dateGroup.alpha = 0; noticeText.gameObject.SetActive(false);
        if (chipCard != null) { chipCard.gameObject.SetActive(false); stepText.text = ""; }
    }

    void ApplyLook(bool h)
    {
        historic = h;
        cam.backgroundColor = h ? new Color(.78f, .66f, .46f) : def.backdrop;
        UpdateVisibility(Mathf.Max(1, shotIndex + 1));
        sepia.color = new Color(.55f, .36f, .12f, h ? .20f : 0f);
        if (noticeText != null) noticeText.gameObject.SetActive(h || def.actorsAlwaysVisible);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            // Back on the history card returns to the end card; only Back on the end card (or mid-reel) leaves the reel.
            if (historyPanel != null && historyPanel.gameObject.activeSelf) { HideHistory(); return; }
            Close(); return;
        }
        if (!ready) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
        UpdateMasterTimelinePause();
        if (!done && !Paused)
        {
            t = HoldAtShowcase(t, masterDirector != null ? (float)masterDirector.time : t + dt * ReelRate);
            if (t >= def.TotalDuration - (masterDirector != null ? .001f : 0f)) { Evaluate(def.TotalDuration); Finish(); }
            else Evaluate(t);
        }
        if (flash >= 0f)
        {
            flash += Paused ? 0f : dt * ReelRate;
            float a = 1f - Mathf.Abs(flash - FlashTime * .5f) / (FlashTime * .5f);
            flashImg.color = new Color(1f, .93f, .75f, Mathf.Clamp01(a));
            if (flash >= FlashTime * .5f && flashShotApplied < 0f) { flashShotApplied = 1f; ApplyLook(pendingHistoric); }
            if (flash >= FlashTime) { flash = -1f; flashImg.color = new Color(1f, .93f, .75f, 0f); }
        }
        if (def.spinDegPerSec != 0f && churchInstance != null && !done && !Paused) churchInstance.transform.RotateAround(stage.position + def.stageOffset + Vector3.up * .1f, Vector3.up, def.spinDegPerSec * dt * ReelRate);
        float time = t;
        for (int i = 0; i < idles.Count; i++) idles[i].Tick(time);
        AnimateTitle();
        TickFigures(t);
        TickAmbient(t);
        if (singkabanDance != null) singkabanDance.Tick(t);
        if (!Paused) TickOverlays(dt * ReelRate);
        UpdatePlaybackHint();
        if (done && !Paused)
        {
            endCameraTime += dt * ReelRate;
            Vector3 drift = new Vector3(Mathf.Sin(endCameraTime * .4f) * .015f, Mathf.Sin(endCameraTime * .3f) * .008f, 0f);
            cam.transform.SetPositionAndRotation(endCameraPosition + endCameraRotation * drift, endCameraRotation);
        }
        TickReelMusic(false);
        TickStampSound(false);
    }

    bool pendingHistoric;

    void Evaluate(float time)
    {
        float acc = 0; int idx = def.shots.Length - 1; float local = 1f;
        for (int i = 0; i < def.shots.Length; i++)
        {
            var s = def.shots[i];
            if (time < acc + s.duration || i == def.shots.Length - 1) { idx = i; local = Mathf.Clamp01((time - acc) / s.duration); break; }
            acc += s.duration;
        }
        var shot = def.shots[idx];
        // Retain a small path velocity at the ends instead of easing into a frozen frame.
        float cameraLocal = shot.showcaseAt > 0f ? Mathf.Clamp01(local * shot.duration / shot.showcaseAt) : local;
        float e = Mathf.Lerp(Ease(shot, cameraLocal), cameraLocal, .1f);
        ShotCamera(shot, idx, e, time, out var pos, out var look, out float roll);
        if (Mathf.Abs(shot.orbitDegrees) > .01f) pos = look + Quaternion.Euler(0, shot.orbitDegrees * e, 0) * (pos - look);
        if (shot.sway > 0f)   // gentle handheld drift so the camera feels operated, not mechanical (fades out as the shot ends)
        {
            float w = shot.sway * .5f;
            float st = time * 1.1f;
            pos += new Vector3(Mathf.Sin(st * .9f), Mathf.Sin(st * 1.3f + 1f) * .6f, Mathf.Sin(st * .7f + 2f)) * w;
            look += new Vector3(Mathf.Sin(st * 1.1f + 3f), Mathf.Sin(st * .8f), 0f) * w * .5f;
        }
        var rotation = Quaternion.AngleAxis(WhipYaw(), Vector3.up) * Quaternion.LookRotation(look - pos, Vector3.up) * Quaternion.Euler(0, 0, roll);
        bool smoothCamera = idx == shotIndex && !Paused && !seekingCamera;
        float cameraBlend = smoothCamera ? 1f - Mathf.Exp(-Mathf.Min(Time.unscaledDeltaTime, .1f) / .14f) : 1f;
        cam.transform.SetPositionAndRotation(Vector3.Lerp(cam.transform.position, pos, cameraBlend), Quaternion.Slerp(cam.transform.rotation, rotation, cameraBlend));
        float fov = shot.fovTo > 0f ? Mathf.Lerp(shot.fov, shot.fovTo, e) : AutoFov(shot, e);
        cam.fieldOfView = FitFov(fov);
        ApplyMasterCamera();

        if (idx != shotIndex)
        {
            bool first = shotIndex < 0;
            shotIndex = idx;
            if (!StartTransition(shot, first) && shot.historic != historic && flash < 0f) { pendingHistoric = shot.historic; flashShotApplied = -1f; flash = 0f; }
            UpdateVisibility(idx + 1);
            dateText.text = idx == 0 && !string.IsNullOrEmpty(bumper) ? bumper : shot.dateCard ?? ""; captionText.text = shot.caption ?? "";
            bool cited = !string.IsNullOrEmpty(shot.cite);
            citeText.text = cited ? "SOURCE: " + shot.cite : "";
            MalolosUI.PlaceC(captionText.rectTransform, 345, cited ? 82 : 95, 640, cited ? 140 : 170);   // make room for the credit line
            titleStart = Time.unscaledTime;
            SetChip(shot);
        }
        UpdateCinematic(shot, time);
        float shotTime = local * shot.duration;
        TickChip(shot, shotTime);
        float fade = Mathf.Clamp01(Mathf.Min(shotTime / .4f, (shot.duration - shotTime) / .4f));
        dateGroup.alpha = string.IsNullOrEmpty(dateText.text) ? 0 : fade;
        captionGroup.alpha = string.IsNullOrEmpty(shot.caption) ? 0 : fade;
    }

    /// <summary>Easing by shot style: slow-in dolly, soft landing pullback, steady orbit.</summary>
    static float Ease(HeritageReelDefinition.Shot s, float t)
    {
        var kind = s.ease;
        if (kind == HeritageReelDefinition.Shot.EaseKind.Auto)
            kind = s.preset == "DollyIn" ? HeritageReelDefinition.Shot.EaseKind.EaseIn
                 : s.preset == "Pullback" || s.preset == "DetailCloseUp" || s.preset == "WideEstablish" ? HeritageReelDefinition.Shot.EaseKind.EaseOut
                 : HeritageReelDefinition.Shot.EaseKind.Smooth;
        switch (kind)
        {
            case HeritageReelDefinition.Shot.EaseKind.Linear: return t;
            case HeritageReelDefinition.Shot.EaseKind.EaseIn: return t * t * (3f - 2f * t) * .6f + t * t * .4f;       // builds, then settles
            case HeritageReelDefinition.Shot.EaseKind.EaseOut: return 1f - Mathf.Pow(1f - t, 2.2f);
            default: return t * t * (3f - 2f * t);
        }
    }

    /// <summary>A small default lens push on dolly-ins and a gentle widen on pullbacks, unless the shot sets its own fov end.</summary>
    static float AutoFov(HeritageReelDefinition.Shot s, float e) => s.preset == "DollyIn" ? Mathf.Lerp(s.fov, s.fov - 4f, e) : s.preset == "Pullback" ? Mathf.Lerp(s.fov, s.fov + 4f, e) : s.fov;

    /// <summary>The date card punches in (small overshoot) and the caption slides up, like a title being set down.</summary>
    void AnimateTitle()
    {
        if (dateText == null || captionPill == null) return;
        float u = Mathf.Clamp01((Time.unscaledTime - titleStart) / .42f);
        float pop = u >= 1f ? 1f : 1f + .16f * Mathf.Sin(u * Mathf.PI * 1.5f) * (1f - u);   // 0.. overshoot .. 1
        float grow = Mathf.SmoothStep(.8f, 1f, Mathf.Clamp01(u * 2.2f));
        dateText.rectTransform.localScale = Vector3.one * (grow * pop);
        if (!captionRestSet) { captionRest = captionPill.anchoredPosition; captionRestSet = true; }
        float slide = 1f - Mathf.Pow(1f - Mathf.Clamp01((Time.unscaledTime - titleStart - .12f) / .35f), 3f);
        captionPill.anchoredPosition = captionRest + new Vector2(0f, -26f * (1f - slide));
    }

    /// <summary>Keeps the authored horizontal framing reasonably intact on tall portrait phones.</summary>
    float FitFov(float fov)
    {
        float aspect = rt != null ? (float)rt.width / rt.height : 1.78f;
        if (aspect >= 1f) return fov;
        float hRef = 2f * Mathf.Atan(Mathf.Tan(fov * Mathf.Deg2Rad * .5f) * 1.5f);   // authored for ~3:2 framing
        float needed = 2f * Mathf.Atan(Mathf.Tan(hRef * .5f) / aspect) * Mathf.Rad2Deg;
        return Mathf.Clamp(Mathf.Lerp(fov, needed, .6f), fov, 70f);
    }

    // ------------------------------------------------------------------ exit

    public void Close()
    {
        if (closing) return;
        closing = true;
        onClosed?.Invoke();
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (loadingOverlay != null) Destroy(loadingOverlay.gameObject);   // closed while still loading
        DestroyMasterTimeline();
        DestroyReelMusic();
        if (cam != null) cam.targetTexture = null;
        if (rt != null) { rt.Release(); Destroy(rt); }
        if (vignetteTex != null) Destroy(vignetteTex);
        if (singkabanDance != null) singkabanDance.Dispose();
        DestroyV2();
        foreach (var m in mats) if (m != null) Destroy(m);
        mats.Clear();
        Resources.UnloadUnusedAssets();   // release the reel-only models (they were loaded just for this reel)
        if (!closing) { closing = true; onClosed?.Invoke(); }
    }
}








