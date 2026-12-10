using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;
using UnityEngine.UI;

/// <summary>21 Nov 2026: the Lakas combo meter's public entry points (safe when RunFun does not exist yet).</summary>
public static class Lakas
{
    /// <summary>A trick fills the meter by 'amount' (0..1 of one level).</summary>
    public static void Add(float amount, string why) { if (RunFun.Instance != null) RunFun.Instance.AddLakas(amount, why); }
    /// <summary>A hit (shield or bike took it): the meter drops back to x1.</summary>
    public static void Break() { if (RunFun.Instance != null) RunFun.Instance.BreakLakas(); }
    public static int Multiplier => RunFun.Instance != null ? RunFun.Instance.Mult : 1;
}

/// <summary>
/// 21 Nov 2026 (DON: "more features and effects, more entertaining"; he picked all four):
///  1. LAKAS combo meter: near misses, clean jumps/slides, pad launches, roof landings, coin streaks, right gate answers and sabit fill it.
///     Full = next level x2 -> x3 -> x5. While above x1 every metre run scores extra (mult - 1) points and every trick scores x mult.
///     6 s without a trick, or a hit the shield/bike took, drops it to x1. x3+ glows the screen edge, x5 puts fire at the runner's feet.
///  2. Close call: RunFeedback's late dodge past something tall slows time to 0.3 for half a second, kicks the camera in, "MUNTIK NA!" (+50 x mult).
///  3. Sabit: swipe up right behind a moving same-direction vehicle in your lane = hang on its back for SabitSeconds. It carries you (safe),
///     clears the road ahead of it, then speeds off; a left/right swipe jumps off early.
///  4. Fireworks (paputok in the sky ahead: rocket, then a ball of glowing festival-colour sparks) at every 1,000 m, Lakas x5, a 3-gate streak and
///     a finished run goal; a cheering crowd (the other runner outfits, playing the reels' Cheer clip) on both sidewalks at big moments.
/// Created once per run scene by RelicSetHUD (RunFun.Ensure).
/// </summary>
public sealed class RunFun : MonoBehaviour
{
    public static RunFun Instance { get; private set; }
    public static void Ensure()
    {
        if (Instance != null) return;
        var go = new GameObject("RunFun");
        Instance = go.AddComponent<RunFun>();
        var cv = ShowcaseQuiz.MakeCanvas(go); cv.sortingOrder = 186;
        var gr = go.GetComponent<GraphicRaycaster>(); if (gr != null) gr.enabled = false;
        Instance.BuildUi();
        RunFeedback.Trick += Instance.OnTrick;
        RunGoals.Completed += Instance.OnGoal;
    }
    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        RunFeedback.Trick -= OnTrick; RunGoals.Completed -= OnGoal;
        if (graphs != null) foreach (var g in graphs) if (g.IsValid()) g.Destroy();
    }

    public static void Fireworks(int rockets) { if (Instance != null) Instance.QueueFireworks(rockets); }
    public static void Crowd() { if (Instance != null) Instance.SpawnCrowd(); }

    PlayerController player;
    float lastDistance;

    void Update()
    {
        if (player == null) { player = FindFirstObjectByType<PlayerController>(); if (player == null) return; }
        // a new run: the distance dropped
        if (player.CurrentDistance + 5f < lastDistance) ResetRun();
        lastDistance = player.CurrentDistance;
        bool live = !player.IsGameOver && Time.timeScale > 0f && !SceneLoader.IsGameplaySuspended;
        TickLakas(live);
        TickCloseCall();
        TickSabit(live);
        TickFireworks();
        TickCrowd();
        if (live && player.CurrentDistance >= nextMilestone) { nextMilestone += 1000f; QueueFireworks(3); RunFx.Say(Mathf.RoundToInt(nextMilestone - 1000f) + " m!", new Color(1f, .85f, .3f)); }
        if (player.IsGameOver && Mult > 1) { level = 0; fill = 0f; }
    }

    void LateUpdate() { LateSabit(); }

    void ResetRun()
    {
        level = 0; fill = 0f; lastTrickAt = -99f; distanceCarry = 0f; nextMilestone = 1000f;
        EndSabit(false);
        foreach (var p in crowd) if (p.go != null) p.go.SetActive(false);
    }

    // =====================================================================================================  1. LAKAS
    static readonly int[] Mults = { 1, 2, 3, 5 };
    int level; float fill, lastTrickAt = -99f, distanceCarry, nextMilestone = 1000f, lastBonusDistance;
    public int Mult => Mults[level];
    const float DecaySeconds = 6f;
    RectTransform meter, barFill; TMP_Text multText, meterLabel; Image meterBg; Image[] edges = new Image[4];
    float meterPulse, edgeA;

    void BuildUi()
    {
        var root = MalolosUI.Rect(transform, "Root"); MalolosUI.Stretch(root);
        // screen-edge glow (x3 and up)
        var grad = Gradient();
        for (int i = 0; i < 4; i++)
        {
            var img = MalolosUI.Img(root, "Edge" + i, grad, new Color(1f, .5f, .1f, 0f)); img.raycastTarget = false; img.preserveAspect = false;
            var rt = img.rectTransform;
            // the gradient is bright at its local left edge (x = 0, the pivot); each band is rotated so that side sits on a screen edge
            rt.pivot = new Vector2(0f, .5f);
            if (i < 2)
            {
                float x = i == 0 ? 0f : 1f;
                rt.anchorMin = new Vector2(x, 0f); rt.anchorMax = new Vector2(x, 1f); rt.sizeDelta = new Vector2(90f, 0f);
                rt.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? 0f : 180f);
            }
            else
            {
                float y = i == 2 ? 0f : 1f;
                rt.anchorMin = rt.anchorMax = new Vector2(.5f, y); rt.sizeDelta = new Vector2(90f, 2400f);
                rt.localRotation = Quaternion.Euler(0f, 0f, i == 2 ? 90f : -90f);
            }
            rt.anchoredPosition = Vector2.zero;
            edges[i] = img; img.gameObject.SetActive(false);
        }
        // the meter: top-right under the pause button
        meterBg = MalolosUI.Img(root, "Lakas", MalolosUI.Rounded, new Color32(14, 22, 34, 215)); meterBg.raycastTarget = false;
        meter = meterBg.rectTransform; meter.anchorMin = meter.anchorMax = meter.pivot = new Vector2(1f, 1f);
        meter.sizeDelta = new Vector2(250f, 86f); meter.anchoredPosition = new Vector2(-26f, -232f);
        meterLabel = MalolosUI.Text(meter, "LAKAS", 22, MalolosUI.TitleFont, new Color32(250, 244, 230, 255)); MalolosUI.PlaceC(meterLabel.rectTransform, 64f, 24f, 110f, 26f);
        multText = MalolosUI.Text(meter, "x1", 52, MalolosUI.TitleFont, MalolosUI.Yellow); MalolosUI.Outlined(multText, .22f, .6f);
        MalolosUI.PlaceC(multText.rectTransform, 190f, 40f, 100f, 60f);
        var barBack = MalolosUI.Img(meter, "BarBack", MalolosUI.Rounded, new Color(1f, 1f, 1f, .18f)); MalolosUI.PlaceC(barBack.rectTransform, 74f, 58f, 120f, 16f);
        var fillImg = MalolosUI.Img(barBack.rectTransform, "Fill", MalolosUI.Rounded, MalolosUI.Yellow);
        barFill = fillImg.rectTransform; barFill.anchorMin = barFill.anchorMax = barFill.pivot = new Vector2(0f, .5f); barFill.sizeDelta = new Vector2(0f, 16f); barFill.anchoredPosition = Vector2.zero;
        foreach (var g in meter.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        meter.gameObject.SetActive(false);
    }

    static Sprite Gradient()
    {
        const int n = 64; var tex = new Texture2D(n, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int x = 0; x < n; x++) { float a = 1f - x / (n - 1f); tex.SetPixel(x, 0, new Color(1, 1, 1, a * a)); }
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, n, 1), new Vector2(.5f, .5f), 100f);
    }

    public void AddLakas(float amount, string why)
    {
        if (player == null || player.IsGameOver) return;
        lastTrickAt = Time.time;
        var gm = GameManager.Instance; if (gm != null) gm.AddBonusScore(Mathf.RoundToInt(amount * 100f) * Mult);
        if (level >= Mults.Length - 1) { fill = 1f; meterPulse = 1f; return; }
        fill += amount;
        meterPulse = 1f;
        if (fill >= 1f)
        {
            level++; fill = level >= Mults.Length - 1 ? 1f : 0f;
            Color c = LevelColor();
            if (RunFx.Say("LAKAS x" + Mult + "!", c)) RunFx.FlashScreen(c, .12f);   // 22 Nov: the meter itself shows the level; the word only when the screen is free
            AudioManager.PlayAccent(1.2f + level * .15f, .6f);
            if (level >= 2) SpawnCrowd();
            if (level == Mults.Length - 1) QueueFireworks(5);
        }
    }

    public void BreakLakas() { if (level > 0) RunFx.Say("LAKAS LOST", new Color(.8f, .85f, 1f)); level = 0; fill = 0f; }

    Color LevelColor() => level == 0 ? new Color(.75f, .8f, .9f) : level == 1 ? new Color(.45f, 1f, .5f) : level == 2 ? new Color(1f, .6f, .15f) : new Color(1f, .3f, .2f);

    void TickLakas(bool live)
    {
        bool show = live && player.CurrentDistance > 5f;
        if (meter.gameObject.activeSelf != show) meter.gameObject.SetActive(show);
        if (live && level > 0)
        {
            if (Time.time - lastTrickAt > DecaySeconds) { level = 0; fill = 0f; }   // 22 Nov: no "LAKAS ENDED" word (the meter shows it)
            // every metre run scores (mult - 1) extra while the meter is up
            float d = player.CurrentDistance - lastBonusDistance;
            if (d > 0f && d < 50f) { distanceCarry += d * (Mult - 1); int whole = Mathf.FloorToInt(distanceCarry); if (whole > 0) { distanceCarry -= whole; GameManager.Instance?.AddBonusScore(whole); } }
        }
        lastBonusDistance = player.CurrentDistance;
        // the meter
        Color c = LevelColor();
        multText.text = "x" + Mult; multText.color = c;
        float timeLeft = level > 0 ? 1f - Mathf.Clamp01((Time.time - lastTrickAt) / DecaySeconds) : 1f;
        barFill.sizeDelta = new Vector2(120f * Mathf.Clamp01(level >= Mults.Length - 1 ? timeLeft : fill), 16f);
        barFill.GetComponent<Image>().color = c;
        meterPulse = Mathf.MoveTowards(meterPulse, 0f, Time.unscaledDeltaTime * 3f);
        float k = 1f + .12f * Mathf.Sin(meterPulse * Mathf.PI) + (level == Mults.Length - 1 ? .04f * Mathf.Sin(Time.unscaledTime * 10f) : 0f);
        meter.localScale = Vector3.one * k;
        // edge glow from x3, fire from x5
        float target = live && level >= 2 ? (level == 3 ? .5f + .15f * Mathf.Sin(Time.unscaledTime * 8f) : .32f) : 0f;
        edgeA = Mathf.MoveTowards(edgeA, target, Time.unscaledDeltaTime * 1.5f);
        for (int i = 0; i < 4; i++) { edges[i].gameObject.SetActive(edgeA > .01f); edges[i].color = new Color(c.r, c.g, c.b, edgeA); }
        if (live && level == Mults.Length - 1 && Time.unscaledTime >= nextFire) { nextFire = Time.unscaledTime + .04f; RunFx.Fire(player.transform.position + Vector3.up * .15f); }
    }
    float nextFire;

    void OnTrick(bool closeCall)
    {
        if (closeCall) { Lakas.Add(.35f, "close call"); CloseCall(); }
        else Lakas.Add(.2f, "clean pass");
    }

    void OnGoal(RunGoals.Goal g) { QueueFireworks(3); SpawnCrowd(); }

    // =====================================================================================================  2. CLOSE CALL
    const float CloseScale = .3f, CloseSeconds = .5f;
    const bool RemovedCloseCallCue = true;   // 23 Nov (DON): set false to bring back the MUNTIK NA word and the tight-dodge slow-mo
    float closeUntil = -1f, nextCloseAt; bool closeSetLane;

    void CloseCall()
    {
        GameManager.Instance?.AddBonusScore(50 * Mult);
        // 23 Nov (DON: "remove the muntik na HAHAHA"): no word, no slow-mo, no flash - a near miss only feeds the score and the Lakas meter quietly
        if (RemovedCloseCallCue) return;
        RunFx.Say("MUNTIK NA!", new Color(.6f, .95f, 1f));
        if (!RunFeedback.LastNearMissTight) return;   // 23 Nov (DON): a normal near miss is just the word and the bonus; only a super tight dodge gets the slow-mo
        if (Time.unscaledTime < nextCloseAt || !Mathf.Approximately(Time.timeScale, 1f)) return;   // never on top of a gate slow-mo, a pause or a ride's own time
        if (LandmarkShowcaseManager.Instance != null && LandmarkShowcaseManager.Instance.IsShowcasing) return;
        nextCloseAt = Time.unscaledTime + 3f;
        Time.timeScale = CloseScale; closeUntil = Time.unscaledTime + CloseSeconds;
        if (!PlayerController.LaneIgnoresSlowMo) { PlayerController.LaneIgnoresSlowMo = true; closeSetLane = true; }   // the player's own swipes stay full speed (DON's rule)
        RunFeedback.FovPunch(-7f);
        RunFx.FlashScreen(new Color(.6f, .9f, 1f), .12f);
    }

    void TickCloseCall()
    {
        if (closeUntil < 0f || Time.unscaledTime < closeUntil) return;
        closeUntil = -1f;
        if (Mathf.Approximately(Time.timeScale, CloseScale)) Time.timeScale = 1f;   // only undo our own slow-mo
        if (closeSetLane) { PlayerController.LaneIgnoresSlowMo = false; closeSetLane = false; }
    }

    // =====================================================================================================  3. SABIT
    const float SabitSeconds = 4.5f;
    VehicleMover sabitCar; float sabitEnd = -1f, sabitGap, sabitLateral; int sabitLane, swipesSeen = -1, sabitSwipes; bool sabitMadeInvincible;
    Transform liftedModel; Vector3 liftBase; float animSpeedBefore = 1f;
    public bool IsSabit => sabitCar != null;

    void TickSabit(bool live)
    {
        if (!live) { if (IsSabit && player.IsGameOver) EndSabit(false); return; }
        int sw = player.RecognizedSwipeCount;
        bool upNow = (swipesSeen >= 0 && sw != swipesSeen && player.LastRecognizedSwipe == MalolosRush.Controls.SwipeDirection.Up);
#if UNITY_EDITOR
        upNow |= Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
#endif
        swipesSeen = sw;
        if (IsSabit)
        {
            if (Time.time >= sabitEnd || player.CurrentLaneIndex != sabitLane || sabitCar == null || !sabitCar.gameObject.activeInHierarchy) EndSabit(true);
            return;
        }
        if (upNow) TryStartSabit();
    }

    /// <summary>Starts a sabit on the moving vehicle right ahead in the runner's lane. Public for tests.</summary>
    public bool TryStartSabit()
    {
        if (player == null || IsSabit) return false;
        var pm = PowerUpManager.Instance;
        if (pm != null && (pm.IsMotorbikeActive || pm.IsMotorcycleActive)) return false;
        Vector3 pp = player.transform.position, f = player.ForwardDirection, r = player.RightDirection;
        VehicleMover best = null; float bestGap = 9f; float bestHalf = 0f;
        foreach (var m in FindObjectsByType<VehicleMover>(FindObjectsSortMode.None))
        {
            if (m == null || !m.isActiveAndEnabled || m.IsParked || m.FacesPlayer) continue;
            Vector3 d = m.transform.position - pp;
            if (Mathf.Abs(Vector3.Dot(d, r)) > player.LaneDistance * .45f) continue;
            float half = HalfLength(m, f);
            float gap = Vector3.Dot(d, f) - half;   // runner to the vehicle's back
            if (gap < -.5f || gap > bestGap) continue;
            best = m; bestGap = gap; bestHalf = half;
        }
        if (best == null) return false;
        sabitCar = best; sabitGap = bestHalf + 1.05f; sabitLane = player.CurrentLaneIndex;
        sabitLateral = Vector3.Dot(best.transform.position - pp, r);
        sabitEnd = Time.time + SabitSeconds;
        best.enabled = false;   // we carry it now
        if (!player.IsInvincible) { player.SetInvincible(true); sabitMadeInvincible = true; }
        ClearAhead(best, f, (player.CurrentForwardSpeed * player.ActiveSpeedMultiplier) * (SabitSeconds + 2.5f) + 30f);
        // the runner hangs on the back step: model lifted a little, the run slowed to a sway
        var anim = player.CharacterAnimator;
        if (anim != null) { liftedModel = anim.transform; liftBase = liftedModel.localPosition; animSpeedBefore = anim.speed; anim.speed = .35f; }
        RunFx.Say("SABIT!", new Color(1f, .85f, .3f));
        AudioManager.PlayAccent(.8f, .7f);
        Lakas.Add(.4f, "sabit");
        GameManager.Instance?.AddBonusScore(40 * Mult);
        return true;
    }

    void LateSabit()
    {
        if (!IsSabit || player == null) return;
        Vector3 f = player.ForwardDirection, r = player.RightDirection;
        Vector3 p = player.transform.position; p.y = sabitCar.transform.position.y;
        sabitCar.transform.position = p + f * sabitGap;   // straight in front, in the runner's lane
        if (liftedModel != null) liftedModel.localPosition = liftBase + Vector3.up * .45f;
    }

    void EndSabit(bool driveOff)
    {
        if (sabitCar != null)
        {
            sabitCar.enabled = true;
            if (driveOff && player != null) sabitCar.SetSpeed(player.CurrentForwardSpeed * player.ActiveSpeedMultiplier * 1.6f);   // it drives off ahead of the runner
            if (driveOff) RunFx.Say("SALAMAT PO!", new Color(1f, .85f, .3f));
        }
        sabitCar = null; sabitEnd = -1f;
        if (liftedModel != null) { liftedModel.localPosition = liftBase; liftedModel = null; }
        if (player != null)
        {
            var anim = player.CharacterAnimator; if (anim != null) anim.speed = animSpeedBefore;
            var pm = PowerUpManager.Instance;
            if (sabitMadeInvincible && !(pm != null && pm.IsMotorcycleActive)) player.SetInvincible(false);
        }
        sabitMadeInvincible = false;
    }

    static float HalfLength(VehicleMover m, Vector3 f)
    {
        float best = 2f;
        foreach (var c in m.GetComponentsInChildren<Collider>())
        {
            var b = c.bounds;
            float half = Mathf.Abs(f.x) * b.extents.x + Mathf.Abs(f.z) * b.extents.z;
            best = Mathf.Max(best, half);
        }
        return best;
    }

    /// <summary>Everything that would stop the carried vehicle in its lane goes (with a poof), so the sabit ride never runs into a wall.</summary>
    void ClearAhead(VehicleMover carried, Vector3 f, float reach)
    {
        var spawner = RoadSpawner.Instance; if (spawner == null) return;
        Vector3 from = carried.transform.position;
        var hits = Physics.OverlapBox(from + f * (reach * .5f), new Vector3(player.LaneDistance * .45f, 3f, reach * .5f), Quaternion.LookRotation(f, Vector3.up), ~0, QueryTriggerInteraction.Ignore);
        var done = new HashSet<GameObject>();
        foreach (var h in hits)
        {
            var pooled = h.GetComponentInParent<PooledObject>(); var v = h.GetComponentInParent<VehicleMover>();
            var root = pooled != null ? pooled.gameObject : v != null ? v.gameObject : null;
            if (root == null || root == carried.gameObject || !done.Add(root)) continue;
            if (root.GetComponentInChildren<CoinCollectible>(true) != null || root.GetComponentInChildren<PowerUpPickup>(true) != null
                || root.GetComponentInChildren<RelicSetPiecePickup>(true) != null || root.GetComponentInChildren<HeritageKeyPickup>(true) != null
                || root.GetComponent<JumpPad>() != null || root.GetComponent<TanongGate>() != null) continue;
            if (v == null && !root.CompareTag("Obstacle") && !h.CompareTag("Obstacle")) continue;
            PoofFx.PlayFor(root);
            spawner.CollectObject(root);
        }
    }

    // =====================================================================================================  4a. FIREWORKS
    struct Spark { public Transform t; public Renderer r; public Vector3 pos, vel; public float age, life, s0, s1; public Color c; public bool on, rocket; public int burst; }
    Spark[] sparks; int nextSpark; Material glow; MaterialPropertyBlock mpb; static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    int queued; float nextRocketAt;
    static readonly Color[] Paputok = { new Color(1f, .25f, .2f), new Color(1f, .8f, .2f), new Color(.3f, .7f, 1f), new Color(.35f, 1f, .45f), new Color(1f, .45f, .85f), new Color(1f, .6f, .2f) };

    // 22 Nov (calmer screen): one fireworks show per FireworksEvery seconds, so they stay a treat for the big wins
    const float FireworksEvery = 20f; float nextFireworksOk;
    void QueueFireworks(int rockets)
    {
        if (Time.unscaledTime < nextFireworksOk) return;
        nextFireworksOk = Time.unscaledTime + FireworksEvery;
        queued = Mathf.Min(queued + rockets, 8);
    }

    bool InitSparks()
    {
        if (sparks != null) return glow != null;
        glow = Resources.Load<Material>("PickupFx/M_ShineCore");   // the pickup shine's additive glow: no new shader
        mpb = new MaterialPropertyBlock();
        int n = GraphicsQuality.Level == GraphicsQuality.Low ? 90 : 170;
        sparks = new Spark[n];
        var mesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var holder = new GameObject("Paputok").transform;
        for (int i = 0; i < n; i++)
        {
            var g = new GameObject("s" + i); g.transform.SetParent(holder, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = glow; r.enabled = false;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            sparks[i] = new Spark { t = g.transform, r = r };
        }
        WorldBendRuntimeMaterials.Prepare(holder.gameObject);   // 9 Dec: fireworks follow the world bend
        return glow != null;
    }

    void TickFireworks()
    {
        if (queued > 0 && Time.unscaledTime >= nextRocketAt && player != null && !player.IsGameOver && InitSparks())
        {
            queued--; nextRocketAt = Time.unscaledTime + Random.Range(.25f, .5f);
            Vector3 f = player.ForwardDirection, r = player.RightDirection;
            Vector3 start = player.transform.position + f * Random.Range(50f, 70f) + r * Random.Range(-12f, 12f) + Vector3.up * 2f;   // lower and closer, so the burst sits in the sky above the road, not off the top of the screen
            var s = Take(); s.rocket = true; s.pos = start; s.vel = Vector3.up * Random.Range(15f, 19f) + r * Random.Range(-2f, 2f);
            s.life = Random.Range(.75f, .95f); s.s0 = 1.2f; s.s1 = 1f; s.c = new Color(1f, .9f, .6f); s.burst = Random.Range(0, Paputok.Length);
            Put(s);
            AudioManager.PlayAccent(1.9f, .25f);
        }
        if (sparks == null) return;
        var cam = Camera.main; if (cam == null) return;
        float dt = Time.unscaledDeltaTime;
        Quaternion face = cam.transform.rotation;
        for (int i = 0; i < sparks.Length; i++)
        {
            if (!sparks[i].on) continue;
            var s = sparks[i]; s.age += dt;
            if (s.age >= s.life)
            {
                s.on = false; s.r.enabled = false;
                if (s.rocket) { sparks[i] = s; Pop(s.pos, Paputok[s.burst]); continue; }
                sparks[i] = s; continue;
            }
            if (!s.rocket) { s.vel *= Mathf.Max(0f, 1f - 1.6f * dt); s.vel.y -= 4.5f * dt; }
            else if (Random.value < .6f) Trail(s.pos);
            s.pos += s.vel * dt;
            float u = s.age / s.life;
            s.t.position = s.pos; s.t.rotation = face; s.t.localScale = Vector3.one * Mathf.Lerp(s.s0, s.s1, u);
            float k = s.rocket ? 2f : 2.2f * (1f - u * u);
            s.r.GetPropertyBlock(mpb); mpb.SetColor(BaseColor, new Color(s.c.r * k, s.c.g * k, s.c.b * k, 1f)); s.r.SetPropertyBlock(mpb);
            sparks[i] = s;
        }
    }

    Spark Take() { var s = sparks[nextSpark]; s.age = 0f; s.on = true; s.rocket = false; s.r.enabled = true; return s; }
    void Put(Spark s) { sparks[nextSpark] = s; nextSpark = (nextSpark + 1) % sparks.Length; }

    void Trail(Vector3 at)
    {
        var s = Take(); s.pos = at; s.vel = Random.insideUnitSphere * .8f; s.life = .35f; s.s0 = .7f; s.s1 = .1f; s.c = new Color(1f, .75f, .4f); Put(s);
    }

    void Pop(Vector3 at, Color c)
    {
        int n = GraphicsQuality.Level == GraphicsQuality.Low ? 18 : 34;
        for (int i = 0; i < n; i++)
        {
            var s = Take(); s.pos = at; s.vel = Random.onUnitSphere * Random.Range(11f, 16f); s.life = Random.Range(1.1f, 1.6f);
            s.s0 = 2.2f; s.s1 = .4f; s.c = i % 5 == 0 ? Color.Lerp(c, Color.white, .6f) : c; Put(s);
        }
        var flash = Take(); flash.pos = at; flash.vel = Vector3.zero; flash.life = .25f; flash.s0 = 14f; flash.s1 = 6f; flash.c = Color.Lerp(c, Color.white, .5f); Put(flash);
        AudioManager.PlayAccent(.55f, .45f);
    }

    // =====================================================================================================  4b. CROWD
    struct Fan { public GameObject go; public Animator anim; public float side; }
    readonly List<Fan> crowd = new List<Fan>(); readonly List<PlayableGraph> graphs = new List<PlayableGraph>();
    AnimationClip cheer; bool crowdTried; float nextCrowdAt;

    bool InitCrowd()
    {
        if (crowdTried) return crowd.Count > 0;
        crowdTried = true;
        foreach (var c in Resources.LoadAll<AnimationClip>("ReelClips/Cheer")) if (c.humanMotion) { cheer = c; break; }
        var skins = FindFirstObjectByType<PlayerSkinController>();
        if (cheer == null || skins == null || skins.CatalogSkins == null) return false;
        var equipped = skins.CurrentDefinition;
        var holder = new GameObject("CheeringCrowd").transform;
        foreach (var def in skins.CatalogSkins)
        {
            if (crowd.Count >= 4) break;
            if (def == null || def.visualPrefab == null || def == equipped) continue;
            var go = Instantiate(def.visualPrefab, holder);
            go.name = "Fan_" + def.skinId;
            foreach (var col in go.GetComponentsInChildren<Collider>(true)) Destroy(col);
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;   // visual only
            go.transform.localScale *= def.runningScaleMultiplier;
            var anim = go.GetComponentInChildren<Animator>();
            bool odd = false;   // an outfit whose mesh is not where it stands (Katipunero: 38 m bounds) is left out
            foreach (var rend in go.GetComponentsInChildren<Renderer>(true)) if (rend.gameObject.activeInHierarchy && (rend.bounds.size.y > 3f || rend.bounds.size.magnitude > 6f)) odd = true;
            if (anim == null || !anim.isHuman || odd) { Destroy(go); continue; }
            anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.CullCompletely;
            var graph = PlayableGraph.Create("Cheer_" + def.skinId);
            var output = AnimationPlayableOutput.Create(graph, "Anim", anim);
            var clip = AnimationClipPlayable.Create(graph, cheer); clip.SetTime(Random.Range(0f, cheer.length));
            output.SetSourcePlayable(clip);
            graph.Play(); graphs.Add(graph);
            go.SetActive(false);
            crowd.Add(new Fan { go = go, anim = anim, side = crowd.Count % 2 == 0 ? -1f : 1f });
        }
        return crowd.Count > 0;
    }

    void SpawnCrowd()
    {
        if (player == null || player.IsGameOver || Time.unscaledTime < nextCrowdAt || !InitCrowd()) return;
        nextCrowdAt = Time.unscaledTime + 12f;
        Vector3 f = player.ForwardDirection, r = player.RightDirection;
        Vector3 roadCentre = player.transform.position - r * ((player.CurrentLaneIndex - 1) * player.LaneDistance);
        float edge = player.LaneDistance * 1.5f + 2.2f;   // just past the curb
        for (int i = 0; i < crowd.Count; i++)
        {
            var fan = crowd[i];
            Vector3 at = roadCentre + f * (45f + i * 5f) + r * fan.side * (edge + Random.Range(0f, .8f));
            if (Physics.Raycast(at + Vector3.up * 5f, Vector3.down, out var hit, 12f, ~0, QueryTriggerInteraction.Ignore)) at.y = hit.point.y;
            fan.go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(-f + r * -fan.side * .6f, Vector3.up));
            fan.go.SetActive(true); WorldBendRuntimeMaterials.Prepare(fan.go);   // 9 Dec: the crowd follows the world bend
        }
        RunFx.Say("HOORAY!", new Color(1f, .85f, .4f));
    }

    /// <summary>29 Nov (Festival Parade): the cheering crowd along a stretch (origin + forward f), alternating sides 'edge' metres from the
    /// centre line, the first 'from' metres in and 'step' apart. False when no crowd can be made (no Cheer clip / outfits).</summary>
    public static bool CrowdAlong(Vector3 origin, Vector3 f, Vector3 r, float edge, float from, float step)
    {
        if (Instance == null || !Instance.InitCrowd()) return false;
        var c = Instance.crowd;
        for (int i = 0; i < c.Count; i++)
        {
            var fan = c[i];
            Vector3 at = origin + f * (from + i * step) + r * fan.side * (edge + Random.Range(0f, .6f));
            if (Physics.Raycast(at + Vector3.up * 5f, Vector3.down, out var hit, 12f, ~0, QueryTriggerInteraction.Ignore)) at.y = hit.point.y;
            fan.go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(-f * .4f + r * -fan.side, Vector3.up));   // facing the road and the parade
            fan.go.SetActive(true); WorldBendRuntimeMaterials.Prepare(fan.go);   // 9 Dec: the crowd follows the world bend
        }
        Instance.nextCrowdAt = Time.unscaledTime + 12f;
        return true;
    }

    void TickCrowd()
    {
        if (player == null) return;
        Vector3 pp = player.transform.position, f = player.ForwardDirection;
        foreach (var fan in crowd)
            if (fan.go != null && fan.go.activeSelf && Vector3.Dot(fan.go.transform.position - pp, f) < -8f) fan.go.SetActive(false);
    }
}
