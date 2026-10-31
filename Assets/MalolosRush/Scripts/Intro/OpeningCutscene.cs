using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The 12-second opening cutscene: a student drops his yellow STUDENT PASS in the college lobby, a helpful guard picks it up and runs after him,
/// the student misreads it and bolts out the door and down the stairs, the pass slips away again, and the camera swings into the real runner view.
/// It is a visual-only stage (OpeningStage + copies of the approved School Boy and Guard prefabs) built on the road behind the start line.
/// The real player, spawner and guard are never touched; SceneLoader owns when it plays and what happens afterwards.
/// Everything is driven by one clock (Evaluate(t)), so natural completion and SKIP share one Finish path.
/// Seven shots: A 0-1.6 lobby side wide + pass drop, B 1.6-3.1 ground insert, guard picks up, C 3.1-4.6 low guard chase, D 4.6-6.2 student panic,
/// E 6.2-8.2 down the stairs, F 8.2-9.7 the pass falls again, G 9.7-12 swing into the follow camera.
/// </summary>
public sealed class OpeningCutscene : MonoBehaviour
{
    public const string SeenKey = "MalolosRush.OpeningIntroSeen";
    public const float Duration = 12f;
    const float TA = 1.6f, TB = 3.1f, TC = 4.6f, TD = 6.2f, TE = 8.2f, TF = 9.7f;

    public static bool Active { get; private set; }
    /// <summary>Test hook: when >= 0 the cutscene is frozen at this time (seconds) instead of playing.</summary>
    public static float DebugHold = -1f;
    public static float LastMeasuredSeconds { get; private set; }
    public static string LastOutcome { get; private set; } = "";
    public static int StartedCount { get; private set; }

    static OpeningCutsceneConfig config;
    public static OpeningCutsceneConfig Config => config != null ? config : config = Resources.Load<OpeningCutsceneConfig>("OpeningCutsceneConfig");
    public static bool Seen { get => PlayerPrefs.GetInt(SeenKey, 0) == 1; set { PlayerPrefs.SetInt(SeenKey, value ? 1 : 0); PlayerPrefs.Save(); } }
    public static bool PlayOnMenuPlay { get => PlayerPrefs.GetInt("OpeningStoryOnPlay_v1", 1) == 1; set { PlayerPrefs.SetInt("OpeningStoryOnPlay_v1", value ? 1 : 0); PlayerPrefs.Save(); } }
    public static bool AutoPlayDue => !TestRun.Active && PlayOnMenuPlay && Config != null && Config.studentPrefab != null && Config.guardPrefab != null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Active = false; DebugHold = -1f; config = null; LastOutcome = ""; StartedCount = 0; }

    public bool Done { get; private set; }
    public bool Completed { get; private set; }     // true = ran to 12.0s, false = skipped / failed
    public float Time01 => Mathf.Clamp01(clock / Duration);
    public float Clock => clock;
    /// <summary>The SKIP button's action; also used by tests. Safe to call at any time, any number of times.</summary>
    public void RequestSkip() { if (!finished) skipRequested = true; }

    // ---- scene references
    PlayerController player; CameraFollow follow; Camera cam;
    Vector3 O, F, R; float groundY;
    GameObject student, guard, staff, pass;
    OpeningStage stage;
    Animator studentAnim, guardAnim;
    Transform studentModel, guardModel;
    readonly List<Canvas> hiddenCanvases = new();
    readonly List<Renderer> hiddenPlayerRenderers = new();
    float originalFov;
    bool followWasEnabled, started, finished, skipRequested;
    float clock, realStart;

    // ---- UI + audio
    Canvas uiCanvas; TMP_Text subtitle; CanvasGroup subtitleGroup, titleGroup;
    AudioSource audioSource;
    readonly List<(float t, AudioClip clip, float vol)> cues = new();
    int nextCue;

    // ---- motion tables. Student speed (m/s); distance is integrated so he is exactly on the start line at 12.0s.
    static readonly Vector2[] StudentSpeed = { new(0, 1.4f), new(4.3f, 1.4f), new(4.7f, 0), new(5.7f, 0), new(6.3f, 4f), new(8.2f, 5f), new(9.7f, 6.5f), new(12f, 18f) };
    const int Grid = 1200;
    readonly float[] cum = new float[Grid + 1];
    float total;
    float cardS;                                        // where the pass first lands
    const float LandS = -33.6f, LandLat = 3.0f;         // where it lands the second time (beside the road, on the sidewalk side)
    const float DropT = 0.9f, LandT = 1.25f, PickT = 2.65f, ReleaseT = 8.3f, SecondLandT = 9.0f;
    Vector3 handPos, camFPos;
    float guardAtCut = float.NaN;

    // ------------------------------------------------------------------ setup

    public static OpeningCutscene Create(Transform parent, PlayerController player, CameraFollow follow)
    {
        var go = new GameObject("OpeningCutscene");
        go.transform.SetParent(parent, false);
        var cut = go.AddComponent<OpeningCutscene>();
        if (!cut.Prepare(player, follow)) { Destroy(go); return null; }
        return cut;
    }

    bool Prepare(PlayerController p, CameraFollow f)
    {
        try
        {
            var cfg = Config;
            if (cfg == null || cfg.studentPrefab == null || cfg.guardPrefab == null || p == null || f == null)
            { Debug.LogError("[Intro] Missing config/prefab/player/camera - skipping the opening cutscene."); return false; }
            player = p; follow = f; cam = f.GetComponent<Camera>();
            if (cam == null) { Debug.LogError("[Intro] CameraFollow has no Camera."); return false; }
            O = p.transform.position; F = p.ForwardDirection; R = p.RightDirection; groundY = O.y;
            F.y = 0; F.Normalize(); R.y = 0; R.Normalize();

            for (int i = 1; i <= Grid; i++)
            { float t = i * (Duration / Grid); cum[i] = cum[i - 1] + SpeedAt(t - Duration / Grid * .5f) * (Duration / Grid); }
            total = cum[Grid];
            cardS = S(DropT) + 0.05f;

            stage = new OpeningStage(O, F, R, groundY); stage.Build();
            student = Clone(cfg.studentPrefab, "Intro_Student", cfg.studentController, out studentAnim, out studentModel);
            guard = Clone(cfg.guardPrefab, "Intro_Guard", cfg.guardController, out guardAnim, out guardModel);
            staff = Clone(cfg.guardPrefab, "Intro_Staff", cfg.guardController, out _, out _);       // the receptionist behind the desk
            staff.transform.SetPositionAndRotation(stage.W(OpeningStage.LobbyBack + 5.2f, -6.0f, OpeningStage.LobbyY), Quaternion.LookRotation(R));
            BuildPass(); BuildUi(); BuildAudio();

            foreach (var r in p.GetComponentsInChildren<Renderer>(true)) if (r.enabled) { hiddenPlayerRenderers.Add(r); r.enabled = false; }
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (c.isRootCanvas && c != uiCanvas && c.gameObject.scene == p.gameObject.scene && c.enabled) { hiddenCanvases.Add(c); c.enabled = false; }
            followWasEnabled = f.enabled; f.enabled = false;
            originalFov = cam.fieldOfView;
            Active = true;
            Evaluate(0f);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("[Intro] Setup failed: " + e);
            Cleanup();
            return false;
        }
    }

    GameObject Clone(GameObject prefab, string name, RuntimeAnimatorController controller, out Animator animator, out Transform model)
    {
        var root = new GameObject(name).transform;
        var visual = Instantiate(prefab, root);
        visual.name = prefab.name;
        visual.transform.localPosition = Vector3.zero; visual.transform.localRotation = Quaternion.identity;
        foreach (var c in visual.GetComponentsInChildren<Collider>(true)) Destroy(c);
        foreach (var rb in visual.GetComponentsInChildren<Rigidbody>(true)) Destroy(rb);
        foreach (var cc in visual.GetComponentsInChildren<CharacterController>(true)) Destroy(cc);
        foreach (var m in visual.GetComponentsInChildren<MonoBehaviour>(true)) m.enabled = false;   // visual only: no gameplay logic runs on these copies
        animator = visual.GetComponentInChildren<Animator>(true);
        if (animator != null)
        {
            animator.applyRootMotion = false;
            if (controller != null) animator.runtimeAnimatorController = controller;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Play(0, 0, Config.standingPoseTime);
            animator.speed = 0f;
        }
        model = visual.transform;
        return root.gameObject;
    }

    // ------------------------------------------------------------------ the Student Pass (generic yellow card, school name as text only)

    void BuildPass()
    {
        pass = new GameObject("Intro_StudentPass");
        const int w = 320, h = 200;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[w * h];
        Color32 clear = new(0, 0, 0, 0), ink = new Color32(0x16, 0x21, 0x40, 255), body = new Color32(0xFF, 0xD2, 0x1F, 255),
                band = new Color32(0xF2, 0xA9, 0x00, 255), cream = new Color32(0xFF, 0xF4, 0xDC, 255), grey = new Color32(0xC9, 0x9A, 0x10, 255);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int cx = Mathf.Min(x, w - 1 - x), cy = Mathf.Min(y, h - 1 - y);
                const int r = 26;
                bool inCorner = cx < r && cy < r;
                float d = inCorner ? Vector2.Distance(new Vector2(cx, cy), new Vector2(r, r)) : 0f;
                Color32 c;
                if (inCorner && d > r) c = clear;
                else if (inCorner ? d > r - 7 : (cx < 7 || cy < 7)) c = ink;
                else if (y > h - 66) c = band;
                else c = body;
                if (c.Equals(body))
                {
                    bool photo = x > 26 && x < 110 && y > 28 && y < 128;
                    if (photo) c = cream;
                    if (photo && (Vector2.Distance(new Vector2(x, y), new Vector2(68, 94)) < 15 || (y > 38 && y < 70 && Vector2.Distance(new Vector2(x, y), new Vector2(68, 38)) < 32))) c = grey;
                    if (x > 132 && x < 290 && ((y > 96 && y < 108) || (y > 66 && y < 78))) c = grey;
                }
                px[y * w + x] = c;
            }
        tex.SetPixels32(px); tex.Apply();
        const float width = 0.3f;
        var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), w / width);
        var face = new GameObject("Face", typeof(SpriteRenderer)); face.transform.SetParent(pass.transform, false);
        face.GetComponent<SpriteRenderer>().sprite = sprite;
        float ch = width * (h / (float)w);
        Text3D(face.transform, "STUDENT PASS", .17f, new Vector3(0, ch * .5f * .62f, -0.002f), width * .94f);
        Text3D(face.transform, OpeningStage.SchoolName, .075f, new Vector3(width * .17f, -ch * .5f * .5f, -0.002f), width * .5f);
        pass.SetActive(false);
    }

    static void Text3D(Transform parent, string text, float size, Vector3 localPos, float width)
    {
        var t = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshPro>();
        t.transform.SetParent(parent, false); t.transform.localPosition = localPos;
        t.font = MalolosUI.TitleFont; t.text = text; t.fontSize = size; t.color = MalolosUI.Ink;
        t.alignment = TextAlignmentOptions.Center; t.textWrappingMode = TextWrappingModes.NoWrap;
        t.rectTransform.sizeDelta = new Vector2(width, 0.1f); t.sortingOrder = 5;
    }

    // ------------------------------------------------------------------ UI (SKIP + subtitles + title)

    void BuildUi()
    {
        var root = new GameObject("IntroUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        uiCanvas = root.GetComponent<Canvas>(); uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay; uiCanvas.sortingOrder = 31000;   // under the loading screen (32000)
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(760f, 1350f); scaler.matchWidthOrHeight = 0f;
        float scale = Screen.width / 760f;
        Rect safe = Screen.safeArea;
        float safeTop = (Screen.height - safe.yMax) / scale, safeBottom = safe.yMin / scale;

        var pill = new GameObject("Subtitle", typeof(RectTransform), typeof(Image), typeof(CanvasGroup)).GetComponent<RectTransform>();
        pill.SetParent(root.transform, false);
        pill.anchorMin = pill.anchorMax = pill.pivot = new Vector2(.5f, 0f);
        pill.anchoredPosition = new Vector2(0, safeBottom + 190f); pill.sizeDelta = new Vector2(640f, 96f);
        var pillImg = pill.GetComponent<Image>(); pillImg.sprite = MalolosUI.Rounded; pillImg.type = Image.Type.Sliced; pillImg.color = MalolosUI.Glass; pillImg.raycastTarget = false;
        subtitleGroup = pill.GetComponent<CanvasGroup>(); subtitleGroup.alpha = 0; subtitleGroup.blocksRaycasts = false;
        subtitle = MalolosUI.Text(pill, "", 46, MalolosUI.TitleFont, Color.white); MalolosUI.Stretch(subtitle.rectTransform);
        subtitle.raycastTarget = false;

        var tg = new GameObject("Title", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
        tg.SetParent(root.transform, false);
        tg.anchorMin = tg.anchorMax = tg.pivot = new Vector2(.5f, 1f);
        tg.anchoredPosition = new Vector2(0, -(safeTop + 150f)); tg.sizeDelta = new Vector2(700f, 100f);
        titleGroup = tg.GetComponent<CanvasGroup>(); titleGroup.alpha = 0; titleGroup.blocksRaycasts = false;
        var title = MalolosUI.Text(tg, "MALOLOS RUSH", 70, MalolosUI.TitleFont, MalolosUI.Yellow); MalolosUI.Stretch(title.rectTransform);
        MalolosUI.Outlined(title, .26f, 1f); title.raycastTarget = false;

        var skip = new GameObject("Skip", typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<RectTransform>();
        skip.SetParent(root.transform, false);
        skip.anchorMin = skip.anchorMax = skip.pivot = new Vector2(1f, 1f);
        skip.anchoredPosition = new Vector2(-40f, -(safeTop + 40f)); skip.sizeDelta = new Vector2(210f, 92f);
        var img = skip.GetComponent<Image>(); img.sprite = MalolosUI.Rounded; img.type = Image.Type.Sliced; img.color = MalolosUI.Glass;
        skip.GetComponent<Button>().onClick.AddListener(() => skipRequested = true);
        var label = MalolosUI.Text(skip, "SKIP  >>", 40, MalolosUI.TitleFont, Color.white); MalolosUI.Stretch(label.rectTransform); label.raycastTarget = false;
    }

    // ------------------------------------------------------------------ audio (small original synthesized effects; respects mute + SFX volume)

    void BuildAudio()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 0f; audioSource.playOnAwake = false;
        var rustle = Synth("intro_rustle", .28f, (t, n) => (n * .5f) * Mathf.Sin(t * Mathf.PI / .28f) * .6f);
        var tap = Synth("intro_tap", .09f, (t, n) => (n * .7f + Mathf.Sin(t * 520f) * .3f) * Mathf.Exp(-t * 55f));
        var pick = Synth("intro_pickup", .16f, (t, n) => Mathf.Sin(t * Mathf.Lerp(700f, 1100f, t / .16f) * 6.28f) * (1f - t / .16f) * .5f);
        var step = Synth("intro_step", .09f, (t, n) => (Mathf.Sin(t * 95f * 6.28f) * .7f + n * .25f) * Mathf.Exp(-t * 38f));
        var gasp = Synth("intro_gasp", .32f, (t, n) => n * .55f * Mathf.Sin(t / .32f * Mathf.PI) * (0.4f + 0.6f * t / .32f));
        var sting = Synth("intro_sting", .75f, (t, n) =>
        {
            float f = t < .2f ? 523.25f : t < .4f ? 659.25f : 783.99f;
            return (Mathf.PingPong(t * f * 2f, 1f) * 2f - 1f) * .35f * Mathf.Exp(-(t % .2f) * 6f) * (t > .6f ? 1f - (t - .6f) / .15f : 1f);
        });
        cues.Add((0.3f, rustle, .5f)); cues.Add((DropT + .2f, tap, .6f)); cues.Add((LandT, tap, .8f));
        for (float t = 0.2f; t < 4.3f; t += .6f) cues.Add((t, step, .22f));
        cues.Add((PickT, pick, .7f));
        for (float t = 3.2f; t < 4.6f; t += .28f) cues.Add((t, step, .4f));
        cues.Add((4.75f, gasp, .8f));
        for (float t = 5.8f; t < 11.9f; t += Mathf.Lerp(.26f, .17f, (t - 5.8f) / 6.1f)) { cues.Add((t, step, .6f)); cues.Add((t + .05f, step, .3f)); }
        cues.Add((SecondLandT, tap, .8f));
        cues.Add((10.4f, sting, .75f));
        cues.Sort((a, b) => a.t.CompareTo(b.t));
    }

    static AudioClip Synth(string name, float seconds, Func<float, float, float> sample)
    {
        const int sr = 22050;
        var data = new float[Mathf.CeilToInt(seconds * sr)];
        var rng = new System.Random(name.GetHashCode());
        for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(sample(i / (float)sr, (float)(rng.NextDouble() * 2 - 1)), -1f, 1f);
        var clip = AudioClip.Create(name, data.Length, 1, sr, false); clip.SetData(data, 0);
        return clip;
    }

    void PlayCues(float t)
    {
        while (nextCue < cues.Count && cues[nextCue].t <= t)
        {
            var am = AudioManager.Instance;
            bool mute = am != null && am.IsMuted;
            if (!mute && audioSource != null && t - cues[nextCue].t < .25f)
                audioSource.PlayOneShot(cues[nextCue].clip, cues[nextCue].vol * (am != null ? am.SfxVolume : 1f));
            nextCue++;
        }
    }

    // ------------------------------------------------------------------ timeline

    float SpeedAt(float t)
    {
        for (int i = 1; i < StudentSpeed.Length; i++)
            if (t <= StudentSpeed[i].x) return Mathf.Lerp(StudentSpeed[i - 1].y, StudentSpeed[i].y, Mathf.InverseLerp(StudentSpeed[i - 1].x, StudentSpeed[i].x, t));
        return StudentSpeed[^1].y;
    }
    /// <summary>Student position along the road relative to the start line (negative = behind it).</summary>
    float S(float t)
    {
        float g = Mathf.Clamp(t, 0f, Duration) / Duration * Grid; int i = Mathf.Min((int)g, Grid - 1);
        return -(total - Mathf.Lerp(cum[i], cum[i + 1], g - i));
    }

    // The guard is staged on his own until the cut at 4.6 (waits by the door, walks to the pass, picks it up, sets off); after the cut
    // he is placed relative to the student (a gap that closes while the student freezes, then opens as the student bolts).
    float GuardPre(float t)
    {
        float standS = -49.3f, cardSpot = cardS - .25f;
        if (t < 1.7f) return standS;
        if (t < 2.3f) return Mathf.Lerp(standS, cardSpot, Mathf.SmoothStep(0, 1, (t - 1.7f) / .6f));
        if (t < 3.1f) return cardSpot;
        float u = t - 3.1f, ramp = .5f;
        return cardSpot + (u < ramp ? 2f * u * u / ramp : 4f * (u - ramp * .5f));
    }
    float GuardLatPre(float t) => t < 1.7f ? -1.8f : Mathf.Lerp(-1.8f, .1f, Mathf.SmoothStep(0, 1, (t - 1.7f) / .6f));
    float Gap(float t) => Mathf.Lerp(4.2f, 1.8f, Mathf.InverseLerp(TC, 5.7f, Mathf.Min(t, 5.7f)));
    float GuardSpeedPost(float t) => Mathf.Max(1.2f, Mathf.Min(4.4f, SpeedAt(t) * .9f));
    float GuardS(float t)
    {
        if (t < TC) return GuardPre(t);
        if (t <= 5.7f) return S(t) - Gap(t);
        if (float.IsNaN(guardAtCut)) guardAtCut = S(5.7f) - Gap(5.7f);
        float s = guardAtCut; const float dt = .02f;
        for (float x = 5.7f; x < t; x += dt) s += GuardSpeedPost(x + dt * .5f) * Mathf.Min(dt, t - x);
        return s;
    }

    static float Sm(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
    static float FL(float s) => OpeningStage.FloorY(s);
    Vector3 P(float s, float lat, float y) => O + F * s + R * lat + Vector3.up * (groundY + y);
    Vector3 OnFloor(float s, float lat) => P(s, lat, FL(s));

    void Evaluate(float t)
    {
        t = Mathf.Clamp(t, 0f, Duration);
        float s = S(t);

        // ---- student: shrugs the backpack, turns at the shout, freezes, flinches, bolts
        float yaw = 0f, pitch = 0f, roll = 0f;
        if (t > 4.3f) yaw = 180f * Sm(4.35f, 4.75f, t);
        if (t > 5.5f) yaw = 180f * (1f - Sm(5.5f, 5.8f, t));
        if (t > 4.7f && t < 5.7f)
        {
            pitch = -16f * Mathf.Sin(Mathf.Clamp01((t - 4.7f) / .5f) * Mathf.PI) - 6f;
            roll = Mathf.Sin(t * 34f) * 2.5f * Mathf.Clamp01((t - 5.0f) / .3f);
        }
        else if (t > .3f && t < .9f) roll = Mathf.Sin((t - .3f) / .6f * Mathf.PI) * 5f;
        student.transform.position = OnFloor(s, 0);
        student.transform.rotation = Quaternion.LookRotation(F) * Quaternion.Euler(0, yaw, 0);
        studentModel.localRotation = Quaternion.Euler(pitch, 0, roll);
        float vs = SpeedAt(t);
        if (studentAnim != null) studentAnim.speed = vs < .05f ? 0f : Mathf.Lerp(.4f, 1f, vs / 18f) * (vs < 2f ? .6f : 1f);

        // ---- guard
        float gs = GuardS(t);
        float lat = t < TC ? GuardLatPre(t) : Mathf.Lerp(.5f, .25f, Sm(5.7f, 8f, t));
        float gyaw = t < 2.95f ? 180f : t < 3.25f ? Mathf.Lerp(180f, 0f, Mathf.SmoothStep(0, 1, (t - 2.95f) / .3f)) : 0f;
        guard.transform.position = OnFloor(gs, lat);
        guard.transform.rotation = Quaternion.LookRotation(F) * Quaternion.Euler(0, gyaw, 0);
        float bend = t < 2.2f ? 0f : t < 2.6f ? Sm(2.2f, 2.6f, t) : 1f - Sm(2.7f, 3.05f, t);
        float vg = t < 1.7f ? 0f : t < 2.3f ? 1.3f : t < 3.1f ? 0f : t < TC ? Mathf.Min(4f, (t - 3.1f) * 8f) : t < 5.7f ? 2.5f : GuardSpeedPost(t);
        if (guardAnim != null) guardAnim.speed = vg < .05f ? 0f : Mathf.Clamp(vg / 5f, .35f, 1.05f);

        // bend to pick the pass up, then hold it out in the right hand until it slips (bone overrides after the Animator)
        if (guardAnim != null)
        {
            var spine = guardAnim.GetBoneTransform(HumanBodyBones.Spine); var hipB = guardAnim.GetBoneTransform(HumanBodyBones.Hips);
            Vector3 right = guard.transform.right;
            if (bend > 0f && spine != null) { spine.rotation = Quaternion.AngleAxis(48f * bend, right) * spine.rotation; if (hipB != null) hipB.rotation = Quaternion.AngleAxis(14f * bend, right) * hipB.rotation; }
            float armW = Sm(2.9f, 3.4f, t) * (1f - Sm(ReleaseT, ReleaseT + .4f, t));
            var arm = guardAnim.GetBoneTransform(HumanBodyBones.RightUpperArm); var fore = guardAnim.GetBoneTransform(HumanBodyBones.RightLowerArm);
            var hand = guardAnim.GetBoneTransform(HumanBodyBones.RightHand);
            float wave = t > 3.1f ? Mathf.Sin(t * 9f) * 8f : 0f;
            if (arm != null && fore != null && hand != null && armW > 0f)
            {
                Vector3 upperWant = (F * .45f - Vector3.up * .75f + R * .55f).normalized;
                Vector3 foreWant = (F * .85f - Vector3.up * .1f + R * .45f + Vector3.up * wave * .01f).normalized;
                arm.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation((fore.position - arm.position).normalized, upperWant), armW) * arm.rotation;
                fore.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation((hand.position - fore.position).normalized, foreWant), armW) * fore.rotation;
            }
        }

        UpdatePass(t, gs, lat);
        PoseCamera(t, s, gs, lat);
        UpdateOverlays(t);
    }

    void UpdatePass(float t, float gs, float lat)
    {
        handPos = guard.transform.position + Vector3.up * .5f;
        bool show = t >= DropT;
        pass.SetActive(show);
        if (!show) return;
        Quaternion flat = Quaternion.AngleAxis(-90f - 18f, Vector3.up) * Quaternion.LookRotation(F, Vector3.up) * Quaternion.Euler(90f, 0, 0);
        Vector3 ground1 = OnFloor(cardS, .45f) + Vector3.up * .02f;
        if (t < LandT)                                       // 1: slips out of the backpack pocket and flutters down
        {
            float tau = t - DropT;
            pass.transform.position = P(cardS, .45f, FL(cardS) + Mathf.Max(.02f, .5f - 4.9f * tau * tau));
            pass.transform.rotation = Quaternion.LookRotation(F) * Quaternion.Euler(70f + 220f * tau, 40f * tau, 25f * Mathf.Sin(tau * 14f));
        }
        else if (t < 2.35f)                                  // 2: lies on the lobby floor
        {
            pass.transform.position = ground1 + (t < LandT + .15f ? Vector3.up * Mathf.Sin((t - LandT) / .15f * Mathf.PI) * .03f : Vector3.zero);
            pass.transform.rotation = flat;
        }
        else if (t < ReleaseT)                               // 3: in the guard's hand
        {
            var bone = guardAnim != null ? guardAnim.GetBoneTransform(HumanBodyBones.RightHand) : null;
            Vector3 hand = bone != null ? bone.position + Vector3.up * .05f + R * .06f : guard.transform.position + Vector3.up * 1f + R * .4f;
            handPos = hand;
            float wave = t > 3.1f ? Mathf.Sin(t * 9f) * 12f : 0f;
            pass.transform.position = Vector3.Lerp(ground1, hand, Sm(2.35f, PickT + .3f, t));
            pass.transform.rotation = Quaternion.Slerp(flat, Quaternion.LookRotation(-R, Vector3.up) * Quaternion.Euler(0, 0, wave), Sm(2.35f, PickT + .3f, t));
        }
        else                                                 // 4: slips out again at the foot of the stairs and lands on the sidewalk side
        {
            float gsR = GuardS(ReleaseT);
            Vector3 from = OnFloor(gsR + .3f, GuardLatAt(ReleaseT) + .35f) + Vector3.up * .85f;
            Vector3 to = P(LandS, LandLat, FL(LandS) + .02f);
            float u = Mathf.Clamp01((t - ReleaseT) / (SecondLandT - ReleaseT));
            Vector3 pos = Vector3.Lerp(from, to, u * (2f - u)) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * .7f);
            pass.transform.position = pos;
            pass.transform.rotation = u < 1f ? Quaternion.LookRotation(F) * Quaternion.Euler(70f + 360f * u, 50f * u, 20f * Mathf.Sin(u * 12f)) : flat;
        }
    }
    float GuardLatAt(float t) => t < TC ? GuardLatPre(t) : Mathf.Lerp(.5f, .25f, Sm(5.7f, 8f, t));

    void PoseCamera(float t, float s, float gs, float lat)
    {
        Vector3 pos, look; float fov;
        if (t < TA)                                         // A: lobby side medium-wide; the pass falls behind him and the camera drifts to keep it
        {
            float k = t / TA;
            float cs = Mathf.Lerp(s - .15f, (s + cardS) * .5f, Sm(DropT, 1.3f, t));
            pos = P(cs, 5.2f - k * .4f, FL(cs) + 1.25f); look = P(cs, -.5f, FL(cs) + .75f); fov = 50f;
        }
        else if (t < TB)                                    // B: ground-level insert, tilts up from the pass to the guard's hand
        {
            float k = (t - TA) / (TB - TA);
            pos = P(cardS - .1f, 2.6f - .3f * k, FL(cardS) + .7f);
            look = Vector3.Lerp(P(cardS, .45f, FL(cardS) + .04f), handPos, Sm(2.35f, 2.95f, t)); fov = 44f;
        }
        else if (t < TC)                                    // C: low-angle medium of the guard, running at us, subtle push-in
        {
            float k = (t - TB) / (TC - TB);
            pos = P(gs + 1.0f, Mathf.Lerp(2.4f, 1.9f, k), FL(gs) + .3f); look = P(gs + .1f, lat, FL(gs) + .85f); fov = 46f;
        }
        else if (t < TD)                                    // D: over the student's shoulder, arcing to his panicked face; then he runs off from the held frame
        {
            float anchor = S(Mathf.Min(t, 5.6f)); float fa = FL(anchor);
            float k = Sm(4.7f, 5.5f, t);
            Vector3 a = P(anchor + .8f, .2f, fa + 1.05f), b = P(anchor - .95f, 1.05f, fa + .95f);
            pos = Vector3.Lerp(a, b, k) + R * (.3f * Mathf.Sin(k * Mathf.PI));
            Vector3 lg = P(gs, lat, FL(gs) + .95f), ls = P(anchor, 0, fa + .85f);
            look = Vector3.Lerp(lg, ls, Sm(4.8f, 5.4f, t)); fov = Mathf.Lerp(50f, 38f, k);
        }
        else if (t < TE)                                    // E: behind and above, following him down the stairs
        {
            float sc = s - 4.2f;
            pos = P(sc, .5f, FL(sc) + 1.9f); look = P(s + 1.0f, 0, FL(s) + .45f); fov = 52f;
        }
        else if (t < TF)                                    // F: from behind the guard's shoulder: the pass slips away and lands on the sidewalk
        {
            pos = CamFPos(); look = FLook(t); fov = 52f;
        }
        else                                                // G: one continuous swing into the real follow view
        {
            Vector3 fp = FollowPos(s), fl = FollowLook(s);
            float w = Sm(TF, Duration, t);
            pos = Vector3.Lerp(CamFPos(), fp, w); look = Vector3.Lerp(FLook(TF), fl, w); fov = Mathf.Lerp(52f, originalFov, w);
            // exact handoff: at 12.0s position, look and fov equal the follow camera's own start pose
        }
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
        cam.fieldOfView = fov;
    }

    bool camFSet;
    Vector3 CamFPos()
    {
        if (!camFSet) { float g = GuardS(TE) - 1.6f; camFPos = P(g, .7f, FL(g) + 1.35f); camFSet = true; }
        return camFPos;
    }
    Vector3 FLook(float t)
    {
        float s = S(t), k = Sm(8.4f, SecondLandT, t);
        return Vector3.Lerp(P(s + .3f, 0, FL(s) + .4f), P(LandS, LandLat * .9f, .25f), k);
    }

    Vector3 FollowPos(float s) => O + F * (s + follow.offset.z) + R * follow.offset.x + Vector3.up * follow.offset.y;
    Vector3 FollowLook(float s) => O + F * (s + follow.lookAheadDistance) + Vector3.up * follow.lookHeight;

    void UpdateOverlays(float t)
    {
        string line = t >= 3.2f && t < 4.5f ? "Hey! Wait!"
                    : t >= 4.8f && t < 6.0f ? "What did I do?!"
                    : t >= 6.5f && t < 7.8f ? "You dropped your—" : "";
        if (line.Length > 0) subtitle.text = line;
        subtitleGroup.alpha = line.Length > 0 ? 1f : 0f;
        titleGroup.alpha = Mathf.Clamp01((t - 10.2f) / .25f) * (1f - Mathf.Clamp01((t - 11.6f) / .35f));
    }

    // ------------------------------------------------------------------ run + finish

    /// <summary>Test hook: pose the whole stage at time t (and step the animators) without playing.</summary>
    public void EvaluateAt(float t)
    {
        clock = t;
        Evaluate(t);
        PlayableStep(studentAnim); PlayableStep(guardAnim);
        Evaluate(t);                      // re-applies bone poses and the pass on the freshly stepped skeleton
    }
    static void PlayableStep(Animator a) { if (a != null && a.isActiveAndEnabled) a.Update(.12f); }

    float pausedTotal, pausedAt = -1f;
    void OnApplicationPause(bool paused)
    {
        if (paused) pausedAt = Time.realtimeSinceStartup;
        else if (pausedAt >= 0f) { pausedTotal += Time.realtimeSinceStartup - pausedAt; pausedAt = -1f; }
    }
    void Start() { started = true; realStart = Time.realtimeSinceStartup; StartedCount++; }

    void Update()
    {
        if (Done) return;
        if (DebugHold >= 0f) { clock = DebugHold; return; }
        if (skipRequested) { Finish(false); return; }
        // Wall-clock driven so a hitching first frame cannot stretch the intro past 12 s (a slow frame drops animation frames instead);
        // time spent paused/unfocused is subtracted so leaving the app never fast-forwards the story.
        clock = Time.realtimeSinceStartup - realStart - pausedTotal;
        if (clock >= Duration) { clock = Duration; Finish(true); }
    }

    void LateUpdate()
    {
        if (Done || finished) return;
        PlayCues(clock);
        Evaluate(clock);          // after the Animator has updated this frame
    }

    /// <summary>Single, idempotent end: natural completion, SKIP, failure and scene teardown all come through here.</summary>
    public void Finish(bool completed)
    {
        if (finished) return;
        finished = true; Completed = completed;
        LastMeasuredSeconds = started ? Time.realtimeSinceStartup - realStart : 0f;
        LastOutcome = completed ? "completed" : "skipped";
        if (started) Seen = true;                    // only after it really started
        Cleanup();
        Done = true;
        Destroy(gameObject);                         // the driver itself goes too: nothing of the intro is left behind
    }

    void Cleanup()
    {
        Active = false;
        if (cam != null && originalFov > 0f) cam.fieldOfView = originalFov;
        if (follow != null) follow.enabled = followWasEnabled || follow.enabled;
        foreach (var r in hiddenPlayerRenderers) if (r != null) r.enabled = true;
        foreach (var c in hiddenCanvases) if (c != null) c.enabled = true;
        hiddenPlayerRenderers.Clear(); hiddenCanvases.Clear();
        if (student != null) Destroy(student);
        if (guard != null) Destroy(guard);
        if (staff != null) Destroy(staff);
        if (pass != null) Destroy(pass);
        if (stage != null) stage.Destroy();
        if (uiCanvas != null) Destroy(uiCanvas.gameObject);
        if (audioSource != null) audioSource.Stop();
    }

    void OnDestroy() { if (!finished) { finished = true; LastOutcome = "interrupted"; Cleanup(); } Done = true; }
}
