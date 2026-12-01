using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 21 Nov 2026 (DON: "it's more fun if there are many effects"): screen-space run effects, all UI on one overlay canvas (no particles,
/// no new shaders, nothing to strip in a build), never blocking a touch. What it draws:
///  - coin pickup: gold sparkles + a small "+N" that rises; the coin counter bounces
///  - jump / landing: a dust puff at the feet; a glowing trail while flying high (jump pad, bike air jump)
///  - speed lines at the screen edge while a boost or a ride is on
///  - near miss: "WHOOSH!" and sparks when a moving vehicle passes in the next lane
///  - shouts with a soft colour flash: coin streaks (NICE! / GALING! / ASTIG!), jump pad launch, roof landing
/// Created by RelicSetHUD (RunFx.Ensure). Low graphics quality halves the particle counts.
/// </summary>
public sealed class RunFx : MonoBehaviour
{
    static RunFx inst;
    public static void Ensure()
    {
        if (inst != null) return;
        var go = new GameObject("RunFx");
        inst = go.AddComponent<RunFx>();
        var cv = ShowcaseQuiz.MakeCanvas(go); cv.sortingOrder = 190;   // under the Tanong banner (200) and the Singkaban bubbles (210)
        var gr = go.GetComponent<GraphicRaycaster>(); if (gr != null) gr.enabled = false;   // never eats a swipe or a tap
        inst.Build();
    }

    // ------------------------------------------------------------------ public calls (all safe when the effect layer does not exist yet)
    public static void Coin(Vector3 world, int value) { if (inst != null) inst.DoCoin(world, value); }
    public static void PadLaunch(Vector3 world) { if (inst != null) inst.DoPad(world); }
    public static void Shout(string text, Color c) { if (inst != null) inst.DoShout(text, c, true); }
    /// <summary>1 Dec (DON: jeepney font for road events): a shout in the jeepney signboard font (MalolosUI.SignFont).</summary>
    public static void StreetShout(string text, Color c) { if (inst != null) { inst.nextFont = MalolosUI.SignFont; inst.DoShout(text, c, true); inst.nextFont = null; } }
    TMPro.TMP_FontAsset nextFont;
    /// <summary>21 Nov: a shout without the colour flash (Lakas level-ups, close calls handle their own flash).</summary>
    public static bool Say(string text, Color c) => inst != null && inst.DoShout(text, c, false);   // false = a praise word dropped (screen busy)
    public static void FlashScreen(Color c, float alpha) { if (inst != null) inst.Flash(c, alpha); }
    /// <summary>21 Nov: Lakas x5 fire at the runner's feet (orange and gold embers rising).</summary>
    public static void Fire(Vector3 world)
    {
        if (inst == null || !inst.ToLocal(world, out var at)) return;
        inst.Emit(at + new Vector2(Random.Range(-30f, 30f), 0f), Random.value < .5f ? new Color(1f, .45f, .1f, .9f) : new Color(1f, .8f, .2f, .9f), 40f, 120f, .4f, 40f, 8f, 300f, 1f, 160f, 40f, 90f);
    }

    /// <summary>21 Nov: Baha water splashing at the runner's feet (big = a landing: a wide crown of drops).</summary>
    public static void Splash(Vector3 world, int n, bool big)
    {
        if (inst == null || !inst.ToLocal(world + Vector3.up * .25f, out var at)) return;
        for (int i = 0, m = inst.Scaled(n); i < m; i++)
        {
            Color c = i % 3 == 0 ? new Color(.72f, .63f, .48f, .85f) : new Color(.86f, .92f, .96f, .85f);   // muddy and white drops
            inst.Emit(at + new Vector2(Random.Range(-40f, 40f), 0f), c, big ? 260f : 140f, big ? 620f : 360f, big ? .6f : .4f, big ? 20f : 14f, 5f, -1900f, .6f, 0f, big ? 120f : 70f, 90f);
        }
    }

    /// <summary>21 Nov: a shield or the bike took a hit: shards burst from the runner, a white-then-colour flash, a big ring, "SALBA!".</summary>
    public static void Shatter(Color c)
    {
        if (inst == null || inst.player == null) return;
        inst.Flash(Color.Lerp(c, Color.white, .5f), .22f);
        RunFeedback.FovPunch(-4f);
        if (inst.ToLocal(inst.player.transform.position + Vector3.up * 1f, out var at))
        {
            inst.Ring(at, new Color(c.r, c.g, c.b, .95f), 1000f, .5f);
            for (int i = 0, n = inst.Scaled(26); i < n; i++)
                inst.Emit(at, i % 3 == 0 ? Color.white : c, 600f, 1400f, .6f, 30f, 6f, -1200f, 1.5f, 200f);
            inst.DoShout("SALBA!", Color.Lerp(c, Color.white, .3f), false);   // replaces "LAKAS LOST": the save is the news
        }
        inst.Squash(-.2f);
    }

    /// <summary>21 Nov (run choices): a ring, confetti and sparks at a world point (sorpresa box, Bilis/Ingat gates).</summary>
    public static void Burst(Vector3 world, Color c, int confetti)
    {
        if (inst == null || !inst.ToLocal(world, out var at)) return;
        inst.Ring(at, new Color(c.r, c.g, c.b, .9f), 700f, .5f);
        inst.Confetti(at, confetti);
        for (int i = 0, n = inst.Scaled(12); i < n; i++) inst.Emit(at, i % 2 == 0 ? Color.white : c, 400f, 900f, .45f, 24f, 4f, 0f, 3f);
    }

    /// <summary>21 Nov (risky vs safe lanes): a pulsing "x3 GINTO!" tag with an arrow floats over the first gold coin until the runner reaches it.</summary>
    public static void MarkRisky(Transform firstCoin) { if (inst != null) { inst.riskyT = firstCoin; inst.riskyShown = Time.unscaledTime; } }

    // ------------------------------------------------------------------ pools
    struct P { public RectTransform rt; public Image img; public Vector2 pos, vel; public float age, life, s0, s1, grav, drag, rot; public Color c; public bool on, line; }
    struct T { public TMP_Text t; public float age, life; public Vector2 pos, vel; public bool big, on; }
    P[] parts; T[] texts; P[] lines;
    RectTransform root, partRoot, lineRoot, textRoot; Image flash; float flashA, flashFade = 3f; Color flashC;
    static Sprite dot;
    int nextPart, nextText, nextLine;
    const int PartCount = 220, TextCount = 8, LineCount = 26;

    void Build()
    {
        root = MalolosUI.Rect(transform, "Fx"); MalolosUI.Stretch(root);
        if (dot == null) dot = MakeDot();
        flash = MalolosUI.Img(root, "Flash", null, new Color(1f, 1f, 1f, 0f)); MalolosUI.Stretch(flash.rectTransform); flash.gameObject.SetActive(false);
        lineRoot = Layer("Lines"); partRoot = Layer("Parts"); textRoot = Layer("Texts");
        parts = new P[PartCount];
        for (int i = 0; i < PartCount; i++) parts[i] = NewP(partRoot, i);
        lines = new P[LineCount];
        for (int i = 0; i < LineCount; i++) { lines[i] = NewP(lineRoot, i); lines[i].line = true; }
        BuildJuice();
        texts = new T[TextCount];
        for (int i = 0; i < TextCount; i++)
        {
            var t = MalolosUI.Text(textRoot, "", 64, MalolosUI.TitleFont, Color.white); MalolosUI.Outlined(t, .28f, .8f);
            t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap;
            var rt = t.rectTransform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f); rt.sizeDelta = new Vector2(900f, 160f);
            t.gameObject.SetActive(false);
            texts[i] = new T { t = t };
        }
    }

    RectTransform Layer(string name)
    {
        var rt = MalolosUI.Rect(root, name); MalolosUI.Stretch(rt);
        rt.gameObject.AddComponent<Canvas>();   // its own canvas: moving sparkles only rebuild this layer
        return rt;
    }

    P NewP(RectTransform parent, int i)
    {
        var img = MalolosUI.Img(parent, "p" + i, dot, Color.white); img.raycastTarget = false; img.preserveAspect = false;   // speed lines stretch the dot
        var rt = img.rectTransform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
        img.gameObject.SetActive(false);
        return new P { rt = rt, img = img };
    }

    static Sprite MakeDot()
    {
        const int n = 64; var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float dx = (x + .5f) / n * 2f - 1f, dy = (y + .5f) / n * 2f - 1f, r = Mathf.Sqrt(dx * dx + dy * dy);
            float a = Mathf.Clamp01(1f - r); a = a * a * (3f - 2f * a);   // soft round
            px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
        }
        tex.SetPixels32(px); tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100f);
    }

    bool Low => GraphicsQuality.Level == GraphicsQuality.Low;
    int Scaled(int n) => Low ? Mathf.Max(1, n / 2) : n;

    void Emit(Vector2 at, Color c, float speedMin, float speedMax, float life, float s0, float s1, float grav, float drag, float upBias = 0f, float spread = 360f, float dirDeg = 90f)
    {
        var p = parts[nextPart]; nextPart = (nextPart + 1) % parts.Length;
        float ang = (dirDeg + Random.Range(-spread * .5f, spread * .5f)) * Mathf.Deg2Rad, sp = Random.Range(speedMin, speedMax);
        p.pos = at; p.vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * sp + Vector2.up * upBias;
        p.age = 0f; p.life = life * Random.Range(.8f, 1.2f); p.s0 = s0; p.s1 = s1; p.grav = grav; p.drag = drag; p.c = c; p.on = true;
        p.img.color = c; p.rt.sizeDelta = Vector2.one * s0; p.rt.anchoredPosition = at; p.rt.localRotation = Quaternion.identity;
        p.img.gameObject.SetActive(true);
        parts[(nextPart + parts.Length - 1) % parts.Length] = p;
    }

    bool ToLocal(Vector3 world, out Vector2 local)
    {
        local = Vector2.zero;
        var cam = Camera.main; if (cam == null) return false;
        Vector3 sp = cam.WorldToScreenPoint(world);
        if (sp.z < 0f) return false;
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out local);
    }

    // ------------------------------------------------------------------ effects
    static readonly Color Gold = new Color(1f, .83f, .25f), GoldPale = new Color(1f, .95f, .6f), Dust = new Color(.86f, .8f, .7f, .7f);
    static readonly Color[] Festival = { new Color32(237, 28, 36, 255), new Color32(255, 201, 14, 255), new Color32(0, 162, 232, 255), new Color32(34, 177, 76, 255), new Color32(255, 105, 180, 255) };
    int coinStreak; float lastCoinAt = -9f, lastPlusAt = -9f; float counterBounce;

    void DoCoin(Vector3 world, int value)
    {
        if (ToLocal(world + Vector3.up * .4f, out var at))
        {
            for (int i = 0, n = Scaled(7); i < n; i++) Emit(at, i % 3 == 0 ? GoldPale : Gold, 160f, 420f, .45f, 22f, 4f, -600f, 2.5f, 120f);
            if (Time.unscaledTime - lastPlusAt > .12f) { lastPlusAt = Time.unscaledTime; PopText("+" + value, at + new Vector2(0f, 60f), GoldPale, false); }   // a magnet pull must not stack a tower of "+1"
            FlyCoin(at);
        }
        else counterBounce = 1f;
        if (Time.time - lastCoinAt > 1.4f) coinStreak = 0;
        lastCoinAt = Time.time; coinStreak++;
        if (coinStreak == 15 || coinStreak == 30 || coinStreak % 25 == 0) Lakas.Add(.25f, "coins");
        // 22 Nov (calmer screen): praise only when the screen is free; the flash comes with the word or not at all, no confetti for a coin streak
        if (coinStreak == 15) { if (DoShout("NICE!", Gold, false)) Flash(Gold, .1f); }
        else if (coinStreak == 30) { if (DoShout("GALING!", Gold, false)) Flash(Gold, .12f); }
        else if (coinStreak == 50 || (coinStreak > 50 && coinStreak % 25 == 0)) { if (DoShout("ASTIG!", Gold, false)) Flash(Gold, .14f); }
    }

    void DoPad(Vector3 world)
    {
        if (DoShout("ASTIG!", new Color(.45f, 1f, .6f), false)) Flash(new Color(.5f, 1f, .7f), .14f);
        Lakas.Add(.35f, "pad");
        if (ToLocal(world, out var at)) { Confetti(at, 34); Ring(at, new Color(.5f, 1f, .7f, .9f), 520f, .5f); }
        Squash(.22f);
    }

    void Confetti(Vector2 at, int n)
    {
        for (int i = 0, m = Scaled(n); i < m; i++) Emit(at, Festival[i % Festival.Length], 300f, 900f, .9f, 20f, 12f, -1500f, 1.2f, 500f, 120f, 90f);
    }

    // 22 Nov (DON: "too much going on on the screen, hard to catch up"): a screen-load test counted 17 shouts in 72 s, some two at once, and the
    // big words sat in the middle of the road where the next hazards appear. Now:
    //  - shouts and says pop in the SKY band (between the Lakas meter and the horizon), never over the road;
    //  - praise words (NICE, GALING, ASTIG, HOORAY, LAKAS xN, MUNTIK NA...) are dropped when another message showed in the last PraiseGap s,
    //    and come at most once per PraiseEvery s. Real news (coins won, game prompts, TALON!, TAYA!...) always shows.
    const float ShoutY = 480f, SayY = 420f, PraiseGap = 2.5f, PraiseEvery = 6f;   // the sky under the Lakas meter: above the horizon and the feature signs (a Tanong card keeps its own clean zone)
    float lastMsgAt = -99f, lastPraiseAt = -99f;
    static readonly HashSet<string> Praise = new HashSet<string> { "NICE!", "GALING!", "ASTIG!", "HOORAY!", "MUNTIK NA!", "SABIT!", "SALAMAT PO!", "SHORTCUT!" };
    static bool IsPraise(string s) => Praise.Contains(s) || s.StartsWith("LAKAS x");

    bool DoShout(string s, Color c, bool flash)
    {
        float now = Time.unscaledTime;
        if (!flash && IsPraise(s))
        {
            if (now - lastMsgAt < PraiseGap || now - lastPraiseAt < PraiseEvery) return false;
            lastPraiseAt = now;
        }
        lastMsgAt = now;
        PopText(s, new Vector2(Random.Range(-30f, 30f), flash ? ShoutY : SayY), c, true);
        { var tt = texts[(nextText + texts.Length - 1) % texts.Length].t; tt.fontSize = tt.fontSizeMax = flash ? 96f : 62f; tt.fontSizeMin = tt.fontSizeMax * .45f; }   // a say is smaller than a shout
        if (flash) Flash(c, .14f);
        return true;
    }

    void Flash(Color c, float alpha) { flashC = c; flashA = Mathf.Max(flashA, alpha); flash.gameObject.SetActive(true); }

    void PopText(string s, Vector2 at, Color c, bool big)
    {
        // a big shout replaces any other big shout still on screen, so two never stack on top of each other
        if (big) for (int i = 0; i < texts.Length; i++) if (texts[i].on && texts[i].big) { texts[i].on = false; texts[i].t.gameObject.SetActive(false); }
        var t = texts[nextText]; nextText = (nextText + 1) % texts.Length;
        t.on = true; t.big = big; t.age = 0f; t.life = big ? 1.1f : .6f; t.pos = at; t.vel = new Vector2(0f, big ? 60f : 220f);
        MalolosUI.UseFont(t.t, nextFont, .28f, .8f);   // the street font only when asked; every other shout stays Barlow
        t.t.text = s; t.t.color = c; t.t.fontSize = big ? 96f : 46f;   // 22 Nov: was 120 (calmer screen)
        // 1 Dec (demo): a long shout (the wider jeepney font especially) shrinks to fit the screen instead of running off both edges
        t.t.enableAutoSizing = true; t.t.fontSizeMax = t.t.fontSize; t.t.fontSizeMin = t.t.fontSize * .45f;
        t.t.gameObject.SetActive(true);
        texts[(nextText + texts.Length - 1) % texts.Length] = t;
    }

    // ------------------------------------------------------------------ per frame
    PlayerController player; TMP_Text coinCounter; bool wasAir, wasRoof; float airStart, takeoffY, nextTrail, nextLine2, nextNearScan;
    readonly List<VehicleMover> movers = new(); readonly Dictionary<int, float> lastZ = new(); float nearCooldown;

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (player == null) { player = FindFirstObjectByType<PlayerController>(); if (player != null) { wasAir = player.IsAirborne; takeoffY = player.transform.position.y; } }
        if (coinCounter == null && GameManager.Instance != null) coinCounter = GameManager.Instance.HudCoinText;
        if (player != null && !player.IsGameOver && Time.timeScale > 0f) WatchPlayer();
        TickParts(parts, dt);
        TickParts(lines, dt);
        TickJuice(dt);
        TickRiskyTag();
        for (int i = 0; i < texts.Length; i++)
        {
            if (!texts[i].on) continue;
            var t = texts[i]; t.age += dt;
            if (t.age >= t.life) { t.on = false; t.t.gameObject.SetActive(false); texts[i] = t; continue; }
            t.pos += t.vel * dt;
            float k = t.big ? (t.age < .16f ? t.age / .16f * 1.3f : t.age < .3f ? Mathf.Lerp(1.3f, 1f, (t.age - .16f) / .14f) : 1f) : Mathf.Min(1f, .6f + t.age * 4f);
            t.t.rectTransform.anchoredPosition = t.pos; t.t.rectTransform.localScale = Vector3.one * k;
            t.t.alpha = Mathf.Clamp01((t.life - t.age) / .3f);
            texts[i] = t;
        }
        if (flash.gameObject.activeSelf)
        {
            flashA = Mathf.MoveTowards(flashA, 0f, dt * flashFade * .35f);
            flash.color = new Color(flashC.r, flashC.g, flashC.b, flashA);
            if (flashA <= 0f) flash.gameObject.SetActive(false);
        }
        if (coinCounter != null)
        {
            counterBounce = Mathf.MoveTowards(counterBounce, 0f, dt / .18f);
            coinCounter.rectTransform.localScale = Vector3.one * (1f + .22f * Mathf.Sin(counterBounce * Mathf.PI));
        }
    }

    void TickParts(P[] arr, float dt)
    {
        for (int i = 0; i < arr.Length; i++)
        {
            if (!arr[i].on) continue;
            var p = arr[i]; p.age += dt;
            if (p.age >= p.life) { p.on = false; p.img.gameObject.SetActive(false); arr[i] = p; continue; }
            float u = p.age / p.life;
            p.vel.y += p.grav * dt; p.vel *= Mathf.Max(0f, 1f - p.drag * dt); p.pos += p.vel * dt;
            p.rt.anchoredPosition = p.pos;
            if (p.line) p.rt.sizeDelta = new Vector2(p.s0, Mathf.Lerp(p.s1, p.s1 * 1.6f, u));
            else p.rt.sizeDelta = Vector2.one * Mathf.Lerp(p.s0, p.s1, u);
            var c = p.c; c.a *= 1f - u * u; p.img.color = c;
            arr[i] = p;
        }
    }

    void WatchPlayer()
    {
        var pos = player.transform.position;
        bool air = player.IsAirborne;
        // take-off and landing dust
        if (air && !wasAir) { airStart = Time.time; takeoffY = pos.y; Puff(pos, 7); Squash(.14f); }
        if (!air && wasAir && Time.time - airStart > .25f)
        {
            Puff(pos, 10);
            float fall = Mathf.Clamp01((Time.time - airStart - .25f) / .9f);
            Squash(-.12f - .14f * fall);   // a bigger flight lands with a bigger squash
            if (ToLocal(pos + Vector3.up * .05f, out var ringAt)) Ring(ringAt, new Color(1f, .95f, .8f, .55f + .3f * fall), 260f + 260f * fall, .4f);
        }
        wasAir = air;
        // a glowing trail while flying high (pad launch, bike air jump, roof hops)
        if (air && pos.y - takeoffY > 1.1f && Time.unscaledTime >= nextTrail && ToLocal(pos + Vector3.up * .9f, out var tr))
        {
            nextTrail = Time.unscaledTime + (Low ? .06f : .03f);
            Emit(tr, Random.value < .5f ? new Color(.5f, .95f, 1f, .9f) : new Color(1f, .9f, .45f, .9f), 0f, 30f, .35f, 34f, 6f, 0f, 0f);
        }
        // roof landing
        TickDizzy(pos);
        bool roof = player.IsOnRoof;
        if (roof && !wasRoof) { if (DoShout("GALING!", new Color(1f, .75f, .3f), false)) Flash(new Color(1f, .8f, .4f), .12f); Lakas.Add(.35f, "roof"); }
        wasRoof = roof;
        // speed lines while boosted or riding
        var pm = PowerUpManager.Instance;
        bool fast = player.ActiveSpeedMultiplier > 1.05f || (pm != null && (pm.IsMotorbikeActive || pm.IsMotorcycleActive));
        if (fast && Time.unscaledTime >= nextLine2) { nextLine2 = Time.unscaledTime + (Low ? .06f : .025f); SpeedLine(); }
        NearMiss();
    }

    void Puff(Vector3 feet, int n)
    {
        if (!ToLocal(feet + Vector3.up * .1f, out var at)) return;
        for (int i = 0, m = Scaled(n); i < m; i++)
        {
            float side = (i & 1) == 0 ? 180f : 0f;
            Emit(at, Dust, 60f, 220f, .5f, 26f, 70f, 40f, 3f, 30f, 50f, side);
        }
    }

    void SpeedLine()
    {
        var p = lines[nextLine]; nextLine = (nextLine + 1) % lines.Length;
        float w = root.rect.width, h = root.rect.height;
        float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad; var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
        float k = Random.Range(.55f, .8f);   // starts between the middle and the edge of an ellipse that fits the screen, then shoots outward
        p.pos = new Vector2(dir.x * w * .5f * k, dir.y * h * .5f * k);
        p.vel = dir * Random.Range(900f, 1500f); p.age = 0f; p.life = .32f; p.s0 = 18f; p.s1 = Random.Range(180f, 320f); p.grav = 0f; p.drag = 0f;
        p.c = new Color(.95f, .98f, 1f, .85f); p.on = true;
        p.img.color = p.c; p.rt.anchoredPosition = p.pos; p.rt.sizeDelta = new Vector2(p.s0, p.s1);
        p.rt.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg - 90f);
        p.img.gameObject.SetActive(true);
        lines[(nextLine + lines.Length - 1) % lines.Length] = p;
    }

    void NearMiss()
    {
        if (Time.unscaledTime >= nextNearScan)
        {
            nextNearScan = Time.unscaledTime + .5f;
            movers.Clear(); movers.AddRange(FindObjectsByType<VehicleMover>(FindObjectsSortMode.None));
        }
        nearCooldown -= Time.unscaledDeltaTime;
        Vector3 f = player.ForwardDirection, r = Vector3.Cross(Vector3.up, f), pp = player.transform.position;
        float lane = player.LaneDistance;
        foreach (var m in movers)
        {
            if (m == null || !m.isActiveAndEnabled || m.IsParked) continue;
            Vector3 d = m.transform.position - pp;
            float z = Vector3.Dot(d, f), x = Vector3.Dot(d, r);
            int id = m.GetInstanceID();
            bool had = lastZ.TryGetValue(id, out float pz);
            lastZ[id] = z;
            if (!had || pz <= 0f || z > 0f || pz > 12f) continue;   // only the frame it goes past the runner
            float ax = Mathf.Abs(x);
            if (ax < lane * .55f || ax > lane * 1.35f || nearCooldown > 0f) continue;   // the next lane, not the runner's own
            nearCooldown = 3f;   // 22 Nov: was 1.6 s (calmer screen) Lakas.Add(.15f, "whoosh");
            if (ToLocal(pp + r * Mathf.Sign(x) * .8f + Vector3.up * 1f, out var at))
            {
                for (int i = 0, n = Scaled(12); i < n; i++) Emit(at, i % 2 == 0 ? Color.white : new Color(.6f, .9f, 1f), 300f, 800f, .35f, 16f, 3f, 0f, 3f, 0f, 70f, x > 0f ? 180f : 0f);
                PopText("WHOOSH!", at + new Vector2(x > 0f ? -120f : 120f, 120f), new Color(.6f, .9f, 1f), false);
            }
        }
        if (lastZ.Count > 200) lastZ.Clear();
    }

    // ================================================================== 21 Nov (DON's goal: "professional level, fancy effects for kids"): JUICE
    //  - every coin flies up into the HUD coin counter; the counter pops when it arrives
    //  - power-up pickup: a flash in its colour, a shockwave ring, confetti and a camera whoosh (on top of RelicSetHUD's badge fly-up)
    //  - the runner squashes and stretches on take-off and landing (a spring on the model's scale), a ground ring on landings and pad launches
    struct Fly { public RectTransform rt; public Image img; public Vector2 from, ctrl; public float age, life; public bool on; }
    struct Rg { public RectTransform rt; public Image img; public float age, life, size; public Color c; public bool on; }
    Fly[] flyCoins; Rg[] rings; int nextFly, nextRing; float lastFlyAt;
    RectTransform coinTarget; Canvas coinTargetCanvas; bool coinTargetSearched; Sprite coinSprite;
    PowerUpManager hookedPm;
    Transform squashT; Vector3 squashBase; float sq, sqVel; bool squashing;
    static Sprite ringSprite;

    void BuildJuice()
    {
        if (ringSprite == null) ringSprite = MakeRing();
        var flyRoot = Layer("Coins");
        flyCoins = new Fly[Low ? 14 : 26];
        for (int i = 0; i < flyCoins.Length; i++)
        {
            var img = MalolosUI.Img(flyRoot, "c" + i, dot, Gold); img.raycastTarget = false;
            var rt = img.rectTransform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f); rt.sizeDelta = new Vector2(58f, 58f);
            img.gameObject.SetActive(false);
            flyCoins[i] = new Fly { rt = rt, img = img };
        }
        rings = new Rg[8];
        for (int i = 0; i < rings.Length; i++)
        {
            var img = MalolosUI.Img(partRoot, "ring" + i, ringSprite, Color.white); img.raycastTarget = false; img.preserveAspect = false;
            var rt = img.rectTransform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
            img.gameObject.SetActive(false);
            rings[i] = new Rg { rt = rt, img = img };
        }
    }

    static Sprite MakeRing()
    {
        const int n = 128; var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float dx = (x + .5f) / n * 2f - 1f, dy = (y + .5f) / n * 2f - 1f, r = Mathf.Sqrt(dx * dx + dy * dy);
            float a = Mathf.Clamp01(1f - Mathf.Abs(r - .86f) / .12f); a = a * a * (3f - 2f * a);   // a soft band near the edge
            px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
        }
        tex.SetPixels32(px); tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100f);
    }

    /// <summary>The HUD coin icon (or the counter text) the flying coins aim at, found once.</summary>
    bool CoinTarget(out Vector2 local)
    {
        local = Vector2.zero;
        if (!coinTargetSearched && coinCounter != null)
        {
            coinTargetSearched = true;
            var parent = coinCounter.transform.parent;
            if (parent != null)
                foreach (var img in parent.GetComponentsInChildren<Image>(true))
                    if (img.sprite != null && img.sprite.name.ToLowerInvariant().Contains("coin")) { coinTarget = img.rectTransform; coinSprite = img.sprite; break; }
            if (coinTarget == null) coinTarget = coinCounter.rectTransform;
            coinTargetCanvas = coinTarget.GetComponentInParent<Canvas>();
            if (coinSprite != null) foreach (var f in flyCoins) { f.img.sprite = coinSprite; f.img.color = Color.white; f.img.preserveAspect = true; }
        }
        if (coinTarget == null || !coinTarget.gameObject.activeInHierarchy) return false;
        var cam = coinTargetCanvas != null && coinTargetCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? coinTargetCanvas.worldCamera : null;
        Vector2 sp = RectTransformUtility.WorldToScreenPoint(cam, coinTarget.position);
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out local);
    }

    void FlyCoin(Vector2 at)
    {
        if (Time.unscaledTime - lastFlyAt < .04f || !CoinTarget(out var target)) { counterBounce = 1f; return; }
        lastFlyAt = Time.unscaledTime;
        var f = flyCoins[nextFly]; nextFly = (nextFly + 1) % flyCoins.Length;
        if (f.on) counterBounce = 1f;   // reused before it arrived: still count the pop
        f.from = at; f.age = 0f; f.life = Random.Range(.42f, .55f); f.on = true;
        f.ctrl = Vector2.Lerp(at, target, .35f) + new Vector2(Random.Range(-160f, 160f), Random.Range(220f, 380f));   // a high curve, each coin a little different
        f.rt.anchoredPosition = at; f.rt.localScale = Vector3.one;
        f.img.gameObject.SetActive(true);
        flyCoins[(nextFly + flyCoins.Length - 1) % flyCoins.Length] = f;
    }

    void Ring(Vector2 at, Color c, float size, float life)
    {
        var g = rings[nextRing]; nextRing = (nextRing + 1) % rings.Length;
        g.age = 0f; g.life = life; g.size = size; g.c = c; g.on = true;
        g.rt.anchoredPosition = at; g.rt.sizeDelta = Vector2.zero; g.img.color = c;
        g.img.gameObject.SetActive(true);
        rings[(nextRing + rings.Length - 1) % rings.Length] = g;
    }

    /// <summary>+ = stretch tall (take-off), - = squash flat (landing).</summary>
    void Squash(float amount) { sqVel += amount * 26f; squashing = true; }

    void OnPowerUp(PowerUpType type)
    {
        Color c = PowerUpPickup.ShineColor(type);
        Flash(c, .3f);
        RunFeedback.FovPunch(6f);   // a quick widen: the whoosh of grabbing it
        if (player != null && ToLocal(player.transform.position + Vector3.up * 1f, out var at))
        {
            Ring(at, new Color(c.r, c.g, c.b, .95f), 900f, .55f);
            Ring(at, new Color(1f, 1f, 1f, .7f), 560f, .4f);
            Confetti(at, 40);
            for (int i = 0, n = Scaled(16); i < n; i++) Emit(at, i % 2 == 0 ? Color.white : c, 500f, 1100f, .5f, 26f, 4f, 0f, 3f);
        }
        Squash(.18f);
        AudioManager.PlayAccent(1.5f, .35f);
    }

    void TickJuice(float dt)
    {
        if (dizzy != null && (player == null || player.IsGameOver || Time.timeScale <= 0f)) foreach (var d in dizzy) if (d.gameObject.activeSelf) d.gameObject.SetActive(false);   // never left orbiting over a menu
        if (hookedPm == null && PowerUpManager.Instance != null) { hookedPm = PowerUpManager.Instance; hookedPm.PowerUpCollected += OnPowerUp; }
        // flying coins
        Vector2 target = Vector2.zero; bool hasTarget = flyCoins != null && CoinTarget(out target);
        if (flyCoins != null)
            for (int i = 0; i < flyCoins.Length; i++)
            {
                if (!flyCoins[i].on) continue;
                var f = flyCoins[i];
                if (!hasTarget) { f.on = false; f.img.gameObject.SetActive(false); flyCoins[i] = f; continue; }
                f.age += dt;
                float u = Mathf.Clamp01(f.age / f.life), e = u * u;   // speeds up into the counter
                if (u >= 1f)
                {
                    f.on = false; f.img.gameObject.SetActive(false); flyCoins[i] = f; counterBounce = 1f;
                    for (int k = 0, n = Scaled(3); k < n; k++) Emit(target, GoldPale, 80f, 240f, .3f, 18f, 3f, 0f, 3f);
                    continue;
                }
                Vector2 a = Vector2.Lerp(f.from, f.ctrl, e), b = Vector2.Lerp(f.ctrl, target, e);
                f.rt.anchoredPosition = Vector2.Lerp(a, b, e);
                f.rt.localScale = Vector3.one * Mathf.Lerp(1.15f, .7f, u);
                f.rt.localRotation = Quaternion.Euler(0f, 0f, u * 300f);
                flyCoins[i] = f;
            }
        // rings: grow fast, flatten like a shockwave on the ground, fade
        if (rings != null)
            for (int i = 0; i < rings.Length; i++)
            {
                if (!rings[i].on) continue;
                var g = rings[i]; g.age += dt;
                if (g.age >= g.life) { g.on = false; g.img.gameObject.SetActive(false); rings[i] = g; continue; }
                float u = g.age / g.life, grow = 1f - (1f - u) * (1f - u) * (1f - u);
                g.rt.sizeDelta = new Vector2(g.size * grow, g.size * grow * .42f);
                var c = g.c; c.a *= 1f - u; g.img.color = c;
                rings[i] = g;
            }
        // squash and stretch on the runner's model (a damped spring; the base scale is re-read whenever the spring is at rest)
        var anim = player != null ? player.CharacterAnimator : null;
        var t = anim != null ? anim.transform : null;
        if (t != squashT) { if (squashT != null && squashing) squashT.localScale = squashBase; squashT = t; squashing = false; sq = sqVel = 0f; }
        if (squashT == null) return;
        if (!squashing) { squashBase = squashT.localScale; return; }
        float sdt = Mathf.Min(Time.deltaTime, .05f);
        sqVel += (-180f * sq - 14f * sqVel) * sdt; sq += sqVel * sdt;
        sq = Mathf.Clamp(sq, -.3f, .3f);
        if (Mathf.Abs(sq) < .002f && Mathf.Abs(sqVel) < .02f) { squashing = false; sq = sqVel = 0f; squashT.localScale = squashBase; return; }
        squashT.localScale = new Vector3(squashBase.x * (1f - sq * .5f), squashBase.y * (1f + sq), squashBase.z * (1f - sq * .5f));
    }

    void OnDestroy() { if (hookedPm != null) hookedPm.PowerUpCollected -= OnPowerUp; }

    // ------------------------------------------------------------------ 21 Nov: dizzy cartoon stars while the runner stumbles
    Image[] dizzy; bool wasStumbling; static Sprite starSprite;

    static Sprite MakeStar()
    {
        const int n = 64; var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float dx = (x + .5f) / n * 2f - 1f, dy = (y + .5f) / n * 2f - 1f, r = Mathf.Sqrt(dx * dx + dy * dy), ang = Mathf.Atan2(dy, dx) + Mathf.PI / 2f;
            float edge = .45f + .45f * Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 2.5f)), 3f);   // five points
            float a = Mathf.Clamp01((edge - r) * 18f);
            px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
        }
        tex.SetPixels32(px); tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100f);
    }

    void TickDizzy(Vector3 pos)
    {
        bool st = player.IsStumbling;
        if (dizzy == null)
        {
            if (!st) return;
            if (starSprite == null) starSprite = MakeStar();
            dizzy = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var img = MalolosUI.Img(partRoot, "dizzy" + i, starSprite, Color.white); img.raycastTarget = false;
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = img.rectTransform.pivot = new Vector2(.5f, .5f);
                img.gameObject.SetActive(false); dizzy[i] = img;
            }
        }
        if (st && !wasStumbling) { PopText("ARAY!", Vector2.zero + new Vector2(0f, 260f), new Color(1f, .6f, .5f), false); Squash(-.18f); }
        wasStumbling = st;
        Vector2 head = Vector2.zero; bool show = st && ToLocal(pos + Vector3.up * 2.05f, out head);
        for (int i = 0; i < 3; i++)
        {
            if (dizzy[i].gameObject.activeSelf != show) dizzy[i].gameObject.SetActive(show);
            if (!show) continue;
            float a = Time.unscaledTime * 7f + i * Mathf.PI * 2f / 3f;
            float depth = Mathf.Sin(a);   // the orbit is a flat ellipse: stars in front are bigger
            dizzy[i].rectTransform.anchoredPosition = head + new Vector2(Mathf.Cos(a) * 85f, depth * 22f);
            dizzy[i].rectTransform.sizeDelta = Vector2.one * (42f - depth * 12f);
            dizzy[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, Time.unscaledTime * 240f + i * 40f);
            dizzy[i].color = i == 1 ? new Color(1f, .95f, .5f) : new Color(1f, .82f, .2f);
        }
    }

    // ------------------------------------------------------------------ 21 Nov: the risky-lane tag
    Transform riskyT; float riskyShown; RectTransform riskyTag;

    void BuildRiskyTag()
    {
        var bg = MalolosUI.Img(textRoot, "RiskyTag", MalolosUI.Rounded, new Color(1f, .55f, .1f, 1f)); bg.raycastTarget = false;
        riskyTag = bg.rectTransform; riskyTag.anchorMin = riskyTag.anchorMax = new Vector2(.5f, .5f); riskyTag.pivot = new Vector2(.5f, 0f); riskyTag.sizeDelta = new Vector2(270f, 80f);   // centre anchors: positions come from ToLocal
        var face = MalolosUI.Img(riskyTag, "Face", MalolosUI.Rounded, new Color32(20, 34, 66, 240)); MalolosUI.Stretch(face.rectTransform, 5f); face.raycastTarget = false;
        var t = MalolosUI.Text(riskyTag, "x3 GINTO!", 44, MalolosUI.TitleFont, new Color(1f, .78f, .2f)); MalolosUI.Outlined(t, .2f, .5f); MalolosUI.Stretch(t.rectTransform);
        var arrow = MalolosUI.Img(riskyTag, "Arrow", null, new Color(1f, .55f, .1f, 1f)); arrow.raycastTarget = false;
        var ar = arrow.rectTransform; ar.anchorMin = ar.anchorMax = new Vector2(.5f, 0f); ar.pivot = new Vector2(.5f, .5f); ar.sizeDelta = new Vector2(30f, 30f);
        ar.anchoredPosition = new Vector2(0f, -4f); ar.localRotation = Quaternion.Euler(0f, 0f, 45f);   // a square turned into a point
        arrow.transform.SetAsFirstSibling();
        riskyTag.gameObject.SetActive(false);
    }

    void TickRiskyTag()
    {
        bool show = false; Vector2 at = Vector2.zero;
        if (riskyT != null && player != null && !player.IsGameOver && Time.timeScale > 0f && riskyT.gameObject.activeInHierarchy)
        {
            float ahead = Vector3.Dot(riskyT.position - player.transform.position, player.ForwardDirection);
            if (ahead > 10f && ahead < 120f && ToLocal(riskyT.position + Vector3.up * 1.6f, out at)) show = true;
            if (ahead <= 10f) riskyT = null;   // reached: the choice is made
        }
        else riskyT = null;
        if (riskyTag == null) { if (!show) return; BuildRiskyTag(); }
        if (riskyTag.gameObject.activeSelf != show) riskyTag.gameObject.SetActive(show);
        if (!show) return;
        riskyTag.anchoredPosition = at;
        float pop = Mathf.Clamp01((Time.unscaledTime - riskyShown) / .25f);
        riskyTag.localScale = Vector3.one * (Mathf.Lerp(.4f, 1f, pop) + .06f * Mathf.Sin(Time.unscaledTime * 9f));
    }
}
