using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>
/// The 12-second opening cutscene: a student drops his yellow STUDENT PASS in the college lobby, a helpful guard picks it up and runs after him,
/// the student misreads it and bolts out the door and down the stairs, the student turns right, and the camera swings into the real runner view.
/// It is a visual-only stage (OpeningStage + copies of the approved School Boy and Guard prefabs) built on the road behind the start line.
/// The real player, spawner and guard are never touched; SceneLoader owns when it plays and what happens afterwards.
/// Everything is driven by one clock (Evaluate(t)), so natural completion and SKIP share one Finish path.
/// 8 seconds: 0-1.5 lobby wide + drop, 1.5-3.4 pickup, 3.4-4.4 chase shout, 4.4-5.6 panic, then a cut to the run: 5.6-8 swing into the follow camera.
/// </summary>
public sealed class OpeningCutscene : MonoBehaviour
{
    public const string SeenKey = "MalolosRush.OpeningIntroSeen";
    public const float Duration = 8f;          // DON, 8 Nov: no more than 8 seconds; the exit/stairs/turn scenes were cut
    const float CutT = 5.6f;                    // real time of the cut from the lobby panic to the run
    const float TA = 2f, TC = 4f, TD = 5.5f, TE = 8f, TF = 10f;   // story-clock shot boundaries (lobby shots only)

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
    ActorMotion studentMotion, guardMotion, staffMotion;
    Transform studentModel, guardModel;
    readonly List<Canvas> hiddenCanvases = new();
    readonly List<Renderer> hiddenPlayerRenderers = new();
    Transform hiddenSkinMount; bool skinMountWasActive;
    float originalFov;
    bool followWasEnabled, started, finished, skipRequested;
    float clock, realStart;

    // ---- UI + audio
    Canvas uiCanvas; TMP_Text subtitle; CanvasGroup subtitleGroup, titleGroup;
    AudioSource audioSource;
    readonly List<(float t, AudioClip clip, float vol)> cues = new();
    int nextCue;

    // ---- authored distance/speed knots put the student exactly on the start line at 12.0s.
    // (time, distance along exit path, speed). Cubic Hermite segments share velocities:
    // feet cross the doorway at 6.75, reach the stair foot at 8 and finish the right turn at 10.
    static readonly Vector3[] Motion = { new(0,-50.4f,1.2f), new(3.9f,-45.72f,1.2f),
        new(4.25f,-45.5f,0), new(5.5f,-45.5f,0), new(6.2f,-43.5f,4.7f),
        new(6.75f,OpeningStage.DoorS,5), new(7,OpeningStage.StairTop,4.6f),
        new(8,OpeningStage.StairEnd,4), new(8.5f,-33.7f,4.5f), new(10,-27,9), new(12,0,18) };
    float cardS;                                        // where the pass first lands
    const float DropT = 2.05f, LandT = 2.42f, PickT = 3.25f;
    Vector3 handPos;
    Sprite passSprite; Texture2D passTexture;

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
            O.y = 0; // ground elevation is applied once by OpeningStage.W.
            F.y = 0; F.Normalize(); R.y = 0; R.Normalize();

            cardS = S(DropT) + 0.05f;

            stage = new OpeningStage(O, F, R, groundY); stage.Build();
            student = Clone(cfg.studentPrefab, "Intro_Student", cfg.studentController, out studentAnim, out studentModel);
            studentModel.localScale *= 1.5f; // same fitted scale as the approved gameplay School Boy
            guard = Clone(cfg.guardPrefab, "Intro_Guard", cfg.guardController, out guardAnim, out guardModel);
            staff = Clone(cfg.guardPrefab, "Intro_Staff", cfg.guardController, out var staffAnim, out _);
            staff.transform.SetPositionAndRotation(stage.W(OpeningStage.DoorS - 4.5f, 4.0f, OpeningStage.LobbyY), Quaternion.LookRotation(-stage.Right(OpeningStage.DoorS)));
            studentMotion = new ActorMotion(studentAnim); guardMotion = new ActorMotion(guardAnim); staffMotion = new ActorMotion(staffAnim);
            BuildPass(); BuildUi(); BuildAudio();

            foreach (var r in p.GetComponentsInChildren<Renderer>(true)) if (r.enabled) { hiddenPlayerRenderers.Add(r); r.enabled = false; }
            // The equipped outfit (Presidential, Festival, ...) lives under the skin mount and can be swapped in AFTER this point,
            // which left it standing in the lobby. Switching the whole mount off hides today's outfit and any later swap.
            var skinController = p.GetComponent<PlayerSkinController>();
            if (skinController != null && skinController.visualMount != null)
            { hiddenSkinMount = skinController.visualMount; skinMountWasActive = hiddenSkinMount.gameObject.activeSelf; hiddenSkinMount.gameObject.SetActive(false); }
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
        passTexture = tex; passSprite = sprite;
        var face = new GameObject("Face", typeof(SpriteRenderer)); face.transform.SetParent(pass.transform, false);
        face.GetComponent<SpriteRenderer>().sprite = sprite;
        float ch = width * (h / (float)w);
        Text3D(face.transform, "STUDENT MUSEUM PASS", .12f, new Vector3(0, ch * .5f * .62f, -0.002f), width * .94f);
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
        // Soft, round sounds only (DON: the old noise bursts and the loud sting were jump scares). Every sound fades in over a few ms.
        float Fade(float t,float len)=>Mathf.Clamp01(t/.012f)*Mathf.Clamp01((len-t)/.04f);
        var rustle = Synth("intro_rustle", .3f, (t, n) => n * .06f * Mathf.Sin(t / .3f * Mathf.PI));
        var tap = Synth("intro_tap", .14f, (t, n) => Mathf.Sin(t * 170f * 6.28f) * Mathf.Exp(-t * 28f) * Fade(t, .14f) * .5f);
        var pick = Synth("intro_pickup", .2f, (t, n) => Mathf.Sin(t * Mathf.Lerp(520f, 700f, t / .2f) * 6.28f) * Fade(t, .2f) * .35f);
        var sting = Synth("intro_sting", .9f, (t, n) =>
        {
            float f = t < .25f ? 392f : t < .5f ? 494f : 587f;       // soft G-B-D chime, sine tones
            return Mathf.Sin(t * f * 6.28f) * Mathf.Exp(-(t % .25f) * 4f) * Fade(t, .9f) * .3f;
        });
        cues.Add((1.9f, rustle, .5f)); cues.Add((DropT + .2f, tap, .5f)); cues.Add((LandT, tap, .6f));
        cues.Add((PickT, pick, .5f));
        cues.Add((5.5f, sting, .5f));   // the cut to the run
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
            bool mute = am != null && (am.IsMuted || am.SfxMuted);
            if (!mute && audioSource != null && t - cues[nextCue].t < .25f)
                audioSource.PlayOneShot(cues[nextCue].clip, cues[nextCue].vol * (am != null ? am.EffectiveSfxVolume : 1f));
            nextCue++;
        }
    }

    // ------------------------------------------------------------------ timeline

    static float Sm(float a,float b,float t) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    float S(float t)
    {
        t=Mathf.Clamp(t,0,Duration);
        for(int i=1;i<Motion.Length;i++) if(t<=Motion[i].x)
        {
            var a=Motion[i-1];var b=Motion[i];float dt=b.x-a.x,u=(t-a.x)/dt,u2=u*u,u3=u2*u;
            return (2*u3-3*u2+1)*a.y+(u3-2*u2+u)*dt*a.z+(-2*u3+3*u2)*b.y+(u3-u2)*dt*b.z;
        }
        return 0;
    }
    float SpeedAt(float t) => Mathf.Max(0,(S(Mathf.Min(Duration,t+.005f))-S(Mathf.Max(0,t-.005f)))/(Mathf.Min(Duration,t+.005f)-Mathf.Max(0,t-.005f)));
    static float FL(float s) => OpeningStage.FloorY(s);
    Vector3 P(float s,float lat,float y) => stage.W(s,lat,y);
    Vector3 OnFloor(float s,float lat) => P(s,lat,FL(s));
    float GuardS(float t)
    {
        float start=cardS-.8f;
        if(t<2.5f)return Mathf.Lerp(start,cardS-.25f,Sm(2.15f,2.5f,t));
        if(t<3.45f)return cardS-.25f;
        if(t<5.5f)return Mathf.Lerp(cardS-.25f,S(5.5f)-1.6f,Sm(3.45f,5.5f,t));
        return S(Mathf.Max(5.5f,t-.55f))-1.6f;
    }
    float GuardLatAt(float t) => Mathf.Lerp(1.8f,.25f,Sm(2.15f,2.65f,t));
    // More time to establish the school; the sidewalk/road approach now occupies 2.5s.
    // Remap the shared story clock so actors, camera, card and captions stay synchronized.
    static float StoryTime(float t)
    {
        if(t<1.5f)return t*(2f/1.5f);                 // establish the lobby and the drop quickly
        if(t<CutT)return 2f+(t-1.5f)*(3.5f/(CutT-1.5f));
        return 5.5f+(t-CutT);                          // after the cut the story clock simply runs on
    }
    // After the cut the student is already running on the real road toward the start line.
    // Hermite from (CutT, -31 m, 8 m/s) to (Duration, 0 m, 18 m/s): the same state the gameplay run starts in.
    const float PostStart=-31f;
    static float S2(float t)
    {
        float dt=Duration-CutT,u=Mathf.Clamp01((t-CutT)/dt),u2=u*u,u3=u2*u;
        return (2*u3-3*u2+1)*PostStart+(u3-2*u2+u)*dt*8f+(-2*u3+3*u2)*0f+(u3-u2)*dt*18f;
    }
    void EvaluatePost(float real)
    {
        float t=StoryTime(real),s=S2(real),vs=Mathf.Max(0,(S2(real+.005f)-S2(real-.005f))/.01f);
        studentMotion?.Sample(real,s-PostStart,vs);
        student.transform.SetPositionAndRotation(OnFloor(s,0),Quaternion.LookRotation(stage.Forward(s)));
        studentModel.localRotation=Quaternion.identity;
        guard.SetActive(false);pass.SetActive(false);   // the guard and pass stay behind in the lobby
        float u=Sm(CutT,Duration,real);
        var a=new ShotPose(P(s-3.2f,-3f,FL(s)+2.1f),P(s+.9f,0,FL(s)+.95f),58);
        var pose=new ShotPose(Vector3.Lerp(a.pos,FollowPos(s),u),Vector3.Lerp(a.look,FollowLook(s),u),Mathf.Lerp(a.fov,originalFov,u));
        cam.transform.SetPositionAndRotation(pose.pos,Quaternion.LookRotation(pose.look-pose.pos,Vector3.up));cam.fieldOfView=pose.fov;
        UpdateOverlays(t);
    }
    void Evaluate(float t)
    {
        if(t>=CutT){EvaluatePost(t);return;}
        guard.SetActive(true);
        t=StoryTime(t);
        t=Mathf.Clamp(t,0,Duration);float s=S(t),gs=GuardS(t),lat=GuardLatAt(t),vs=SpeedAt(t);
        studentMotion?.Sample(t,s-Motion[0].y,vs);
        float vg=(GuardS(t+.01f)-GuardS(Mathf.Max(0,t-.01f)))/.02f;
        guardMotion?.Sample(t,gs-GuardS(0),Mathf.Max(0,vg));staffMotion?.Sample(t,0,0);
        float yaw=180*Sm(4,4.45f,t)*(1-Sm(5.1f,5.5f,t));
        float recoil=Sm(4.35f,4.6f,t)*(1-Sm(4.85f,5.4f,t));
        student.transform.SetPositionAndRotation(OnFloor(s,0),Quaternion.LookRotation(stage.Forward(s))*Quaternion.Euler(0,yaw,0));
        studentModel.localRotation=Quaternion.Euler(-9*recoil,0,2*Mathf.Sin(t*13)*recoil);
        guard.transform.SetPositionAndRotation(OnFloor(gs,lat),Quaternion.LookRotation(stage.Forward(gs)));
        if(guardAnim!=null && guardAnim.isHuman)
        {
            float bend=Sm(2.55f,3.05f,t)*(1-Sm(3.2f,3.65f,t));
            var hips=guardAnim.GetBoneTransform(HumanBodyBones.Hips);var spine=guardAnim.GetBoneTransform(HumanBodyBones.Spine);
            var lf=guardAnim.GetBoneTransform(HumanBodyBones.LeftFoot);var rf=guardAnim.GetBoneTransform(HumanBodyBones.RightFoot);
            Vector3 lp=lf!=null?lf.position:Vector3.zero,rp=rf!=null?rf.position:Vector3.zero;
            Quaternion lr=lf!=null?lf.rotation:Quaternion.identity,rr=rf!=null?rf.rotation:Quaternion.identity;
            if(hips!=null)hips.position-=Vector3.up*(bend*.37f);
            if(spine!=null)spine.rotation=Quaternion.AngleAxis(55*bend,guard.transform.right)*spine.rotation;
            if(bend>0)
            {
                SolveLimb(guardAnim.GetBoneTransform(HumanBodyBones.LeftUpperLeg),guardAnim.GetBoneTransform(HumanBodyBones.LeftLowerLeg),lf,lp,guard.transform.forward,1);
                SolveLimb(guardAnim.GetBoneTransform(HumanBodyBones.RightUpperLeg),guardAnim.GetBoneTransform(HumanBodyBones.RightLowerLeg),rf,rp,guard.transform.forward,1);
                if(lf!=null)lf.rotation=lr;if(rf!=null)rf.rotation=rr;
            }
            var arm=guardAnim.GetBoneTransform(HumanBodyBones.RightUpperArm);var fore=guardAnim.GetBoneTransform(HumanBodyBones.RightLowerArm);var hand=guardAnim.GetBoneTransform(HumanBodyBones.RightHand);
            if(arm!=null && fore!=null && hand!=null)
            {
                float reach=Sm(2.65f,3.05f,t)*(1-Sm(3.2f,3.65f,t));
                Vector3 target=OnFloor(cardS,.45f)+Vector3.up*.04f;float hold=Sm(3.25f,3.7f,t);
                Vector3 held=guard.transform.position+guard.transform.forward*.6f+guard.transform.right*.26f+Vector3.up*(1.12f+Mathf.Sin(t*7)*.035f);
                target=Vector3.Lerp(target,held,hold);float w=Mathf.Max(reach,hold);
                SolveLimb(arm,fore,hand,target,guard.transform.right+guard.transform.forward*.25f,w);
            }
        }
        UpdatePass(t,gs,lat);PoseCamera(t,s,gs,lat);UpdateOverlays(t);
    }
    static void SolveLimb(Transform upper,Transform lower,Transform end,Vector3 target,Vector3 hint,float weight)
    {
        if(upper==null||lower==null||end==null||weight<=0)return;
        Vector3 origin=upper.position,delta=target-origin;
        float a=Vector3.Distance(origin,lower.position),b=Vector3.Distance(lower.position,end.position);
        float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.001f,a+b-.001f);
        Vector3 direction=delta.normalized,bend=Vector3.ProjectOnPlane(hint,direction).normalized;
        float x=(a*a-b*b+d*d)/(2*d),height=Mathf.Sqrt(Mathf.Max(0,a*a-x*x));
        Vector3 joint=origin+direction*x+bend*height;
        upper.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(lower.position-origin,joint-origin),weight)*upper.rotation;
        lower.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(end.position-lower.position,origin+direction*d-lower.position),weight)*lower.rotation;
    }
    void UpdatePass(float t,float gs,float lat)
    {
        handPos=guard.transform.position+Vector3.up*1.1f;
        pass.SetActive(t>=DropT);if(t<DropT)return;
        var facing=Quaternion.LookRotation(stage.Forward(cardS));Quaternion flat=facing*Quaternion.Euler(90,0,18);
        Vector3 ground=OnFloor(cardS,.45f)+Vector3.up*.025f;
        if(t<LandT)
        {
            float u=(t-DropT)/(LandT-DropT);pass.transform.position=ground+Vector3.up*(.7f*(1-u*u));
            pass.transform.rotation=Quaternion.Slerp(facing*Quaternion.Euler(20,0,30),flat,u);
        }
        else
        {
            var bone=guardAnim!=null && guardAnim.isHuman?guardAnim.GetBoneTransform(HumanBodyBones.RightHand):null;
            handPos=bone!=null?bone.position:handPos;float u=Sm(3.02f,3.5f,t);
            pass.transform.position=Vector3.Lerp(ground,handPos,u);
            pass.transform.rotation=Quaternion.Slerp(flat,Quaternion.LookRotation(-stage.Right(gs))*Quaternion.Euler(0,0,Mathf.Sin(t*7)*5),u);
        }
    }
    struct ShotPose
    {
        public Vector3 pos,look;public float fov;
        public ShotPose(Vector3 p,Vector3 l,float f){pos=p;look=l;fov=f;}
    }
    ShotPose Shot(int shot,float t)
    {
        float s=S(t);
        switch(shot)
        {
            case 0:return new ShotPose(P(-51.2f,-2.9f,FL(s)+2.35f),P(-45.5f,1.6f,FL(s)+2.1f),76);
            case 1:return new ShotPose(P(cardS+.85f,-1.65f,FL(cardS)+.65f),Vector3.Lerp(P(cardS,.45f,FL(cardS)+.06f),handPos+Vector3.up*.16f,Sm(2.85f,3.8f,t)),48);
            case 2:
                float k=Sm(4,4.65f,t);
                return new ShotPose(Vector3.Lerp(P(s+.8f,-1.4f,FL(s)+1.4f),P(s-1.5f,-1,FL(s)+1.2f),k),Vector3.Lerp(P(GuardS(t),GuardLatAt(t),FL(GuardS(t))+1.1f),P(s,0,FL(s)+1.13f),k),Mathf.Lerp(55,48,k));
            case 3:
                float side=Sm(6.85f,7.3f,t);
                return new ShotPose(Vector3.Lerp(P(s-2.8f,-.65f,FL(s-2.8f)+1.9f),P(s-1,-4.2f,FL(s)+2.1f),side),P(s+.3f,0,FL(s)+.7f),60);
            default:return new ShotPose(P(s-2.8f,-3.2f,FL(s)+2.1f),P(s+.9f,0,FL(s)+.95f),58);
        }
    }
    void PoseCamera(float t,float s,float gs,float lat)
    {
        ShotPose pose;
        if(t>=TF)
        {
            var a=Shot(4,t);float u=Sm(TF,Duration,t);
            pose=new ShotPose(Vector3.Lerp(a.pos,FollowPos(s),u),Vector3.Lerp(a.look,FollowLook(s),u),Mathf.Lerp(a.fov,originalFov,u));
        }
        else
        {
            int shot=t<TA?0:t<TC?1:t<TD?2:t<TE?3:4;pose=Shot(shot,t);
            if(shot>0)
            {
                float begin=shot==1?TA:shot==2?TC:shot==3?TD:TE;float u=Sm(begin,begin+.3f,t);var prev=Shot(shot-1,t);
                pose=new ShotPose(Vector3.Lerp(prev.pos,pose.pos,u),Vector3.Lerp(prev.look,pose.look,u),Mathf.Lerp(prev.fov,pose.fov,u));
            }
        }
        cam.transform.SetPositionAndRotation(pose.pos,Quaternion.LookRotation(pose.look-pose.pos,Vector3.up));cam.fieldOfView=pose.fov;
    }
    Vector3 FollowPos(float s) => OnFloor(s,0)+stage.Forward(s)*follow.offset.z+stage.Right(s)*follow.offset.x+Vector3.up*follow.offset.y;
    Vector3 FollowLook(float s) => OnFloor(s,0)+stage.Forward(s)*follow.lookAheadDistance+Vector3.up*follow.lookHeight;
    void UpdateOverlays(float t)
    {
        string line=t>=3.5f && t<4.4f?"Hey! Wait!":t>=4.45f && t<5.45f?"What did I do?!":t>=6.1f && t<7.3f?"You dropped your—":"";
        if(line.Length>0)subtitle.text=line;subtitleGroup.alpha=line.Length>0?1:0;
        titleGroup.alpha=Sm(6.3f,6.6f,t)*(1-Sm(7.3f,7.6f,t));   // story clock: shows from just after the cut
    }
    // Distance-driven humanoid clips on visual copies only, sampled before procedural pickup.
    sealed class ActorMotion
    {
        PlayableGraph graph;AnimationMixerPlayable mixer;
        AnimationClipPlayable idle,walk,run;AnimationClip idleClip,walkClip,runClip;
        public ActorMotion(Animator animator)
        {
            if(animator==null || !animator.isHuman)return;
            animator.speed=1;
            foreach(var clip in animator.runtimeAnimatorController.animationClips)if(clip.name.IndexOf("Run",StringComparison.OrdinalIgnoreCase)>=0){runClip=clip;break;}
            foreach(var clip in Resources.LoadAll<AnimationClip>("ReelClips/Walk_A"))if(clip.humanMotion){walkClip=clip;break;}
            foreach(var clip in Resources.LoadAll<AnimationClip>("ReelClips/Idle"))if(clip.humanMotion){idleClip=clip;break;}
            if(runClip==null)return;walkClip=walkClip!=null?walkClip:runClip;idleClip=idleClip!=null?idleClip:runClip;
            graph=PlayableGraph.Create("OpeningActor");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);mixer=AnimationMixerPlayable.Create(graph,3);
            idle=AnimationClipPlayable.Create(graph,idleClip);walk=AnimationClipPlayable.Create(graph,walkClip);run=AnimationClipPlayable.Create(graph,runClip);
            graph.Connect(idle,0,mixer,0);graph.Connect(walk,0,mixer,1);graph.Connect(run,0,mixer,2);
            AnimationPlayableOutput.Create(graph,"IntroVisual",animator).SetSourcePlayable(mixer);graph.Play();
        }
        public void Sample(float t,float distance,float speed)
        {
            if(!graph.IsValid())return;float moving=Sm(.02f,.7f,speed),sprint=Sm(1.7f,4.8f,speed);
            mixer.SetInputWeight(0,1-moving);mixer.SetInputWeight(1,moving*(1-sprint));mixer.SetInputWeight(2,moving*sprint);
            idle.SetTime(t%idleClip.length);walk.SetTime((distance/1.35f%1)*walkClip.length);
            // The runner's stylized 18+ m/s travel must not turn the legs into a 6-cycle/s blur.
            // Match normal gameplay cadence and arrive at the Run clip's start phase at handoff.
            run.SetTime(Mathf.Repeat((t-Duration)*1.08f,runClip.length));graph.Evaluate(0);
        }
        public void Destroy(){if(graph.IsValid())graph.Destroy();}
    }

    // ------------------------------------------------------------------ run + finish

    /// <summary>Test hook: pose the whole stage at time t (and step the animators) without playing.</summary>
    public void EvaluateAt(float t)
    {
        clock = t;
        Evaluate(t);
    }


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
        if (clock >= Duration) { clock = Duration; Evaluate(Duration); Finish(true); }
    }

    /// <summary>The real runner stands at the start line the whole time. Hide it every frame, so an outfit that is swapped in
    /// late (Presidential, Festival, ...) or anything that re-enables a renderer can never show up in the intro.</summary>
    void KeepRunnerHidden()
    {
        if (player == null) return;
        if (hiddenSkinMount != null && hiddenSkinMount.gameObject.activeSelf) hiddenSkinMount.gameObject.SetActive(false);
        foreach (var r in player.GetComponentsInChildren<Renderer>(true))
            if (r.enabled) { hiddenPlayerRenderers.Add(r); r.enabled = false; }
    }

    void LateUpdate()
    {
        if (Done || finished) return;
        KeepRunnerHidden();
        PlayCues(StoryTime(clock));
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
        if (!completed && stage != null && cam != null)
            cam.transform.SetPositionAndRotation(FollowPos(0), Quaternion.LookRotation(FollowLook(0)-FollowPos(0)));
        Cleanup();
        Done = true;
        Destroy(gameObject);                         // the driver itself goes too: nothing of the intro is left behind
    }

    void Cleanup()
    {
        Active = false;
        if (cam != null && originalFov > 0f) cam.fieldOfView = originalFov;
        if (follow != null) follow.enabled = followWasEnabled || follow.enabled;
        if (hiddenSkinMount != null) hiddenSkinMount.gameObject.SetActive(skinMountWasActive); hiddenSkinMount = null;
        foreach (var r in hiddenPlayerRenderers) if (r != null) r.enabled = true;
        foreach (var c in hiddenCanvases) if (c != null) c.enabled = true;
        hiddenPlayerRenderers.Clear(); hiddenCanvases.Clear();
        studentMotion?.Destroy(); guardMotion?.Destroy(); staffMotion?.Destroy();
        if (passSprite != null) Destroy(passSprite); if (passTexture != null) Destroy(passTexture);
        if (audioSource != null) audioSource.Stop();
        var clips = new HashSet<AudioClip>(); foreach (var cue in cues) clips.Add(cue.clip);
        foreach (var clip in clips) if (clip != null) Destroy(clip); cues.Clear();
        if (student != null) Destroy(student);
        if (guard != null) Destroy(guard);
        if (staff != null) Destroy(staff);
        if (pass != null) Destroy(pass);
        if (stage != null) stage.Destroy();
        if (uiCanvas != null) Destroy(uiCanvas.gameObject);
    }

    void OnDestroy() { if (!finished) { finished = true; LastOutcome = "interrupted"; Cleanup(); } Done = true; }
}
