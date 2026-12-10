using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum ThemedKind { Karatig, Kalesa, Singkaban, Market, Band, Photo }

/// <summary>
/// 28 Nov 2026: DON's Mini-Game Expansion Pack, all six events, each THEMED BY PLACE (DON's pick) and EARNED (DON: "it's a dessert, work for it
/// first"): no mini-game (these or the Pista games) before EarnAt metres of the run, and MiniGameGap metres of normal road between any two.
///   Karatig Jeepney Rush (MacArthur)  - a Karatig jeepney leads a gold coin trail; 65% of the trail = +1 Heritage Key, 90% = +2.
///   Kalesa Escort (Casa Real, old outer road) - the same with a kalesa.
///   Singkaban Festival (Paseo)       - collect 3 ribbons of the called colour, then pass under a Singkaban arch = +1 key.
///   Market Order (Public Market)     - collect 3 of the ordered pastry (ensaymada or inipit) = +1 key; the wrong one just doesn't count.
///   Marching Band (Cathedral, Bahay Paaralan) - the band plays on the sidewalks; jump over 4 of 6 drum rings = +1 key.
///   Heritage Photo (approaching a landmark showcase) - a camera frame; tap when it turns green = +1 key. No real camera is used.
/// Rewards go through GameManager.AddHeritageRelic (the existing key count, banked at Game Over), at most once per event. Missing never hurts.
/// RoadSpawner.ThemedEventStep picks the kind for the zone and reserves a clean stretch (no hazards, power-ups, pads or oncoming traffic);
/// Photo needs no stretch (the showcase approach is already clear) and is started here. Everything follows the runner's position, so pause freezes it.
/// </summary>
public class ThemedEvents : MonoBehaviour
{
    public static ThemedEvents Instance { get; private set; }
    public static void Ensure() { if (Instance == null) Instance = new GameObject("ThemedEvents").AddComponent<ThemedEvents>(); }
    public static bool Busy => Instance != null && Instance.state != State.Idle;

    // ---- the "dessert" rule, shared with the Pista games
    public const float EarnAt = 1200f, MiniGameGap = 600f;
    static float lastMiniGameAt = -1e9f, lastPlayerRun;
    /// <summary>True when the run has gone far enough for a mini-game and the last one was MiniGameGap metres ago.</summary>
    public static bool Earned(float run) => run >= EarnAt && run - lastMiniGameAt >= MiniGameGap;
    public static void MarkMiniGame(float run) => lastMiniGameAt = run;

    // ---- which event belongs where (zone indices from LandmarkZoneManager; the market has its own profile)
    public static bool KindForZone(int zone, bool market, out ThemedKind kind)
    {
        kind = ThemedKind.Karatig;
        if (market) { kind = ThemedKind.Market; return true; }
        switch (zone)
        {
            case 0: case 1: kind = ThemedKind.Karatig; return true;      // STI College, flyover: MacArthur
            case 2: kind = ThemedKind.Singkaban; return true;            // Paseo del Congreso
            case 4: case 7: kind = ThemedKind.Kalesa; return true;       // Casa Real, the old outer road
            case 5: case 6: kind = ThemedKind.Band; return true;         // Cathedral, Bahay Paaralan
        }
        return false;                                                     // Barasoain (3): the Heritage Photo instead
    }
    public static float StretchLength(ThemedKind k) => k == ThemedKind.Karatig || k == ThemedKind.Kalesa ? 120f : 100f;
    public static bool UsesCoinTrail(ThemedKind k) => k == ThemedKind.Karatig || k == ThemedKind.Kalesa;
    public const float TrailSpacing = 3.2f;

    // ---- the guide route (Karatig, Kalesa): centre, left, right, centre, 30 m legs, smooth 7 m lane changes
    static readonly int[] Route = { 1, 0, 2, 1 };
    const float Leg = 30f, Change = 7f, Lead = 20f;
    public static float TrailX(float along, float[] laneX)
    {
        int leg = Mathf.Clamp(Mathf.FloorToInt(along / Leg), 0, Route.Length - 1);
        float x = laneX[Route[leg]], into = along - leg * Leg;
        if (leg > 0 && into < Change) x = Mathf.Lerp(laneX[Route[leg - 1]], x, Mathf.SmoothStep(0f, 1f, into / Change));
        return x;
    }

    enum State { Idle, Waiting, Active }
    State state;
    ThemedKind kind;
    Vector3 origin, f, r; float[] lanes; float length;
    int total, got, target; bool rewarded;
    PlayerController player; float placedRun;
    readonly List<GameObject> props = new List<GameObject>();
    Transform guide; Quaternion guideTurn = Quaternion.identity;
    KaratigRushSet set; bool setTried;
    static readonly Color KeyBlue = new Color(.35f, .65f, 1f);

    // objective pickups (Singkaban ribbons, Market pastries) and band rows
    struct Item { public Transform t; public float along; public int lane, type; public bool good, taken; }
    // 1 Dec (DON: "make the mini game mechanics unique"): Market = remember-the-order - three pastries in a set order, shown once
    readonly int[] order = new int[3]; float revealUntil; bool revealShown;
    // 1 Dec (DON picked "Kalesa Ride (breather)"): the Kalesa event opens a calm screen ride (PistaGames.KalesaRideGame) instead of an escort trail
    bool rideAsked;
    readonly List<Item> items = new List<Item>();
    int wantColour;   // Singkaban: 0 red, 1 yellow, 2 blue; Market: 0 ensaymada, 1 inipit
    static readonly string[] ColourName = { "PULA", "DILAW", "ASUL" };
    static readonly Color[] ColourRGB = { new Color(.9f, .15f, .15f), new Color(1f, .8f, .1f), new Color(.15f, .4f, .95f) };
    static readonly string[] ColourHex = { "#FF4646", "#FFC430", "#4C8CFF" };
    static readonly string[] PastryName = { "ENSAYMADA", "INIPIT" };

    void Awake() { Instance = this; CoinCollectible.Collected += OnCoin; }
    // 7 Dec (audit): the karatula's banner block is a static flag - a quit to the menu mid-Karatig must not leave the zone banner off for good
    void OnDestroy() { CoinCollectible.Collected -= OnCoin; ZoneBanner.Suppressed = false; if (Instance == this) Instance = null; }

    // ================================================================ placing
    public void Place(ThemedKind k, Vector3 stretchOrigin, Vector3 forward, Vector3 right, float[] laneX, int trailCoins)
    {
        Clear();
        kind = k; origin = stretchOrigin; f = forward; r = right; lanes = laneX; length = StretchLength(k);
        got = 0; rewarded = false; state = State.Waiting; rideAsked = false;
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        placedRun = player != null ? player.CurrentDistance : 0f;
        switch (k)
        {
            case ThemedKind.Karatig: case ThemedKind.Kalesa:
                total = Mathf.Max(1, trailCoins); target = Mathf.Max(1, Mathf.RoundToInt(total * .65f)); break;
            case ThemedKind.Band: total = 6; target = 4; break;
            default: total = 6; target = 3; break;
        }
        wantColour = Random.Range(0, k == ThemedKind.Market ? 2 : 3);
        if (k == ThemedKind.Market) { for (int i = 0; i < 3; i++) order[i] = Random.Range(0, 2); if (order[0] == order[1] && order[1] == order[2]) order[Random.Range(0, 3)] ^= 1; }
    }

    /// <summary>Tests: place an event 'metres' ahead of the runner with no spawner reservation (coin events then have no coin trail).</summary>
    public void DebugPlaceAhead(ThemedKind k, float metres)
    {
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (player == null) return;
        var fw = player.ForwardDirection; var rt = player.RightDirection;
        Vector3 o = player.transform.position + fw * metres; o.y = 0f;
        float lane = 2.7f; float px = Vector3.Dot(player.transform.position - player.SegmentOrigin, rt);
        o -= rt * px;   // the stretch origin sits on the road centre line
        Place(k, o + rt * 0f, fw, rt, new[] { -lane, 0f, lane }, k == ThemedKind.Karatig || k == ThemedKind.Kalesa ? 37 : 0);
    }

    float Along(Vector3 w) => Vector3.Dot(w - origin, f);
    float Side(Vector3 w) => Vector3.Dot(w - origin, r);
    Vector3 At(float along, float x, float y) { var p = origin + f * along + r * x; p.y = origin.y + y; return p; }

    // read-only (tests, hints)
    public int CoinsGot => got; public int Target => target; public int Total => total; public bool Active => state == State.Active; public ThemedKind Kind => kind;
    public int RouteLaneAt(Vector3 w, float ahead)
    {
        if (state == State.Idle) return -1;
        if (kind == ThemedKind.Singkaban || kind == ThemedKind.Market)
        {   // the lane of the next good item ahead
            float a = Along(w); int best = -1; float bd = 1e9f;
            foreach (var it in items) if ((kind == ThemedKind.Market ? got < 3 && it.type == order[got] : it.good) && !it.taken && it.along > a - .5f && it.along - a < bd) { bd = it.along - a; best = it.lane; }   // 7 Dec: Market items are judged at pick-up (the order)
            return best;
        }
        float aa = Mathf.Clamp(Along(w) + ahead, 0f, length - .01f);
        return Route[Mathf.Clamp(Mathf.FloorToInt(aa / Leg), 0, Route.Length - 1)];
    }
    /// <summary>Tests (Band): metres to the next drum row ahead, or -1.</summary>
    public float NextBeatAhead(Vector3 w)
    {
        if (state != State.Active || kind != ThemedKind.Band) return -1f;
        float a = Along(w), best = -1f;
        foreach (var it in items) if (!it.taken && it.lane == 1 && it.along > a) { float d = it.along - a; if (best < 0f || d < best) best = d; }
        return best;
    }

    // ================================================================ running
    void Update()
    {
        if (player == null) { player = FindFirstObjectByType<PlayerController>(); if (player == null) return; }
        if (player.CurrentDistance + 20f < lastPlayerRun) { lastMiniGameAt = -1e9f; photoLastRun = -1e9f; if (state == State.Idle) ZoneBanner.Suppressed = false; }   // a new run: earn it again
        lastPlayerRun = player.CurrentDistance;
        var gm = GameManager.Instance;
        if (state == State.Idle) return;   // 10 Dec (DON: "remove it"): the Heritage Photo no longer starts (PhotoWatch kept but unused)
        if (player.IsGameOver || (gm != null && gm.IsGameOver) || player.CurrentDistance + 5f < placedRun) { Clear(); return; }
        if (kind == ThemedKind.Photo) { PhotoUpdate(); return; }

        var pp = player.transform.position;
        float along = Along(pp);
        if (state == State.Waiting)
        {
            if (along < -60f) return;
            state = State.Active;
            RunHighlights.MiniGame();
            Begin();
        }

        if (kind == ThemedKind.Kalesa)
        {   // the ride opens near the start of the stretch, once the runner is calm (on the ground, no slow-mo, no showcase)
            if (!rideAsked && along > -8f)
            {
                var show = LandmarkShowcaseManager.Instance;
                bool calm = gm != null && !gm.IsPaused && !gm.IsGameOver && Time.timeScale > .95f && (show == null || !show.IsShowcasing) && !player.IsAirborne;
                if (calm)
                {
                    PistaGames.Ensure();
                    rideAsked = PistaGames.Instance.StartKalesaRide((kept, beats) =>
                    {
                        if (state == State.Idle) return;
                        total = Mathf.Max(1, beats); got = kept; target = Mathf.CeilToInt(total * .6f);
                        Finish();
                    });
                }
                else if (along > 25f) { Clear(); return; }   // never got a calm moment: skip it quietly
            }
            if (!rideAsked && (Vector3.Dot(player.ForwardDirection, f) < .9f || player.CurrentDistance - placedRun > length + 220f)) Clear();
            if (rideAsked && player.CurrentDistance - placedRun > length + 400f) Clear();   // 7 Dec (bug hunt): a ride that never reported back can't hold the event slot all run
            return;
        }
        if (guide != null)
        {
            float ja = along + Lead;
            if (along > length - Lead) ja += (along - (length - Lead)) * 1.6f;   // pulls away at the end
            float jx = TrailX(Mathf.Clamp(ja, 0f, length), lanes), jx2 = TrailX(Mathf.Clamp(ja + 2f, 0f, length), lanes);
            Vector3 dir = (f * 2f + r * (jx2 - jx)).normalized;
            guide.SetPositionAndRotation(At(ja, jx, 0f), Quaternion.LookRotation(dir, Vector3.up) * guideTurn);
            GuideFx(dir);
        }
        TickFx();

        // pickups and drum rows
        float side = Side(pp), feet = pp.y - origin.y;
        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            if (it.taken || it.t == null) continue;
            if (kind == ThemedKind.Singkaban) it.t.rotation = Quaternion.LookRotation(f, Vector3.up) * Quaternion.Euler(0f, 28f * Mathf.Sin(Time.time * 2.2f + it.along), 0f);
            else if (kind != ThemedKind.Band) { it.t.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World); }
            else { float s = 1f + .08f * Mathf.Sin(Time.time * 8f); it.t.localScale = it.t.name == "DrumPulse" ? new Vector3(s, 1f, s) : new Vector3(1.9f * s, .04f, 1.9f * s); }
            float d = along - it.along;
            if (Mathf.Abs(d) > 1.1f) continue;
            if (kind == ThemedKind.Band)
            {
                if (it.lane != 1) continue;   // one beat per row (any lane): the centre ring stands for the row
                if (d < .9f) continue;        // judge just after the row passes under the runner
                it.taken = true; items[i] = it;
                if (feet > .35f) { got++; Beat(it.along, true); } else Beat(it.along, false);
                UpdateLabel();
                continue;
            }
            if (Mathf.Abs(side - lanes[it.lane]) > 1.1f) continue;
            it.taken = true;
            if (kind == ThemedKind.Market) it.good = got < 3 && it.type == order[got];
            items[i] = it;
            it.t.gameObject.SetActive(false);
            if (it.good)
            {
                got++;
                RunFx.Burst(it.t.position, kind == ThemedKind.Singkaban ? ColourRGB[wantColour] : MalolosUI.Yellow, 10);
                AudioManager.Play(AudioManager.Sfx.Coin); AudioManager.PlayAccent(1.1f + got * .1f, .5f);
            }
            else RunFx.Say(kind == ThemedKind.Market ? (got >= 3 ? "BUO NA ANG ORDER!" : "MALI ANG ORDER!") : "IBANG KULAY!", MalolosUI.Cream);
            UpdateLabel();
        }

        if (kind == ThemedKind.Market && revealShown && Time.time >= revealUntil) { revealShown = false; UpdateLabel(); }
        if (along > length + 5f) Finish();
        else if (Vector3.Dot(player.ForwardDirection, f) < .9f || player.CurrentDistance - placedRun > length + 220f) Finish();   // 29 Nov: a corner or a lost stretch never leaves it busy
    }

    void Begin()
    {
        ShowPill(true);
        switch (kind)
        {
            case ThemedKind.Karatig: SpawnGuide(true); RunFx.StreetShout("KARATIG JEEPNEY RUSH!", MalolosUI.Yellow); break;   // 1 Dec: jeepney signboard font
            case ThemedKind.Kalesa: RunFx.Shout("KALESA RIDE!", MalolosUI.Yellow); break;
            case ThemedKind.Singkaban: BuildRibbons(); BuildArch(); CheerCrowd(2.6f); RunFx.Shout("SINGKABAN! KUNIN ANG " + ColourName[wantColour] + "!", ColourRGB[wantColour]); break;
            case ThemedKind.Market: BuildPastries(); BuildStalls(); CheerCrowd(2.6f); RunFx.Shout("TANDAAN ANG ORDER!", MalolosUI.Yellow); revealUntil = Time.time + 3.5f; revealShown = true; break;
            case ThemedKind.Band: BuildDrums(); BuildBand(); RunFx.Shout("MARCHING BAND! TALON SA TAMBOL!", MalolosUI.Yellow); break;
        }
        AudioManager.PlayAccent(1.25f, .6f);
        UpdateLabel();
    }

    void OnCoin(Vector3 at)
    {
        if (state != State.Active || rewarded || !UsesCoinTrail(kind)) return;
        float a = Along(at);
        if (a < -3f || a > length + 6f || Mathf.Abs(Side(at)) > 6f) return;
        got++;
        UpdateLabel();
    }

    // ---- 30 Nov (DON: polish the road mini-games): music notes float up from the Karatig jeepney (its radio), dust puffs kick up
    // behind the kalesa. A small pool of shapes, no colliders, gone when the event clears.
    struct Fx { public Transform t; public float age, life; public Vector3 vel; public float spin; }
    readonly List<Fx> fx = new List<Fx>(); float nextFx;
    void GuideFx(Vector3 dir)
    {
        if (Time.time < nextFx || (kind != ThemedKind.Karatig && kind != ThemedKind.Kalesa)) return;
        bool jeep = kind == ThemedKind.Karatig;
        nextFx = Time.time + (jeep ? .32f : .16f);
        Transform t;
        if (jeep)
        {
            t = Root("Note", guide.position + Vector3.up * 3.1f + r * Random.Range(-.6f, .6f));
            Color c = Random.value < .5f ? new Color(1f, .82f, .15f) : new Color(.95f, .3f, .55f);
            Prim(PrimitiveType.Sphere, t, Vector3.zero, new Vector3(.34f, .26f, .1f), c, Quaternion.Euler(0f, 0f, -20f));
            Prim(PrimitiveType.Cube, t, new Vector3(.15f, .3f, 0f), new Vector3(.06f, .6f, .06f), c);
            Prim(PrimitiveType.Cube, t, new Vector3(.25f, .55f, 0f), new Vector3(.22f, .08f, .06f), c, Quaternion.Euler(0f, 0f, -25f));
            t.gameObject.SetActive(false); t.gameObject.SetActive(true);   // the bend adapter picks it up
            fx.Add(new Fx { t = t, life = 1.3f, vel = Vector3.up * 1.6f + r * Random.Range(-.5f, .5f), spin = Random.Range(-40f, 40f) });
        }
        else
        {
            t = Root("Dust", guide.position - dir * 1.8f + r * Random.Range(-.5f, .5f) + Vector3.up * .25f);
            Prim(PrimitiveType.Sphere, t, Vector3.zero, new Vector3(1.4f, .7f, 1.1f) * Random.Range(.22f, .34f), new Color(.93f, .89f, .8f));   // flat, pale dust
            t.gameObject.SetActive(false); t.gameObject.SetActive(true);   // the bend adapter picks it up
            fx.Add(new Fx { t = t, life = .7f, vel = Vector3.up * .6f - dir * .6f + r * Random.Range(-.4f, .4f), spin = 0f });
        }
    }
    void TickFx()
    {
        for (int i = fx.Count - 1; i >= 0; i--)
        {
            var e = fx[i];
            if (e.t == null) { fx.RemoveAt(i); continue; }
            e.age += Time.deltaTime;
            if (e.age >= e.life) { props.Remove(e.t.gameObject); Destroy(e.t.gameObject); fx.RemoveAt(i); continue; }
            float k = e.age / e.life;
            e.t.position += e.vel * Time.deltaTime; e.t.Rotate(0f, 0f, e.spin * Time.deltaTime, Space.Self);
            e.t.localScale = Vector3.one * (k < .2f ? k / .2f : 1f - Mathf.Max(0f, k - .6f) / .4f) * (e.spin == 0f ? 1f + k : 1f);
            fx[i] = e;
        }
    }

    void Beat(float along, bool hit)
    {
        if (hit)
        {
            AudioManager.PlayAccent(.8f + got * .12f, .8f);
            if (player != null) RunFx.Burst(player.transform.position + Vector3.up * .3f, MalolosUI.Yellow, 8);
            // 30 Nov: festival confetti on every good beat (pink and blue on top of the gold)
            if (player != null) { RunFx.Burst(player.transform.position + Vector3.up * .8f, new Color(.95f, .3f, .55f), 10); RunFx.Burst(player.transform.position + Vector3.up * .8f, new Color(.25f, .6f, 1f), 10); }
            if (got == target) RunFx.Say("GALING!", MalolosUI.Yellow);
        }
    }

    void Finish()
    {
        if (!rewarded)
        {
            rewarded = true;   // at most once per event
            var gm = GameManager.Instance;
            bool pass = got >= target;
            if (pass && gm != null)
            {
                int keys = UsesCoinTrail(kind) && got >= Mathf.CeilToInt(total * .9f) ? 2 : 1;
                int given = 0;
                for (int i = 0; i < keys; i++) if (gm.AddHeritageRelic()) given++;
                if (given > 0)
                {
                    RunFx.Shout(given == 2 ? "PERFECT! +2 HERITAGE KEYS" : "+1 HERITAGE KEY!", KeyBlue);
                    if (player != null) RunFx.Burst(player.transform.position + Vector3.up * 1.4f, KeyBlue, 30);
                    RunFun.Fireworks(given == 2 ? 4 : 2);
                    AudioManager.PlayAccent(1.6f, .7f);
                }
            }
            else RunFx.Say("SAYANG! " + got + "/" + target, MalolosUI.Cream);
            // 29 Nov (DON, option 1): a PERFECT event opens the Pista Bonanza bonus round
            bool perfect = UsesCoinTrail(kind) ? got >= Mathf.CeilToInt(total * .9f) : got >= 5;
            if (perfect && RunMechanics.Instance != null) RunMechanics.Instance.StartBonanza();
        }
        Clear();
    }

    // 30 Nov (DON: polish Market / Singkaban): the cheering crowd (other runner outfits, RunFun) lines the street, in front of the stalls
    void CheerCrowd(float off) { float edge = Mathf.Abs(lanes[2] - lanes[0]) * .5f + off; RunFun.CrowdAlong(origin, f, r, edge, 12f, 16f); }

    /// <summary>10 Dec 2026 (DON: DEMO buttons must play right away): ends the running event so a DEMO press is not blocked.
    /// Not while a screen game is open (the Kalesa Ride reports back to this event).</summary>
    public void DemoStop() { if (state != State.Idle && !PistaGames.OverlayOpen) Clear(); }
    void Clear()
    {
        foreach (var e in fx) if (e.t != null) Destroy(e.t.gameObject);
        fx.Clear();
        state = State.Idle;
        if (guide != null) Destroy(guide.gameObject);
        guide = null;
        foreach (var p in props) if (p != null) Destroy(p);
        props.Clear(); items.Clear();
        ShowPill(false); ShowFrame(false);
    }

    // ================================================================ art
    KaratigRushSet Set { get { if (!setTried) { setTried = true; set = Resources.Load<KaratigRushSet>("Karatig/KaratigRushSet"); } return set; } }

    GameObject Visual(GameObject prefab)
    {
        var go = Instantiate(prefab);
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
        foreach (var m in go.GetComponentsInChildren<MonoBehaviour>(true)) if (!(m is PooledObject) && m.GetType().Name != "KalesaHorseTrot") Destroy(m);
        var fx = go.transform.Find("FX"); if (fx != null) fx.gameObject.SetActive(false);   // obstacle jump/slide chevrons
        go.tag = "Untagged";
        foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
        if (go.GetComponent<PooledObject>() == null) go.AddComponent<PooledObject>();
        go.SetActive(false); go.SetActive(true);   // lets the world-bend adapter see it
        WorldBendRuntimeMaterials.Prepare(go);   // 10 Dec: explicit too (the activation hook does not run in every build)
        return go;
    }

    void SpawnGuide(bool jeep)
    {
        GameObject prefab = jeep ? (Set != null ? Set.jeep : null) : Resources.Load<GameObject>("KalesaCore/Kalesa_Visual_v01");
        if (prefab == null) return;
        var go = Visual(prefab); go.name = jeep ? "Themed_Karatig" : "Themed_Kalesa";
        // the Karatig game prefab is an oncoming vehicle (nose toward the runner): turn it round. The kalesa visual faces its own forward.
        guideTurn = jeep ? Quaternion.Euler(0f, 180f, 0f) * prefab.transform.rotation : prefab.transform.rotation;
        guide = go.transform;
    }

    static Material lit; static MaterialPropertyBlock mpb;
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    GameObject Prim(PrimitiveType type, Transform parent, Vector3 lp, Vector3 s, Color c, Quaternion? rot = null)
    {
        if (lit == null) { var sh = Shader.Find("Universal Render Pipeline/Lit"); lit = new Material(sh); lit.enableInstancing = true; }
        if (mpb == null) mpb = new MaterialPropertyBlock();
        var g = GameObject.CreatePrimitive(type); Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false); g.transform.localPosition = lp; g.transform.localScale = s; if (rot.HasValue) g.transform.localRotation = rot.Value;
        var mr = g.GetComponent<MeshRenderer>(); mr.sharedMaterial = lit; mpb.SetColor(BaseColorId, c); mr.SetPropertyBlock(mpb);
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }
    Transform Root(string name, Vector3 at)
    {
        var go = new GameObject(name); go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(f, Vector3.up));
        go.AddComponent<PooledObject>(); props.Add(go);
        WorldBendRuntimeMaterials.Prepare(go);   // 10 Dec: its children (built next) are caught by the next-frame recheck
        return go.transform;
    }

    // Singkaban: 6 rows, each with the called colour in one lane and another colour beside it
    void BuildRibbons()
    {
        for (int row = 0; row < 6; row++)
        {
            float a = 14f + row * 13f;
            int goodLane = Random.Range(0, 3), badLane = (goodLane + Random.Range(1, 3)) % 3;
            AddRibbon(a, goodLane, wantColour, true);
            AddRibbon(a, badLane, (wantColour + Random.Range(1, 3)) % 3, false);
        }
    }
    void AddRibbon(float a, int lane, int colour, bool good)
    {
        var t = Root("Ribbon", At(a, lanes[lane], 1.2f)); t.localScale = Vector3.one * 1.5f;   // readable from the start of the stretch
        var model = Resources.Load<GameObject>("EventProps/EP_SingkabanRibbon");
        if (model != null)
        {   // 29 Nov: Rounded Style 03 rosette; its EP_Tint material takes the ribbon colour
            var m = Instantiate(model, t, false); m.transform.localScale = Vector3.one * 1.15f; m.transform.localPosition = new Vector3(0f, .1f, 0f);
            if (mpb == null) mpb = new MaterialPropertyBlock();
            foreach (var r in m.GetComponentsInChildren<Renderer>())
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) if (ms[i] != null && ms[i].name.StartsWith("EP_Tint")) { mpb.Clear(); mpb.SetColor(BaseColorId, ColourRGB[colour]); r.SetPropertyBlock(mpb, i); }
            }
            // 30 Nov polish: a gold medal halo behind the rosette and a matching colour spot on the road, so each lane reads as a colour
            // from far away (the rosette alone looked like a little figure); the rosette now sways to face the runner instead of spinning
            Prim(PrimitiveType.Cylinder, t, new Vector3(0f, .12f, .07f), new Vector3(1.02f, .015f, 1.02f), new Color(1f, .8f, .25f), Quaternion.Euler(90f, 0f, 0f));
            Prim(PrimitiveType.Cylinder, t, new Vector3(0f, .12f, .08f), new Vector3(1.12f, .012f, 1.12f), new Color(.98f, .94f, .82f), Quaternion.Euler(90f, 0f, 0f));
            Prim(PrimitiveType.Cylinder, t, new Vector3(0f, -.79f, 0f), new Vector3(1.25f, .01f, 1.25f), new Color(.98f, .94f, .82f));
            Prim(PrimitiveType.Cylinder, t, new Vector3(0f, -.785f, 0f), new Vector3(1.05f, .01f, 1.05f), ColourRGB[colour]);
            t.gameObject.SetActive(false); t.gameObject.SetActive(true);
            items.Add(new Item { t = t, along = a, lane = lane, good = good });
            return;
        }
        Prim(PrimitiveType.Cube, t, Vector3.zero, new Vector3(.62f, .62f, .08f), ColourRGB[colour], Quaternion.Euler(0f, 0f, 45f));
        Prim(PrimitiveType.Sphere, t, Vector3.zero, new Vector3(.26f, .26f, .14f), Color.white);
        for (int i = -1; i <= 1; i++)
            Prim(PrimitiveType.Cube, t, new Vector3(i * .16f, -.55f, 0f), new Vector3(.07f, .5f, .02f), i == 0 ? Color.white : ColourRGB[colour], Quaternion.Euler(0f, 0f, i * 12f));
        items.Add(new Item { t = t, along = a, lane = lane, good = good });
    }
    void BuildArch()
    {
        var t = Root("SingkabanArch", At(length - 2f, 0f, 0f));
        float half = Mathf.Abs(lanes[2] - lanes[0]) * .5f + 2.6f;
        var model = Resources.Load<GameObject>("EventProps/EP_SingkabanArch");
        if (model != null)
        {   // 29 Nov: Rounded Style 03 bamboo arch with kayas curls and banderitas; the lettering stays a TextMeshPro
            var m = Instantiate(model, t, false); m.transform.localScale = new Vector3(half / 5.3f, 1f, 1f);
            ArchLabel(t);
            HudClearSign.Add(t.Find("Label"));   // 7 Dec (DON): never over the HUD
            t.gameObject.SetActive(false); t.gameObject.SetActive(true);
            return;
        }
        Color bamboo = new Color(.78f, .68f, .32f);
        foreach (float x in new[] { -half, half })
        {
            Prim(PrimitiveType.Cylinder, t, new Vector3(x, 3.1f, 0f), new Vector3(.32f, 3.1f, .32f), bamboo);
            for (int k = 0; k < 6; k++) Prim(PrimitiveType.Sphere, t, new Vector3(x, 1.2f + k * .85f, -.18f), new Vector3(.5f, .5f, .3f), ColourRGB[k % 3]);
        }
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 6.2f, 0f), new Vector3(half * 2f + .6f, .34f, .34f), bamboo);
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 5.45f, -.05f), new Vector3(5.2f, 1.1f, .12f), new Color(.98f, .94f, .82f));
        ArchLabel(t);
        HudClearSign.GroupTop(t, 5f, 3.2f, 5.45f);   // 7 Dec (DON): the name board shrinks away before it covers the HUD
        for (int k = 0; k < 13; k++)
        {
            float x = -half + k * (half * 2f / 12f), sag = .5f * (1f - Mathf.Pow((x / half), 2f));
            Prim(PrimitiveType.Cube, t, new Vector3(x, 4.7f - sag, 0f), new Vector3(.36f, .36f, .03f), ColourRGB[k % 3], Quaternion.Euler(0f, 0f, 45f));
        }
    }

    void ArchLabel(Transform t)
    {
        var sign = new GameObject("Label", typeof(RectTransform)); sign.transform.SetParent(t, false); sign.transform.localPosition = new Vector3(0f, 5.45f, -.13f);
        var tm = sign.AddComponent<TextMeshPro>(); tm.text = "SINGKABAN"; tm.font = MalolosUI.TitleFont; tm.fontSize = 9f; tm.color = new Color(.75f, .12f, .1f);
        tm.alignment = TextAlignmentOptions.Center; tm.rectTransform.sizeDelta = new Vector2(5f, 1.1f);
    }

    // Market: 6 rows, the ordered pastry in one lane and the other pastry beside it
    void BuildPastries()
    {
        OrderBoard();
        for (int row = 0; row < 6; row++)
        {
            float a = 14f + row * 13f;
            int laneA = Random.Range(0, 3), laneB = (laneA + Random.Range(1, 3)) % 3;   // both pastries every row: pick the right NEXT one
            AddPastry(a, laneA, 0, false);
            AddPastry(a, laneB, 1, false);
        }
    }
    void AddPastry(float a, int lane, int type, bool good)
    {
        var t = Root(type == 0 ? "Ensaymada" : "Inipit", At(a, lanes[lane], 1.1f)); t.localScale = Vector3.one * 2f;
        var model = Resources.Load<GameObject>("EventProps/" + (type == 0 ? "EP_Ensaymada" : "EP_Inipit"));
        if (model != null)
        {   // 29 Nov (round 2): Rounded Style 03 pastries on a plate with a pink fluted liner
            Instantiate(model, t, false);
            Bilao(t, 2f);
            t.gameObject.SetActive(false); t.gameObject.SetActive(true);
            items.Add(new Item { t = t, along = a, lane = lane, type = type, good = good });
            return;
        }
        Prim(PrimitiveType.Cylinder, t, new Vector3(0f, -.22f, 0f), new Vector3(.75f, .03f, .75f), Color.white);   // a little plate
        if (type == 0)
        {   // ensaymada: a golden swirl dome, white sugar and cheese on top
            Prim(PrimitiveType.Sphere, t, Vector3.zero, new Vector3(.62f, .36f, .62f), new Color(.95f, .72f, .35f));
            Prim(PrimitiveType.Sphere, t, new Vector3(0f, .12f, 0f), new Vector3(.5f, .16f, .5f), new Color(1f, .98f, .92f));
            for (int k = 0; k < 6; k++) Prim(PrimitiveType.Cube, t, new Vector3(Mathf.Cos(k) * .14f, .2f, Mathf.Sin(k) * .14f), new Vector3(.08f, .03f, .03f), new Color(1f, .85f, .2f), Quaternion.Euler(0f, k * 50f, 0f));
        }
        else
        {   // inipit: two soft chiffon layers with a cream filling, cut in a square
            Prim(PrimitiveType.Cube, t, new Vector3(0f, -.1f, 0f), new Vector3(.6f, .14f, .44f), new Color(.92f, .74f, .42f));
            Prim(PrimitiveType.Cube, t, new Vector3(0f, -.01f, 0f), new Vector3(.58f, .05f, .42f), new Color(1f, .95f, .78f));
            Prim(PrimitiveType.Cube, t, new Vector3(0f, .08f, 0f), new Vector3(.6f, .14f, .44f), new Color(.92f, .74f, .42f));
        }
        items.Add(new Item { t = t, along = a, lane = lane, good = good });
    }
    // 30 Nov (DON: polish, "what is happening"): a woven bilao tray on the road under each pastry so it reads from far away
    void Bilao(Transform t, float scale)
    {
        float y = -1.08f / scale;
        Prim(PrimitiveType.Cylinder, t, new Vector3(0f, y, 0f), new Vector3(2.1f, .02f, 2.1f) / scale, new Color(.62f, .43f, .2f));
        Prim(PrimitiveType.Cylinder, t, new Vector3(0f, y + .012f, 0f), new Vector3(1.7f, .02f, 1.7f) / scale, new Color(.86f, .68f, .38f));
        for (int k = 0; k < 4; k++) Prim(PrimitiveType.Cube, t, new Vector3(0f, y + .022f, 0f), new Vector3(1.66f, .01f, .07f) / scale, new Color(.7f, .5f, .25f), Quaternion.Euler(0f, k * 45f, 0f));
    }
    // 30 Nov: an ORDER board over the road at the start of the market stretch, with the ordered pastry on top
    void OrderBoard()
    {
        float half = Mathf.Abs(lanes[2] - lanes[0]) * .5f + 2.2f;
        var t = Root("OrderBoard", At(2f, 0f, 0f));
        Color bamboo = new Color(.78f, .68f, .32f), pink = new Color(.95f, .45f, .6f);
        foreach (float x in new[] { -half, half })
        {
            Prim(PrimitiveType.Cylinder, t, new Vector3(x, 2.9f, 0f), new Vector3(.3f, 2.9f, .3f), bamboo);
            Prim(PrimitiveType.Sphere, t, new Vector3(x, 5.9f, 0f), Vector3.one * .45f, pink);
        }
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 5.3f, 0f), new Vector3(half * 2f + .5f, .3f, .3f), bamboo);
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 4.55f, -.05f), new Vector3(6.4f, 1.3f, .12f), new Color(.98f, .94f, .82f));
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 4.55f, -.02f), new Vector3(6.7f, 1.55f, .08f), pink);
        for (int k = 0; k < 11; k++)
        {   // little pennants under the board
            float x = -half + k * (half * 2f / 10f);
            Prim(PrimitiveType.Cube, t, new Vector3(x, 3.6f, 0f), new Vector3(.32f, .32f, .03f), k % 2 == 0 ? pink : new Color(1f, .8f, .15f), Quaternion.Euler(0f, 0f, 45f));
        }
        var sign = new GameObject("Label", typeof(RectTransform)); sign.transform.SetParent(t, false); sign.transform.localPosition = new Vector3(0f, 4.55f, -.13f);
        var tm = sign.AddComponent<TextMeshPro>(); tm.text = "TANDAAN ANG ORDER!"; tm.font = MalolosUI.TitleFont; tm.fontSize = 7f; tm.color = new Color(.55f, .12f, .25f);
        tm.alignment = TextAlignmentOptions.Center; tm.rectTransform.sizeDelta = new Vector2(6.2f, 1.2f);
        // the three pastries of the order on top of the board, left to right, with 1 2 3 tags
        for (int k = 0; k < 3; k++)
        {
            var model = Resources.Load<GameObject>("EventProps/" + (order[k] == 0 ? "EP_Ensaymada" : "EP_Inipit"));
            float x = (k - 1) * 2.2f;
            if (model != null)
            {
                var top = new GameObject("OrderPastry" + k).transform; top.SetParent(t, false); top.localPosition = new Vector3(x, 6.05f, 0f); top.localScale = Vector3.one * 2.2f;
                Instantiate(model, top, false); top.gameObject.AddComponent<PickupSpin>();
            }
            Prim(PrimitiveType.Sphere, t, new Vector3(x - .75f, 6.55f, -.2f), new Vector3(.42f, .42f, .1f), pink);
            var num = new GameObject("Num", typeof(RectTransform)); num.transform.SetParent(t, false); num.transform.localPosition = new Vector3(x - .75f, 6.55f, -.27f);
            var nt = num.AddComponent<TextMeshPro>(); nt.text = (k + 1).ToString(); nt.font = MalolosUI.TitleFont; nt.fontSize = 4f; nt.color = Color.white; nt.alignment = TextAlignmentOptions.Center; nt.rectTransform.sizeDelta = new Vector2(.5f, .5f);
        }
        HudClearSign.GroupTop(t, 4f, 3.5f, 4.55f);   // 7 Dec (DON): the order board and its pastries shrink away before they cover the HUD
        t.gameObject.SetActive(false); t.gameObject.SetActive(true);
    }
    void BuildStalls()
    {
        var ms = Resources.Load<PistaMeshySet>("Pista/PistaMeshySet");
        if (ms == null) return;
        float edge = Mathf.Abs(lanes[2] - lanes[0]) * .5f + 2.6f;
        for (int i = 0; i < 3; i++)
        {
            var pre = i % 2 == 0 ? ms.stall : ms.cart; if (pre == null) continue;
            foreach (float s in new[] { -1f, 1f })
            {
                var t = Root("MarketProp", At(18f + i * 30f + (s > 0 ? 9f : 0f), s * (edge + (i % 2 == 0 ? 2.2f : 1.8f)), 0f));
                var g = Instantiate(pre, t, false); g.transform.localRotation = Quaternion.Euler(0f, s > 0 ? -90f : 90f, 0f); g.transform.localScale = Vector3.one * (i % 2 == 0 ? 2.8f : 2.4f);
            }
        }
    }

    // Band: 6 drum rows (a gold ring in each lane), 14 m apart: jump as you pass over one
    void BuildDrums()
    {
        for (int row = 0; row < 6; row++)
        {
            float a = 16f + row * 14f;
            for (int lane = 0; lane < 3; lane++)
            {
                var t = Root("DrumRing", At(a, lanes[lane], .05f));
                var model = Resources.Load<GameObject>("EventProps/EP_DrumPad");
                if (model != null)
                {   // 29 Nov (round 2): a marching drum lying on the road (gold rims, cream head, red target, crossed sticks); pulses to the beat
                    var m = Instantiate(model, t, false); m.name = "DrumPulse";
                    t.gameObject.SetActive(false); t.gameObject.SetActive(true);
                    items.Add(new Item { t = m.transform, along = a, lane = lane, good = true });
                    continue;
                }
                var ring = Prim(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(1.9f, .04f, 1.9f), new Color(1f, .78f, .15f));
                Prim(PrimitiveType.Cylinder, t, new Vector3(0f, .02f, 0f), new Vector3(1.3f, .04f, 1.3f), new Color(.85f, .12f, .12f));
                Prim(PrimitiveType.Cylinder, t, new Vector3(0f, .04f, 0f), new Vector3(.9f, .04f, .9f), new Color(.98f, .96f, .9f));
                items.Add(new Item { t = ring.transform, along = a, lane = lane, good = true });
            }
        }
    }
    const float BandScale = 1.35f;
    void BuildBand()
    {
        if (Set == null || Set.band == null || Set.band.Length == 0) return;
        float edge = Mathf.Abs(lanes[2] - lanes[0]) * .5f + 2.4f;
        for (int i = 0; i < 4; i++)
        {
            var pre = Set.band[i % Set.band.Length]; if (pre == null) continue;
            float s = i % 2 == 0 ? -1f : 1f;
            var g = Visual(pre); g.name = "Themed_Band";
            if (BandMarch.Apply(g)) { g.SetActive(false); g.SetActive(true); }   // 7 Dec: the musicians march in step (world bend sees the new pieces)
            g.transform.SetPositionAndRotation(At(20f + i * 22f, s * edge, 0f), Quaternion.LookRotation(f, Vector3.up) * pre.transform.rotation);
            // 7 Dec (DON: "too small and at the very edge"): adult-sized (the model's musicians are 1.3-1.4 m), and re-formed from a deep
            // block into a marching column right along the outer lane: 2 files x 3 rows, the inner file just outside the lane line
            // (clear of the drums and the runner), so the whole band reads close to the road instead of deep on the sidewalk
            g.transform.localScale = Vector3.one * BandScale;
            var men = g.transform.Find("Visual/Musicians");
            if (men != null && men.childCount > 0)
            {
                float spacing = Mathf.Abs(lanes[2] - lanes[1]), mid = (lanes[0] + lanes[2]) * .5f;
                float inner = mid + s * (Mathf.Abs(lanes[2] - lanes[0]) * .5f + spacing * .5f + .45f);
                float along = 20f + i * 22f;
                for (int k = 0; k < men.childCount; k++)
                {
                    int file = k % 2, row = k / 2;
                    var at = At(along - 1.4f + row * 1.4f + file * .35f, inner + s * file * 1.0f, 0f);
                    men.GetChild(k).position = at;
                }
                men.GetComponent<BandMarch>()?.Recache();
            }
            props.Add(g);
        }
    }

    // ================================================================ Heritage Photo
    float photoLastRun = -1e9f; Transform photoTarget; bool photoTried, photoTapped;
    LandmarkShowcaseTrigger[] triggers;
    void PhotoWatch(GameManager gm)
    {
        if (gm == null || !gm.HasRunStarted || gm.IsPaused || gm.IsGameOver || Time.timeScale <= 0f || player.IsGameOver) return;
        float run = player.CurrentDistance;
        if (run - photoLastRun < 2000f || !Earned(run)) return;   // at most one photo per lap-ish
        if (PistaGames.Busy || RunMechanics.Busy || RunMechanics.BonanzaSoon) return;   // 7 Dec bug check: also never during a road mechanic
        if (triggers == null) triggers = FindObjectsByType<LandmarkShowcaseTrigger>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        var fw = player.ForwardDirection; var pp = player.transform.position;
        foreach (var t in triggers)
        {
            if (t == null) continue;
            Vector3 d = t.transform.position - pp;
            float ahead = Vector3.Dot(d, fw), side = Vector3.Dot(d, player.RightDirection);
            if (ahead < 125f || ahead > 140f || Mathf.Abs(side) > 25f) continue;
            if (TanongGate.AnyAhead(pp, fw, -15f, ahead + 20f)) return;   // 7 Dec bug check: a gate already on the road would overlap the photo
            StartPhoto(t.transform, run);
            return;
        }
    }
    public void DebugStartPhoto()
    {
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (player == null) return;
        var go = new GameObject("PhotoTarget"); go.transform.position = player.transform.position + player.ForwardDirection * 130f;
        StartPhoto(go.transform, player.CurrentDistance);
        props.Add(go);   // after StartPhoto (its Clear() empties props)
    }
    void StartPhoto(Transform landmarkTrigger, float run)
    {
        Clear();
        RunHighlights.MiniGame();
        kind = ThemedKind.Photo; state = State.Active; photoTarget = landmarkTrigger; photoLastRun = run; MarkMiniGame(run);
        placedRun = run; got = 0; total = 1; target = 1; rewarded = false; photoTried = false; photoTapped = false;
        ShowFrame(true);
        PhotoArch(landmarkTrigger);
        RunFx.Shout("HERITAGE PHOTO!", MalolosUI.Yellow);
        AudioManager.PlayAccent(1.25f, .6f);
    }
    // 30 Nov (DON goal: studio-quality mini-games): a PHOTO SPOT arch with a big camera on top stands where the tap window turns green
    // (100 m before the landmark), so the road itself says "get ready to snap" and passing under it = TAP NOW
    void PhotoArch(Transform target)
    {
        if (player == null || target == null) return;
        f = player.ForwardDirection; r = player.RightDirection;
        float ahead = Vector3.Dot(target.position - player.transform.position, f);
        if (ahead < 112f) return;
        origin = player.transform.position + f * (ahead - 100f);
        origin -= r * Vector3.Dot(player.transform.position - player.SegmentOrigin, r); origin.y = player.SegmentOrigin.y;
        float half = player.LaneDistance + 2.4f;
        var t = Root("PhotoArch", At(0f, 0f, 0f));
        Color navy = new Color(.09f, .13f, .25f), gold = new Color(1f, .78f, .2f), cream = new Color(.98f, .94f, .82f);
        foreach (float x in new[] { -half, half })
        {
            Prim(PrimitiveType.Cube, t, new Vector3(x, 2.9f, 0f), new Vector3(.36f, 5.8f, .36f), navy);
            Prim(PrimitiveType.Cube, t, new Vector3(x, .15f, 0f), new Vector3(.7f, .3f, .7f), gold);
        }
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 5.5f, 0f), new Vector3(half * 2f + .5f, .4f, .4f), navy);
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 4.75f, -.05f), new Vector3(5.6f, 1.2f, .12f), cream);
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 4.75f, -.02f), new Vector3(5.9f, 1.45f, .08f), gold);
        var sign = new GameObject("Label", typeof(RectTransform)); sign.transform.SetParent(t, false); sign.transform.localPosition = new Vector3(0f, 4.75f, -.13f);
        var tm = sign.AddComponent<TextMeshPro>(); tm.text = "PHOTO SPOT"; tm.font = MalolosUI.TitleFont; tm.fontSize = 9f; tm.color = navy;
        tm.alignment = TextAlignmentOptions.Center; tm.rectTransform.sizeDelta = new Vector2(5.4f, 1.1f);
        // the camera on top: body, grip, lens rings, flash and shutter button
        var cam = new GameObject("Camera").transform; cam.SetParent(t, false); cam.localPosition = new Vector3(0f, 6.6f, 0f);
        Prim(PrimitiveType.Cube, cam, Vector3.zero, new Vector3(2.2f, 1.3f, .7f), navy);
        Prim(PrimitiveType.Cube, cam, new Vector3(0f, .05f, -.02f), new Vector3(2.24f, .36f, .72f), new Color(.85f, .25f, .25f));
        Prim(PrimitiveType.Cube, cam, new Vector3(-.55f, .8f, 0f), new Vector3(.6f, .3f, .5f), navy);
        Prim(PrimitiveType.Cylinder, cam, new Vector3(0f, 0f, -.45f), new Vector3(.95f, .2f, .95f), gold, Quaternion.Euler(90f, 0f, 0f));
        Prim(PrimitiveType.Cylinder, cam, new Vector3(0f, 0f, -.58f), new Vector3(.7f, .1f, .7f), new Color(.15f, .2f, .35f), Quaternion.Euler(90f, 0f, 0f));
        Prim(PrimitiveType.Sphere, cam, new Vector3(-.15f, .15f, -.66f), Vector3.one * .18f, Color.white);
        Prim(PrimitiveType.Cube, cam, new Vector3(.75f, .45f, -.36f), new Vector3(.36f, .22f, .04f), new Color(1f, .97f, .75f));
        Prim(PrimitiveType.Cylinder, cam, new Vector3(.7f, .72f, 0f), new Vector3(.24f, .06f, .24f), gold);
        HudClearSign.GroupTop(t, 4f, 6.5f, 4.75f);   // 7 Dec (DON: "the arch and sign hide the coins and numbers"): the PHOTO SPOT board and camera shrink away near the HUD

        // white corner brackets on the road just past the arch: the "frame" you run into
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { 0f, 1f })
        {
            float x = sx * (half - .9f), z = 1.5f + sz * 6f, dz = sz > 0f ? -1f : 1f;
            Prim(PrimitiveType.Cube, t, new Vector3(x, .03f, z + dz * .6f), new Vector3(.22f, .02f, 1.4f), Color.white);
            Prim(PrimitiveType.Cube, t, new Vector3(x - sx * .6f, .03f, z), new Vector3(1.4f, .02f, .22f), Color.white);
        }
        t.gameObject.SetActive(false); t.gameObject.SetActive(true);
    }

    /// <summary>Tests: the tap the player would make.</summary>
    public void DebugTap() => photoTapped = true;
    bool TapThisFrame()
    {
        if (photoTapped) { photoTapped = false; return true; }
        for (int i = 0; i < Input.touchCount; i++) { var t = Input.GetTouch(i); if (t.phase == TouchPhase.Ended && t.deltaPosition.sqrMagnitude < 400f) return true; }
        return Input.touchCount == 0 && Input.GetMouseButtonUp(0);
    }
    void PhotoUpdate()
    {
        if (photoTarget == null) { Clear(); return; }
        float ahead = Vector3.Dot(photoTarget.position - player.transform.position, player.ForwardDirection);
        bool green = ahead <= 100f && ahead >= 66f;
        SetFrameColour(green);
        if (!photoTried && TapThisFrame())
        {
            photoTried = true;
            if (green && GameManager.Instance != null && GameManager.Instance.AddHeritageRelic())
            {
                FlashFrame();
                RunFx.FlashScreen(Color.white, .7f);
                got = 1;
                RunFx.Shout("SNAP! +1 HERITAGE KEY", KeyBlue);
                if (RunMechanics.Instance != null) RunMechanics.Instance.StartBonanza(1.6f);   // a perfect snap opens the bonus round too
                RunFun.Fireworks(2); AudioManager.PlayAccent(1.6f, .7f);
            }
            else RunFx.Say("MALABO! (blurry)", MalolosUI.Cream);
            rewarded = true;
        }
        if (ahead < 60f || photoTried) { photoDoneAt = photoDoneAt < 0f ? Time.time : photoDoneAt; }
        if (photoDoneAt >= 0f && Time.time - photoDoneAt > .6f) { photoDoneAt = -1f; Clear(); }
    }
    float photoDoneAt = -1f;

    // ================================================================ UI: one pill under the HUD, and the photo frame
    Canvas canvas; RectTransform pill, frame; TMP_Text label, frameText; readonly List<Image> corners = new List<Image>();
    // 1 Dec (DON: "a sign board using that font, in the follow-the-jeep segment, instead of the arch"): during Karatig the top of the HUD
    // shows a jeepney karatula (ink rim, red frame, cream board, Jeepney Brush lettering) in the arch banner's place, with the count on it
    RectTransform signboard; TMP_Text signText;
    /// <summary>7 Dec (DON: "the arch and sign hide the coins and numbers"): the top of the event UI, just under the score / coins / keys rows
    /// (they end about 370 units down a 1920-high screen). ZoneBanner sits under the event label while an event runs.</summary>
    public const float HudClearTop = 384f, EventUiHeight = 150f;
    void BuildUI()
    {
        var go = new GameObject("ThemedEventsUI"); go.transform.SetParent(transform, false);
        canvas = ShowcaseQuiz.MakeCanvas(go); canvas.sortingOrder = 185;
        var root = MalolosUI.Rect(go.transform, "Root"); MalolosUI.Stretch(root);
        var sa = Screen.safeArea; float topInset = Screen.height > 0 ? (Screen.height - sa.yMax) / Screen.height * 1920f : 0f;
        pill = MalolosUI.Rect(root, "Pill");
        pill.anchorMin = pill.anchorMax = new Vector2(.5f, 1f); pill.pivot = new Vector2(.5f, 1f);
        pill.sizeDelta = new Vector2(520f, 86f); pill.anchoredPosition = new Vector2(0f, -HudClearTop - topInset);   // 7 Dec (DON): under the HUD rows, never over the coin / key numbers
        var bg = MalolosUI.Img(pill, "Bg", MalolosUI.Rounded, MalolosUI.Glass); MalolosUI.Stretch(bg.rectTransform);
        var edge = MalolosUI.Img(pill, "Edge", MalolosUI.Rounded, MalolosUI.Yellow); MalolosUI.Stretch(edge.rectTransform);
        edge.rectTransform.offsetMax = new Vector2(0f, -80f);
        label = MalolosUI.Text(pill, "", 44, MalolosUI.TitleFont, MalolosUI.Cream); MalolosUI.Outlined(label, .22f, .6f); MalolosUI.Stretch(label.rectTransform);
        label.alignment = TextAlignmentOptions.Center;
        // photo frame: four white corner brackets around the middle of the screen, a short hint under them
        frame = MalolosUI.Rect(root, "Frame");
        frame.anchorMin = frame.anchorMax = new Vector2(.5f, .5f); frame.sizeDelta = new Vector2(760f, 600f); frame.anchoredPosition = new Vector2(0f, 230f);
        foreach (var c in new[] { new Vector2(-1, 1), new Vector2(1, 1), new Vector2(-1, -1), new Vector2(1, -1) })
        {
            for (int k = 0; k < 2; k++)
            {
                var im = MalolosUI.Img(frame, "Corner", null, Color.white);
                var rt = im.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(.5f + c.x * .5f, .5f + c.y * .5f); rt.pivot = new Vector2(c.x > 0 ? 1f : 0f, c.y > 0 ? 1f : 0f);
                rt.sizeDelta = k == 0 ? new Vector2(120f, 14f) : new Vector2(14f, 120f);
                corners.Add(im);
            }
        }
        frameText = MalolosUI.Text(frame, "TAP KAPAG BERDE!", 50, MalolosUI.TitleFont, MalolosUI.Cream); MalolosUI.Outlined(frameText, .22f, .6f);
        var ft = frameText.rectTransform; ft.anchorMin = ft.anchorMax = new Vector2(.5f, 0f); ft.sizeDelta = new Vector2(760f, 80f); ft.anchoredPosition = new Vector2(0f, -60f);
        frameText.alignment = TextAlignmentOptions.Center;
        // the karatula, where the zone arch banner sits
        signboard = MalolosUI.Rect(root, "KaratigSignboard");
        signboard.anchorMin = signboard.anchorMax = new Vector2(.5f, 1f); signboard.pivot = new Vector2(.5f, 1f);
        signboard.sizeDelta = new Vector2(540f, 140f); signboard.anchoredPosition = new Vector2(0f, -HudClearTop - topInset);   // DON: "make it larger a bit"; 7 Dec: under the HUD rows
        void Layer(string n, Color c, float inset, float down = 0f)
        {
            var im = MalolosUI.Img(signboard, n, MalolosUI.Rounded, c); var r = im.rectTransform; MalolosUI.Stretch(r);
            r.offsetMin = new Vector2(inset, inset - down); r.offsetMax = new Vector2(-inset, -inset - down);
        }
        Layer("Shadow", new Color(0f, 0f, 0f, .3f), -4f, 8f);
        Layer("Ink", MalolosUI.Ink, -4f);
        Layer("RedFrame", new Color32(200, 40, 44, 255), 4f);
        Layer("Board", new Color32(255, 246, 226, 255), 14f);
        Layer("PinLine", MalolosUI.Ink, 20f);
        Layer("BoardIn", new Color32(255, 246, 226, 255), 23f);
        foreach (float bx in new[] { -1f, 1f })   // two bolts, like a board screwed on a jeep
        {
            var bolt = MalolosUI.Img(signboard, "Bolt", MalolosUI.Rounded, new Color32(150, 156, 170, 255)); var br = bolt.rectTransform;
            br.anchorMin = br.anchorMax = new Vector2(.5f + bx * .5f, .5f); br.sizeDelta = new Vector2(12f, 12f); br.anchoredPosition = new Vector2(-bx * 9f, 0f);
        }
        signText = MalolosUI.Text(signboard, "", 58, MalolosUI.SignFont != null ? MalolosUI.SignFont : MalolosUI.TitleFont, new Color32(22, 33, 64, 255));
        var st = signText.rectTransform; MalolosUI.Stretch(st); st.offsetMin = new Vector2(34f, 18f); st.offsetMax = new Vector2(-34f, -18f);
        signText.alignment = TextAlignmentOptions.Center; signText.enableAutoSizing = true; signText.fontSizeMin = 30f; signText.fontSizeMax = 70f;
        pill.gameObject.SetActive(false); frame.gameObject.SetActive(false); signboard.gameObject.SetActive(false);
    }
    void ShowPill(bool on)
    {
        if (on && canvas == null) BuildUI();
        bool board = on && kind == ThemedKind.Karatig;   // Karatig: the karatula in the arch banner's place instead of the pill
        if (pill != null) pill.gameObject.SetActive(on && !board);
        if (signboard != null && signboard.gameObject.activeSelf != board)
        {
            signboard.gameObject.SetActive(board);
            if (board) { signboard.localScale = Vector3.one; var pop = signboard.GetComponent<PistaPopIn>(); if (pop != null) Destroy(pop); signboard.gameObject.AddComponent<PistaPopIn>(); }
        }
        ZoneBanner.Suppressed = board;
        if (board) ZoneBanner.Hide();
    }
    void ShowFrame(bool on) { if (on && canvas == null) BuildUI(); if (frame != null) frame.gameObject.SetActive(on); }
    void SetFrameColour(bool green)
    {
        var c = green ? new Color(.35f, .95f, .4f) : Color.white;
        foreach (var im in corners) if (im != null) im.color = c;
        if (frameText != null) frameText.text = green ? "TAP NA!" : "TAP KAPAG BERDE!";
    }
    void FlashFrame() { foreach (var im in corners) if (im != null) im.color = MalolosUI.Yellow; }
    void UpdateLabel()
    {
        if (label == null) return;
        string title;
        switch (kind)
        {
            case ThemedKind.Karatig: title = "<color=#FFC430>KARATIG RUSH</color>"; break;
            case ThemedKind.Kalesa: title = "<color=#FFC430>KALESA RIDE</color>"; break;
            case ThemedKind.Singkaban: title = "<color=#FFC430>SINGKABAN</color> <color=" + ColourHex[wantColour] + ">" + ColourName[wantColour] + "</color>"; break;
            case ThemedKind.Market:
                {   // the full order for the first seconds, then only what is done; the rest is "???" (memory)
                    var sb = new System.Text.StringBuilder("<size=80%>");
                    for (int k = 0; k < 3; k++)
                    {
                        if (k > 0) sb.Append(" <color=#FFC430>></color> ");
                        bool show = Time.time < revealUntil || k < got;
                        sb.Append(k < got ? "<color=#7CE07C>" : "<color=#FFF4DC>").Append(show ? PastryName[order[k]] : "???").Append("</color>");
                    }
                    label.text = sb.Append("</size>").ToString();
                    return;
                }
            case ThemedKind.Band: title = "<color=#FFC430>TAMBOL</color>"; break;
            default: title = ""; break;
        }
        if (kind == ThemedKind.Karatig && signText != null) signText.text = "<color=#C8282C>KARATIG RUSH</color>  " + got + "/" + target;   // painted on the karatula
        label.text = title + "  " + got + "/" + target;
    }
}
