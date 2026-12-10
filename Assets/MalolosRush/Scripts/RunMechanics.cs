using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum MechKind { TrafficLight, MarketCart, Parade }

/// <summary>
/// 28 Nov 2026: the expansion pack's "more interactive mechanics" and Relic Fever (DON: "ok do it").
///  - COIN STREAK + RELIC FEVER (everywhere): coins picked up in a row build a streak (a coin that passes the runner uncollected resets it).
///    At FeverAt coins: Relic Fever for FeverSeconds - a soft gold glow, every coin counts double; keep the streak through the whole Fever
///    and get +1 Heritage Key. No new currency (coins and Heritage Keys only).
///  - TRAFFIC LIGHT CHALLENGE (MacArthur): a gantry with one light per lane, yellow from afar, then red/green ~70 m before it.
///    Red lanes hold stopped cars (jump onto them or dodge), the green lane is clear and has the coins.
///  - MARKET CART ESCAPE (Public Market): two vendor carts roll in from the sidewalks and stop in a lane; one lane always stays open.
///  - FESTIVAL PARADE (Paseo, old town): three colourful floats with dancers roll slowly ahead in different lanes; weave past them.
/// The road mechanics are obstacle patterns (no reward, no earn gate); RoadSpawner.MechanicStep reserves their clean stretch.
/// Everything follows the runner's position or scaled time, so pause freezes it.
/// </summary>
public class RunMechanics : MonoBehaviour
{
    public static RunMechanics Instance { get; private set; }
    public static void Ensure() { if (Instance == null) Instance = new GameObject("RunMechanics").AddComponent<RunMechanics>(); }
    public static bool FeverActive => Instance != null && Instance.feverLeft > 0f;
    public static bool Busy => Instance != null && Instance.mech != null;

    public const int FeverAt = 40;
    const float FeverSeconds = 8f;

    PlayerController player;
    int streak; float feverLeft; bool feverClean; float lastRun;

    void Awake() { Instance = this; CoinCollectible.Collected += OnCoin; }
    void OnDestroy() { CoinCollectible.Collected -= OnCoin; if (Instance == this) Instance = null; }

    // ================================================================ streak + fever
    void OnCoin(Vector3 at)
    {
        if (bonanza) bonanzaCoins++;
        streak++; RunHighlights.Streak(streak);
        if (feverLeft <= 0f && streak >= FeverAt) StartFever();
        UpdateStreakUI(true);
    }

    void StartFever()
    {
        feverLeft = FeverSeconds; feverClean = true;
        RunFx.Shout("RELIC FEVER! x2", MalolosUI.Yellow);
        RunFun.Fireworks(2); AudioManager.PlayAccent(1.5f, .7f);
        ShowGlow(true);
    }

    /// <summary>29 Nov (demo shortcut): start Relic Fever now, as if the streak had just reached FeverAt.</summary>
    public void DemoFever() { if (feverLeft > 0f) return; streak = Mathf.Max(streak, FeverAt); StartFever(); UpdateStreakUI(true); }

    void Miss()
    {
        if (streak >= 10) RunFx.Say("STREAK " + streak + "!", MalolosUI.Cream);
        streak = 0;
        if (feverLeft > 0f) feverClean = false;
        UpdateStreakUI(false);
    }

    void StreakUpdate()
    {
        // a coin that went past the runner uncollected breaks the streak (judged once per coin)
        var pp = player.transform.position; var fw = player.ForwardDirection; var rt = player.RightDirection;
        var live = CoinCollectible.Live;
        for (int i = live.Count - 1; i >= 0; i--)
        {
            var c = live[i];
            if (c == null || c.streakJudged) continue;
            if (c.IsCollected) { c.streakJudged = true; continue; }
            Vector3 d = c.transform.position - pp;
            float ahead = Vector3.Dot(d, fw);
            if (ahead > -2.5f || ahead < -12f) continue;
            c.streakJudged = true;
            if (bonanza) continue;   // the bonus round never breaks a streak
            if (Mathf.Abs(Vector3.Dot(d, rt)) < 6f && Mathf.Abs(d.y) < 4f) { Miss(); break; }
        }
        if (feverLeft > 0f)
        {
            feverLeft -= Time.deltaTime;
            if (glow != null) { var c = glow.color; c.a = .55f + .25f * Mathf.Sin(Time.time * 6f); glow.color = c; }
            if (feverLeft <= 0f)
            {
                if (!bonanza) ShowGlow(false);
                if (feverClean && GameManager.Instance != null && GameManager.Instance.AddHeritageRelic())
                {
                    RunFx.Shout("FEVER BONUS! +1 HERITAGE KEY", new Color(.35f, .65f, 1f));
                    RunFx.Burst(pp + Vector3.up * 1.4f, new Color(.35f, .65f, 1f), 26);
                    AudioManager.PlayAccent(1.6f, .7f);
                }
                streak = 0; UpdateStreakUI(false);
            }
        }
    }

    // ================================================================ road mechanics
    class Mech { public MechKind kind; public Vector3 o, f, r; public float[] lanes; public float len; public int green; public float t, placedRun; public bool announced; }
    Mech mech;
    readonly List<GameObject> props = new List<GameObject>();
    readonly List<Renderer> lamps = new List<Renderer>();   // per lane: red, yellow, green
    bool lightsSet;
    struct Mover { public Transform t; public float along, x, toX, speed; public bool rolling; public Quaternion rot; public float lastX, lastV, lean, leanV; }   // rot..leanV: 7 Dec cart push / jiggle / settle
    readonly List<Mover> movers = new List<Mover>();

    public static float StretchLength(MechKind k) => k == MechKind.TrafficLight ? 90f : k == MechKind.MarketCart ? 95f : 120f;

    public void Place(MechKind kind, Vector3 origin, Vector3 forward, Vector3 right, float[] laneX, int greenLane)
    {
        ClearMech();
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        RunHighlights.MiniGame();
        mech = new Mech { kind = kind, o = origin, f = forward, r = right, lanes = laneX, len = StretchLength(kind), green = greenLane, placedRun = player != null ? player.CurrentDistance : 0f };
        switch (kind)
        {
            case MechKind.TrafficLight: BuildLights(); break;
            case MechKind.MarketCart: BuildCarts(); break;
            case MechKind.Parade: BuildParade(); break;
        }
        foreach (var p in props) if (p != null) WorldBendRuntimeMaterials.Prepare(p);   // 10 Dec: stopped cars, carts and floats follow the bend
    }
    /// <summary>Tests: a mechanic 'metres' ahead of the runner, no spawner reservation.</summary>
    public void DebugPlaceAhead(MechKind kind, float metres, int greenLane = 1)
    {
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        var fw = player.ForwardDirection; var rt = player.RightDirection;
        Vector3 o = player.transform.position + fw * metres; o -= rt * Vector3.Dot(player.transform.position - player.SegmentOrigin, rt); o.y = 0f;
        Place(kind, o, fw, rt, new[] { -2.7f, 0f, 2.7f }, greenLane);
    }
    public int SafeLaneAt(Vector3 w)
    {   // tests: a lane with no mover ahead within 25 m
        if (mech == null) return -1;
        if (mech.kind == MechKind.TrafficLight) return mech.green;
        float a = Along(w); bool[] blocked = new bool[3];
        foreach (var m in movers) { float d = m.along - a; if (d > -3f && d < 28f) for (int i = 0; i < 3; i++) if (Mathf.Abs(mech.lanes[i] - m.x) < 1.6f || (m.rolling && Mathf.Abs(mech.lanes[i] - m.toX) < 1.6f)) blocked[i] = true; }
        int cur = player != null ? player.CurrentLaneIndex : 1;
        if (!blocked[cur]) return cur;
        for (int k = 1; k < 3; k++) { if (cur - k >= 0 && !blocked[cur - k]) return cur - k; if (cur + k < 3 && !blocked[cur + k]) return cur + k; }
        return cur;
    }

    float Along(Vector3 w) => Vector3.Dot(w - mech.o, mech.f);
    Vector3 At(float along, float x, float y) { var p = mech.o + mech.f * along + mech.r * x; p.y = mech.o.y + y; return p; }

    void Update()
    {
        if (player == null) { player = FindFirstObjectByType<PlayerController>(); if (player == null) return; }
        var gm = GameManager.Instance;
        if (player.CurrentDistance + 20f < lastRun) { streak = 0; feverLeft = 0f; ShowGlow(false); ClearMech(); EndBonanza(false); bonanzaPending = false; UpdateStreakUI(false); }   // a new run
        lastRun = player.CurrentDistance;
        if (player.IsGameOver || (gm != null && gm.IsGameOver)) { if (feverLeft > 0f) { feverLeft = 0f; ShowGlow(false); } ClearMech(); EndBonanza(false); return; }
        if (gm != null && !gm.HasRunStarted) return;
        StreakUpdate();
        BonanzaUpdate();
        if (mech == null) return;

        float a = Along(player.transform.position);
        mech.t += Time.deltaTime;
        switch (mech.kind)
        {
            case MechKind.TrafficLight:
                if (!lightsSet && a > 20f - 72f) { lightsSet = true; SetLights(false); AudioManager.PlayAccent(.9f, .4f); }
                else if (!lightsSet) SetLights(true);
                break;
            case MechKind.MarketCart:
                for (int i = 0; i < movers.Count; i++)
                {
                    var m = movers[i]; if (m.t == null || m.t.GetComponent<KnockAway>() != null) continue;   // 9 Dec: knocked away - it flies on its own
                    float p = Mathf.Clamp01((a - (m.along - 48f)) / 22f);   // rolls in while the runner is 48 m -> 26 m away
                    float x = Mathf.Lerp(m.x, m.toX, Mathf.SmoothStep(0f, 1f, p));
                    // 7 Dec (DON: "not awkward"): a pushed cart, not a sliding box - it leans back as it gets going, jiggles over the
                    // road while it rolls, tips forward as it brakes and rocks to a stop (a spring on the lean)
                    if (Time.deltaTime <= 0f) { movers[i] = m; continue; }   // paused: keep the lean as it is (no jolt on resume)
                    float dt = Time.deltaTime, v = (x - m.lastX) / dt, acc = (v - m.lastV) / dt;
                    float target = Mathf.Clamp(acc * .3f, -11f, 11f), speed01 = Mathf.Clamp01(Mathf.Abs(v) / 4f);
                    m.leanV += (180f * (target - m.lean) - 9f * m.leanV) * dt; m.lean += m.leanV * dt;
                    float jig = speed01 * 2.6f * Mathf.Sin(Time.time * 19f + i * 2f);
                    m.t.position = At(m.along, x, .07f * speed01 * Mathf.Abs(Mathf.Sin(Time.time * 23f + i)));
                    m.t.rotation = Quaternion.AngleAxis(m.lean + jig, mech.f) * Quaternion.AngleAxis(speed01 * .8f * Mathf.Sin(Time.time * 15f), mech.r) * m.rot;
                    m.lastX = x; m.lastV = v;
                    m.rolling = p > 0f && p < 1f; movers[i] = m;
                    var w = m.t.Find("Warn");
                    if (w != null) { w.localPosition = new Vector3(0f, 4f + .18f * Mathf.Sin(Time.time * 6f + i), 0f); w.localScale = Vector3.one * (p >= 1f ? .7f : 1f + .12f * Mathf.Abs(Mathf.Sin(Time.time * 8f))); }
                }
                break;
            case MechKind.Parade:
                for (int i = 0; i < movers.Count; i++)
                {
                    var m = movers[i]; if (m.t == null || m.t.GetComponent<KnockAway>() != null) continue;   // 9 Dec: knocked away - it flies on its own
                    if (a > -60f) m.along += m.speed * Time.deltaTime;   // the floats start rolling when the runner comes near
                    m.t.position = At(m.along, m.x, 0f);
                    // 7 Dec: the model dancers' hop is FloatDancer's now (this bob fought it); the block dancers of the fallback float keep it
                    var dancers = m.t.Find("Dancers");
                    if (dancers != null) foreach (Transform d in dancers) if (d.GetComponent<FloatDancer>() == null) d.localPosition = new Vector3(d.localPosition.x, 1.05f + .12f * Mathf.Abs(Mathf.Sin(Time.time * 7f + d.GetSiblingIndex())), d.localPosition.z);
                    movers[i] = m;
                }
                break;
        }
        // 29 Nov: also ends after a corner (the runner's 'along' stops growing once the road turns, which left the market carts
        // stuck as busy forever and blocked every later event) and, as a last guard, after enough run distance
        // 30 Nov (DON: "what is happening"): a title as the runner comes up to the stretch, and a cheer once it is passed
        if (!mech.announced && a > -55f)
        {
            mech.announced = true;
            RunFx.StreetShout(mech.kind == MechKind.TrafficLight ? "TRAFFIC LIGHT! RUN THE GREEN LANE" : mech.kind == MechKind.MarketCart ? "KARITON! CARTS ROLLING IN" : "PARADA! DODGE THE FLOATS", MalolosUI.Yellow);   // 1 Dec: jeepney signboard font
            AudioManager.PlayAccent(1.2f, .5f);
        }
        bool turned = Vector3.Dot(player.ForwardDirection, mech.f) < .9f;
        if (a > mech.len + 25f) { RunFx.Say(mech.kind == MechKind.TrafficLight ? "GREEN LIGHT, GALING!" : "LIGTAS! NICE DODGE!", MalolosUI.Yellow); RunFun.Fireworks(1); ClearMech(); }
        else if (turned || player.CurrentDistance - mech.placedRun > mech.len + 200f) ClearMech();
    }

    /// <summary>10 Dec 2026 (DEMO): ends the road mechanic and any bonus round so a DEMO press plays right away.</summary>
    public void DemoStop() { if (mech != null) ClearMech(); if (bonanza) EndBonanza(false); bonanzaPending = false; }
    void ClearMech()
    {
        mech = null; lightsSet = false;
        foreach (var p in props) if (p != null) Destroy(p);
        props.Clear(); lamps.Clear(); movers.Clear();
    }

    // ---- art helpers
    static Material lit, unlit; static MaterialPropertyBlock mpb;
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    GameObject Prim(PrimitiveType type, Transform parent, Vector3 lp, Vector3 s, Color c, Quaternion? rot = null, bool glowing = false)
    {
        if (lit == null) { lit = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true }; }
        if (unlit == null) { var sh = Shader.Find("Universal Render Pipeline/Unlit"); unlit = new Material(sh != null ? sh : lit.shader) { enableInstancing = true }; }
        if (mpb == null) mpb = new MaterialPropertyBlock();
        var g = GameObject.CreatePrimitive(type); Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false); g.transform.localPosition = lp; g.transform.localScale = s; if (rot.HasValue) g.transform.localRotation = rot.Value;
        var mr = g.GetComponent<MeshRenderer>(); mr.sharedMaterial = glowing ? unlit : lit; mpb.SetColor(BaseColorId, c); mr.SetPropertyBlock(mpb);
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }
    static void Paint(Renderer r, Color c) { if (mpb == null) mpb = new MaterialPropertyBlock(); mpb.SetColor(BaseColorId, c); r.SetPropertyBlock(mpb); }
    Transform Root(string name, Vector3 at)
    {
        var go = new GameObject(name); go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(mech.f, Vector3.up));
        go.AddComponent<PooledObject>(); props.Add(go);
        return go.transform;
    }
    GameObject Solid(Transform t, Vector3 center, Vector3 size)
    {   // a real obstacle: front and side hits end the run, like any road obstacle
        t.gameObject.tag = "Obstacle"; int layer = LayerMask.NameToLayer("Obstacle"); if (layer >= 0) t.gameObject.layer = layer;
        var col = t.gameObject.AddComponent<BoxCollider>(); col.center = center; col.size = size;
        var rb = t.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
        return t.gameObject;
    }

    // ---- Traffic Light Challenge
    static readonly Color Red = new Color(1f, .12f, .1f), Amber = new Color(1f, .72f, .1f), Go = new Color(.2f, 1f, .35f), Off = new Color(.12f, .12f, .13f);
    void BuildLights()
    {
        float half = Mathf.Abs(mech.lanes[2] - mech.lanes[0]) * .5f + 2.4f;
        var g = Root("TrafficGantry", At(20f, 0f, 0f));
        // 29 Nov (DON: polish to the game's art style): the Rounded Style 03 gantry model (Art/EventProps_v01); the old blocks stay as a fallback
        var model = EventProp("EP_TrafficGantry");
        if (model != null) { var m = Instantiate(model, g, false); m.transform.localScale = new Vector3(half / 5.1f, 1f, 1f); }
        else
        {
            Color steel = new Color(.55f, .57f, .6f);
            foreach (float x in new[] { -half, half }) Prim(PrimitiveType.Cylinder, g, new Vector3(x, 3.3f, 0f), new Vector3(.3f, 3.3f, .3f), steel);
            Prim(PrimitiveType.Cube, g, new Vector3(0f, 6.4f, 0f), new Vector3(half * 2f + .4f, .3f, .3f), steel);
        }
        lamps.Clear();
        for (int i = 0; i < 3; i++)
        {
            float x = mech.lanes[i];
            if (model == null) Prim(PrimitiveType.Cube, g, new Vector3(x, 5.4f, 0f), new Vector3(.7f, 1.9f, .45f), new Color(.1f, .1f, .12f));
            for (int k = 0; k < 3; k++)
            {
                var lamp = model != null
                    ? Prim(PrimitiveType.Cylinder, g, new Vector3(x, 6.0f - k * .6f, -.2f), new Vector3(.38f, .012f, .38f), Off, Quaternion.Euler(90f, 0f, 0f), true)   // a flat lens inside the model's visor
                    : Prim(PrimitiveType.Sphere, g, new Vector3(x, 6.0f - k * .6f, -.25f), new Vector3(.44f, .44f, .12f), Off, null, true);
                lamps.Add(lamp.GetComponent<Renderer>());
            }
        }
        g.gameObject.SetActive(false); g.gameObject.SetActive(true);   // lets the world-bend adapter see the model
        // white stop line across the red lanes, then stopped cars just past it
        var stop = Root("StopLine", At(58f, 0f, .03f));
        Prim(PrimitiveType.Cube, stop, Vector3.zero, new Vector3(half * 2f - 4.6f, .02f, .35f), Color.white);
        var cars = ThemedArt != null ? ThemedArt.stoppedCars : null;
        int ci = 0;
        for (int i = 0; i < 3; i++)
        {
            if (i == mech.green || cars == null || cars.Length == 0) continue;
            var pre = cars[ci++ % cars.Length]; if (pre == null) continue;
            var go = Instantiate(pre, At(i == (mech.green + 1) % 3 ? 63f : 70f, mech.lanes[i], 0f), Quaternion.LookRotation(mech.f, Vector3.up) * pre.transform.rotation);
            props.Add(go);
            var vm = go.GetComponent<VehicleMover>(); if (vm != null) vm.Park(mech.f);
        }
        SetLights(true);
    }
    void SetLights(bool waiting)
    {
        for (int i = 0; i < 3 && lamps.Count >= 9; i++)
        {
            bool blink = waiting && Mathf.Repeat(Time.time, .8f) < .4f;
            Paint(lamps[i * 3 + 0], !waiting && i != mech.green ? Red : Off);
            Paint(lamps[i * 3 + 1], waiting ? (blink ? Amber : Off) : Off);
            Paint(lamps[i * 3 + 2], !waiting && i == mech.green ? Go : Off);
        }
    }

    // ---- Market Cart Escape
    void BuildCarts()
    {
        var ms = Resources.Load<PistaMeshySet>("Pista/PistaMeshySet");
        float edge = Mathf.Abs(mech.lanes[2] - mech.lanes[0]) * .5f + 2.2f;
        // cart A from the left sidewalk into the centre lane; cart B from the right sidewalk into the right lane (the left lane stays open)
        AddCart(ms, 40f, -edge, mech.lanes[1]);
        AddCart(ms, 78f, edge, mech.lanes[2]);
    }
    void AddCart(PistaMeshySet ms, float along, float fromX, float toX)
    {
        var t = Root("VendorCart", At(along, fromX, 0f));
        if (ms != null && ms.cart != null) { var g = Instantiate(ms.cart, t, false); g.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); g.transform.localScale = Vector3.one * 3f; }
        else Prim(PrimitiveType.Cube, t, new Vector3(0f, .8f, 0f), new Vector3(1.6f, 1.6f, 1.2f), new Color(.95f, .6f, .1f));
        // a striped awning so it reads as a market cart from far away
        for (int k = 0; k < 4; k++) Prim(PrimitiveType.Cube, t, new Vector3(-.6f + k * .4f, 2.95f, 0f), new Vector3(.4f, .06f, 1.4f), k % 2 == 0 ? new Color(1f, .85f, .1f) : Color.white);
        // 30 Nov: a bobbing yellow "!" sign over each cart so the player sees it is about to roll into a lane
        var warn = new GameObject("Warn").transform; warn.SetParent(t, false); warn.localPosition = new Vector3(0f, 4f, 0f);
        Prim(PrimitiveType.Cube, warn, Vector3.zero, new Vector3(.95f, .95f, .12f), new Color(1f, .82f, .1f), Quaternion.Euler(0f, 0f, 45f), true);
        Prim(PrimitiveType.Cube, warn, new Vector3(0f, .1f, -.08f), new Vector3(.14f, .42f, .04f), new Color(.1f, .1f, .12f), null, true);
        Prim(PrimitiveType.Cube, warn, new Vector3(0f, -.24f, -.08f), new Vector3(.14f, .13f, .04f), new Color(.1f, .1f, .12f), null, true);
        Solid(t, new Vector3(0f, 1.1f, 0f), new Vector3(1.8f, 2.2f, 1.6f));
        movers.Add(new Mover { t = t, along = along, x = fromX, toX = toX, rot = t.rotation, lastX = fromX });
    }

    // ---- Festival Parade
    static readonly Color[] Fiesta = { new Color(.95f, .2f, .45f), new Color(1f, .75f, .1f), new Color(.2f, .6f, 1f), new Color(.3f, .8f, .3f) };
    void BuildParade()
    {
        int[] lane = { 0, 2, 1 }; float[] at = { 30f, 62f, 96f };
        for (int i = 0; i < 3; i++) AddFloat(at[i], mech.lanes[lane[i]], i);
        // spectators waving on both sidewalks
        float edge = Mathf.Abs(mech.lanes[2] - mech.lanes[0]) * .5f + 2.4f;
        // 29 Nov: the cheering crowd (other runner outfits playing Cheer, RunFun) lines the parade; block people only if it cannot be made
        if (!RunFun.CrowdAlong(mech.o, mech.f, mech.r, edge + .4f, 12f, 24f))
            for (int k = 0; k < 8; k++)
            {
                var t = Root("Spectator", At(10f + k * 13f, (k % 2 == 0 ? -1f : 1f) * (edge + .4f), 0f));
                Person(t, Vector3.zero, Fiesta[k % 4], .9f);
            }
    }
    static readonly string[] FloatColour = { "Pink", "Yellow", "Blue" };
    static readonly string[] DancerName = { "Parade_DancerF", "Parade_DancerM", "Parade_DancerF_Yellow" };
    static GameObject EventProp(string name) => Resources.Load<GameObject>("EventProps/" + name);
    void AddFloat(float along, float x, int idx)
    {
        var t = Root("ParadeFloat", At(along, x, 0f));
        var model = EventProp("EP_ParadeFloat_" + FloatColour[idx % 3]);
        if (model != null)
        {   // 29 Nov: Rounded Style 03 float + the existing rounded parade dancers and flower arch (SingkabanParade_v02)
            Instantiate(model, t, false);
            var arch = Resources.Load<GameObject>("SingkabanParade_v02/Parade_FlowerArch");
            if (arch != null) { var a = Instantiate(arch, t, false); a.transform.localPosition = new Vector3(0f, 1.15f, -.2f); a.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * arch.transform.localRotation; a.transform.localScale = arch.transform.localScale * 1.25f; }
            var crew = new GameObject("Dancers").transform; crew.SetParent(t, false); crew.localPosition = new Vector3(0f, .1f, 0f);
            for (int k = 0; k < 3; k++)
            {
                // 7 Dec (DON: "not awkward"): dancers with arms that dance on the beat (were armless statues)
                FloatDancer.Make(crew, DancerName[(idx + k) % 3], new Vector3(-.65f + k * .65f, 1.05f, -1.2f + (k % 2) * .5f), .85f, idx * 3 + k);
            }
            foreach (var c in t.GetComponentsInChildren<Collider>(true)) Destroy(c);
            Solid(t, new Vector3(0f, 1.5f, 0f), new Vector3(2.2f, 3f, 4.4f));
            movers.Add(new Mover { t = t, along = along, x = x, toX = x, speed = 5f });
            t.gameObject.SetActive(false); t.gameObject.SetActive(true);
            return;
        }
        Color body = Fiesta[idx % 4], trim = Fiesta[(idx + 1) % 4];
        Prim(PrimitiveType.Cube, t, new Vector3(0f, .55f, 0f), new Vector3(2.2f, .9f, 4.4f), body);
        for (int k = 0; k < 6; k++) Prim(PrimitiveType.Cube, t, new Vector3(0f, .2f, -2.0f + k * .8f), new Vector3(2.26f, .3f, .4f), k % 2 == 0 ? trim : Color.white);
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1.5f, 1.5f })
            Prim(PrimitiveType.Cylinder, t, new Vector3(sx * 1.15f, .3f, sz), new Vector3(.6f, .1f, .6f), new Color(.15f, .15f, .15f), Quaternion.Euler(0f, 0f, 90f));
        // a flower arch over the deck
        foreach (float sx in new[] { -.95f, .95f }) Prim(PrimitiveType.Cylinder, t, new Vector3(sx, 2.1f, 1.4f), new Vector3(.12f, 1.1f, .12f), new Color(.78f, .68f, .32f));
        for (int k = 0; k < 9; k++)
        {
            float ang = Mathf.PI * k / 8f;
            Prim(PrimitiveType.Sphere, t, new Vector3(Mathf.Cos(ang) * .95f, 3.1f + Mathf.Sin(ang) * .6f, 1.4f), Vector3.one * .4f, Fiesta[k % 4]);
        }
        var dancers = new GameObject("Dancers").transform; dancers.SetParent(t, false);
        for (int k = 0; k < 3; k++) Person(dancers, new Vector3(-.6f + k * .6f, 1.05f, -.6f + (k % 2) * .5f), Fiesta[(idx + k + 2) % 4], .85f);
        Solid(t, new Vector3(0f, 1.5f, 0f), new Vector3(2.2f, 3f, 4.4f));
        movers.Add(new Mover { t = t, along = along, x = x, toX = x, speed = 5f });
    }
    void Person(Transform parent, Vector3 lp, Color shirt, float scale)
    {
        var p = new GameObject("Person").transform; p.SetParent(parent, false); p.localPosition = lp; p.localScale = Vector3.one * scale;
        Prim(PrimitiveType.Capsule, p, new Vector3(0f, .55f, 0f), new Vector3(.4f, .45f, .3f), new Color(.2f, .25f, .45f));
        Prim(PrimitiveType.Capsule, p, new Vector3(0f, 1.05f, 0f), new Vector3(.46f, .32f, .34f), shirt);
        Prim(PrimitiveType.Sphere, p, new Vector3(0f, 1.48f, 0f), Vector3.one * .3f, new Color(.78f, .58f, .42f));
        Prim(PrimitiveType.Sphere, p, new Vector3(0f, 1.58f, .02f), new Vector3(.32f, .16f, .32f), new Color(.1f, .08f, .07f));
        foreach (float sx in new[] { -1f, 1f }) Prim(PrimitiveType.Capsule, p, new Vector3(sx * .3f, 1.35f, 0f), new Vector3(.12f, .3f, .12f), shirt, Quaternion.Euler(0f, 0f, sx * -30f));
    }

    KaratigRushSet art; bool artTried;
    KaratigRushSet ThemedArt { get { if (!artTried) { artTried = true; art = Resources.Load<KaratigRushSet>("Karatig/KaratigRushSet"); } return art; } }

    // ================================================================ Pista Bonanza (29 Nov, DON: bonus round, option 1)
    // A PERFECT themed event (ThemedEvents.Finish) opens ~7 s of road with all three lanes full of gold coins and nothing to hit: the road
    // ahead is reserved and cleared (RoadSpawner.ReserveBonusRoad), coin rows are built as the runner goes (29 Nov: lane lines only - all lanes, then one gold path, then all lanes),
    // the runner cannot crash, the screen glows gold and a "+coins" total pops at the end. Bonus coins never break the coin streak.
    public static bool BonanzaActive => Instance != null && Instance.bonanza;
    /// <summary>29 Nov: the Bonanza is on or about to start (the 1.2 s after a perfect event): no other event may be placed then.</summary>
    public static bool BonanzaSoon => Instance != null && (Instance.bonanza || Instance.bonanzaPending);
    const float BonanzaFrom = 22f, BonanzaLen = 150f, RowGap = 2.4f;
    bool bonanza, bonanzaPending, keptInvincible; float bonanzaAt, bonanzaRun, bonanzaWanted, bLen = BonanzaLen, bLeg = 35f, bLead = 10f; int bonanzaCoins, rowsMade;
    Vector3 bO, bF, bR; float bLane; GameObject bonusCoin;
    readonly List<GameObject> bonusCoins = new List<GameObject>();

    public void StartBonanza(float delay = 1.2f)
    {
        if (bonanza || bonanzaPending) return;
        bonanzaPending = true; bonanzaAt = Time.time + delay; bonanzaWanted = Time.time;   // after the event's own reward has shown
    }
    void BonanzaUpdate()
    {
        if (bonanzaPending && Time.time >= bonanzaAt) { bonanzaPending = false; BeginBonanza(); }
        if (!bonanza) return;
        float a = Vector3.Dot(player.transform.position - bO, bF);
        while (rowsMade * RowGap < Mathf.Min(bLen, a + 75f - BonanzaFrom)) { MakeRow(rowsMade); rowsMade++; }
        for (int i = 0; i < bonusCoins.Count; i++) if (bonusCoins[i] != null) bonusCoins[i].transform.Rotate(0f, 160f * Time.deltaTime, 0f, Space.World);
        // traffic that drives in from beyond the cleared road (oncoming jeepneys) poofs before it reaches the coins
        if (Time.time >= nextSweep)
        {
            nextSweep = Time.time + .25f;
            var pp = player.transform.position;
            foreach (var v in FindObjectsByType<VehicleMover>(FindObjectsSortMode.None)) Sweep(v.gameObject, pp);
            foreach (var o in GameObject.FindGameObjectsWithTag("Obstacle")) Sweep(o, pp);
        }
        // 29 Nov: a corner also ends it ('a' stops growing once the road turns, which kept the runner invincible for good)
        if (a > BonanzaFrom + bLen + 4f || Vector3.Dot(player.ForwardDirection, bF) < .9f || player.CurrentDistance - bonanzaRun > BonanzaFrom + bLen + 120f) EndBonanza(true);
    }
    float nextSweep;
    void Sweep(GameObject o, Vector3 pp)
    {
        if (o == null || !o.activeInHierarchy || props.Contains(o)) return;
        float ahead = Vector3.Dot(o.transform.position - pp, bF);
        if (ahead < 1f || ahead > 80f || Mathf.Abs(Vector3.Dot(o.transform.position - bO, bR)) > bLane * 1.5f + .8f) return;
        if (o.GetComponentInChildren<CoinCollectible>(true) != null || o.GetComponentInChildren<PowerUpPickup>(true) != null || o.GetComponentInChildren<HeritageKeyPickup>(true) != null) return;
        PoofFx.PlayFor(o);
        if (RoadSpawner.Instance != null && o.GetComponent<PooledObject>() != null) RoadSpawner.Instance.CollectObject(o); else o.SetActive(false);
    }
    void BeginBonanza()
    {
        if (player == null || RoadSpawner.Instance == null || player.IsGameOver) return;
        // 29 Nov: rows stop before the next corner; too close to one = start just after the turn
        bLen = Mathf.Min(BonanzaLen, RoadSpawner.Instance.MetresToCorner - BonanzaFrom - 6f);
        if (bLen < (Time.time - bonanzaWanted > 15f ? 20f : 45f)) { bonanzaPending = true; bonanzaAt = Time.time + .5f; return; }   // short old-town streets: a shorter round after 15 s
        bonusCoin = RoadSpawner.Instance.ReserveBonusRoad(BonanzaFrom + bLen + 12f);
        if (bonusCoin == null) return;
        bF = player.ForwardDirection; bR = player.RightDirection; bLane = player.LaneDistance;
        // the road's centre line (the segment origin's line), not the runner: a mid-swipe start would shift every row by a lane
        var so = player.SegmentOrigin;
        bO = so + bF * Vector3.Dot(player.transform.position - so, bF); bO.y = so.y;
        bonanza = true; bonanzaCoins = 0; rowsMade = 0; bonanzaRun = player.CurrentDistance;
        float v = Mathf.Max(10f, player.EffectiveForwardSpeed); bLeg = Mathf.Clamp(v * 2f, 25f, 50f); bLead = Mathf.Clamp(v * .6f, 6f, 14f);
        keptInvincible = PowerUpManager.Instance != null && PowerUpManager.Instance.IsMotorcycleActive;
        player.SetInvincible(true);
        ShowGlow(true);
        RunFx.Shout("PISTA BONANZA!", MalolosUI.Yellow);
        RunFun.Fireworks(3); AudioManager.PlayAccent(1.4f, .7f);
    }
    void MakeRow(int i)
    {
        if (bonusCoin == null) return;
        // 29 Nov (DON: "only 3 lanes ... coins in between ... hard to track"): every coin sits on a lane line at running height (no in-between
        // coins, no jump arcs). First 30 m and the last 30 m: all three lanes full. In between: ONE gold path that moves one lane at a time,
        // about every 2 s at the runner's speed; the next lane's coins start ~0.6 s before the old lane stops, so the player sees where to swipe.
        float a = BonanzaFrom + i * RowGap, d = a - BonanzaFrom;
        const float y = .9f, Open = 30f;
        float Leg = bLeg, Lead = bLead;
        for (int lane = -1; lane <= 1; lane++)
        {
            bool on;
            if (d < Open || d > bLen - Open) on = true;
            else
            {
                float pd = d - Open; int leg = Mathf.FloorToInt(pd / Leg);
                on = lane == PathLane(leg) || (pd - leg * Leg > Leg - Lead && lane == PathLane(leg + 1));
            }
            if (!on) continue;
            float x = lane * bLane;
            var p = bO + bF * a + bR * x; p.y = bO.y + y;
            var go = Instantiate(bonusCoin, p, Quaternion.LookRotation(bF, Vector3.up));
            go.SetActive(true); bonusCoins.Add(go);
            WorldBendRuntimeMaterials.Prepare(go);   // 9 Dec: Bonanza coins have no pool tag - bend them like the road
        }
    }
    /// <summary>Tests: the path lane (0-2) 'ahead' metres in front of the runner, or -1 where all lanes are full / no Bonanza.</summary>
    public int DebugBonanzaLane(float ahead)
    {
        if (!bonanza || player == null) return -1;
        float d = Vector3.Dot(player.transform.position - bO, bF) + ahead - BonanzaFrom;
        if (d < 30f || d > bLen - 30f) return -1;
        return PathLane(Mathf.FloorToInt((d - 30f) / bLeg)) + 1;
    }
    static readonly int[] BonanzaPath = { 0, -1, 0, 1, 0, 1, 0, -1 };   // centre, left, centre, right ... (always one swipe away)
    static int PathLane(int leg) => BonanzaPath[((leg % BonanzaPath.Length) + BonanzaPath.Length) % BonanzaPath.Length];
    void EndBonanza(bool showTotal)
    {
        if (!bonanza) return;
        bonanza = false;
        foreach (var c in bonusCoins) if (c != null) Destroy(c);
        bonusCoins.Clear();
        if (player != null && !keptInvincible && !(PowerUpManager.Instance != null && PowerUpManager.Instance.IsMotorcycleActive)) player.SetInvincible(false);
        if (feverLeft <= 0f) ShowGlow(false);
        if (showTotal) { RunFx.Shout("BONANZA! +" + bonanzaCoins, MalolosUI.Yellow); RunFun.Fireworks(2); AudioManager.PlayAccent(1.7f, .7f); }
    }

    // ================================================================ UI: streak chip and the Fever glow
    Canvas canvas; RectTransform chip; TMP_Text chipText; Image glow;
    void BuildUI()
    {
        var go = new GameObject("RunMechanicsUI"); go.transform.SetParent(transform, false);
        canvas = ShowcaseQuiz.MakeCanvas(go); canvas.sortingOrder = 150;
        var root = MalolosUI.Rect(go.transform, "Root"); MalolosUI.Stretch(root);
        glow = MalolosUI.Img(root, "FeverGlow", GlowSprite(), new Color(1f, .78f, .2f, .6f)); MalolosUI.Stretch(glow.rectTransform);
        glow.raycastTarget = false; glow.preserveAspect = false; glow.gameObject.SetActive(false);   // stretched to the screen edges
        var sa = Screen.safeArea; float topInset = Screen.height > 0 ? (Screen.height - sa.yMax) / Screen.height * 1920f : 0f;
        chip = MalolosUI.Rect(root, "Streak");
        chip.anchorMin = chip.anchorMax = new Vector2(0f, 1f); chip.pivot = new Vector2(0f, 1f);
        chip.sizeDelta = new Vector2(300f, 64f); chip.anchoredPosition = new Vector2(28f, -420f - topInset);
        var bg = MalolosUI.Img(chip, "Bg", MalolosUI.Rounded, MalolosUI.Glass); MalolosUI.Stretch(bg.rectTransform);
        chipText = MalolosUI.Text(chip, "", 38, MalolosUI.TitleFont, MalolosUI.Cream); MalolosUI.Outlined(chipText, .22f, .6f); MalolosUI.Stretch(chipText.rectTransform);
        chipText.alignment = TextAlignmentOptions.Center;
        chip.gameObject.SetActive(false);
    }
    void UpdateStreakUI(bool pulse)
    {
        if (canvas == null) BuildUI();
        bool show = streak >= 10 || feverLeft > 0f;
        chip.gameObject.SetActive(show);
        if (!show) return;
        chipText.text = feverLeft > 0f ? "<color=#FFC430>FEVER</color>  " + streak : "STREAK <color=#FFC430>" + streak + "</color>/" + FeverAt;
        if (pulse) chip.localScale = Vector3.one * 1.08f;
    }
    void LateUpdate() { if (chip != null && chip.localScale.x > 1f) chip.localScale = Vector3.one * Mathf.MoveTowards(chip.localScale.x, 1f, Time.unscaledDeltaTime * .8f); }
    void ShowGlow(bool on) { if (canvas == null) BuildUI(); if (glow != null) glow.gameObject.SetActive(on); }
    static Sprite glowSprite;
    static Sprite GlowSprite()
    {   // a soft gold frame: clear in the middle, glowing at the screen edges
        if (glowSprite != null) return glowSprite;
        const int N = 64; var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
        {
            float dx = Mathf.Abs(x - (N - 1) * .5f) / (N * .5f), dy = Mathf.Abs(y - (N - 1) * .5f) / (N * .5f);
            float e = Mathf.Max(dx, dy); float a = Mathf.Clamp01((e - .62f) / .38f); a *= a;
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }
        tex.Apply();
        glowSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(.5f, .5f));
        return glowSprite;
    }
}
