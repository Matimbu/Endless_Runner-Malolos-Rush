using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.EventSystems;
using UnityEngine.Playables;
using UnityEngine.UI;

public enum PistaKind { Palosebo, Pabitin, Palayok, Patintero, LuksongBaka, Sipa, TumbangPreso, KalesaRide }   // 23 Nov: Luksong Baka + Sipa (DON) - append only

/// <summary>
/// 22 Nov 2026 (DON: "do more interesting engaging interactive features in game, mini games maybe?"; he picked all four):
/// fiesta (pista) mini-games that come up during a run, one at a time, and never kill the runner.
///  - PALOSEBO: a greased bamboo pole beside the road. The run pauses and a screen game opens: TAP FAST to climb before the time runs out.
///  - BASAG-PALAYOK: three clay pots hang over the road. A screen game: a pot swings, TAP when it is over the gold ring to smash it.
///  - PABITIN: a bamboo frame over all three lanes with gifts hanging at jump height (a zigzag path + a grand prize). JUMP to grab them.
///  - PATINTERO: four chalk lines across the road, a guard on each. The guard follows your lane: switch lanes LATE to slip past ("LUSOT").
///    A tag ("TAYA!") only costs that line's coins.
/// RoadSpawner.PistaStep reserves a clean stretch (no hazards, no oncoming traffic, no coin trail) and calls Place(); this class builds the
/// world props (BentLit materials from Resources/Pista, made by Editor/PistaBuilder.cs, so they curve with the world), runs the games and
/// pays coins. Created once per run scene by RelicSetHUD (PistaGames.Ensure()).
/// </summary>
public sealed partial class PistaGames : MonoBehaviour
{
    public static PistaGames Instance { get; private set; }

    public static void Ensure()
    {
        if (Instance != null) return;
        Instance = new GameObject("PistaGames").AddComponent<PistaGames>();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        foreach (var g in graphs) if (g.IsValid()) g.Destroy();
        foreach (var m in mats.Values) if (m != null) Destroy(m);
    }

    // ============================================================================================ schedule (asked by RoadSpawner)
    readonly List<PistaKind> order = new List<PistaKind> { PistaKind.Palosebo, PistaKind.LuksongBaka, PistaKind.Pabitin, PistaKind.Sipa, PistaKind.Palayok, PistaKind.TumbangPreso, PistaKind.Patintero };
    int nextIndex;

    /// <summary>The game the next reserved stretch will hold.</summary>
    public static PistaKind PeekNext => Instance != null ? Instance.order[Instance.nextIndex % Instance.order.Count] : PistaKind.Palosebo;
    /// <summary>True while a game is placed ahead or running (only one at a time).</summary>
    public static bool Busy => Instance != null && Instance.ev != null;
    public static bool OverlayOpen => Instance != null && Instance.overlayOpen;   // 10 Dec (DEMO)
    public static bool IsOverlay(PistaKind k) => k == PistaKind.Palosebo || k == PistaKind.Palayok || k == PistaKind.Sipa || k == PistaKind.TumbangPreso;
    /// <summary>How long a stretch the game needs after its start point (metres).</summary>
    public static float StretchLength(PistaKind k) => k == PistaKind.Pabitin ? 98f : k == PistaKind.Patintero ? 100f : k == PistaKind.LuksongBaka ? 96f : 30f;

    static readonly Color[] Festival =
    {
        new Color(.90f, .16f, .22f), new Color(1f, .78f, .18f), new Color(.16f, .45f, .90f), new Color(.20f, .70f, .32f),
        new Color(.93f, .35f, .62f), new Color(1f, .55f, .12f), new Color(.55f, .30f, .85f),
    };
    static readonly Color Gold = new Color(1f, .78f, .2f), Bamboo = new Color(.80f, .66f, .36f), BambooDark = new Color(.55f, .42f, .20f);
    static readonly Color Cream = new Color32(255, 244, 220, 255), Navy = new Color32(22, 33, 64, 255), Red = new Color32(214, 48, 49, 255);

    class Prize { public Transform t; public int lane, value; public bool big, grand, taken; public float z, y, phase; }
    class Guard { public Transform t; public float z, x, speed; public bool resolved; public Transform fallbackArms; }

    class Event
    {
        public PistaKind kind; public Vector3 origin, f, r; public float[] lanes; public GameObject root;
        public bool announced, started, finished; public float edgeL, edgeR;
        public readonly List<Prize> prizes = new List<Prize>();
        public readonly List<Guard> guards = new List<Guard>();
        public readonly List<Baka> bakas = new List<Baka>();
        public int gifts, giftsTaken, lusot, tagged, lukso, bangga, goldBaka;
    }
    Event ev;
    PlayerController player; float lastDistance;

    /// <summary>Builds the props for 'kind' with its start line at 'origin' (road level) and starts watching for the runner.</summary>
    public void Place(PistaKind kind, Vector3 origin, Vector3 forward, Vector3 right, float[] laneX)
    {
        Clear();
        nextIndex++;
        if (nextIndex % order.Count == 0) Shuffle();
        ev = new Event { kind = kind, origin = origin, f = forward, r = right, lanes = laneX };
        RunHighlights.MiniGame();
        ev.edgeL = Mathf.Min(laneX[0], laneX[2]) - 2.6f; ev.edgeR = Mathf.Max(laneX[0], laneX[2]) + 2.6f;
        ev.root = new GameObject("Pista_" + kind);
        ev.root.transform.SetPositionAndRotation(origin, Quaternion.LookRotation(forward, Vector3.up));
        switch (kind)
        {
            case PistaKind.Palosebo: BuildPalosebo(ev); break;
            case PistaKind.Palayok: BuildPalayokWorld(ev); break;
            case PistaKind.Pabitin: BuildPabitin(ev); break;
            case PistaKind.Patintero: BuildPatintero(ev); break;
            case PistaKind.LuksongBaka: BuildLuksongBaka(ev); break;
            case PistaKind.Sipa: BuildSipaWorld(ev); break;
            case PistaKind.TumbangPreso: BuildPresoWorld(ev); break;
        }
        FiestaStalls(ev);
        WorldBendRuntimeMaterials.Prepare(ev.root);   // 10 Dec: the game's props follow the bend
    }

    /// <summary>23 Nov: DON's Meshy market stand and fish ball cart on the sidewalks at the arch entrance, so each Pista feels like a fiesta.
    /// Outside the road edges: never in a lane, no colliders.</summary>
    void FiestaStalls(Event e)
    {
        if (Meshy == null) return;
        var p = e.root.transform;
        if (Meshy.stall != null) Model(Meshy.stall, p, new Vector3(e.edgeL - StallOut, 0f, -5f), StallSize, StallYaw);
        if (Meshy.cart != null) Model(Meshy.cart, p, new Vector3(e.edgeR + CartOut, 0f, -3f), CartSize, CartYaw);
        // the taho vendor (DON's Meshy kid + carrying pole) waits beside the stall, buckets on the sidewalk side
        if (Meshy.taho != null) Model(Meshy.taho, p, new Vector3(e.edgeL - TahoOut, 0f, -1.6f), TahoSize, TahoYaw);
    }
    const float TahoOut = 1.3f, TahoSize = 1.55f, TahoYaw = 90f;
    const float StallOut = 2.2f, StallSize = 2.8f, StallYaw = 90f, CartOut = 1.8f, CartSize = 2.4f, CartYaw = -90f;

    void Shuffle()
    {
        for (int i = order.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (order[i], order[j]) = (order[j], order[i]); }
    }

    void Clear()
    {
        // the outfit guards are kept for the next Patintero: take them off the props before those are destroyed
        foreach (var body in guardBodies) if (body != null) { body.SetActive(false); body.transform.SetParent(guardHolder, false); }
        if (ev != null && ev.root != null) Destroy(ev.root);
        ev = null;
    }

    // ============================================================================================ per frame
    void Update()
    {
        if (player == null) { player = FindFirstObjectByType<PlayerController>(); if (player == null) return; }
        if (player.CurrentDistance + 5f < lastDistance) { Clear(); nextIndex = 0; }   // a new run
        lastDistance = player.CurrentDistance;
        if (ev == null || overlayOpen) return;
        Vector3 d = player.transform.position - ev.origin;
        float z = Vector3.Dot(d, ev.f), x = Vector3.Dot(d, ev.r), y = player.transform.position.y - ev.origin.y;
        bool live = !player.IsGameOver && !SceneLoader.IsGameplaySuspended && Time.timeScale > 0f;
        if (z > StretchLength(ev.kind) + 35f || z < -400f) { Clear(); return; }   // passed (or a corner/teleport moved the runner away)
        if (!live) return;
        switch (ev.kind)
        {
            case PistaKind.Palosebo:
            case PistaKind.Sipa:
            case PistaKind.TumbangPreso:
            case PistaKind.Palayok: TickOverlayTrigger(z); break;
            case PistaKind.LuksongBaka: TickBaka(z, x, y); break;
            case PistaKind.Pabitin: TickPabitin(z, x, y); break;
            case PistaKind.Patintero: TickPatintero(z, x); break;
        }
    }

    // ============================================================================================ world props (BentLit)
    readonly Dictionary<Color, Material> mats = new Dictionary<Color, Material>();
    Material baseMat, glowMat;

    Material Mat(Color c, bool glow = false)
    {
        var key = glow ? new Color(c.r, c.g, c.b, .5f) : c;
        if (mats.TryGetValue(key, out var m) && m != null) return m;
        if (baseMat == null) baseMat = Resources.Load<Material>("Pista/M_PistaBase");
        if (glowMat == null) glowMat = Resources.Load<Material>("Pista/M_PistaGlow");
        var src = glow ? (glowMat != null ? glowMat : baseMat) : baseMat;
        m = src != null ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, 1f));
        if (glow) m.SetColor("_EmissionColor", new Color(c.r, c.g, c.b) * .55f);
        mats[key] = m;
        return m;
    }

    Transform Prim(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Color c, Quaternion? rot = null, bool glow = false)
    {
        var g = GameObject.CreatePrimitive(type);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localRotation = rot ?? Quaternion.identity;
        var rend = g.GetComponent<Renderer>(); rend.sharedMaterial = Mat(c, glow);
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g.transform;
    }

    // 23 Nov: DON's Meshy models (Resources/Pista/PistaMeshySet, normalised: bottom at 0, longest side 1 m); null = keep the old shapes
    PistaMeshySet meshy; bool meshyTried;
    PistaMeshySet Meshy { get { if (!meshyTried) { meshyTried = true; meshy = Resources.Load<PistaMeshySet>("Pista/PistaMeshySet"); } return meshy; } }
    Transform Model(GameObject prefab, Transform parent, Vector3 pos, float size, float yaw = 0f)
    {
        var go = Instantiate(prefab, parent, false);
        go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f); go.transform.localScale = Vector3.one * size;
        return go.transform;
    }

    // ---- 29 Nov 2026 (DON: "continue the pista game props polish"): rounded, modelled pieces instead of boxes
    /// <summary>A Rounded Style 03 model from Resources/EventProps (Art/EventProps_v01), its materials swapped for the bent Pista
    /// materials of the same colours (so it curves with the world like every other Pista prop); EP_Tint takes 'tint'. Null if missing.</summary>
    Transform PropModel(string name, Transform parent, Vector3 pos, Vector3 scale, float yaw = 0f, Color? tint = null)
    {
        var pre = Resources.Load<GameObject>("EventProps/" + name); if (pre == null) return null;
        var go = Instantiate(pre, parent, false);
        go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f); go.transform.localScale = scale;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                if (ms[i] == null) continue;
                var tex = ms[i].HasProperty("_BaseMap") ? ms[i].GetTexture("_BaseMap") : null;
                if (tex != null) { ms[i] = TexMat(tex); continue; }   // textured (Meshy) models keep their colour map on a bent material
                Color c = tint.HasValue && ms[i].name.StartsWith("EP_Tint") ? tint.Value : ms[i].HasProperty("_BaseColor") ? ms[i].GetColor("_BaseColor") : Color.white;
                ms[i] = Mat(c);
            }
            r.sharedMaterials = ms; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return go.transform;
    }

    readonly Dictionary<Texture, Material> texMats = new Dictionary<Texture, Material>();
    Material TexMat(Texture tex)
    {
        if (texMats.TryGetValue(tex, out var m) && m != null) return m;
        if (baseMat == null) baseMat = Resources.Load<Material>("Pista/M_PistaBase");
        m = baseMat != null ? new Material(baseMat) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", Color.white);
        texMats[tex] = m; mats[new Color(-1f, texMats.Count, 0f, 0f)] = m;   // also listed in mats so it is destroyed with them
        return m;
    }

    static readonly Dictionary<Vector3, Mesh> roundRects = new Dictionary<Vector3, Mesh>();
    /// <summary>A w x h rounded rectangle, 'depth' thick, centred, facing -Z (the runner).</summary>
    static Mesh RoundRect(float w, float h, float r, float depth)
    {
        var key = new Vector3(Mathf.Round(w * 100f), Mathf.Round(h * 100f), Mathf.Round(depth * 1000f + r * 10f));
        if (roundRects.TryGetValue(key, out var cached) && cached != null) return cached;
        r = Mathf.Min(r, Mathf.Min(w, h) * .5f - .001f);
        var outline = new List<Vector2>(); const int seg = 5;
        Vector2[] centres = { new Vector2(w * .5f - r, h * .5f - r), new Vector2(-w * .5f + r, h * .5f - r), new Vector2(-w * .5f + r, -h * .5f + r), new Vector2(w * .5f - r, -h * .5f + r) };
        for (int c = 0; c < 4; c++) for (int i = 0; i <= seg; i++) { float a = (c * 90f + i * 90f / seg) * Mathf.Deg2Rad; outline.Add(centres[c] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); }
        int n = outline.Count; var v = new List<Vector3>(); var t = new List<int>();
        float zf = -depth * .5f, zb = depth * .5f;
        v.Add(new Vector3(0f, 0f, zf)); for (int i = 0; i < n; i++) v.Add(new Vector3(outline[i].x, outline[i].y, zf));
        for (int i = 0; i < n; i++) { t.Add(0); t.Add(1 + (i + 1) % n); t.Add(1 + i); }            // front
        int b0 = v.Count; v.Add(new Vector3(0f, 0f, zb)); for (int i = 0; i < n; i++) v.Add(new Vector3(outline[i].x, outline[i].y, zb));
        for (int i = 0; i < n; i++) { t.Add(b0); t.Add(b0 + 1 + i); t.Add(b0 + 1 + (i + 1) % n); }  // back
        int s0 = v.Count;
        for (int i = 0; i < n; i++) { var o = outline[i]; var o2 = outline[(i + 1) % n]; int k = v.Count;
            v.Add(new Vector3(o.x, o.y, zf)); v.Add(new Vector3(o2.x, o2.y, zf)); v.Add(new Vector3(o2.x, o2.y, zb)); v.Add(new Vector3(o.x, o.y, zb));
            t.Add(k); t.Add(k + 1); t.Add(k + 2); t.Add(k); t.Add(k + 2); t.Add(k + 3); }
        var m = new Mesh { name = "PistaRoundRect" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
        roundRects[key] = m; return m;
    }
    static Mesh pennant;
    /// <summary>A small triangle pennant hanging from its top edge (pivot at the top centre), facing -Z.</summary>
    static Mesh Pennant
    {
        get
        {
            if (pennant != null) return pennant;
            float w = .36f, h = .44f, d = .015f;
            var v = new List<Vector3> { new Vector3(-w * .5f, 0f, -d), new Vector3(w * .5f, 0f, -d), new Vector3(0f, -h, -d), new Vector3(-w * .5f, 0f, d), new Vector3(w * .5f, 0f, d), new Vector3(0f, -h, d) };
            var t = new List<int> { 0, 1, 2, 3, 5, 4, 0, 3, 4, 0, 4, 1, 1, 4, 5, 1, 5, 2, 2, 5, 3, 2, 3, 0 };
            pennant = new Mesh { name = "PistaPennant" }; pennant.SetVertices(v); pennant.SetTriangles(t, 0); pennant.RecalculateNormals(); pennant.RecalculateBounds();
            return pennant;
        }
    }
    Transform MeshPart(Transform parent, Mesh mesh, Vector3 pos, Color c, Quaternion? rot = null, bool glow = false)
    {
        var g = new GameObject(mesh.name); g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localRotation = rot ?? Quaternion.identity;
        g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Mat(c, glow);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g.transform;
    }

    Transform Node(Transform parent, string name, Vector3 pos)
    {
        var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = pos; return t;
    }

    /// <summary>A bamboo pole with darker rings, standing at local (x, z).</summary>
    void BambooPole(Transform p, float x, float z, float height, float radius = .13f)
    {
        Prim(p, PrimitiveType.Cylinder, new Vector3(x, height * .5f, z), new Vector3(radius * 2f, height * .5f, radius * 2f), Bamboo);
        for (float ny = .9f; ny < height - .2f; ny += .9f)
            Prim(p, PrimitiveType.Cylinder, new Vector3(x, ny, z), new Vector3(radius * 2.25f, .03f, radius * 2.25f), BambooDark);
        // 29 Nov polish: a rounded top, a cream rope lashing and a small leaf tuft
        Prim(p, PrimitiveType.Sphere, new Vector3(x, height, z), new Vector3(radius * 2.1f, radius * 1.4f, radius * 2.1f), BambooDark);
        Prim(p, PrimitiveType.Cylinder, new Vector3(x, height - .5f, z), new Vector3(radius * 2.4f, .07f, radius * 2.4f), Cream);
        for (int k = 0; k < 3; k++) Prim(p, PrimitiveType.Sphere, new Vector3(x + (k - 1) * .16f, height + .12f + (k % 2) * .08f, z), new Vector3(.34f, .1f, .16f), new Color(.27f, .55f, .26f), Quaternion.Euler(0f, k * 60f, (k - 1) * 30f));
    }

    /// <summary>A horizontal bamboo across the road (along x) at height y.</summary>
    void BambooBeamX(Transform p, float x0, float x1, float y, float z)
    {
        Prim(p, PrimitiveType.Cylinder, new Vector3((x0 + x1) * .5f, y, z), new Vector3(.2f, (x1 - x0) * .5f, .2f), Bamboo, Quaternion.Euler(0f, 0f, 90f));
        // 29 Nov polish: node rings along it and cream rope lashings where it meets the poles
        for (float nx = x0 + 1f; nx < x1 - .6f; nx += 1.1f) Prim(p, PrimitiveType.Cylinder, new Vector3(nx, y, z), new Vector3(.225f, .025f, .225f), BambooDark, Quaternion.Euler(0f, 0f, 90f));
        foreach (float lx in new[] { x0 + .3f, x1 - .3f }) Prim(p, PrimitiveType.Cylinder, new Vector3(lx, y, z), new Vector3(.25f, .09f, .25f), Cream, Quaternion.Euler(0f, 0f, 90f));
    }

    /// <summary>A string of banderitas (little festival flags) across the road at height y, sagging in the middle.</summary>
    void Banderitas(Transform p, float x0, float x1, float y, float z, float sag = .55f)
    {
        int n = Mathf.Max(4, Mathf.RoundToInt((x1 - x0) / .62f));
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n, x = Mathf.Lerp(x0, x1, t), yy = y - sag * 4f * t * (1f - t);
            if (i < n)
            {
                float t2 = (i + 1f) / n, x2 = Mathf.Lerp(x0, x1, t2), y2 = y - sag * 4f * t2 * (1f - t2);
                var a = new Vector3(x, yy, z); var b = new Vector3(x2, y2, z); var mid = (a + b) * .5f;
                float ang = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
                Prim(p, PrimitiveType.Cube, mid, new Vector3(Vector3.Distance(a, b), .025f, .025f), new Color(.95f, .95f, .9f), Quaternion.Euler(0f, 0f, ang));
                // 29 Nov polish: a real triangle pennant hanging from the rope (was a diamond cube)
                MeshPart(p, Pennant, new Vector3(mid.x, mid.y - .01f, z), Festival[i % Festival.Length], Quaternion.Euler(0f, 0f, ang * .6f));
            }
        }
    }

    // ---------------------------------------------------------------------------------- PALOSEBO (world cue)
    void BuildPalosebo(Event e)
    {
        var p = e.root.transform;
        float x = e.edgeR - .4f;
        // the greased pole: dark, shiny, very tall, with a prize bag and flags at the top
        if (Meshy != null && Meshy.prizePole != null) Model(Meshy.prizePole, p, new Vector3(x, 0f, 0f), 7f, 180f);   // 23 Nov: DON's Meshy pole + prize bag
        else
        {
            Prim(p, PrimitiveType.Cylinder, new Vector3(x, 4.5f, 0f), new Vector3(.32f, 4.5f, .32f), new Color(.33f, .21f, .10f));
            Prim(p, PrimitiveType.Sphere, new Vector3(x, 9.3f, 0f), new Vector3(.9f, .9f, .9f), Red, null, true);
            Prim(p, PrimitiveType.Cube, new Vector3(x, 9.3f, 0f), new Vector3(.95f, .14f, .95f), Gold, null, true);
            Prim(p, PrimitiveType.Sphere, new Vector3(x, 9.85f, 0f), new Vector3(.3f, .3f, .3f), Gold, null, true);
        }
        BambooPole(p, e.edgeL + .4f, 0f, 6.2f);
        Banderitas(p, e.edgeL + .4f, x, 6f, 0f, .6f);
        Banderitas(p, e.edgeL + .4f, x, 5.2f, 0f, .9f);
        Sign(p, "PALOSEBO!", new Vector3(0f, 7.4f, -.2f), 2.6f);
    }

    // ---------------------------------------------------------------------------------- BASAG-PALAYOK (world cue)
    void BuildPalayokWorld(Event e)
    {
        var p = e.root.transform;
        BambooPole(p, e.edgeL + .4f, 0f, 6.4f); BambooPole(p, e.edgeR - .4f, 0f, 6.4f);
        BambooBeamX(p, e.edgeL + .4f, e.edgeR - .4f, 5.6f, 0f);
        Banderitas(p, e.edgeL + .4f, e.edgeR - .4f, 5.4f, .3f, .5f);
        for (int i = 0; i < 3; i++)
        {
            float x = e.lanes[i];
            var pot = Node(p, "Pot" + i, new Vector3(x, 5.6f, 0f));
            Prim(pot, PrimitiveType.Cube, new Vector3(0f, -.4f, 0f), new Vector3(.03f, .8f, .03f), new Color(.85f, .8f, .7f));
            if (Meshy != null && Meshy.clayPot != null) Model(Meshy.clayPot, pot, new Vector3(0f, -2.4f, 0f), 1.6f, i * 40f);   // 23 Nov: DON's Meshy pot (its rope reaches the string)
            else
            {
                Prim(pot, PrimitiveType.Sphere, new Vector3(0f, -1.75f, 0f), new Vector3(1.45f, 1.2f, 1.45f), new Color(.72f, .36f, .18f));
                Prim(pot, PrimitiveType.Cylinder, new Vector3(0f, -1.12f, 0f), new Vector3(.8f, .1f, .8f), new Color(.6f, .28f, .14f));
                Prim(pot, PrimitiveType.Cylinder, new Vector3(0f, -1.75f, 0f), new Vector3(1.48f, .07f, 1.48f), Festival[i * 2 % Festival.Length]);
            }
            pot.gameObject.AddComponent<PistaSway>().amount = 7f;
        }
        Sign(p, "BASAG-PALAYOK!", new Vector3(0f, 7.3f, -.2f), 2.3f);
    }

    /// <summary>A flat cream sign with navy text, facing the runner.</summary>
    void Sign(Transform p, string text, Vector3 at, float scale)
    {
        var holder = Node(p, "Sign", at);
        holder.localRotation = Quaternion.identity;
        if (at.y > 4f) HudClearSign.Add(holder);   // 7 Dec (DON): the big overhead title signs shrink away before they cover the HUD
        float k = scale * .8f, w = text.Length * .42f * k + .9f, hgt = 1.15f * k;
        // 29 Nov polish: a rounded cream board on a rounded red rim, bamboo bars along the top and bottom, two ropes up to the beam
        MeshPart(holder, RoundRect(w + .2f, hgt + .2f, .22f * k, .06f), new Vector3(0f, 0f, .03f), Red, null, true);
        MeshPart(holder, RoundRect(w, hgt, .16f * k, .08f), Vector3.zero, Cream, null, true);
        foreach (float by in new[] { hgt * .5f + .12f, -hgt * .5f - .12f })
            Prim(holder, PrimitiveType.Cylinder, new Vector3(0f, by, -.02f), new Vector3(.12f, w * .5f + .25f, .12f), Bamboo, Quaternion.Euler(0f, 0f, 90f));
        foreach (float rx in new[] { -w * .38f, w * .38f })
            Prim(holder, PrimitiveType.Cylinder, new Vector3(rx, hgt * .5f + .55f, 0f), new Vector3(.035f, .42f, .035f), Cream);
        var tgo = new GameObject("Text"); tgo.transform.SetParent(holder, false);
        tgo.transform.localPosition = new Vector3(0f, 0f, -.06f); tgo.transform.localRotation = Quaternion.identity;
        var tmp = tgo.AddComponent<TextMeshPro>();
        if (MalolosUI.TitleFont != null) tmp.font = MalolosUI.TitleFont;
        tmp.text = text; tmp.alignment = TextAlignmentOptions.Center; tmp.color = new Color32(198, 40, 40, 255);
        tmp.enableAutoSizing = true; tmp.fontSizeMin = 1f; tmp.fontSizeMax = 9f * k; tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.rectTransform.sizeDelta = new Vector2(w - .3f, hgt - .15f);
    }

    // ---------------------------------------------------------------------------------- overlay games: trigger
    bool overlayOpen;

    /// <summary>10 Dec 2026 (DON, adviser demo: "when i click it it doesnt go to the mini games"): the road trigger skips a screen game
    /// when the runner is mid-jump, in slow-mo or another event is on, so a DEMO press could look dead. DEMO now opens the screen game
    /// itself as soon as the 3-2-1 is over and the runner is on the ground. Null = opened, else why it must wait (DemoShortcuts retries).</summary>
    /// <summary>10 Dec (DEMO): drops a road game that is placed but not yet played, so a DEMO press is not blocked by it.</summary>
    public void DemoDropRoadGame() { if (!overlayOpen && ev != null) Clear(); }
    public string DemoOpenNow(PistaKind kind)
    {
        if (overlayOpen) return "another event is on";
        var gm = GameManager.Instance;
        if (gm == null || gm.IsGameOver) return "no run";
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (player == null || player.IsGameOver) return "no run";
        var show = LandmarkShowcaseManager.Instance;
        if (gm.IsPaused || Time.timeScale < .95f || (show != null && show.IsShowcasing) || player.IsAirborne) return "wait";
        Clear();   // a road game already placed ahead goes; this one opens now
        StartCoroutine(Overlay(kind));
        return null;
    }

    void TickOverlayTrigger(float z)
    {
        if (!ev.announced && z > -70f)
        {
            ev.announced = true;
            RunFx.Shout(ev.kind == PistaKind.Palosebo ? "PALOSEBO!" : ev.kind == PistaKind.Sipa ? "SIPA!" : ev.kind == PistaKind.TumbangPreso ? "TUMBANG PRESO!" : "BASAG-PALAYOK!", Gold);
            AudioManager.PlayAccent(1.2f, .5f);
        }
        if (ev.started || z < -7f) return;
        var gm = GameManager.Instance; var show = LandmarkShowcaseManager.Instance;
        bool calm = gm != null && !gm.IsPaused && !gm.IsGameOver && Time.timeScale > .95f && (show == null || !show.IsShowcasing) && !player.IsAirborne;
        if (!calm) { if (z > 20f) Clear(); return; }   // never pauses mid-slow-mo, mid-jump or over a showcase; too late = skipped
        ev.started = true;
        StartCoroutine(Overlay(ev.kind));
    }

    IEnumerator Overlay(PistaKind kind)
    {
        var gm = GameManager.Instance;
        if (gm == null || !gm.BeginOverlayPause()) yield break;
        overlayOpen = true;
        player.SetShowcaseSafe(true);
        var go = new GameObject("PistaGameUI");
        var canvas = ShowcaseQuiz.MakeCanvas(go);
        float h; var design = MalolosUI.DesignRoot(canvas.transform as RectTransform, "Design", out h, 1340f);
        var ui = new Ui { design = design, h = h, canvas = canvas.transform as RectTransform };
        if (kind == PistaKind.Sipa) BarrioBackdrop(ui);
        else IllustratedBackdrop(ui, kind);
        // 22 Nov polish: the game screen does not just appear - a gold flash wipes in while the screen fades and settles, and it fades out at the end
        var cg = go.AddComponent<CanvasGroup>(); cg.alpha = 0f;
        // 10 Dec (phone audit: a blank blue screen for ~0.4 s as the Kalesa Ride opened, and the pole / can / pots popping in after the fade in
        // the others): each game's scene is built now (up to its first yield) so the fade-in shows the finished screen.
        System.Collections.IEnumerator ride = null; bool rideMore = false;
        ride = kind == PistaKind.KalesaRide ? KalesaRideGame(ui) : kind == PistaKind.Palosebo ? PaloseboGame(ui) : kind == PistaKind.Sipa ? SipaGame(ui)
             : kind == PistaKind.TumbangPreso ? PresoGame(ui) : PalayokGame(ui);   // every screen game builds its scene, then yields GET READY
        rideMore = ride.MoveNext();
        Vector3 baseScale = design.localScale;
        var wipe = MalolosUI.Img(canvas.transform, "Wipe", null, new Color(1f, .85f, .35f, 1f)); MalolosUI.Stretch(wipe.rectTransform); wipe.transform.SetAsLastSibling();
        AudioManager.PlayAccent(1.35f, .45f);
        for (float a = 0f; a < .4f; a += Time.unscaledDeltaTime)
        {
            float k = Mathf.Clamp01(a / .4f), e = 1f - (1f - k) * (1f - k);
            cg.alpha = Mathf.Clamp01(a / .15f);
            wipe.color = new Color(1f, .85f, .35f, 1f - e);
            design.localScale = baseScale * (1.12f - .12f * e);
            yield return null;
        }
        Destroy(wipe.gameObject); cg.alpha = 1f; design.localScale = baseScale;
        if (rideMore) { yield return ride.Current; while (ride.MoveNext()) yield return ride.Current; }
        if (kind == PistaKind.Palayok) ShardsOnRoad();   // 23 Nov: DON's Meshy shards where the broken pots hung
        // 1 Dec (demo): the game is played - its big road banner would fill the camera as the run resumes right under it (and hide the
        // breather coins), so it goes; the poles and props stay
        if (kind != PistaKind.KalesaRide && ev != null && ev.kind == kind && ev.root != null) foreach (var t in ev.root.GetComponentsInChildren<Transform>(true)) if (t.name == "Sign") t.gameObject.SetActive(false);
        for (float a = 0f; a < .3f; a += Time.unscaledDeltaTime) { cg.alpha = 1f - a / .3f; design.localScale = baseScale * (1f + .06f * a / .3f); yield return null; }
        Destroy(go);
        overlayOpen = false;
        player.SetShowcaseSafe(false, 4.5f);   // safe through the 3-2-1 and a moment after
        if (ev != null && ev.kind == kind) ev.finished = true;
        gm.EndOverlayPause();
        if (kind == PistaKind.KalesaRide) { var done = rideDone; rideDone = null; done?.Invoke(rideHits, rideBeats); }   // the ride IS the breather
        else StartCoroutine(BreatherSting(gm));
    }

    /// <summary>1 Dec (DON: "another room of breather"): once the 3-2-1 is over, a soft cue that this stretch is calm (RoadSpawner keeps it clear).</summary>
    IEnumerator BreatherSting(GameManager gm)
    {
        for (float w = 0f; w < 6f && gm != null && gm.IsPaused; w += Time.unscaledDeltaTime) yield return null;
        if (gm == null || gm.IsGameOver) yield break;
        RunFx.Shout("HINGA MUNA...", new Color(1f, .72f, .82f));
        AudioManager.PlayAccent(.85f, .35f);
        yield return new WaitForSeconds(.45f);
        AudioManager.PlayAccent(1.05f, .3f);
    }

    // ============================================================================================ screen kit
    class Ui
    {
        public RectTransform canvas, design; public float h;
        public readonly List<Bit> bits = new List<Bit>();
        public float shake;
    }
    class Bit { public RectTransform rt; public Vector2 v; public float spin, life, max, grav; public Graphic g; }

    static Sprite circle, tri;
    static Sprite Circle
    {
        get
        {
            if (circle != null) return circle;
            const int n = 128; var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = x + .5f - n * .5f, dy = y + .5f - n * .5f, d = Mathf.Sqrt(dx * dx + dy * dy);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(n * .5f - 1f - d)));
            }
            tex.Apply();
            return circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100f);
        }
    }
    static Sprite Tri
    {
        get
        {
            if (tri != null) return tri;
            const int n = 64; var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float half = (y + .5f) / n * .5f * n;   // pointing down: wide at the top (y = n), a point at the bottom
                float d = half - Mathf.Abs(x + .5f - n * .5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(d)));
            }
            tex.Apply();
            return tri = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100f);
        }
    }

    static Image Shape(Transform parent, string name, Sprite s, Color c, float cx, float cy, float w, float h, float rot = 0f)
    {
        var img = MalolosUI.Img(parent, name, s, c); img.preserveAspect = false;
        MalolosUI.PlaceC(img.rectTransform, cx, cy, w, h);
        if (rot != 0f) img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rot);
        return img;
    }

    static TMP_Text Label(Transform parent, string text, float size, Color c, float cx, float cy, float w = 700f, float h = 80f)
    {
        var t = MalolosUI.Text(parent, text, size, MalolosUI.TitleFont, c); MalolosUI.PlaceC(t.rectTransform, cx, cy, w, h);
        return t;
    }

    static Texture2D PistaTexture(string name) => Resources.Load<Texture2D>("FiestaArt/" + name);

    // Art calls place the image in design units while preserving the source proportions.
    static RawImage PistaArt(Transform parent, string name, Texture2D texture, float x, float y, float maxWidth, float maxHeight)
    {
        var rect = MalolosUI.Rect(parent, name);
        var image = rect.gameObject.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        if (texture == null) image.color = Color.clear;
        float aspect = texture == null ? 1f : texture.width / (float)texture.height;
        float width = Mathf.Min(maxWidth, maxHeight * aspect);
        MalolosUI.PlaceC(rect, x, y, width, width / aspect);
        return image;
    }

    static void IllustratedBackdrop(Ui ui, PistaKind kind)
    {
        var holder = MalolosUI.Rect(ui.canvas, "FiestaIllustration");
        MalolosUI.Stretch(holder);
        holder.SetAsFirstSibling();
        if (kind == PistaKind.KalesaRide)
        {
            var sky = holder.gameObject.AddComponent<Image>();
            sky.color = new Color32(1, 202, 253, 255);
            return;
        }

        var art = holder.gameObject.AddComponent<RawImage>();
        art.texture = PistaTexture(kind == PistaKind.Palosebo ? "Plaza" : kind == PistaKind.Palayok ? "Yard" : "Street");
        // Frame the road higher so the lata and its chalk circle both sit on the street.
        if (kind == PistaKind.TumbangPreso) art.uvRect = new Rect(0f, 0f, 1f, .88f);
    }

    static Sprite ringSprite;
    static Sprite RingSprite
    {
        get
        {
            if (ringSprite != null) return ringSprite;
            const int side = 128;
            var texture = new Texture2D(side, side, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[side * side];
            for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
            {
                float radius = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(64f, 64f));
                float alpha = Mathf.Clamp01(3.5f - Mathf.Abs(radius - 59f));
                pixels[y * side + x] = new Color32(255, 255, 255, (byte)(255f * alpha));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return ringSprite = Sprite.Create(texture, new Rect(0f, 0f, side, side), new Vector2(.5f, .5f));
        }
    }

    void BarrioBackdrop(Ui ui)
    {
        var holder = MalolosUI.Rect(ui.canvas, "Riverside");
        MalolosUI.Stretch(holder);
        holder.SetAsFirstSibling();
        var art = holder.gameObject.AddComponent<RawImage>();
        art.texture = Resources.Load<Texture2D>("SipaArt/Riverside");
        art.raycastTarget = true;
    }

    void Confetti(Ui ui, Vector2 at, int n, float power = 1f)
    {
        for (int i = 0; i < n; i++)
        {
            var img = Shape(ui.design, "Confetti", i % 3 == 0 ? Circle : null, Festival[Random.Range(0, Festival.Length)], at.x, at.y, Random.Range(12f, 22f), Random.Range(18f, 30f));
            img.raycastTarget = false;
            float a = Random.Range(0f, Mathf.PI * 2f), s = Random.Range(300f, 900f) * power;
            ui.bits.Add(new Bit { rt = img.rectTransform, g = img, v = new Vector2(Mathf.Cos(a) * s, Mathf.Sin(a) * s + 300f), spin = Random.Range(-720f, 720f), life = 0f, max = Random.Range(1.2f, 2f), grav = -1400f });
        }
    }

    void Coins(Ui ui, Vector2 at, int n)
    {
        for (int i = 0; i < n; i++)
        {
            var img = Shape(ui.design, "Coin", Circle, Gold, at.x, at.y, 34f, 34f);
            var inner = Shape(img.transform, "In", Circle, new Color(1f, .9f, .45f), 17f, 17f, 22f, 22f);
            float a = Random.Range(.3f, Mathf.PI - .3f), s = Random.Range(400f, 800f);
            ui.bits.Add(new Bit { rt = img.rectTransform, g = img, v = new Vector2(Mathf.Cos(a) * s, Mathf.Sin(a) * s), spin = Random.Range(-200f, 200f), max = 1.4f, grav = -1600f });
        }
    }

    /// <summary>Moves the screen bits (unscaled time) and the shake. Call once per frame inside a game loop.</summary>
    static void TickUi(Ui ui, float dt)
    {
        for (int i = ui.bits.Count - 1; i >= 0; i--)
        {
            var b = ui.bits[i];
            b.life += dt;
            if (b.rt == null || b.life > b.max) { if (b.rt != null) Destroy(b.rt.gameObject); ui.bits.RemoveAt(i); continue; }
            b.v.y += b.grav * dt;
            b.rt.anchoredPosition += b.v * dt;
            b.rt.localRotation = Quaternion.Euler(0f, 0f, b.rt.localEulerAngles.z + b.spin * dt);
            float fade = Mathf.Clamp01((b.max - b.life) / .35f); var c = b.g.color; c.a = fade; b.g.color = c;
        }
        ui.shake = Mathf.MoveTowards(ui.shake, 0f, dt * 40f);
        ui.design.anchoredPosition = ui.shake > 0f ? Random.insideUnitCircle * ui.shake : Vector2.zero;
    }

    /// <summary>The tilted cream title stamp (same look as the quiz's QUICK QUIZ stamp).</summary>
    static TMP_Text Stamp(Ui ui, string title, string sub)
    {
        var stamp = MalolosUI.Img(ui.design, "Stamp", MalolosUI.Rounded, Cream); MalolosUI.PlaceC(stamp.rectTransform, 380f, 196f, 480f, 92f);
        stamp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 3f);
        var ol = stamp.gameObject.AddComponent<Outline>(); ol.effectColor = Red; ol.effectDistance = new Vector2(5f, -5f);
        var sh = stamp.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0f, 0f, .4f); sh.effectDistance = new Vector2(6f, -10f);
        var t = MalolosUI.Text(stamp.transform, title, 58, MalolosUI.TitleFont, new Color32(198, 40, 40, 255)); MalolosUI.PlaceC(t.rectTransform, 240f, 46f, 470f, 80f);
        var s = Label(ui.design, sub, 30, Navy, 380f, 270f, 720f, 44f);
        return s;
    }

    /// <summary>A timer bar under the title. Returns the fill to resize.</summary>
    static RectTransform TimerBar(Ui ui, out TMP_Text secs)
    {
        var bg = MalolosUI.Img(ui.design, "TimerBg", MalolosUI.Rounded, new Color32(24, 32, 50, 220)); MalolosUI.PlaceC(bg.rectTransform, 380f, 318f, 560f, 30f);
        var ol = bg.gameObject.AddComponent<Outline>(); ol.effectColor = Cream; ol.effectDistance = new Vector2(2f, -2f);
        var fill = MalolosUI.Img(bg.transform, "Fill", MalolosUI.Rounded, Gold);
        var rt = fill.rectTransform; rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, .5f);
        rt.anchoredPosition = new Vector2(4f, 0f); rt.sizeDelta = new Vector2(552f, -8f);
        secs = MalolosUI.Text(bg.transform, "", 26, MalolosUI.TitleFont, Cream); MalolosUI.PlaceC(secs.rectTransform, 280f, 15f, 200f, 30f);
        return rt;
    }

    static void SetTimer(RectTransform fill, TMP_Text secs, float left, float total)
    {
        float k = Mathf.Clamp01(left / total);
        fill.sizeDelta = new Vector2(552f * k, -8f);
        fill.GetComponent<Image>().color = left < 3f ? new Color(.92f, .25f, .2f) : k < .5f ? new Color(1f, .55f, .15f) : Gold;
        secs.text = Mathf.CeilToInt(Mathf.Max(0f, left)).ToString();
        secs.color = k > .5f ? Navy : Cream;
    }

    /// <summary>Full-screen tap catcher (counts presses; any finger, anywhere).</summary>
    static PistaTap TapArea(Ui ui)
    {
        var img = MalolosUI.Img(ui.canvas, "TapArea", null, new Color(1f, 1f, 1f, 0f), true); MalolosUI.Stretch(img.rectTransform);
        return img.gameObject.AddComponent<PistaTap>();
    }

    static IEnumerator ReadyGo(Ui ui)
    {
        var t = PillLabel(ui.design, "HANDA...", 90, Cream, 380f, ui.h * .55f, 460f, 130f);
        for (float a = 0f; a < .8f; a += Time.unscaledDeltaTime) { Root(t).localScale = Vector3.one * (1f + .3f * (1f - a / .8f)); TickUi(ui, Time.unscaledDeltaTime); yield return null; }
        t.text = "GO!"; t.color = Gold; AudioManager.PlayAccent(1.5f, .55f);
        for (float a = 0f; a < .45f; a += Time.unscaledDeltaTime) { Root(t).localScale = Vector3.one * (1.4f - .4f * a / .45f); TickUi(ui, Time.unscaledDeltaTime); yield return null; }
        Destroy(Root(t).gameObject);
    }

    /// <summary>The big result: gold/cream words on a navy ribbon (readable on the bright sky). Move/scale/destroy it with Root(t).</summary>
    static TMP_Text BigResult(Ui ui, string text, Color c)
    {
        var pill = Pill(ui.design, 380f, ui.h * .5f, 720f, 140f);
        var t = MalolosUI.Text(pill.transform, text, 84, MalolosUI.TitleFont, c); MalolosUI.PlaceC(t.rectTransform, 360f, 70f, 700f, 120f);
        return t;
    }
    static RectTransform Root(TMP_Text t) => t.transform.parent != null && t.transform.parent.name == "Pill" ? (RectTransform)t.transform.parent : t.rectTransform;

    /// <summary>A navy rounded pill with a gold edge and a drop shadow, to sit text on.</summary>
    static Image Pill(Transform parent, float cx, float cy, float w, float h)
    {
        var pill = MalolosUI.Img(parent, "Pill", MalolosUI.Rounded, new Color(Navy.r, Navy.g, Navy.b, .92f)); MalolosUI.PlaceC(pill.rectTransform, cx, cy, w, h);
        var ol = pill.gameObject.AddComponent<Outline>(); ol.effectColor = Gold; ol.effectDistance = new Vector2(3f, -3f);
        var sh = pill.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0f, 0f, .4f); sh.effectDistance = new Vector2(0f, -8f);
        return pill;
    }
    /// <summary>A label on its own pill (the pill is the label's parent: move it with Root).</summary>
    static TMP_Text PillLabel(Transform parent, string text, float size, Color c, float cx, float cy, float w, float h)
    {
        var pill = Pill(parent, cx, cy, w, h);
        var t = MalolosUI.Text(pill.transform, text, size, MalolosUI.TitleFont, c); MalolosUI.PlaceC(t.rectTransform, w * .5f, h * .5f, w - 20f, h);
        return t;
    }

    static IEnumerator Hold(Ui ui, float seconds, TMP_Text pop = null)
    {
        for (float a = 0f; a < seconds; a += Time.unscaledDeltaTime)
        {
            if (pop != null) Root(pop).localScale = Vector3.one * (1f + .35f * Mathf.Max(0f, 1f - a * 4f) + .03f * Mathf.Sin(a * 9f));
            TickUi(ui, Time.unscaledDeltaTime); yield return null;
        }
    }

    static void Pay(int coins, string why)
    {
        if (coins > 0) GameManager.Instance?.AddCoinPickup(coins, 0);
        Lakas.Add(.35f, why);
    }

    // ============================================================================================ PALOSEBO (screen game)
    // 7 Dec (DON: "no tap = he slides down by himself, but not difficult to win"): no slipping while you keep tapping; stop for a moment and
    // he slides down on his own, slowly at first, then faster (PaloseboSlip -> PaloseboSlipMax %/s). 19 taps reach the prize (was ~35 with the
    // always-on grease), so about 2.5 taps a second in the 8 s wins.
    public const float PaloseboStep = 5.4f, PaloseboSlip = 8f, PaloseboSlipMax = 24f, PaloseboGrip = .4f;
    static float PaloseboSeconds => Mathf.Max(8f, AgeBand.GateAnswerSeconds);

    IEnumerator PaloseboGame(Ui ui)
    {
        var d = ui.design; float h = ui.h;
        FiestaHeader(ui, "PALOSEBO", "Climb to the prize before time runs out.");
        float total = PaloseboSeconds;
        var fill = FiestaTimer(ui, out var secs);
        secs.SetText("{0} s", Mathf.CeilToInt(total));
        float top = 470f, bottom = h - 250f;
        // Keep the long climb readable against the plaza, with a fixed shadow at the foot.
        Shape(d, "PoleShadow", Circle, new Color(.32f, .15f, .12f, .25f), 376f, bottom + 104f, 226f, 42f);
        var star = MalolosUI.Rect(d, "PrizeRays"); MalolosUI.PlaceC(star, 380f, top - 40f, 10f, 10f);
        for (int i = 0; i < 6; i++)
            Shape(star, "Ray", MalolosUI.Rounded, new Color(1f, .91f, .52f, .40f), 5f, 5f, 14f, 214f, i * 30f);
        star.gameObject.AddComponent<PistaSpin>().speed = 30f;
        float poleMid = (top + bottom) * .5f + 48f, poleLength = bottom - top + 96f;
        Shape(d, "PoleOutline", MalolosUI.Rounded, new Color32(74, 41, 29, 255), 380f, poleMid, 48f, poleLength);
        Shape(d, "Bamboo", MalolosUI.Rounded, new Color32(177, 116, 60, 255), 380f, poleMid, 36f, poleLength - 8f);
        Shape(d, "BambooLight", MalolosUI.Rounded, new Color32(237, 179, 100, 255), 373f, poleMid, 7f, poleLength - 20f);
        for (float y = top + 74f; y < bottom + 85f; y += 96f)
            Shape(d, "BambooNode", MalolosUI.Rounded, new Color32(107, 63, 37, 255), 380f, y, 42f, 6f);
        Shape(d, "Goal", RingSprite, new Color32(255, 216, 86, 242), 380f, top + 64f, 118f, 30f);
        var bag = PistaArt(d, "PrizePouch", PistaTexture("PrizePouch"), 380f, top - 32f, 146f, 155f);
        var bagText = MalolosUI.Text(bag.transform, "+40", 40, MalolosUI.TitleFont, Cream);
        MalolosUI.PlaceC(bagText.rectTransform, bag.rectTransform.rect.width * .5f, bag.rectTransform.rect.height * .65f, 106f, 54f);
        var kid = MalolosUI.Rect(d, "Climber"); MalolosUI.PlaceC(kid, 380f, bottom, 10f, 10f);
        PistaArt(kid, "ClimbingPose", PistaTexture("Climber"), -54f, 4f, 205f, 206f);
        var cue = FiestaFooter(ui, "CLIMB 0%", "GET READY", false);
        var tap = TapArea(ui);

        yield return FiestaReady(ui);
        GestureHint(ui, HintKind.Tap, DesignCentre(d, cue.action.rectTransform));
        tap.count = 0;
        float left = total, height = 0f, lastTap = -9f; bool won = false; int pulls = 0;
        int shownPercent = 0, shownSeconds = Mathf.CeilToInt(total);
        while (left > 0f && !won)
        {
            float dt = Time.unscaledDeltaTime; left -= dt;
            int taps = tap.count; tap.count = 0;
            if (taps > 0)
            {
                height += taps * PaloseboStep; lastTap = Time.unscaledTime; pulls += taps;
                AudioManager.PlayAccent(.9f + height * .008f, .22f);
                if (Random.value < .5f) Confetti(ui, new Vector2(380f + Random.Range(-40f, 40f), Mathf.Lerp(bottom, top + 64f, height / 100f)), 2, .4f);
            }
            float idle = Time.unscaledTime - lastTap - PaloseboGrip;   // the grease: only once you stop tapping
            if (idle > 0f) height = Mathf.Max(0f, height - Mathf.Lerp(PaloseboSlip, PaloseboSlipMax, Mathf.Clamp01(idle / 1.2f)) * dt);
            if (height >= 100f) { height = 100f; won = true; }
            float y = Mathf.Lerp(bottom, top + 64f, height / 100f);
            // 7 Dec (DON: "not awkward"): hand over hand - each tap gathers (squash), pulls up (stretch) and leans to the other
            // hand; with no taps he clings and slips down the grease (shakes, curls in a little)
            float since = Time.unscaledTime - lastTap, k = Mathf.Clamp01(since / .26f);
            float pull = k < .3f ? -.09f * (k / .3f) : .13f * Mathf.Sin((k - .3f) / .7f * Mathf.PI);
            bool slipping = since > PaloseboGrip && height > 1f;
            float side = pulls % 2 == 0 ? 1f : -1f;
            kid.anchoredPosition = new Vector2(380f + (slipping ? Mathf.Sin(Time.unscaledTime * 30f) * 3f : 0f), -y + (k < 1f ? pull * 60f : 0f));
            kid.localScale = slipping ? new Vector3(1.03f, .96f, 1f) : new Vector3(1f - .55f * pull, 1f + pull, 1f);
            kid.localRotation = Quaternion.Euler(0f, 0f, slipping ? 3f * Mathf.Sin(Time.unscaledTime * 11f) : side * 7f * (1f - k));
            int percent = Mathf.RoundToInt(height);
            if (percent != shownPercent)
            {
                shownPercent = percent;
                cue.status.SetText("CLIMB {0}%", percent);
            }
            cue.Show(Time.unscaledTime - lastTap > .5f && height > 3f ? "KEEP TAPPING" : "TAP FAST");
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, left));
            if (seconds != shownSeconds)
            {
                shownSeconds = seconds;
                secs.SetText("{0} s", seconds);
            }
            FillMeter(fill, left / total);

            TickUi(ui, dt);
            yield return null;
        }
        Destroy(tap.gameObject); cue.panel.gameObject.SetActive(false);
        if (won)
        {
            ui.shake = 14f; Confetti(ui, new Vector2(380f, top - 40f), 46, 1.2f); Coins(ui, new Vector2(380f, top - 40f), 16);
            bag.rectTransform.localScale = Vector3.one * 1.3f;
            AudioManager.PlayAccent(1.6f, .7f);
            Pay(40, "palosebo");
            RunFun.Fireworks(3);
            yield return FiestaRecap(ui, 2f, "PANALO!", "You reached the prize", 40);
        }
        else
        {
            int consolation = Mathf.Max(2, Mathf.RoundToInt(height / 100f * 12f));
            Pay(consolation, "palosebo");
            AudioManager.PlayAccent(.75f, .5f);
            yield return FiestaRecap(ui, 1.8f, "ORAS NA!", $"You climbed {Mathf.RoundToInt(height)}% of the pole", consolation);
        }
    }

    // ============================================================================================ BASAG-PALAYOK (screen game)
    static readonly float[] PotSpeed = { 2.3f, 3.1f, 3.9f }, PotWindow = { 14f, 11f, 9f };
    static readonly int[] PotCoins = { 10, 15, 25 };

    int palayokBroken;
    /// <summary>The pots broken in the screen game come down as Meshy shards on the road under them (the run resumes right under the arch).</summary>
    void ShardsOnRoad()
    {
        if (ev == null || ev.root == null || Meshy == null || Meshy.shards == null) return;
        for (int i = 0; i < 3 && i < palayokBroken; i++)
        {
            var pot = ev.root.transform.Find("Pot" + i);
            if (pot == null) continue;
            pot.gameObject.SetActive(false);
            Model(Meshy.shards, ev.root.transform, new Vector3(ev.lanes[i] + .6f, 0f, 1.5f), 1.4f, i * 70f);
        }
    }

    IEnumerator PalayokGame(Ui ui)
    {
        palayokBroken = 0;
        var d = ui.design; float h = ui.h;
        FiestaHeader(ui, "BASAG-PALAYOK", "Tap when the pot lines up with the ring.");
        float pivotY = 360f, rope = Mathf.Min(560f, h - 760f), swingY = pivotY + rope;
        float beamWidth = 760f + MalolosUI.Bleed(d) * 2f;
        Shape(d, "BambooBeam", MalolosUI.Rounded, new Color32(102, 55, 29, 255), 380f, pivotY - 8f, beamWidth, 26f);
        Shape(d, "BambooGrain", MalolosUI.Rounded, new Color32(218, 157, 76, 255), 380f, pivotY - 10f, beamWidth, 16f);
        var ring = Shape(d, "Ring", RingSprite, new Color32(255, 218, 104, 225), 380f, swingY, 216f, 216f);
        Shape(d, "HitterShadow", Circle, new Color(.37f, .20f, .12f, .22f), 388f, h - 148f, 180f, 36f);
        var kid = MalolosUI.Rect(d, "Hitter"); MalolosUI.PlaceC(kid, 380f, h - 258f, 10f, 10f);
        var stickPivot = MalolosUI.Rect(kid, "StickPivot"); MalolosUI.PlaceC(stickPivot, 58f, -72f, 10f, 10f);
        Shape(stickPivot, "BatOutline", MalolosUI.Rounded, new Color32(73, 41, 29, 255), 5f, -83f, 26f, 204f);
        Shape(stickPivot, "Bat", MalolosUI.Rounded, new Color32(194, 128, 62, 255), 4f, -85f, 17f, 196f);
        stickPivot.localRotation = Quaternion.Euler(0f, 0f, -35f);
        PistaArt(kid, "BlindfoldedPose", PistaTexture("Hitter"), 12f, -5f, 229f, 235f);
        var potTexture = PistaTexture("Palayok");
        var cue = FiestaFooter(ui, "POT 1 / 3", "GET READY", false);
        var tap = TapArea(ui);
        yield return FiestaReady(ui);
        GestureHint(ui, HintKind.Tap, new Vector2(380f, swingY + 90f));

        int broken = 0, earned = 0;
        for (int p = 0; p < 3; p++)
        {
            // a new pot drops in on its rope
            var arm = MalolosUI.Rect(d, "PotArm"); MalolosUI.PlaceC(arm, 380f, pivotY, 10f, 10f);
            var line = Shape(arm, "Rope", MalolosUI.Rounded, new Color(.95f, .92f, .85f), 5f, 5f + rope * .5f, 6f, rope);
            var pot = PistaArt(arm, "Pot", potTexture, 5f, 5f + rope, 166f, 153f);
            cue.status.SetText("POT {0} / 3", p + 1);
            cue.Show("WAIT FOR THE RING", false);
            for (float a = 0f; a < .35f; a += Time.unscaledDeltaTime)
            {
                float length = Mathf.Lerp(Mathf.Max(0f, rope - 400f), rope, a / .35f);
                MalolosUI.PlaceC(line.rectTransform, 5f, 5f + length * .5f, 6f, length);
                pot.rectTransform.anchoredPosition = new Vector2(5f, -(5f + length));
                TickUi(ui, Time.unscaledDeltaTime);
                yield return null;
            }
            MalolosUI.PlaceC(line.rectTransform, 5f, 5f + rope * .5f, 6f, rope);
            pot.rectTransform.anchoredPosition = new Vector2(5f, -(5f + rope));
            tap.count = 0;
            float t = Random.Range(0f, 2f), left = 5.5f; bool swung = false, hit = false;
            float amp = 52f, speed = PotSpeed[p] * (AgeBand.Index == 0 ? .8f : 1f), window = PotWindow[p] * (AgeBand.Index == 0 ? 1.3f : 1f);
            while (left > 0f && !swung)
            {
                float dt = Time.unscaledDeltaTime; left -= dt; t += dt;
                float ang = amp * Mathf.Sin(t * speed);
                arm.localRotation = Quaternion.Euler(0f, 0f, ang);
                // 7 Dec: blindfolded, he sways and feels around with the stick while he waits
                kid.localRotation = Quaternion.Euler(0f, 0f, 3f * Mathf.Sin(t * 1.7f));
                stickPivot.localRotation = Quaternion.Euler(0f, 0f, -35f + 5f * Mathf.Sin(t * 2.3f));
                bool linedUp = Mathf.Abs(ang) < window;
                ring.color = linedUp ? HudGood : Gold;
                cue.Show(linedUp ? "TAP NOW" : "WAIT FOR THE RING", linedUp);
                if (tap.count > 0) { swung = true; hit = linedUp; }
                TickUi(ui, dt); yield return null;
            }
            tap.count = 0;
            cue.Show("SWING!", false);
            // 7 Dec (DON: "not awkward"): wind up (stick back, lean back), then the stick comes down with a lunge
            float stick0 = stickPivot.localEulerAngles.z > 180f ? stickPivot.localEulerAngles.z - 360f : stickPivot.localEulerAngles.z;
            for (float a = 0f; a < .1f; a += Time.unscaledDeltaTime)
            {
                float w = Mathf.SmoothStep(0f, 1f, a / .1f);
                stickPivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(stick0, -72f, w));
                kid.localRotation = Quaternion.Euler(0f, 0f, 7f * w);
                kid.localScale = new Vector3(1f - .04f * w, 1f + .04f * w, 1f);
                TickUi(ui, Time.unscaledDeltaTime);
                yield return null;
            }
            for (float a = 0f; a < .13f; a += Time.unscaledDeltaTime)
            {
                float swing = a / .13f;
                stickPivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-72f, 52f, swing * swing));
                kid.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(7f, -11f, swing));
                kid.localScale = new Vector3(1f + .06f * swing, 1f - .06f * swing, 1f);
                TickUi(ui, Time.unscaledDeltaTime);
                yield return null;
            }
            for (float a = 0f; a < .12f; a += Time.unscaledDeltaTime)
            {   // settle back
                float b = a / .12f;
                kid.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-11f, 0f, b));
                kid.localScale = Vector3.Lerp(new Vector3(1.06f, .94f, 1f), Vector3.one, b);
                TickUi(ui, Time.unscaledDeltaTime);
                yield return null;
            }
            kid.localRotation = Quaternion.identity; kid.localScale = Vector3.one;
            stickPivot.localRotation = Quaternion.Euler(0f, 0f, -35f);
            if (hit)
            {
                broken++; palayokBroken = broken; earned += PotCoins[p];
                Vector2 c = DesignCentre(d, pot.rectTransform);
                // the pot shatters: shards, candies and coins
                for (int s = 0; s < 10; s++)
                {
                    var shard = Shape(d, "Shard", Tri, new Color32(184, 92, 46, 255), c.x, c.y, Random.Range(30f, 60f), Random.Range(30f, 60f), Random.Range(0f, 360f));
                    float a2 = Random.Range(0f, Mathf.PI * 2f), sp = Random.Range(300f, 700f);
                    ui.bits.Add(new Bit { rt = shard.rectTransform, g = shard, v = new Vector2(Mathf.Cos(a2) * sp, Mathf.Sin(a2) * sp + 200f), spin = Random.Range(-500f, 500f), max = 1.3f, grav = -1700f });
                }
                Destroy(pot.gameObject);
                Confetti(ui, c, 30); Coins(ui, c, 8 + p * 4);
                ui.shake = 12f; AudioManager.PlayAccent(1.25f + p * .15f, .65f);
                Pay(PotCoins[p], "palayok");
                yield return FiestaRound(ui, 1.1f, "BASAG!", $"+{PotCoins[p]} coins", HudGood);
            }
            else
            {
                AudioManager.PlayAccent(.7f, .45f);
                var res = FiestaNotice(ui, swung ? "SABLAY!" : "ORAS NA!", swung ? "Wait for TAP NOW" : "The pot got away", Cream, RoundFeedbackY(ui));
                for (float a = 0f; a < .8f; a += Time.unscaledDeltaTime)
                {
                    arm.localRotation = Quaternion.Euler(0f, 0f, arm.localEulerAngles.z + 260f * Time.unscaledDeltaTime);
                    // 7 Dec: a miss leaves him dizzy (a wobble that fades)
                    kid.localRotation = Quaternion.Euler(0f, 0f, 8f * (1f - a / .8f) * Mathf.Sin(a * 22f));
                    TickUi(ui, Time.unscaledDeltaTime); yield return null;
                }
                Destroy(res.gameObject);
            }
            Destroy(arm.gameObject);
            kid.localRotation = Quaternion.identity;
            stickPivot.localRotation = Quaternion.Euler(0f, 0f, -35f);
        }
        Destroy(tap.gameObject); cue.panel.gameObject.SetActive(false);
        if (broken == 3)
        {
            Pay(20, "palayok"); earned += 20;
            Confetti(ui, new Vector2(380f, ui.h * .4f), 60, 1.3f); ui.shake = 14f; RunFun.Fireworks(3);
            AudioManager.PlayAccent(1.6f, .7f);
            yield return FiestaRecap(ui, 2f, "PERFECT!", "3 / 3 pots smashed", earned);
        }
        else
        {
            if (broken == 0) { Pay(3, "palayok"); earned = 3; }
            yield return FiestaRecap(ui, 1.6f, broken == 0 ? "SUBUKAN ULIT!" : "AYOS!", $"{broken} / 3 pots smashed", earned);
        }
    }

    /// <summary>The piece's centre in design coordinates (x from the left, y down from the top).</summary>
    static Vector2 DesignCentre(RectTransform design, RectTransform pot)
    {
        Vector3 local = design.InverseTransformPoint(pot.TransformPoint(pot.rect.center));
        // design pivot is its centre; PlaceC measures from the top-left
        return new Vector2(local.x + design.rect.width * .5f, design.rect.height * .5f - local.y);
    }

    // ============================================================================================ LUKSONG BAKA (in the world)
    // 23 Nov (DON picked it from his Singkaban "Laro ng Lahi" list): rows of crouching kids ("baka") across all three lanes; each row is a bit
    // taller, like the real game where the baka rises after every round. Jump over them: LUKSO! pays more each row; touching one = BUMANGGA!
    // (the kid tips over, no crash). A coin arc over each row in the centre lane shows the jump (RoadSpawner.PistaStep).
    public static readonly float[] BakaRows = { 22f, 42f, 62f, 82f };
    // 29 Nov (DON: "the bent kids are too small, awkward"): kid-sized backs on every row (were .6/.82/1.02/1.22, the first two toddler-sized).
    // The 20 m between rows stays: at Pista speeds (24-32 m/s) one jump flies 15-20 m, closer rows would land you on the next kid.
    public static readonly float[] BakaHeights = { .88f, .98f, 1.08f, 1.2f };
    /// <summary>30 Nov: back heights of the small / medium / tall kid in a row (+3 cm each later row) and their coins.</summary>
    public static readonly float[] BakaSizeHeights = { .8f, .98f, 1.18f };
    public static readonly int[] BakaSizeCoins = { 5, 9, 15 };
    class Baka { public float z, h; public int index, gold; public bool resolved; public Transform[] kids; public float[] hs; public int[] size; }
    static readonly Color Skin = new Color(.88f, .67f, .5f), Hair = new Color(.16f, .11f, .08f), Shorts = new Color(.16f, .24f, .48f);

    void BuildLuksongBaka(Event e)
    {
        var p = e.root.transform;
        BambooPole(p, e.edgeL, 2f, 6f); BambooPole(p, e.edgeR, 2f, 6f);
        BambooBeamX(p, e.edgeL, e.edgeR, 5.4f, 2f);
        Banderitas(p, e.edgeL, e.edgeR, 5.2f, 2.2f, .35f);
        Sign(p, "LUKSONG BAKA!", new Vector3(0f, 7f, 2f), 2.4f);
        for (int i = 0; i < BakaRows.Length; i++)
        {
            // 30 Nov (DON picked 1 + 2): every row is a choice. Each lane has a SMALL / MEDIUM / TALL kid (shuffled): small = easy, few coins;
            // tall = harder timing, big coins. One kid per row is the GOLD BAKA (gold banig, spinning star): double coins, in a different lane
            // each row, so you swipe AND jump. All four gold kids cleared = a Heritage Key.
            var b = new Baka { z = BakaRows[i], h = BakaHeights[i], index = i, kids = new Transform[3], hs = new float[3], size = new int[3] };
            var order = new List<int> { 0, 1, 2 }; for (int q = 2; q > 0; q--) { int j = Random.Range(0, q + 1); (order[q], order[j]) = (order[j], order[q]); }
            int prevGold = i > 0 ? e.bakas[i - 1].gold : -1;
            do b.gold = Random.Range(0, 3); while (b.gold == prevGold);
            for (int l = 0; l < 3; l++)
            {
                b.size[l] = order[l]; b.hs[l] = BakaSizeHeights[order[l]] + i * .03f;
                b.kids[l] = CrouchKid(p, new Vector3(e.lanes[l], 0f, b.z), b.hs[l], l == b.gold ? Gold : Festival[(i * 3 + l) % Festival.Length], i * 3 + l + Random.Range(0, 4));
                if (l == b.gold)
                {   // the gold baka: a glowing spinning star over its back
                    var star = Prim(b.kids[l], PrimitiveType.Cube, new Vector3(0f, b.hs[l] + .75f, 0f), new Vector3(.34f, .34f, .08f), Gold, Quaternion.Euler(0f, 0f, 45f), true);
                    star.gameObject.AddComponent<PickupSpin>().degreesPerSecond = 160f;
                }
            }
            Sign(p, (i + 1).ToString(), new Vector3(e.edgeL + .2f, 1.7f, b.z), .9f);   // the round number at the curb
            // 29 Nov (DON: "luksong baka looks awkward, what's missing"): gold jump chevrons on the road before each kid
            for (int l = 0; l < 3; l++)
                for (int c = 0; c < 2; c++)
                    MeshPart(p, Pennant, new Vector3(e.lanes[l], .03f, b.z - 7.5f + c * .9f), Gold, Quaternion.Euler(90f, 180f, 0f), true).localScale = new Vector3(2.4f, 1.6f, 1f);
            e.bakas.Add(b);
        }
        // kids cheering on both sidewalks along the rows (the other runner outfits playing Cheer)
        RunFun.CrowdAlong(p.position, p.forward, p.right, Mathf.Max(Mathf.Abs(e.edgeL), Mathf.Abs(e.edgeR)) + .6f, BakaRows[0] - 4f, 20f);
    }

    /// <summary>A kid bent forward with a flat back (facing away from the runner); the top of the back is at height h.</summary>
    Transform CrouchKid(Transform parent, Vector3 at, float h, Color shirt, int variant = 0)
    {
        var k = Node(parent, "Baka", at);
        // 29 Nov (DON's 4 Meshy kids, "add it in game"): one of the four, top of the back at h (their back is at 1 m); turned a little for life
        var kidModel = PropModel("EP_BakaKid" + (variant & 3), k, Vector3.zero, Vector3.one * h, Random.Range(-8f, 8f));
        if (kidModel != null)
        {
            // the kid plays on a banig (a woven mat in the row colour with cream and dark stripes) and breathes
            var mat = MeshPart(k, RoundRect(1.5f, 1.9f, .18f, .02f), new Vector3(0f, .015f, -.05f), shirt, Quaternion.Euler(90f, 0f, 0f));
            for (int st = -2; st <= 2; st++)
                MeshPart(k, RoundRect(1.36f, .09f, .04f, .01f), new Vector3(0f, .028f, -.05f + st * .34f), st % 2 == 0 ? Cream : new Color(shirt.r * .6f, shirt.g * .6f, shirt.b * .6f), Quaternion.Euler(90f, 0f, 0f));
            Prim(k, PrimitiveType.Cylinder, new Vector3(0f, .035f, -.05f), new Vector3(.9f * h, .004f, 1.05f * h), new Color(.17f, .17f, .19f));   // its shadow
            kidModel.gameObject.AddComponent<PistaBreathe>();
            return k;
        }
        // 29 Nov polish: the Rounded Style kid (back at 1 m), scaled so the top of its back is at h; its shirt takes the row colour
        if (PropModel("EP_KidCrouch", k, Vector3.zero, Vector3.one * h, 0f, shirt) != null) return k;
        float hip = Mathf.Max(.3f, h - .3f);
        Prim(k, PrimitiveType.Cube, new Vector3(-.17f, hip * .5f, -.15f), new Vector3(.17f, hip, .17f), Shorts);
        Prim(k, PrimitiveType.Cube, new Vector3(.17f, hip * .5f, -.15f), new Vector3(.17f, hip, .17f), Shorts);
        Prim(k, PrimitiveType.Capsule, new Vector3(0f, hip + .05f, .1f), new Vector3(.62f, .4f, .5f), shirt, Quaternion.Euler(90f, 0f, 0f));
        Prim(k, PrimitiveType.Cube, new Vector3(-.27f, hip * .6f, .42f), new Vector3(.11f, hip * .75f, .11f), Skin);
        Prim(k, PrimitiveType.Cube, new Vector3(.27f, hip * .6f, .42f), new Vector3(.11f, hip * .75f, .11f), Skin);
        Prim(k, PrimitiveType.Sphere, new Vector3(0f, hip - .02f, .62f), Vector3.one * .34f, Skin);
        Prim(k, PrimitiveType.Sphere, new Vector3(0f, hip + .06f, .66f), new Vector3(.36f, .22f, .36f), Hair);
        return k;
    }

    void TickBaka(float z, float x, float y)
    {
        if (!ev.announced && z > -60f) { ev.announced = true; RunFx.Shout("LUKSONG BAKA!", Gold); RunFx.Say("Tall kid = more coins. GOLD = x2!", Cream); AudioManager.PlayAccent(1.2f, .5f); }
        foreach (var b in ev.bakas)
        {
            if (b.resolved || z < b.z - .3f) continue;
            b.resolved = true;
            int lane = 0; float best = 99f;
            for (int l = 0; l < 3; l++) { float dx = Mathf.Abs(x - ev.lanes[l]); if (dx < best) { best = dx; lane = l; } }
            var kid = b.kids[lane]; float kh = b.hs != null ? b.hs[lane] : b.h; bool gold = lane == b.gold;
            if (y > kh - .15f)
            {
                ev.lukso++;
                int coins = (b.size != null ? BakaSizeCoins[b.size[lane]] : 6 + 3 * b.index) * (gold ? 2 : 1);
                if (gold) ev.goldBaka++;
                Vector3 at = kid != null ? kid.position + Vector3.up * (kh + .6f) : player.transform.position;
                GameManager.Instance?.AddCoinPickup(coins, 0); RunFx.Coin(at, coins);
                RunFx.Burst(at, gold ? Gold : Festival[b.index * 2 % Festival.Length], gold ? 40 : 22);
                RunFx.Say(gold ? "GOLD BAKA! +" + coins : (b.size != null && b.size[lane] == 2 ? "ANG TAAS! +" : "LUKSO! +") + coins, Gold);
                Lakas.Add(.2f, "luksong baka"); AudioManager.PlayAccent(1.2f + b.index * .1f, .5f);
                if (kid != null) StartCoroutine(Squash(kid));
            }
            else
            {
                ev.bangga++;
                RunFx.Say("BUMANGGA!", new Color(1f, .55f, .45f)); RunFx.FlashScreen(new Color(1f, .45f, .4f), .1f);
                AudioManager.PlayAccent(.6f, .45f); RunFeedback.FovPunch(3f);
                if (kid != null) StartCoroutine(TipOver(kid, x > ev.lanes[lane] ? -1f : 1f));
            }
        }
        float end = BakaRows[BakaRows.Length - 1] + 4f;
        if (!ev.finished && z > end)
        {
            ev.finished = true;
            if (ev.goldBaka == BakaRows.Length && GameManager.Instance != null && GameManager.Instance.AddHeritageRelic()) RunFx.Shout("4 GOLD BAKA! +1 KEY", Gold);
            if (ev.lukso == BakaRows.Length) { GameManager.Instance?.AddCoinPickup(30, 0); RunFx.Shout("BAKA MASTER! +30", Gold); RunFun.Fireworks(4); RunFun.Crowd(); AudioManager.PlayAccent(1.7f, .7f); }
            else RunFx.Say(ev.lukso == 0 ? "Sayang! TALON over the baka!" : ev.lukso + "/" + BakaRows.Length + " LUKSO!", Cream);
        }
    }

    static IEnumerator Squash(Transform t)
    {
        Vector3 s0 = t.localScale;
        for (float a = 0f; a < .3f && t != null; a += Time.deltaTime) { float k = Mathf.Sin(a / .3f * Mathf.PI); t.localScale = new Vector3(s0.x * (1f + .15f * k), s0.y * (1f - .2f * k), s0.z); yield return null; }
        if (t != null) t.localScale = s0;
    }

    static IEnumerator TipOver(Transform t, float side)
    {
        Quaternion r0 = t.localRotation;
        for (float a = 0f; a < .35f && t != null; a += Time.deltaTime) { t.localRotation = r0 * Quaternion.Euler(0f, 0f, side * 75f * Mathf.SmoothStep(0f, 1f, a / .35f)); yield return null; }
    }

    // ============================================================================================ SIPA (world cue + screen game)
    // 23 Nov (DON picked it): a giant sipa hangs over the road; the run pauses and a screen game opens: the sipa falls, TAP when it drops into
    // the gold ring (it turns green) to kick it back up. Each kick is a little faster. 12 s; 2 coins a kick, +10 at 8 kicks, +20 at 11.
    void BuildSipaWorld(Event e)
    {
        var p = e.root.transform;
        BambooPole(p, e.edgeL + .4f, 0f, 6.4f); BambooPole(p, e.edgeR - .4f, 0f, 6.4f);
        BambooBeamX(p, e.edgeL + .4f, e.edgeR - .4f, 6f, 0f);
        Banderitas(p, e.edgeL + .4f, e.edgeR - .4f, 5.8f, .3f, .45f);
        var sipa = Node(p, "GiantSipa", new Vector3(0f, 6f, 0f));
        Prim(sipa, PrimitiveType.Cube, new Vector3(0f, -.6f, 0f), new Vector3(.03f, 1.2f, .03f), new Color(.85f, .8f, .7f));
        if (Meshy != null && Meshy.sipa != null) { Model(Meshy.sipa, sipa, new Vector3(0f, -4.6f, 0f), 3.6f); sipa.gameObject.AddComponent<PistaSway>().amount = 9f; Sign(p, "SIPA!", new Vector3(0f, 7.4f, -.2f), 2.4f); return; }   // 23 Nov: DON's Meshy sipa
        Prim(sipa, PrimitiveType.Cylinder, new Vector3(0f, -1.6f, 0f), new Vector3(.9f, .14f, .9f), Gold, null, true);
        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f;
            Prim(sipa, PrimitiveType.Cube, Quaternion.Euler(0f, a, 0f) * new Vector3(.2f, -1.1f, 0f), new Vector3(.12f, 1f, .03f), Festival[i % Festival.Length], Quaternion.Euler(0f, a, -18f), true);
        }
        sipa.gameObject.AddComponent<PistaSway>().amount = 9f;
        Sign(p, "SIPA!", new Vector3(0f, 7.4f, -.2f), 2.4f);
    }

    // 29 Nov 2026 (DON: "instead of tap, the gyro tilt the phone ... new mechanics"; "use the in-game selected skin as a 2D model"):
    // TILT the phone (the accelerometer; Editor: arrow keys / A-D or drag) to move YOUR runner left and right under the falling sipa. When it
    // comes down to your foot and you are under it, you kick it back up automatically; every kick flies a bit higher and drifts more to the
    // side, so you keep chasing it. On the ground = "Nahulog!" and it drops again. The runner is a 2D picture of the equipped outfit
    // in its illustrated Sipa-ready pose. 15 s; 2 coins a kick, +10 at SipaGood kicks, +20 at SipaGreat.
    public const float SipaSeconds = 15f;
    public const int SipaGood = 7, SipaGreat = 11;
    const float SipaMinX = 90f, SipaMaxX = 670f;

    IEnumerator SipaGame(Ui ui)
    {
        var d = ui.design; float h = ui.h;
        // 1 Dec: Sipa uses the shared screen-game HUD (header, timer, action bar, recap) like the other games
        FiestaHeader(ui, "SIPA", Application.isMobilePlatform ? "Tilt your phone to stay under the sipa." : "Tilt (or arrows / drag) to stay under the sipa.");
        var fill = FiestaTimer(ui, out var secs);
        float groundY = h - 250f, kickY = groundY - 150f;
        // the ground: a chalk circle on the plaza
        var spot = Shape(d, "Spot", Circle, new Color(1f, .97f, .85f, .35f), 380f, groundY + 10f, 620f, 70f);
        float px = 380f, pv = 0f;
        var me = MalolosUI.Rect(d, "Me");
        MalolosUI.PlaceC(me, px, groundY - 150f, 300f, 300f);
        var skinId = SkinShop.GetEquippedId();
        var portrait = string.IsNullOrEmpty(skinId) ? null : Resources.Load<Texture2D>("SipaArt/" + skinId);
        if (portrait == null) portrait = Resources.Load<Texture2D>("SipaArt/Skin_Student");
        var runner = MalolosUI.Rect(me, "SipaReady");
        const float height = 295f;
        MalolosUI.PlaceC(runner, 150f, 300f - height * .5f, portrait != null ? height * portrait.width / portrait.height : height * .55f, height);
        var picture = runner.gameObject.AddComponent<RawImage>();
        picture.texture = portrait;
        picture.raycastTarget = false;
        var shadow = Shape(d, "MeShadow", Circle, new Color(0f, 0f, 0f, .25f), px, groundY + 8f, 160f, 30f);
        shadow.transform.SetSiblingIndex(me.GetSiblingIndex());
        // the sipa: a gold washer with festival streamers
        var sipa = MalolosUI.Rect(d, "Sipa"); MalolosUI.PlaceC(sipa, 380f, 420f, 10f, 10f);
        for (int i = 0; i < 5; i++) { var st = Shape(sipa, "Streamer", MalolosUI.Rounded, Festival[i % Festival.Length], 5f + (i - 2) * 12f, -40f, 12f, 80f, (i - 2) * 14f); st.gameObject.AddComponent<PistaSwayUi>().phase = i; }
        Shape(sipa, "Washer", Circle, Gold, 5f, 5f, 60f, 34f);
        Shape(sipa, "Hole", Circle, new Color(.55f, .4f, .1f), 5f, 5f, 18f, 12f);
        var marker = Shape(d, "Marker", Circle, new Color(1f, .85f, .3f, .5f), 380f, groundY + 8f, 70f, 18f);   // where the sipa will land
        var cue = FiestaFooter(ui, "KICKS 0", "GET READY", false);
        yield return FiestaReady(ui);
        GestureHint(ui, HintKind.Tilt, new Vector2(380f, h * .5f));
        cue.Show("KEEP IT UP");
        float total = SipaSeconds, left = total, sx = 380f, sy = 420f, vx = Random.Range(-120f, 120f), vy = 0f, g = 2100f, kickT = 0f, dropPause = 0f;
        float reach = AgeBand.Index == 0 ? 120f : 95f;   // how close (design units) your foot must be; wider for the youngest band
        int kicks = 0; bool dragging = false;
        while (left > 0f)
        {
            float dt = Time.unscaledDeltaTime; left -= dt;
            // ---- move: tilt first, then keys, then a finger / mouse drag
            float input = Mathf.Clamp(Input.acceleration.x * 2.2f, -1f, 1f);
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) input = -1f;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) input = 1f;
            bool touching = Input.touchCount > 0 || Input.GetMouseButton(0);
            if (touching && Mathf.Abs(Input.acceleration.x) < .05f)
            {   // no tilt sensor (Editor, some tablets): follow the finger
                Vector2 sp = Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(d, sp, ui.canvas.GetComponentInParent<Canvas>()?.worldCamera, out var lp))
                { float tx = lp.x - d.rect.xMin; input = Mathf.Clamp((tx - px) / 120f, -1f, 1f); dragging = true; }
            }
            if (!float.IsNaN(DebugSipaSteer)) input = DebugSipaSteer;   // tests
            pv = Mathf.Lerp(pv, input * 900f, dt * 10f);
            px = Mathf.Clamp(px + pv * dt, SipaMinX, SipaMaxX);
            // ---- the sipa
            if (dropPause > 0f)
            {
                dropPause -= dt;
                if (dropPause <= 0f) { sx = Random.Range(200f, 560f); sy = 420f; vx = Random.Range(-120f, 120f); vy = 0f; cue.Show("KEEP IT UP"); }
            }
            else
            {
                vy += g * dt; sy += vy * dt; sx += vx * dt;
                if (sx < SipaMinX - 30f) { sx = SipaMinX - 30f; vx = Mathf.Abs(vx); }
                if (sx > SipaMaxX + 30f) { sx = SipaMaxX + 30f; vx = -Mathf.Abs(vx); }
                if (vy > 0f && sy >= kickY && sy < kickY + 60f && Mathf.Abs(sx - px) < reach)
                {   // a kick
                    kicks++; kickT = .22f;
                    vy = -(1150f + Mathf.Min(kicks, 15) * 18f);
                    float drift = 160f + Mathf.Min(kicks, 15) * 22f;   // more sideways each kick: keep moving
                    vx = (Random.value < .5f ? -1f : 1f) * Random.Range(drift * .5f, drift);
                    if (sx + vx * 1.1f < SipaMinX || sx + vx * 1.1f > SipaMaxX) vx = -vx;   // never kick it out of reach
                    cue.status.text = "KICKS " + kicks; cue.status.rectTransform.localScale = Vector3.one * 1.25f;
                    Confetti(ui, new Vector2(sx, sy), kicks % 5 == 0 ? 26 : 6, kicks % 5 == 0 ? 1f : .5f);
                    AudioManager.PlayAccent(1f + Mathf.Min(kicks, 20) * .03f, .35f);
                    if (kicks == 3 || kicks == SipaGood || kicks == SipaGreat) { ui.shake = 6f; cue.Show(kicks >= SipaGreat ? "ASTIG!" : kicks >= SipaGood ? "GALING!" : "NICE! KEEP IT UP"); }
                }
                if (sy > groundY) { dropPause = .7f; cue.Show("NAHULOG! AGAIN", false); AudioManager.PlayAccent(.7f, .4f); ui.shake = 6f; }
            }
            // ---- draw
            kickT = Mathf.MoveTowards(kickT, 0f, dt);
            float k = Mathf.Sin(Mathf.Clamp01(kickT / .22f) * Mathf.PI);
            // 7 Dec (DON: "not awkward"): a running bounce while moving, a bigger kick hop that tilts toward the sipa, lean into the run
            float run01 = Mathf.Clamp01(Mathf.Abs(pv) / 700f), stepBob = run01 * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 15f)) * 12f;
            me.anchoredPosition = new Vector2(px, -(groundY - 150f) + k * 42f + stepBob);
            me.localScale = new Vector3(1f + k * .07f - run01 * .02f, 1f - k * .05f + run01 * .02f + .015f * Mathf.Sin(Time.unscaledTime * 9f), 1f);
            me.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(-pv * .018f, -10f, 10f) + k * 12f * Mathf.Sign(sx - px));
            shadow.rectTransform.anchoredPosition = new Vector2(px, -(groundY + 8f));
            cue.status.rectTransform.localScale = Vector3.Lerp(cue.status.rectTransform.localScale, Vector3.one, dt * 8f);
            sipa.anchoredPosition = new Vector2(sx, -sy);
            sipa.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(vx * .05f, -30f, 30f));
            marker.enabled = dropPause <= 0f && vy > 0f;
            marker.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(sx + vx * Mathf.Max(0f, (kickY - sy) / Mathf.Max(200f, vy)), SipaMinX - 30f, SipaMaxX + 30f), -(groundY + 8f));
            DebugSipaPlayerX = px; DebugSipaX = sx; DebugSipaKicks = kicks;
            FillMeter(fill, left / total); secs.text = Mathf.CeilToInt(Mathf.Max(0f, left)).ToString();
            TickUi(ui, dt);
            yield return null;
        }
        DebugSipaPlayerX = DebugSipaX = -1f;
        int coins = Mathf.Max(2, kicks * 2 + (kicks >= SipaGreat ? 20 : kicks >= SipaGood ? 10 : 0));
        Pay(coins, "sipa");
        if (kicks >= SipaGood) { Confetti(ui, new Vector2(380f, h * .4f), 50, 1.2f); ui.shake = 12f; RunFun.Fireworks(3); AudioManager.PlayAccent(1.6f, .7f); }
        else AudioManager.PlayAccent(kicks > 0 ? 1.2f : .75f, .5f);
        yield return FiestaRecap(ui, 2f, kicks >= SipaGreat ? "ASTIG!" : kicks >= SipaGood ? "GALING!" : kicks > 0 ? "AYOS!" : "SUBUKAN ULIT!", kicks + (kicks == 1 ? " kick in a row" : " kicks"), coins);
    }

    /// <summary>Tests: where the player and the sipa are in the Sipa game (x of each), or -1 when no Sipa game runs.</summary>
    public static float DebugSipaPlayerX = -1f, DebugSipaX = -1f, DebugSipaSteer = float.NaN; public static int DebugSipaKicks;

    // ============================================================================================ TUMBANG PRESO (world cue + screen game)
    // 23 Nov (DON: "build tumbang preso too", from his Singkaban Laro ng Lahi list): a tin can (lata) on a chalk circle beside the road with a
    // guard. The run pauses: an arrow swings from the thrower's hand - TAP when it points at the lata to throw the tsinelas. TUMBA! = the can
    // flies; then TAP FAST to grab the tsinelas back before the guard resets the can (NAKUHA!) or you are tagged (TAYA!, no bonus). 3 throws,
    // each arrow faster. Hits 10/12/15, a grab +5 each, a perfect game +20.
    static readonly float[] PresoSwing = { 1.9f, 2.5f, 3.1f }, PresoWindow = { 9f, 7.5f, 6f };
    /// <summary>Tests: the next Tumbang Preso throw as a design-unit swipe vector (up = +y).</summary>
    public static Vector2? DebugPresoFlick;
    static readonly int[] PresoCoins = { 10, 12, 15 };
    public const int PresoGrabCoins = 5, PresoPerfect = 20;

    void BuildPresoWorld(Event e)
    {
        var p = e.root.transform;
        BambooPole(p, e.edgeL + .4f, 0f, 6.4f); BambooPole(p, e.edgeR - .4f, 0f, 6.4f);
        BambooBeamX(p, e.edgeL + .4f, e.edgeR - .4f, 6f, 0f);
        Banderitas(p, e.edgeL + .4f, e.edgeR - .4f, 5.8f, .3f, .45f);
        Sign(p, "TUMBANG PRESO!", new Vector3(0f, 7.3f, -.2f), 2.3f);
        // the chalk circle and a giant lata + tsinelas on the sidewalk side
        float x = e.edgeR - 1.2f;
        Prim(p, PrimitiveType.Cylinder, new Vector3(x, .02f, 4f), new Vector3(2.4f, .01f, 2.4f), new Color(.97f, .97f, .95f), null, true);
        Prim(p, PrimitiveType.Cylinder, new Vector3(x, .03f, 4f), new Vector3(2.1f, .01f, 2.1f), new Color(.35f, .35f, .38f));
        // The roadside lata uses plain tin, like the can in the overlay.
        if (PropModel("EP_Lata", p, new Vector3(x, .03f, 4f), Vector3.one) == null)
        {
            Prim(p, PrimitiveType.Cylinder, new Vector3(x, .7f, 4f), new Vector3(.8f, .68f, .8f), new Color(.78f, .8f, .84f));
            foreach (float rimY in new[] { .07f, 1.33f })
                Prim(p, PrimitiveType.Cylinder, new Vector3(x, rimY, 4f), new Vector3(.84f, .035f, .84f), new Color(.63f, .66f, .70f));
        }
        if (PropModel("EP_Tsinelas", p, new Vector3(x - 1.6f, .02f, 2.2f), Vector3.one, 25f) == null)
            Prim(p, PrimitiveType.Cube, new Vector3(x - 1.6f, .06f, 2.2f), new Vector3(.5f, .08f, 1.1f), new Color(.2f, .45f, .9f), Quaternion.Euler(0f, 25f, 0f));
    }

    IEnumerator PresoGame(Ui ui)
    {
        var d = ui.design; float h = ui.h;
        FiestaHeader(ui, "TUMBANG PRESO", "Swipe up at the can. Watch out for the taya.");
        float canX = 380f, canY = Mathf.Max(560f, h * .42f), handX = 380f, handY = h - 360f;
        Shape(d, "ChalkRing", RingSprite, new Color(1f, .98f, .90f, .9f), canX, canY + 50f, 223f, 74f);
        Shape(d, "CanShadow", Circle, new Color(.20f, .13f, .10f, .24f), canX, canY + 48f, 79f, 19f);
        var can = MalolosUI.Rect(d, "Can"); MalolosUI.PlaceC(can, canX, canY, 10f, 10f);
        PistaArt(can, "TinLata", PistaTexture("Lata"), 5f, 5f, 80f, 100f);
        var guard = MalolosUI.Rect(d, "Guard"); MalolosUI.PlaceC(guard, canX + 170f, canY + 135f, 10f, 10f);
        Shape(guard, "GuardShadow", Circle, new Color(.18f, .11f, .13f, .24f), 5f, 84f, 126f, 25f);
        var guardArt = PistaArt(guard, "TayaPose", PistaTexture("Guard"), 5f, 5f, 181f, 170f).rectTransform;
        Vector2 guardArtHome = guardArt.anchoredPosition;
        float guardFace = 1f;
        // 7 Dec (DON: "not awkward"): the taya steps as he patrols (a bounce and a waddle) and turns to face where he walks
        void GuardStep(float speedSign, float walk)
        {
            if (Mathf.Abs(speedSign) > .15f) guardFace = Mathf.MoveTowards(guardFace, Mathf.Sign(speedSign), Time.unscaledDeltaTime * 8f);
            float ph = Time.unscaledTime * 13f;
            guardArt.anchoredPosition = guardArtHome + new Vector2(0f, Mathf.Abs(Mathf.Sin(ph)) * 9f * walk);
            guardArt.localRotation = Quaternion.Euler(0f, 0f, 5f * Mathf.Sin(ph) * walk);
            guardArt.localScale = new Vector3(Mathf.Approximately(guardFace, 0f) ? .05f : guardFace, 1f, 1f);
        }
        var kid = MalolosUI.Rect(d, "Thrower"); MalolosUI.PlaceC(kid, handX, h - 250f, 10f, 10f);
        Shape(kid, "ThrowerShadow", Circle, new Color(.18f, .11f, .13f, .23f), -60f, 95f, 170f, 33f);
        var thrower = PistaArt(kid, "FlickPose", PistaTexture("Thrower"), -64f, -24f, 240f, 235f).rectTransform;
        Vector2 kidHome = kid.anchoredPosition;
        var arrow = MalolosUI.Rect(d, "Arrow"); MalolosUI.PlaceC(arrow, handX, handY, 10f, 10f);
        float reach = handY - canY - 40f;
        const float tipLength = 68f;
        var shaftEdge = Shape(arrow, "ShaftOutline", MalolosUI.Rounded, MalolosUI.Ink, 5f, 5f, 22f, reach).rectTransform;
        var shaft = Shape(arrow, "Shaft", MalolosUI.Rounded, Color.white, 5f, 5f, 12f, reach).rectTransform;
        var tip = MalolosUI.Rect(arrow, "AimPointer"); MalolosUI.PlaceC(tip, 5f, 5f, 10f, 10f);
        SoftArrow(tip, "AimArrow", 5f, 5f, tipLength, 0f);
        var slipper = PistaArt(d, "Tsinelas", PistaTexture("Tsinelas"), handX, handY, 47f, 81f);
        arrow.gameObject.SetActive(false);
        var cue = FiestaFooter(ui, "THROW 1 / 3", "GET READY", false);
        var tap = TapArea(ui);
        yield return FiestaReady(ui);
        GestureHint(ui, HintKind.SwipeUp, new Vector2(handX + 150f, handY + 30f));
        int hits = 0, grabs = 0, earned = 0;
        // 1 Dec (DON: "make the mini game mechanics unique"): a FLICK throw instead of a timing tap (Palayok already is one). Swipe up from
        // anywhere: the swipe's direction aims, its length is the strength (too short falls short, too long flies over). The taya now
        // patrols in front of the lata, faster every round; a tsinelas that meets him is caught ("SALO!").
        Vector2 canPos = new Vector2(canX, -canY), from = new Vector2(handX, -handY), handOff = from - kidHome;
        float fullReach = (canPos - from).magnitude, guardY = -(canY + 135f);
        var cvCam = ui.canvas.GetComponentInParent<Canvas>().rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : ui.canvas.GetComponentInParent<Canvas>().rootCanvas.worldCamera;
        for (int r = 0; r < 3; r++)
        {
            cue.status.SetText("THROW {0} / 3", r + 1);
            cue.Show("SWIPE UP");
            can.anchoredPosition = canPos; can.localRotation = Quaternion.identity; can.gameObject.SetActive(true);
            kid.anchoredPosition = kidHome; kid.localRotation = Quaternion.identity;
            slipper.rectTransform.anchoredPosition = from; slipper.rectTransform.localRotation = Quaternion.identity;
            arrow.gameObject.SetActive(false);
            tap.count = 0;
            float t = Random.Range(0f, 6f), left = 7f, patrol = (1.1f + r * .45f) * (AgeBand.Index == 0 ? .75f : 1f);
            bool thrown = false, dragging = false; Vector2 dragFrom = Vector2.zero, flick = Vector2.zero;
            Vector2 GuardAt(float tt) => new Vector2(canX + 165f * Mathf.Sin(tt * patrol), guardY);
            while (left > 0f && !thrown)
            {
                float dt = Time.unscaledDeltaTime; left -= dt; t += dt;
                guard.anchoredPosition = GuardAt(t);
                GuardStep(Mathf.Cos(t * patrol), Mathf.Clamp01(Mathf.Abs(Mathf.Cos(t * patrol)) * 1.5f));
                // pointer in design units
                bool down = false, up = false; Vector2 screen = Vector2.zero;
                if (Input.touchCount > 0) { var tc = Input.GetTouch(0); screen = tc.position; down = tc.phase == TouchPhase.Began; up = tc.phase == TouchPhase.Ended || tc.phase == TouchPhase.Canceled; }
                else { screen = Input.mousePosition; down = Input.GetMouseButtonDown(0); up = Input.GetMouseButtonUp(0); }
                RectTransformUtility.ScreenPointToLocalPointInRectangle(d, screen, cvCam, out var local);
                if (down) { dragging = true; dragFrom = local; }
                if (dragging)
                {   // the guide arrow shows the throw while the finger is down
                    var v = local - dragFrom;
                    if (v.y > 20f)
                    {
                        arrow.gameObject.SetActive(true);
                        float ang = Mathf.Atan2(-v.x, v.y) * Mathf.Rad2Deg, aimPower = Mathf.Clamp(v.magnitude / 380f, .25f, 1.4f);
                        arrow.localRotation = Quaternion.Euler(0f, 0f, ang);
                        float length = Mathf.Max(tipLength, reach * aimPower), stem = length - tipLength * .60f;
                        MalolosUI.PlaceC(shaftEdge, 5f, 5f - stem * .5f, 22f, stem + 6f);
                        MalolosUI.PlaceC(shaft, 5f, 5f - stem * .5f, 12f, stem);
                        tip.anchoredPosition = new Vector2(5f, length - tipLength * .5f - 5f);
                        bool ready = aimPower >= .85f && aimPower <= 1.15f;
                        thrower.localRotation = Quaternion.Euler(0f, 0f, -9f * Mathf.Clamp01(aimPower));   // 7 Dec: winds up as you pull back
                        cue.Show(ready ? "RELEASE TO THROW" : (aimPower > 1.15f ? "SWIPE TOO LONG" : "SWIPE FARTHER"), ready);
                    }
                    else
                    {
                        arrow.gameObject.SetActive(false);
                        cue.Show("SWIPE UP");
                    }
                    if (up) { dragging = false; if (v.y > 30f) { flick = v; thrown = true; } arrow.gameObject.SetActive(false); if (!thrown) thrower.localRotation = Quaternion.identity; }
                    if (up && !thrown) cue.Show("SWIPE UP");
                }
                if (DebugPresoFlick.HasValue) { flick = DebugPresoFlick.Value; thrown = true; DebugPresoFlick = null; }
                TickUi(ui, dt); yield return null;
            }
            tap.count = 0; arrow.gameObject.SetActive(false);
            if (!thrown)
            {
                cue.Show("TIME'S UP", false);
                AudioManager.PlayAccent(.7f, .45f);
                yield return FiestaRound(ui, .9f, "ORAS NA!", "Swipe up to throw", Cream);
                continue;
            }
            cue.Show("TSINELAS AWAY", false);
            // the tsinelas flies along the flick: direction from the swipe, distance from its length
            Vector2 dir = flick.normalized; float power = Mathf.Clamp(flick.magnitude / 380f, .25f, 1.4f);
            Vector2 to = from + dir * fullReach * power;
            bool caught = false; Vector2 at = from;
            for (float a = 0f; a < .38f; a += Time.unscaledDeltaTime)
            {
                float k = a / .38f; t += Time.unscaledDeltaTime;
                thrower.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-9f, 0f, Mathf.Clamp01(k * 4f)) + 16f * Mathf.Sin(k * Mathf.PI));
                guard.anchoredPosition = GuardAt(t);
                GuardStep(Mathf.Cos(t * patrol), Mathf.Clamp01(Mathf.Abs(Mathf.Cos(t * patrol)) * 1.5f));
                at = Vector2.Lerp(from, to, k);
                slipper.rectTransform.anchoredPosition = at + Vector2.up * (90f * 4f * k * (1f - k));
                slipper.rectTransform.localRotation = Quaternion.Euler(0f, 0f, k * 720f);
                if (Vector2.Distance(at, guard.anchoredPosition) < 62f) { caught = true; break; }
                TickUi(ui, Time.unscaledDeltaTime); yield return null;
            }
            thrower.localRotation = Quaternion.identity;
            if (caught)
            {
                AudioManager.PlayAccent(.75f, .5f); ui.shake = 5f;
                yield return FiestaRound(ui, 1f, "SALO!", "The taya caught your slipper", Cream);
                continue;
            }
            bool hit = Vector2.Distance(to, canPos) < 78f;
            if (!hit)
            {
                AudioManager.PlayAccent(.7f, .45f);
                string title = power < .85f ? "KULANG!" : power > 1.15f ? "SOBRA!" : "SABLAY!";
                string tipText = power < .85f ? "Try a longer swipe" : power > 1.15f ? "Try a shorter swipe" : "Aim your swipe at the can";
                yield return FiestaRound(ui, .9f, title, tipText, Cream);
                continue;
            }
            Vector2 guardHome = guard.anchoredPosition;
            // TUMBA! the can flies off its circle
            hits++;
            Pay(PresoCoins[r], "tumbang preso"); earned += PresoCoins[r];
            ui.shake = 10f; AudioManager.PlayAccent(1.3f + r * .1f, .65f);
            Confetti(ui, new Vector2(canX, canY), 24); Coins(ui, new Vector2(canX, canY), 6 + r * 2);
            var res = FiestaNotice(ui, "TUMBA!", $"+{PresoCoins[r]} coins", HudGood, RoundFeedbackY(ui));
            Vector2 cv = new Vector2(Random.Range(-260f, 260f), 900f); Vector2 cp = can.anchoredPosition;
            for (float a = 0f; a < .7f; a += Time.unscaledDeltaTime)
            {
                float dt = Time.unscaledDeltaTime; cv.y -= 2600f * dt; cp += cv * dt;
                can.anchoredPosition = cp; can.localRotation = Quaternion.Euler(0f, 0f, a * 900f);
                TickUi(ui, dt); yield return null;
            }
            Destroy(res.gameObject);
            // the grab: tap fast while the guard runs to put the can back
            int need = AgeBand.Index == 0 ? 5 : 7, got = 0;
            cue.status.SetText("0 / {0} TAPS", need);
            cue.Show("TAP TO GRAB");
            float race = 1.7f; tap.count = 0;
            for (float a = 0f; a < race && got < need; a += Time.unscaledDeltaTime)
            {
                if (tap.count > 0)
                {
                    got += tap.count;
                    cue.status.SetText("{0} / {1} TAPS", Mathf.Min(got, need), need);
                    tap.count = 0;
                }
                var guardTo = new Vector2(canX + 40f, -canY);
                guard.anchoredPosition = Vector2.Lerp(guardHome, guardTo, a / race);
                GuardStep(guardTo.x - guardHome.x, 1f);
                // 7 Dec (DON: "not awkward"): each tap is a running step - the kid runs out to the slipper (it no longer slides back
                // by itself), bobbing and leaning forward; on the last tap he picks it up
                float prog = Mathf.Clamp01(got / (float)need);
                kid.anchoredPosition = Vector2.Lerp(kidHome, to - handOff, prog) + new Vector2(0f, prog > 0f && prog < 1f ? Mathf.Abs(Mathf.Sin(Time.unscaledTime * 16f)) * 10f : 0f);
                kid.localRotation = Quaternion.Euler(0f, 0f, prog > 0f && prog < 1f ? -6f + 3f * Mathf.Sin(Time.unscaledTime * 16f) : 0f);
                slipper.rectTransform.anchoredPosition = prog >= 1f ? kid.anchoredPosition + handOff : to;
                TickUi(ui, Time.unscaledDeltaTime); yield return null;
            }
            {   // run back home (with the slipper if he got it)
                bool carry = got >= need;
                if (carry)
                {   // bug fix 7 Dec: the loop ends on the winning tap, so finish the last step to the slipper before picking it up
                    Vector2 last = kid.anchoredPosition, pick = to - handOff;
                    for (float a = 0f; a < .08f; a += Time.unscaledDeltaTime)
                    {
                        kid.anchoredPosition = Vector2.Lerp(last, pick, a / .08f);
                        TickUi(ui, Time.unscaledDeltaTime); yield return null;
                    }
                    kid.anchoredPosition = pick;
                }
                Vector2 kidFrom = kid.anchoredPosition;
                for (float a = 0f; a < .35f; a += Time.unscaledDeltaTime)
                {
                    float b = Mathf.SmoothStep(0f, 1f, a / .35f);
                    kid.anchoredPosition = Vector2.Lerp(kidFrom, kidHome, b) + new Vector2(0f, Mathf.Abs(Mathf.Sin(a * 30f)) * 8f * (1f - b));
                    kid.localRotation = Quaternion.Euler(0f, 0f, 4f * (1f - b));
                    if (carry) slipper.rectTransform.anchoredPosition = kid.anchoredPosition + handOff;
                    TickUi(ui, Time.unscaledDeltaTime); yield return null;
                }
                kid.anchoredPosition = kidHome; kid.localRotation = Quaternion.identity;
            }
            cue.Show("THROW COMPLETE", false);
            if (got >= need)
            {
                grabs++; Pay(PresoGrabCoins, "tumbang preso"); earned += PresoGrabCoins;
                AudioManager.PlayAccent(1.5f, .55f); Confetti(ui, new Vector2(handX, handY), 18, .7f);
                yield return FiestaRound(ui, .9f, "NAKUHA!", $"+{PresoGrabCoins} coins", HudGood);
            }
            else
            {
                AudioManager.PlayAccent(.65f, .5f); ui.shake = 6f;
                yield return FiestaRound(ui, .9f, "TAYA!", "The taya got there first", Cream);
            }
        }
        Destroy(tap.gameObject); cue.panel.gameObject.SetActive(false);
        if (hits == 3 && grabs == 3)
        {
            Pay(PresoPerfect, "tumbang preso"); earned += PresoPerfect;
            Confetti(ui, new Vector2(380f, h * .4f), 60, 1.3f); ui.shake = 14f; RunFun.Fireworks(3); AudioManager.PlayAccent(1.6f, .7f);
            yield return FiestaRecap(ui, 2f, "PERFECT!", "3 cans knocked down and 3 slippers grabbed", earned);
        }
        else
        {
            if (hits == 0) { Pay(3, "tumbang preso"); earned = 3; }
            yield return FiestaRecap(ui, 1.7f, hits == 0 ? "SUBUKAN ULIT!" : "AYOS!", $"{hits} / 3 cans knocked over  ·  {grabs} grabs", earned);
        }
    }


    // ============================================================================================ KALESA RIDE (screen game, 1 Dec)
    // DON: "make the mini games mechanics unique and better so it gives another room of breather than just running" - he picked a Kalesa
    // Ride: no obstacles, no fail. The runner rides a kalesa through the old town; horseshoes slide to the ring and a tap on each beat
    // keeps the horse's clip-clop (SAKTO / AYOS). Sights roll by (Casa Real, bahay na bato) and one short sourced fact shows mid-ride.
    // Started by ThemedEvents (the Kalesa event on the Casa Real / old outer road stretch); its Heritage Keys come from the beats.
    System.Action<int, int> rideDone; int rideHits, rideBeats;
    public static float? DebugRideAccuracy;   // tests: 0..1 = the share of beats auto-tapped on time

    /// <summary>Opens the Kalesa Ride screen; 'done' gets (beats kept, beats) after it closes. Returns false when a screen cannot open now.</summary>
    public bool StartKalesaRide(System.Action<int, int> done)
    {
        if (overlayOpen) return false;
        var gm = GameManager.Instance; if (gm == null || gm.IsPaused || gm.IsGameOver) return false;
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (player == null) return false;
        rideDone = done; rideHits = 0; rideBeats = 0;
        StartCoroutine(Overlay(PistaKind.KalesaRide));
        return true;
    }

    static readonly (string fact, string src)[] RideFacts =
    {
        ("Casa Real housed the printing press of the First Philippine Republic: Kalayaan and La Independencia.", "Source: Executive Order No. 173, 4 Oct 1965"),
        ("Casa Real was torn down in 1965 and built again in 1980.", "Source: NHCP / Museo ng Kasaysayang Pampulitika ng Pilipinas"),
    };

    IEnumerator KalesaRideGame(Ui ui)
    {
        var d = ui.design; float h = ui.h, bleed = MalolosUI.Bleed(d), W = 760f + bleed * 2f, x0 = -bleed;
        float G = Mathf.Max(820f, h * .70f);   // the street line (1 Dec review: lower, so the old town fills the screen)
        bool young = AgeBand.Index == 0;
        float beat = young ? .66f : .56f, perfectWin = young ? .13f : .10f, okWin = young ? .26f : .2f;
        int beats = 18;
        var town = PistaTexture("OldTown");
        float tileWidth = Mathf.Max(1460f, W + 100f), townHeight = tileWidth / 3f;
        float roofline = G - townHeight;
        // Keep the sky behind the title quiet, and blend it into the scrolling town strip.
        Shape(d, "SunHalo", Circle, new Color(1f, .94f, .68f, .19f), 610f, 359f, 158f, 158f);
        Shape(d, "MorningSun", Circle, new Color32(255, 237, 155, 255), 610f, 359f, 112f, 112f);
        foreach (var (x, y, size) in new[] { (154f, 374f, 1f), (456f, 413f, .72f) })
        {
            Shape(d, "CloudShade", Circle, new Color32(157, 221, 246, 255), x, y, 189f * size, 42f * size);
            Shape(d, "Cloud", Circle, Cream, x - 35f * size, y - 7f * size, 83f * size, 39f * size);
            Shape(d, "Cloud", Circle, Cream, x + 4f * size, y - 19f * size, 96f * size, 59f * size);
            Shape(d, "Cloud", Circle, Cream, x + 47f * size, y - 7f * size, 76f * size, 40f * size);
        }
        float scrollWidth = tileWidth * 2f;
        var far = MalolosUI.Rect(d, "FarStreet"); MalolosUI.PlaceC(far, 5f, 5f, 10f, 10f);
        for (int tile = 0; tile < 3; tile++)
        {
            var block = PistaArt(far, "OldTownTile", town, 380f + tile * tileWidth, roofline + townHeight * .5f, tileWidth + 1f, townHeight + 1f);
            block.rectTransform.sizeDelta = new Vector2(tileWidth + 1f, townHeight);
            if (tile % 2 != 0) block.uvRect = new Rect(1f, 0f, -1f, 1f);
        }

        Shape(d, "Street", null, new Color32(176, 143, 112, 255), x0 + W * .5f, (G + h) * .5f + 20f, W + 40f, h - G + 40f);
        Shape(d, "Kerb", null, new Color32(220, 182, 130, 255), 380f, G + 5f, W + 40f, 12f);
        var near = MalolosUI.Rect(d, "Cobblestones"); MalolosUI.PlaceC(near, 5f, 5f, 10f, 10f);
        float NW = W + 240f;
        for (int tile = 0; tile < 2; tile++)
        for (int row = 0; row < 5; row++)
        {
            float y = G + 26f + row * 84f;
            Shape(near, "Joint", null, new Color32(141, 106, 83, 95), x0 + (tile + .5f) * NW, y, NW + 1f, 3f);
            for (int stone = 0; stone < 7; stone++)
            {
                float x = x0 + tile * NW + (stone + (row % 2 == 0 ? .25f : .72f)) * NW / 7f;
                Shape(near, "StoneEdge", null, new Color32(141, 106, 83, 94), x, y + 41f, 3f, 82f);
            }
        }

        float rideGround = G + 54f;
        var shadow = Shape(d, "KalesaShadow", Circle, new Color(.25f, .12f, .13f, .27f), 380f, rideGround - 1f, 620f, 48f);
        var kalesa = PistaArt(d, "KalesaAndDriver", PistaTexture("Kalesa"), 380f, rideGround - 183f, 690f, 366f).rectTransform;
        kalesa.anchoredPosition = new Vector2(380f, -(rideGround - kalesa.rect.height * .5f));
        // 7 Dec (DON: "animate the horse legs too"): the four legs are their own pieces (Kalesa_Leg0-3, cut from the same art; Kalesa_Body
        // has them taken out). Each swings from its hip in a trot - diagonal pairs together, one stride every two beats - and lifts a
        // little as it swings forward. The legs sit behind the body, and each reaches up under it, so a swing never opens a gap.
        var legs = new List<(RectTransform r, Vector2 at, float amp, float phase)>();
        var bodyTex = PistaTexture("Kalesa_Body");
        RectTransform wheelSpin = null; float wheelR = 1f, wheelAngle = 0f;
        if (bodyTex != null)
        {
            float px = kalesa.rect.width / 864f;   // design units per source pixel (the art is 864 x 489)
            var legDefs = new (string n, float x0, float y0, float x1, float y1, float hx, float hy, float amp, float phase)[]
            {   // drawn far to near; bounds and hip in source pixels (y down)
                ("Kalesa_Leg0", 348f, 334f, 482f, 486f, 440f, 356f, 13f, Mathf.PI),   // far hind
                ("Kalesa_Leg2", 616f, 336f, 701f, 486f, 668f, 354f, 13f, 0f),         // far front
                ("Kalesa_Leg1", 473f, 334f, 582f, 479f, 508f, 352f, 13f, 0f),         // near hind
                ("Kalesa_Leg3", 689f, 314f, 807f, 458f, 712f, 345f, 15f, Mathf.PI),   // near front (the lifted one)
            };
            foreach (var L in legDefs)
            {
                var tex = PistaTexture(L.n); if (tex == null) continue;
                var r = MalolosUI.Rect(kalesa, L.n); var img = r.gameObject.AddComponent<RawImage>(); img.texture = tex; img.raycastTarget = false;
                float lw = L.x1 - L.x0, lh = L.y1 - L.y0;
                r.anchorMin = r.anchorMax = new Vector2(.5f, .5f);
                r.sizeDelta = new Vector2(lw, lh) * px;
                r.pivot = new Vector2((L.hx - L.x0) / lw, 1f - (L.hy - L.y0) / lh);
                var at = new Vector2((L.hx - 432f) * px, (244.5f - L.hy) * px);
                r.anchoredPosition = at; r.localRotation = Quaternion.identity; r.localScale = Vector3.one;
                legs.Add((r, at, L.amp, L.phase));
            }
            if (legs.Count == 4)
            {
                var body = MalolosUI.Rect(kalesa, "KalesaBody"); var bimg = body.gameObject.AddComponent<RawImage>(); bimg.texture = bodyTex; bimg.raycastTarget = false;
                MalolosUI.Stretch(body);
                kalesa.GetComponent<RawImage>().enabled = false;   // the whole picture stays only for its size
                // 7 Dec (DON: "make the kalesa wheels spin too"): the near wheel is its own piece (Kalesa_Wheel, stretched to a true circle so it
                // can turn; the body has the gaps behind its spokes filled). It turns at the speed the cobblestones scroll.
                var wheelTex = PistaTexture("Kalesa_Wheel");
                if (wheelTex != null)
                {
                    const float wcx = 140.4f, wcy = 375.3f, wax = 107.5f, way = 110.5f;   // centre and radii in source pixels (drawn slightly narrow)
                    var squash = MalolosUI.Rect(kalesa, "WheelSquash");
                    squash.anchorMin = squash.anchorMax = new Vector2(.5f, .5f); squash.sizeDelta = Vector2.zero;
                    squash.anchoredPosition = new Vector2((wcx - 432f) * px, (244.5f - wcy) * px); squash.localScale = new Vector3(wax / way, 1f, 1f);
                    wheelSpin = MalolosUI.Rect(squash, "KalesaWheel"); var wimg = wheelSpin.gameObject.AddComponent<RawImage>(); wimg.texture = wheelTex; wimg.raycastTarget = false;
                    wheelSpin.anchorMin = wheelSpin.anchorMax = new Vector2(.5f, .5f); wheelSpin.pivot = new Vector2(.5f, .5f);
                    wheelSpin.sizeDelta = new Vector2(228f, 228f) * px;   // the sprite is 228 x 228 source pixels
                    wheelSpin.anchoredPosition = Vector2.zero;
                    wheelR = way * px;
                }
            }
            else { foreach (var L in legs) Destroy(L.r.gameObject); legs.Clear(); }
        }
        FiestaHeader(ui, "KALESA RIDE", "Tap as each horseshoe enters the ring.");
        var cue = FiestaFooter(ui, "HITS 0 / 18", "GET READY", false);
        const float trackHeight = 118f, ringX = 142f, pxPerSec = 360f;
        float trackY = -cue.panel.anchoredPosition.y - (FooterH * .5f + StackGap + CapVisualBottom(trackHeight) + trackHeight * .5f);
        var trackCap = LoadingCapsule(d, "BeatTrack", 380f, trackY, PanelW, trackHeight);
        var track = trackCap.root;
        track.SetSiblingIndex(cue.panel.GetSiblingIndex());
        var clip = trackCap.inner;
        clip.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
        float openingInset = CapOpenX * CapK(trackHeight);
        float clipLeft = 380f - PanelW * .5f + openingInset, clipWidth = PanelW - 2f * openingInset;
        float clipMidY = (trackHeight - (CapOpenTop + CapOpenBottom) * CapK(trackHeight)) * .5f;
        float targetX = ringX - clipLeft;
        float laneW = clipWidth - targetX - Pad;
        Shape(clip, "Lane", null, HudInset, targetX + laneW * .5f, clipMidY, laneW, 4f);
        var target = Shape(clip, "BeatTarget", RingSprite, Gold, targetX, clipMidY, 80f, 80f);
        var ringGlow = Shape(clip, "BeatFlash", Circle, new Color(1f, 1f, 1f, 0f), targetX, clipMidY, 63f, 63f);
        var tap = TapArea(ui);
        var notes = new UnityEngine.UI.Image[beats]; var judged = new bool[beats]; var kept = new bool[beats];
        for (int i = 0; i < beats; i++)
        {
            notes[i] = Shape(clip, "Horseshoe", HorseshoeSprite, Gold, -500f, clipMidY, 72f, 72f);
            notes[i].gameObject.SetActive(false);
        }
        CloseCapsule(trackCap);
        yield return FiestaReady(ui);
        GestureHint(ui, HintKind.Tap, DesignCentre(d, target.rectTransform));
        // the ride
        float lead = 1.6f, t = -lead, end = (beats - 1) * beat + .8f, farX = 0f, nearX = 0f, speed = 1f, bob = 0f, glow = 0f;
        int hits = 0, perfect = 0, streak = 0, nextTick = 0;
        string lastBeat = "";
        var fact = RideFacts[Random.Range(0, RideFacts.Length)];
        while (t < end)
        {
            float dt = Time.unscaledDeltaTime; t += dt;
            // the metronome: a soft tick on every beat so the rhythm can be heard
            if (nextTick < beats && t >= nextTick * beat) { AudioManager.PlayAccent(nextTick % 2 == 0 ? 1.9f : 1.7f, .12f); nextTick++; }
            // taps: judge the nearest beat that is still open; taps far from any beat do nothing (no fail on a breather)
            int taps = tap.count; tap.count = 0;
            if (DebugRideAccuracy.HasValue)
            {
                taps = 0;
                for (int i = 0; i < beats; i++) if (!judged[i] && t >= i * beat && t - dt < i * beat) { if (Random.value < DebugRideAccuracy.Value) taps = 1; }
            }
            for (int n = 0; n < taps; n++)
            {
                int best = -1; float bestErr = 9f;
                for (int i = 0; i < beats; i++) { if (judged[i]) continue; float e = Mathf.Abs(t - i * beat); if (e < bestErr) { bestErr = e; best = i; } }
                if (best < 0 || bestErr > okWin) continue;
                judged[best] = true; kept[best] = true; hits++; streak++;
                bool sakto = bestErr <= perfectWin; if (sakto) perfect++;
                AudioManager.PlayAccent(best % 2 == 0 ? 1.25f : 1.05f, sakto ? .55f : .4f);   // clip ... clop
                bob = 1f; glow = 1f;
                lastBeat = sakto ? "SAKTO!" : "AYOS!";
                if (sakto && streak % 4 == 0) Coins(ui, new Vector2(510f, G - 218f), 3);
                cue.status.SetText("HITS {0} / {1}", hits, beats);
            }
            bool inWindow = false;
            for (int i = 0; i < beats; i++)
            {
                float timeUntil = i * beat - t;
                float x = ringX + timeUntil * pxPerSec - clipLeft;
                bool visible = x > -38f && x < clipWidth + 38f;
                if (!judged[i] && timeUntil < -okWin)
                {
                    judged[i] = true;
                    streak = 0;
                    notes[i].color = MalolosUI.GreyDark;
                }
                if (!judged[i] && Mathf.Abs(timeUntil) <= okWin) inWindow = true;
                var note = notes[i].rectTransform;
                note.gameObject.SetActive(visible && !kept[i]);
                if (visible && !kept[i]) note.anchoredPosition = new Vector2(x, -clipMidY);
            }
            target.color = inWindow ? HudGood : Gold;
            cue.Show(inWindow ? "TAP NOW" : (glow > .15f ? lastBeat : "FOLLOW THE BEAT"), inWindow || glow > .15f);
            // the world rolls by; a kept rhythm makes the horse trot a little faster
            speed = Mathf.MoveTowards(speed, 1f + Mathf.Min(streak, 8) * .06f, dt * .8f);
            farX -= 70f * speed * dt; nearX -= 300f * speed * dt;
            if (farX < -scrollWidth) farX += scrollWidth; if (nearX < -NW) nearX += NW;
            far.anchoredPosition = new Vector2(5f + farX, -5f); near.anchoredPosition = new Vector2(5f + nearX, -5f);
            float ph = (t + lead) / beat * Mathf.PI;   // one step per beat
            bob = Mathf.MoveTowards(bob, 0f, dt * 5f);
            float suspension = 5f * Mathf.Abs(Mathf.Sin(ph)) + 8f * bob;
            kalesa.anchoredPosition = new Vector2(380f, -(rideGround - kalesa.rect.height * .5f) + suspension);
            kalesa.localRotation = Quaternion.Euler(0f, 0f, 1.2f * Mathf.Sin(ph));
            if (wheelSpin != null) { wheelAngle = Mathf.Repeat(wheelAngle - Mathf.Rad2Deg * 300f * speed * dt / wheelR, 360f); wheelSpin.localRotation = Quaternion.Euler(0f, 0f, wheelAngle); }
            foreach (var L in legs)
            {   // a trot: swing from the hip; lift a little while the leg comes forward
                float sw = Mathf.Sin(ph + L.phase), fwd = Mathf.Cos(ph + L.phase);
                L.r.localRotation = Quaternion.Euler(0f, 0f, L.amp * Mathf.Min(speed, 1.3f) * sw);
                L.r.anchoredPosition = L.at + new Vector2(0f, 9f * Mathf.Max(0f, fwd));
            }
            shadow.color = new Color(.25f, .12f, .13f, .27f - suspension * .006f);
            glow = Mathf.MoveTowards(glow, 0f, dt * 4f); ringGlow.color = new Color(1f, .9f, .5f, .7f * glow);
            TickUi(ui, dt); yield return null;
        }
        Destroy(tap.gameObject); cue.panel.gameObject.SetActive(false); track.gameObject.SetActive(false);
        rideHits = hits; rideBeats = beats;
        int coins = hits + perfect;
        Pay(coins, "kalesa ride");
        Confetti(ui, new Vector2(380f, h * .45f), hits >= beats * .9f ? 50 : 24, hits >= beats * .9f ? 1.2f : .8f);
        AudioManager.PlayAccent(1.5f, .6f);
        string word = hits >= Mathf.CeilToInt(beats * .9f) ? "SAKTONG-SAKTO!" : hits >= Mathf.CeilToInt(beats * .6f) ? "AYOS NA BIYAHE!" : "SALAMAT SA BIYAHE!";
        yield return FiestaRecap(ui, 7f, word, $"{hits} / {beats} beats hit  ·  {perfect} perfect", coins, fact.fact, fact.src);
    }


    // ============================================================================================ PABITIN (in the world)
    const float PabitinFirst = 14f, PabitinRowGap = 14f, PrizeY = 2.55f;
    const int PabitinRows = 6;

    void BuildPabitin(Event e)
    {
        var p = e.root.transform;
        float zEnd = PabitinFirst + (PabitinRows - 1) * PabitinRowGap + 8f;
        for (float z = 2f; z <= zEnd + .1f; z += (zEnd - 2f) / 3f) { BambooPole(p, e.edgeL, z, 5f); BambooPole(p, e.edgeR, z, 5f); }
        Prim(p, PrimitiveType.Cylinder, new Vector3(e.edgeL, 4.8f, (zEnd + 2f) * .5f), new Vector3(.2f, (zEnd - 2f) * .5f, .2f), Bamboo, Quaternion.Euler(90f, 0f, 0f));
        Prim(p, PrimitiveType.Cylinder, new Vector3(e.edgeR, 4.8f, (zEnd + 2f) * .5f), new Vector3(.2f, (zEnd - 2f) * .5f, .2f), Bamboo, Quaternion.Euler(90f, 0f, 0f));
        Banderitas(p, e.edgeL, e.edgeR, 5.4f, 2f, .3f);
        Sign(p, "PABITIN! TALON!", new Vector3(0f, 6.05f, 1.6f), 2.2f);
        int lane = Random.Range(0, 3);
        for (int row = 0; row < PabitinRows; row++)
        {
            float z = PabitinFirst + row * PabitinRowGap;
            BambooBeamX(p, e.edgeL, e.edgeR, 4.8f, z);
            if (row % 2 == 1) Banderitas(p, e.edgeL, e.edgeR, 5.4f, z + 7f, .15f);   // high, so they never hide the prizes
            // 30 Nov polish: glowing paper star lanterns (parol) hang between the lanes on every beam, above the prizes
            for (int g = 0; g < 2; g++)
            {
                float gx = (e.lanes[g] + e.lanes[g + 1]) * .5f;
                Prim(p, PrimitiveType.Cube, new Vector3(gx, 4.55f, z), new Vector3(.02f, .5f, .02f), new Color(.95f, .95f, .9f));
                var star = Node(p, "Parol", new Vector3(gx, 4.05f, z));
                Color sc = Festival[(row * 2 + g) % Festival.Length];
                for (int k = 0; k < 4; k++) Prim(star, PrimitiveType.Cube, Vector3.zero, new Vector3(.62f, .14f, .06f), sc, Quaternion.Euler(0f, 0f, k * 45f), true);
                Prim(star, PrimitiveType.Sphere, Vector3.zero, new Vector3(.22f, .22f, .1f), new Color(1f, .95f, .7f), null, true);
                foreach (float tx in new[] { -.08f, .08f }) Prim(star, PrimitiveType.Cube, new Vector3(tx, -.48f, 0f), new Vector3(.04f, .5f, .01f), sc, Quaternion.Euler(0f, 0f, tx * 90f));
                star.gameObject.AddComponent<PistaBreathe>();
            }
            bool grand = row == PabitinRows - 1;
            for (int l = 0; l < 3; l++)
            {
                bool big = l == lane;
                if (!big && grand) continue;   // the last row holds only the grand prize
                var prize = new Prize { lane = l, z = z, y = PrizeY, big = big, grand = grand && big, value = grand && big ? 25 : big ? 8 : 2, phase = Random.value * 6f };
                var t = Node(p, grand ? "Grand" : big ? "Gift" : "Candy", new Vector3(e.lanes[l], PrizeY, z));
                Prim(p, PrimitiveType.Cube, new Vector3(e.lanes[l], (4.8f + PrizeY) * .5f + .2f, z), new Vector3(.025f, 4.8f - PrizeY - .3f, .025f), new Color(.95f, .95f, .9f));
                if (big && Meshy != null && Meshy.gift != null)
                {
                    Model(Meshy.gift, t, new Vector3(0f, grand ? -.55f : -.4f, 0f), grand ? 1.15f : .8f, row * 50f);   // 23 Nov: DON's Meshy gift box
                    e.gifts++;
                }
                else if (!big && Meshy != null && Meshy.candy != null)
                    Model(Meshy.candy, t, new Vector3(0f, -.15f, 0f), .75f, 90f);   // 23 Nov: DON's Meshy candy
                else if (big)
                {
                    float s = grand ? .85f : .6f; Color c = grand ? Gold : Festival[(row * 2 + l) % Festival.Length];
                    Prim(t, PrimitiveType.Cube, Vector3.zero, Vector3.one * s, c, null, true);
                    Prim(t, PrimitiveType.Cube, Vector3.zero, new Vector3(s * 1.04f, s * 1.04f, s * .18f), grand ? Red : Gold, null, true);
                    Prim(t, PrimitiveType.Cube, Vector3.zero, new Vector3(s * .18f, s * 1.04f, s * 1.04f), grand ? Red : Gold, null, true);
                    Prim(t, PrimitiveType.Sphere, new Vector3(0f, s * .6f, 0f), Vector3.one * s * .35f, grand ? Red : Gold, null, true);
                    e.gifts++;
                }
                else
                {
                    Color c = Festival[(row + l * 3) % Festival.Length];
                    Prim(t, PrimitiveType.Sphere, Vector3.zero, new Vector3(.5f, .32f, .32f), c, null, true);
                    Prim(t, PrimitiveType.Cube, new Vector3(-.33f, 0f, 0f), new Vector3(.16f, .28f, .05f), c, Quaternion.Euler(0f, 0f, 45f));
                    Prim(t, PrimitiveType.Cube, new Vector3(.33f, 0f, 0f), new Vector3(.16f, .28f, .05f), c, Quaternion.Euler(0f, 0f, 45f));
                }
                prize.t = t; e.prizes.Add(prize);
            }
            // the gift path: the same lane or a neighbour
            lane = Mathf.Clamp(lane + Random.Range(-1, 2), 0, 2);
        }
    }

    void TickPabitin(float z, float x, float y)
    {
        if (!ev.announced && z > -60f) { ev.announced = true; RunFx.Shout("PABITIN!", Gold); RunFx.Say("JUMP to grab the prizes!", Cream); AudioManager.PlayAccent(1.2f, .5f); }
        foreach (var pr in ev.prizes)
        {
            if (pr.taken || pr.t == null) continue;
            pr.t.localRotation = Quaternion.Euler(0f, (Time.time + pr.phase) * 60f, 8f * Mathf.Sin((Time.time + pr.phase) * 2.2f));
            if (Mathf.Abs(z - pr.z) > 2.2f) continue;
            if (Mathf.Abs(x - ev.lanes[pr.lane]) > 1.25f || y < .55f) continue;   // the runner must be jumping
            pr.taken = true; pr.t.gameObject.SetActive(false);
            Vector3 at = pr.t.position;
            GameManager.Instance?.AddCoinPickup(pr.value, 0);
            RunFx.Coin(at, pr.value);
            RunFx.Burst(at, pr.grand ? Gold : pr.big ? Festival[pr.lane * 2] : Cream, pr.grand ? 60 : pr.big ? 26 : 10);
            AudioManager.PlayAccent(pr.grand ? 1.6f : pr.big ? 1.3f + ev.giftsTaken * .05f : 1.1f, pr.big ? .5f : .3f);
            if (pr.big) { ev.giftsTaken++; Lakas.Add(.15f, "pabitin"); if (!pr.grand) RunFx.Say("REGALO " + ev.giftsTaken + "/" + ev.gifts, Gold); }
            if (pr.grand) { RunFx.Shout("GRAND PRIZE! +25", Gold); RunFun.Fireworks(2); }
        }
        if (!ev.finished && z > PabitinFirst + (PabitinRows - 1) * PabitinRowGap + 4f)
        {
            ev.finished = true;
            if (ev.giftsTaken == ev.gifts) { GameManager.Instance?.AddCoinPickup(40, 0); RunFx.Shout("PERFECT PABITIN! +40", Gold); RunFun.Fireworks(4); RunFun.Crowd(); AudioManager.PlayAccent(1.7f, .7f); }
            else RunFx.Say(ev.giftsTaken == 0 ? "Sayang! Next time, TALON!" : "GALING! " + ev.giftsTaken + "/" + ev.gifts + " regalo", Cream);   // 22 Nov polish: kind words, never a bare 0/6
        }
    }

    // ============================================================================================ PATINTERO (in the world)
    const float PatFirst = 22f, PatGap = 23f; const int PatLines = 4;
    static readonly float[] GuardSpeed = { 4.2f, 5f, 5.6f, 6.2f };
    const float PatPlantSeconds = .25f;   // m/s sideways; switch lanes in the last ~0.4 s and you slip past

    void BuildPatintero(Event e)
    {
        var p = e.root.transform;
        BambooPole(p, e.edgeL, 2f, 6f); BambooPole(p, e.edgeR, 2f, 6f);
        BambooBeamX(p, e.edgeL, e.edgeR, 5.1f, 2f);
        Banderitas(p, e.edgeL, e.edgeR, 4.9f, 2.2f, .45f);
        Sign(p, "PATINTERO!", new Vector3(0f, 7f, 2f), 2.5f);
        float roadW = Mathf.Abs(e.lanes[2] - e.lanes[0]) + 3.2f, cx = (e.lanes[0] + e.lanes[2]) * .5f;
        InitGuards();
        // 30 Nov polish (studio pass): a chalk court the whole way - side lines and dashed lane lines - so the game reads as Patintero from far away
        float courtFrom = PatFirst - 8f, courtTo = PatFirst + (PatLines - 1) * PatGap + 6f, courtLen = courtTo - courtFrom;
        foreach (float sx in new[] { -1f, 1f }) Prim(p, PrimitiveType.Cube, new Vector3(cx + sx * roadW * .5f, .03f, courtFrom + courtLen * .5f), new Vector3(.22f, .04f, courtLen), new Color(.97f, .97f, .95f), null, true);
        for (int l = 0; l < 2; l++)
        {
            float lx = (e.lanes[l] + e.lanes[l + 1]) * .5f;
            for (float z = courtFrom + 1f; z < courtTo; z += 3f) Prim(p, PrimitiveType.Cube, new Vector3(lx, .03f, z), new Vector3(.14f, .04f, 1.5f), new Color(.97f, .97f, .95f, .9f), null, true);
        }
        for (int i = 0; i < PatLines; i++)
        {
            float z = PatFirst + i * PatGap;
            Prim(p, PrimitiveType.Cube, new Vector3(cx, .03f, z), new Vector3(roadW, .04f, .55f), new Color(.97f, .97f, .95f), null, true);
            Prim(p, PrimitiveType.Cube, new Vector3(cx, .035f, z - .5f), new Vector3(roadW, .04f, .12f), Festival[i % Festival.Length], null, true);   // 30 Nov: a colour edge per line
            Prim(p, PrimitiveType.Cylinder, new Vector3(cx - roadW * .5f - .3f, .5f, z), new Vector3(.12f, .5f, .12f), Festival[i % Festival.Length]);
            Prim(p, PrimitiveType.Cylinder, new Vector3(cx + roadW * .5f + .3f, .5f, z), new Vector3(.12f, .5f, .12f), Festival[i % Festival.Length]);
            var g = new Guard { z = z, x = e.lanes[1], speed = GuardSpeed[i] * (AgeBand.Index == 0 ? .8f : 1f) };
            g.t = GuardBody(i, p);
            g.t.localPosition = new Vector3(g.x, 0f, z + .4f);
            if (g.t.Find("TayaRing") == null)
            {   // 30 Nov: a red ring and a little red pennant over each guard, readable from the start of the court
                var ring = Node(g.t, "TayaRing", Vector3.zero);
                float gs = Mathf.Max(.01f, g.t.lossyScale.y / Mathf.Max(.01f, p.lossyScale.y)); ring.localScale = Vector3.one / gs;   // skins carry their own scale
                Prim(ring, PrimitiveType.Cylinder, new Vector3(0f, .02f, 0f), new Vector3(2.1f, .01f, 2.1f), Red, null, true);
                Prim(ring, PrimitiveType.Cylinder, new Vector3(0f, .025f, 0f), new Vector3(1.7f, .01f, 1.7f), new Color(.97f, .97f, .95f), null, true);
                Prim(ring, PrimitiveType.Cube, new Vector3(.0f, 2.55f, 0f), new Vector3(.05f, .7f, .05f), new Color(.2f, .2f, .22f));
                Prim(ring, PrimitiveType.Cube, new Vector3(.22f, 2.75f, 0f), new Vector3(.42f, .28f, .03f), Red, null, true);
            }
            e.guards.Add(g);
        }
    }

    void TickPatintero(float z, float x)
    {
        if (!ev.announced && z > -60f) { ev.announced = true; RunFx.Shout("PATINTERO!", Gold); RunFx.Say("Switch lanes LATE to slip past!", Cream); AudioManager.PlayAccent(1.2f, .5f); }
        float dt = Time.deltaTime;
        foreach (var g in ev.guards)
        {
            if (g.t == null) continue;
            float ahead = g.z - z;
            if (!g.resolved)
            {
                // far away: shuffle side to side in the middle; close (under 34 m): chase the runner's lane at the guard's own speed
                float target = ahead < 34f ? x : ev.lanes[1] + Mathf.Sin(Time.time * 2.2f + g.z) * 1.6f;
                target = Mathf.Clamp(target, Mathf.Min(ev.lanes[0], ev.lanes[2]), Mathf.Max(ev.lanes[0], ev.lanes[2]));
                // 22 Nov test: a correct late switch was still tagged (the guard kept chasing). In the last moment the guard PLANTS its feet,
                // so any lane switch started in the last ~0.35 s always slips past; switch early and the guard follows you.
                bool planted = ahead / Mathf.Max(8f, player.EffectiveForwardSpeed) < PatPlantSeconds;
                if (!planted) g.x = Mathf.MoveTowards(g.x, target, g.speed * dt);
                g.t.localPosition = new Vector3(g.x, Mathf.Abs(Mathf.Sin(Time.time * 9f)) * .12f, g.z + .4f);
                if (g.fallbackArms != null) g.fallbackArms.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 8f) * 12f);
                if (ahead <= 0f)
                {
                    g.resolved = true;
                    if (Mathf.Abs(g.x - x) < 1.05f)
                    {
                        ev.tagged++;
                        RunFx.Shout("TAYA!", new Color(1f, .45f, .4f)); RunFx.FlashScreen(new Color(1f, .4f, .35f), .14f);
                        RunFeedback.FovPunch(4f); AudioManager.PlayAccent(.6f, .5f);
                    }
                    else
                    {
                        ev.lusot++;
                        int coins = 4 + ev.lusot * 3;
                        Vector3 at = g.t.position + Vector3.up * 1.4f;
                        GameManager.Instance?.AddCoinPickup(coins, 0); RunFx.Coin(at, coins);
                        RunFx.Burst(at, Gold, 24); RunFx.Say("LUSOT! +" + coins, Gold); Lakas.Add(.2f, "patintero");
                        AudioManager.PlayAccent(1.2f + ev.lusot * .1f, .5f);
                    }
                }
            }
            else g.t.localPosition = new Vector3(g.x, Mathf.Abs(Mathf.Sin(Time.time * 5f)) * .05f, g.z + .4f);
        }
        if (!ev.finished && z > PatFirst + (PatLines - 1) * PatGap + 3f)
        {
            ev.finished = true;
            if (ev.tagged == 0) { GameManager.Instance?.AddCoinPickup(30, 0); RunFx.Shout("PANALO! +30", Gold); RunFun.Fireworks(4); RunFun.Crowd(); AudioManager.PlayAccent(1.7f, .7f); }
            else RunFx.Say(ev.lusot == 0 ? "TAYA! Switch lanes LATE!" : ev.lusot + "/" + PatLines + " LUSOT!", Cream);   // 22 Nov polish: a tip instead of a bare 0/4
        }
    }

    // guards: the other runner outfits playing the reels' Cheer clip (like RunFun's crowd); a simple shape kid if none load
    readonly List<GameObject> guardBodies = new List<GameObject>(); readonly List<PlayableGraph> graphs = new List<PlayableGraph>();
    bool guardsTried; AnimationClip cheer; Transform guardHolder;

    void InitGuards()
    {
        if (guardsTried) return;
        guardsTried = true;
        foreach (var c in Resources.LoadAll<AnimationClip>("ReelClips/Cheer")) if (c.humanMotion) { cheer = c; break; }
        var skins = FindFirstObjectByType<PlayerSkinController>();
        if (cheer == null || skins == null || skins.CatalogSkins == null) return;
        var equipped = skins.CurrentDefinition;
        var holder = guardHolder = new GameObject("PatinteroGuards").transform; holder.SetParent(transform, false);
        foreach (var def in skins.CatalogSkins)
        {
            if (guardBodies.Count >= PatLines) break;
            if (def == null || def.visualPrefab == null || def == equipped) continue;
            var go = Instantiate(def.visualPrefab, holder);
            go.name = "Guard_" + def.skinId;
            foreach (var col in go.GetComponentsInChildren<Collider>(true)) Destroy(col);
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
            go.transform.localScale *= def.runningScaleMultiplier;
            var anim = go.GetComponentInChildren<Animator>();
            bool odd = false;
            foreach (var rend in go.GetComponentsInChildren<Renderer>(true)) if (rend.gameObject.activeInHierarchy && (rend.bounds.size.y > 3f || rend.bounds.size.magnitude > 6f)) odd = true;
            if (anim == null || !anim.isHuman || odd) { Destroy(go); continue; }
            anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            // 30 Nov: the runner skins' skinned bounds are broken (far away), so the guards were culled and never seen; always update them
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.updateWhenOffscreen = true;
            var graph = PlayableGraph.Create("Guard_" + def.skinId);
            var output = AnimationPlayableOutput.Create(graph, "Anim", anim);
            var clip = AnimationClipPlayable.Create(graph, cheer); clip.SetTime(Random.Range(0f, cheer.length));
            output.SetSourcePlayable(clip); graph.Play(); graphs.Add(graph);
            go.SetActive(false);
            guardBodies.Add(go);
        }
    }

    Transform GuardBody(int i, Transform parent)
    {
        if (i < guardBodies.Count && guardBodies[i] != null)
        {
            var go = guardBodies[i];
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // faces the runner
            go.SetActive(true);
            return go.transform;
        }
        // fallback: a simple kid with arms wide
        var kid = Node(parent, "GuardKid" + i, Vector3.zero);
        Prim(kid, PrimitiveType.Capsule, new Vector3(0f, .75f, 0f), new Vector3(.55f, .55f, .4f), Festival[i % Festival.Length]);
        Prim(kid, PrimitiveType.Sphere, new Vector3(0f, 1.5f, 0f), Vector3.one * .42f, new Color(.88f, .67f, .5f));
        var arms = Node(kid, "Arms", new Vector3(0f, 1.15f, 0f));
        Prim(arms, PrimitiveType.Cube, Vector3.zero, new Vector3(1.6f, .14f, .14f), new Color(.88f, .67f, .5f));
        return kid;
    }

    void LateUpdate()
    {
        // give a fallback kid's arms to its guard (set once after BuildPatintero)
        if (ev == null || ev.kind != PistaKind.Patintero) return;
        foreach (var g in ev.guards) if (g.fallbackArms == null && g.t != null) { var a = g.t.Find("Arms"); if (a != null) g.fallbackArms = a; }
    }

    /// <summary>For tests: places 'kind' this many metres ahead of the runner on the current straight.</summary>
    public void DebugPlaceAhead(PistaKind kind, float metres)
    {
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (player == null) return;
        float lane = player.LaneDistance;
        Vector3 roadCentre = player.transform.position - player.RightDirection * ((player.CurrentLaneIndex - 1) * lane);
        Vector3 o = roadCentre + player.ForwardDirection * metres; o.y = 0f;
        float cx = Vector3.Dot(roadCentre - player.SegmentOrigin, player.RightDirection);
        Vector3 originOnLine = o - player.RightDirection * cx;   // lane x values are measured from the segment line, like RoadSpawner's
        int idx = order.IndexOf(kind); if (idx >= 0) nextIndex = idx;
        Place(kind, originOnLine, player.ForwardDirection, player.RightDirection, new[] { cx - lane, cx, cx + lane });
    }
}

/// <summary>Counts presses on the Pista games' full-screen tap area.</summary>
public sealed class PistaTap : MonoBehaviour, IPointerDownHandler
{
    public int count;
    public void OnPointerDown(PointerEventData e) => count++;
}

/// <summary>Slow pendulum sway for a hanging pot (world).</summary>
public sealed class PistaSway : MonoBehaviour
{
    public float amount = 6f; float phase; Quaternion baseRot;
    void Awake() { phase = Random.value * 6f; baseRot = transform.localRotation; }
    void Update() => transform.localRotation = baseRot * Quaternion.Euler(amount * Mathf.Sin(Time.time * 1.6f + phase), 0f, amount * .5f * Mathf.Cos(Time.time * 1.3f + phase));
}

/// <summary>29 Nov: a crouching Luksong Baka kid breathes (a slow, small rise of the back) so the row is not frozen.</summary>
public sealed class PistaBreathe : MonoBehaviour
{
    Vector3 s0; float phase; bool set;
    void Update()
    {
        if (!set) { s0 = transform.localScale; phase = Random.value * 6f; set = true; }
        transform.localScale = new Vector3(s0.x, s0.y * (1f + .035f * Mathf.Sin(Time.time * 2.6f + phase)), s0.z);
    }
}

/// <summary>Screen pieces of the Pista games (unscaled time: the run is paused).</summary>
public sealed class PistaSpin : MonoBehaviour { public float speed = 10f; void Update() => transform.localRotation = Quaternion.Euler(0f, 0f, transform.localEulerAngles.z + speed * Time.unscaledDeltaTime); }
public sealed class PistaSwayUi : MonoBehaviour { public float phase; float baseZ; bool set; void Update() { if (!set) { baseZ = transform.localEulerAngles.z; set = true; } transform.localRotation = Quaternion.Euler(0f, 0f, baseZ + 8f * Mathf.Sin(Time.unscaledTime * 2f + phase)); } }   // 30 Nov: sways around its own starting angle
