using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.EventSystems;
using UnityEngine.Playables;
using UnityEngine.UI;

public enum PistaKind { Palosebo, Pabitin, Palayok, Patintero, LuksongBaka, Sipa, TumbangPreso }   // 23 Nov: Luksong Baka + Sipa (DON) - append only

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
public sealed class PistaGames : MonoBehaviour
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
        if (kind == PistaKind.Sipa) BarrioBackdrop(ui); else FiestaBackdrop(ui, kind);   // 29 Nov: Sipa plays in a barrio yard (DON's references)
        // 22 Nov polish: the game screen does not just appear - a gold flash wipes in while the screen fades and settles, and it fades out at the end
        var cg = go.AddComponent<CanvasGroup>(); cg.alpha = 0f;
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
        if (kind == PistaKind.Palosebo) yield return PaloseboGame(ui); else if (kind == PistaKind.Sipa) yield return SipaGame(ui); else if (kind == PistaKind.TumbangPreso) yield return PresoGame(ui); else yield return PalayokGame(ui);
        if (kind == PistaKind.Palayok) ShardsOnRoad();   // 23 Nov: DON's Meshy shards where the broken pots hung
        for (float a = 0f; a < .3f; a += Time.unscaledDeltaTime) { cg.alpha = 1f - a / .3f; design.localScale = baseScale * (1f + .06f * a / .3f); yield return null; }
        Destroy(go);
        foreach (var t in textures) if (t != null) Destroy(t);
        textures.Clear();
        overlayOpen = false;
        player.SetShowcaseSafe(false, 4.5f);   // safe through the 3-2-1 and a moment after
        if (ev != null && ev.kind == kind) ev.finished = true;
        gm.EndOverlayPause();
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

    // 30 Nov (DON goal: studio-quality mini-games; the Sipa pictures stay Sipa-only): an original inked cartoon kid drawn from shapes -
    // outline on every part, a face with eyes, cheeks and a smile, hair (short, or pigtails), shirt with collar, shorts, tsinelas.
    // Drawn around the kid's chest at (5, 35) like the old block kids, so every animation keeps working. armL / armR: degrees, 0 = hanging, 180 = up.
    static readonly Color Ink = new Color32(38, 30, 40, 255), KidSkin = new Color32(232, 178, 132, 255), KidHair = new Color32(44, 30, 24, 255);
    static Image Inked(Transform p, string n, Sprite sp, Color c, float x, float y, float w, float h, float rot = 0f, float pad = 8f)
    {
        Shape(p, n + "Ink", sp, Ink, x, y, w + pad, h + pad, rot);
        return Shape(p, n, sp, c, x, y, w, h, rot);
    }
    static RectTransform DrawKid(Transform kid, float scale, Color shirt, Color shorts, float armL, float armR, bool blind, int hair, Color? skin = null)
    {
        var art = MalolosUI.Rect(kid, "Art"); MalolosUI.PlaceC(art, 5f, 5f, 10f, 10f); art.localScale = Vector3.one * scale;
        Color sk = skin ?? KidSkin, shade = Color.Lerp(shirt, Color.black, .22f), light = Color.Lerp(shirt, Color.white, .35f);
        // legs, tsinelas, shorts
        foreach (float lx in new[] { -16f, 26f })
        {
            Inked(art, "Leg", MalolosUI.Rounded, sk, lx, 138f, 28f, 62f);
            Inked(art, "Tsinelas", MalolosUI.Rounded, Festival[(int)Mathf.Abs(lx) % Festival.Length], lx + 4f, 172f, 42f, 14f);
        }
        Inked(art, "Shorts", MalolosUI.Rounded, shorts, 5f, 104f, 104f, 46f);
        Shape(art, "ShortsGap", MalolosUI.Rounded, Color.Lerp(shorts, Color.black, .3f), 5f, 116f, 6f, 24f);
        // arms behind the body when they hang, so draw the shirt first
        var torso = Inked(art, "Shirt", MalolosUI.Rounded, shirt, 5f, 38f, 104f, 112f);
        Shape(art, "ShirtShade", MalolosUI.Rounded, shade, 34f, 44f, 40f, 100f);
        Shape(art, "Stripe", MalolosUI.Rounded, light, 5f, 52f, 104f, 14f);
        Shape(art, "Collar", Tri, new Color32(255, 244, 220, 255), 5f, -10f, 36f, 26f);
        foreach (var (sx, ang) in new[] { (-42f, -armL), (52f, armR) })
        {
            var pv = MalolosUI.Rect(art, "Shoulder"); MalolosUI.PlaceC(pv, sx, -8f, 10f, 10f); pv.localRotation = Quaternion.Euler(0f, 0f, ang);
            Inked(pv, "Sleeve", MalolosUI.Rounded, shirt, 5f, 18f, 34f, 34f);
            Inked(pv, "Arm", MalolosUI.Rounded, sk, 5f, 50f, 22f, 56f);
            Inked(pv, "Hand", Circle, sk, 5f, 82f, 26f, 26f, 0f, 7f);
        }
        var life = art.gameObject.AddComponent<PistaKidLife>();   // 30 Nov: breathing, blinking, arms that move
        // head: ears, face, hair
        foreach (float ex in new[] { -40f, 50f }) Inked(art, "Ear", Circle, sk, ex, -56f, 20f, 26f, 0f, 7f);
        Inked(art, "Head", Circle, sk, 5f, -60f, 92f, 92f);
        if (hair == 1) foreach (float px in new[] { -46f, 56f }) Inked(art, "Pigtail", Circle, KidHair, px, -76f, 30f, 42f, 0f, 7f);
        Inked(art, "Hair", Circle, KidHair, 5f, -94f, 98f, 54f, 0f, 7f);
        foreach (float tx in new[] { -20f, 5f, 30f }) Shape(art, "Tuft", Circle, KidHair, tx, -112f + Mathf.Abs(tx - 5f) * .25f, 30f, 28f);
        Shape(art, "Bangs", MalolosUI.Rounded, KidHair, -10f, -80f, 50f, 18f, -12f);
        Shape(art, "HairShine", MalolosUI.Rounded, new Color(1f, 1f, 1f, .18f), 22f, -104f, 30f, 8f, 12f);
        if (blind)
        {
            Inked(art, "Blindfold", MalolosUI.Rounded, Red, 5f, -56f, 104f, 22f, 0f, 6f);
            Inked(art, "Knot", MalolosUI.Rounded, Red, 62f, -50f, 40f, 12f, -35f, 6f).gameObject.AddComponent<PistaSwayUi>().phase = 1f;
        }
        else
        {
            foreach (float ex in new[] { -12f, 22f })
            {
                life.eyes.Add(Shape(art, "EyeWhite", Circle, Color.white, ex, -56f, 18f, 22f).rectTransform);
                life.eyes.Add(Shape(art, "Pupil", Circle, Navy, ex + 2f, -54f, 11f, 13f).rectTransform);
                Shape(art, "Glint", Circle, Color.white, ex + 4f, -58f, 4f, 4f);
            }
            Shape(art, "BrowL", MalolosUI.Rounded, KidHair, -12f, -72f, 18f, 4f, -8f);
            Shape(art, "BrowR", MalolosUI.Rounded, KidHair, 22f, -72f, 18f, 4f, 8f);
        }
        foreach (float cx in new[] { -24f, 34f }) Shape(art, "Cheek", Circle, new Color(1f, .45f, .45f, .45f), cx, -38f, 16f, 10f);
        Shape(art, "Mouth", Circle, new Color32(120, 30, 40, 255), 5f, -32f, 26f, 16f);
        Shape(art, "Lip", Circle, sk, 5f, -37f, 30f, 12f);
        return art;
    }

    /// <summary>A warm fiesta sky: gradient, a big soft sun, rays, two strings of banderitas and a cheering crowd at the bottom. Fully covers the run.</summary>
    void FiestaBackdrop(Ui ui, PistaKind kind)
    {
        var holder = MalolosUI.Rect(ui.canvas, "Backdrop"); MalolosUI.Stretch(holder); holder.SetAsFirstSibling();
        var baseImg = MalolosUI.Img(holder, "Base", null, new Color32(255, 214, 150, 255), true); MalolosUI.Stretch(baseImg.rectTransform);   // eats taps meant for the run
        var grad = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 64; y++) grad.SetPixel(0, y, Color.Lerp(new Color32(255, 214, 150, 255), new Color32(96, 176, 245, 255), y / 63f));
        grad.Apply();
        var gtex = new GameObject("Sky", typeof(RectTransform), typeof(RawImage)); gtex.transform.SetParent(holder, false);
        MalolosUI.Stretch((RectTransform)gtex.transform); var raw = gtex.GetComponent<RawImage>(); raw.texture = grad; raw.raycastTarget = false;
        textures.Add(grad);
        var d = ui.design; float bleed = MalolosUI.Bleed(d);
        // sun and rays
        var rays = MalolosUI.Rect(d, "Rays"); MalolosUI.PlaceC(rays, 380f, ui.h * .36f, 10f, 10f);
        for (int i = 0; i < 12; i++) Shape(rays, "Ray", null, new Color(1f, 1f, 1f, .10f), 5f, 5f, 70f, 1800f, i * 15f);
        rays.gameObject.AddComponent<PistaSpin>().speed = 6f;
        Shape(d, "Sun", Circle, new Color(1f, .93f, .6f, .55f), 380f, ui.h * .36f, 520f, 520f);
        // banderitas
        for (int row = 0; row < 2; row++)
        {
            float y0 = 26f + row * 70f; int n = 16;
            for (int i = 0; i < n; i++)
            {
                float t = (i + .5f) / n, x = -bleed + t * (760f + bleed * 2f), y = y0 + 34f * 4f * t * (1f - t);
                var fl = Shape(d, "Flag", Tri, Festival[(i + row * 3) % Festival.Length], x, y + 22f, 44f, 48f);
                fl.gameObject.AddComponent<PistaSwayUi>().phase = i * .7f;
            }
        }
        // 30 Nov (DON: "improve the environment art"): each screen game gets its own illustrated place behind the crowd
        Environment(d, ui.h, bleed, kind);
        // the crowd: heads and shoulders that bob
        var crowd = MalolosUI.Rect(d, "Crowd"); MalolosUI.PlaceC(crowd, 380f, ui.h - 60f, 760f + bleed * 2f, 140f);
        Shape(d, "Ground", MalolosUI.Rounded, new Color32(92, 150, 70, 255), 380f, ui.h + 40f, 760f + bleed * 2f + 80f, 200f);
        // 30 Nov: the crowd is inked cartoon kids cheering with their arms up (the old block heads read as black dots)
        Color[] tones = { new Color32(232, 178, 132, 255), new Color32(205, 146, 104, 255), new Color32(176, 118, 82, 255), new Color32(240, 196, 156, 255) };
        for (int i = 0; i < 11; i++)
        {
            float x = (i + .5f) / 11f * (760f + bleed * 2f);
            var fan = MalolosUI.Rect(crowd, "Fan"); MalolosUI.PlaceC(fan, x, 44f + (i % 2) * 16f, 10f, 10f);
            float up = i % 3 == 0 ? 170f : i % 3 == 1 ? 140f : 30f;
            DrawKid(fan, .62f, Festival[i % Festival.Length], Shorts, up, i % 2 == 0 ? 165f : 25f, false, i % 2, tones[i % tones.Length]).GetComponent<PistaKidLife>().cheer = true;
            fan.gameObject.AddComponent<PistaBob>().phase = i * 1.3f;
        }
    }
    // ============================================================================================ screen-game environments (30 Nov)
    // Drawn from UI shapes in the game's flat cartoon style: inked outlines on the near things, a light haze on the far ones so the
    // game pieces in front stay the brightest. Palosebo = the town plaza, Palayok = a barrio yard, Tumbang Preso = a barrio street.
    static readonly Color Haze = new Color32(206, 222, 244, 255);
    static Color Hz(Color c, float k = .18f) => Color.Lerp(c, Haze, k);
    static void Env(Transform d, string n, Sprite sp, Color c, float x, float y, float w, float h, float rot = 0f, bool ink = false)
    {
        if (ink) Shape(d, n + "Ink", sp, Hz(Ink, .35f), x, y, w + 6f, h + 6f, rot);
        Shape(d, n, sp, c, x, y, w, h, rot);
    }
    static void Environment(RectTransform d, float h, float bleed, PistaKind kind)
    {
        float G = h - 140f, W = 760f + bleed * 2f, x0 = -bleed;
        // clouds drifting slowly across the sky
        for (int i = 0; i < 4; i++)
        {
            var cl = MalolosUI.Rect(d, "Cloud"); MalolosUI.PlaceC(cl, x0 + (i + .3f) / 4f * W, 250f + (i % 2) * 90f, 10f, 10f);
            float s = i % 2 == 0 ? 1f : .75f;
            foreach (var (cx, cy, r) in new[] { (-50f, 10f, 70f), (0f, -10f, 90f), (55f, 8f, 66f), (100f, 18f, 46f) })
                Shape(cl, "Puff", Circle, new Color(1f, 1f, 1f, .92f), 5f + cx * s, 5f + cy * s, r * s * 1.3f, r * s);
            Shape(cl, "Base", MalolosUI.Rounded, new Color(1f, 1f, 1f, .92f), 5f + 20f * s, 5f + 30f * s, 220f * s, 40f * s);
            cl.gameObject.AddComponent<PistaDriftUi>().speed = 6f + i * 3f;
        }
        // far hills (the Sierra Madre is east of Malolos), two layers
        Env(d, "HillFar", Circle, Hz(new Color32(120, 170, 150, 255), .25f), x0 + W * .25f, G - 230f, W * .8f, 260f);
        Env(d, "HillFar2", Circle, Hz(new Color32(120, 170, 150, 255), .25f), x0 + W * .8f, G - 210f, W * .7f, 230f);
        Env(d, "HillNear", Circle, Hz(new Color32(104, 168, 110, 255), .15f), x0 + W * .55f, G - 150f, W * 1.1f, 220f);
        switch (kind)
        {
            case PistaKind.Palayok: BarrioYard(d, G, W, x0); break;
            case PistaKind.TumbangPreso: BarrioStreet(d, G, W, x0); break;
            default: TownPlaza(d, G, W, x0); break;
        }
    }

    // Palosebo: a town plaza - a cream church with a bell tower, bahay na bato with capiz windows, lamp posts with string lights
    static void TownPlaza(Transform d, float G, float W, float x0)
    {
        Color stone = new Color32(226, 208, 176, 255), cream = new Color32(246, 233, 206, 255), trim = new Color32(214, 186, 140, 255), terra = new Color32(196, 92, 62, 255);
        Color wood = new Color32(150, 92, 52, 255), capiz = new Color32(252, 242, 214, 255), dark = new Color32(92, 64, 52, 255), leaf = new Color32(84, 156, 78, 255);
        // plaza floor with stone joints
        Env(d, "Plaza", null, Hz(stone, .1f), x0 + W * .5f, G + 10f, W + 40f, 80f);
        for (int k = 0; k < 4; k++) Env(d, "Joint", null, Hz(trim, .1f), x0 + W * .5f, G - 26f + k * 20f, W + 40f, 3f);
        // trees behind
        foreach (float tx in new[] { 300f, 380f, 470f }) { Env(d, "TreeTrunk", MalolosUI.Rounded, Hz(dark), tx, G - 60f, 16f, 90f); Env(d, "Tree", Circle, Hz(leaf), tx, G - 140f, 120f, 110f, 0f, true); Env(d, "TreeLight", Circle, Hz(Color.Lerp(leaf, Color.white, .2f)), tx - 18f, G - 156f, 60f, 50f); }
        // the church (left): nave facade with a pediment, a three-tier bell tower
        float cx = 150f, fb = G - 20f;
        Env(d, "RoofBack", Tri, Hz(terra), cx + 60f, fb - 300f, 270f, 100f, 180f, true);
        Env(d, "Facade", null, Hz(cream), cx + 60f, fb - 130f, 230f, 260f, 0f, true);
        Env(d, "Pediment", Tri, Hz(cream), cx + 60f, fb - 296f, 244f, 76f, 180f, true);
        for (int k = 0; k < 3; k++) Env(d, "Band", null, Hz(trim), cx + 60f, fb - 60f - k * 80f, 232f, 8f);
        Env(d, "Door", MalolosUI.Rounded, Hz(wood), cx + 60f, fb - 50f, 64f, 100f, 0f, true);
        Env(d, "DoorArch", Circle, Hz(wood), cx + 60f, fb - 100f, 64f, 50f);
        foreach (float wx in new[] { cx + 5f, cx + 115f }) { Env(d, "Window", MalolosUI.Rounded, Hz(dark), wx, fb - 170f, 30f, 50f); Env(d, "WinArch", Circle, Hz(dark), wx, fb - 195f, 30f, 26f); }
        Env(d, "Rose", Circle, Hz(new Color32(240, 196, 92, 255)), cx + 60f, fb - 285f, 30f, 30f, 0f, true);
        float tx0 = cx - 85f;
        Env(d, "Tower1", null, Hz(cream), tx0, fb - 120f, 90f, 240f, 0f, true);
        Env(d, "Tower2", null, Hz(cream), tx0, fb - 290f, 74f, 110f, 0f, true);
        Env(d, "Tower3", null, Hz(cream), tx0, fb - 380f, 58f, 70f, 0f, true);
        Env(d, "Dome", Circle, Hz(terra), tx0, fb - 418f, 62f, 40f, 0f, true);
        Env(d, "Cross", null, Hz(dark), tx0, fb - 452f, 6f, 34f); Env(d, "CrossBar", null, Hz(dark), tx0, fb - 458f, 20f, 6f);
        Env(d, "Bell", Circle, Hz(new Color32(214, 170, 60, 255)), tx0, fb - 292f, 30f, 36f);
        Env(d, "BellArch", MalolosUI.Rounded, Hz(dark), tx0, fb - 285f, 40f, 60f);
        Env(d, "Bell2", Circle, Hz(new Color32(214, 170, 60, 255)), tx0, fb - 282f, 26f, 30f);
        // bahay na bato row (right): stone ground floor, wooden upper floor with capiz windows, terracotta roof
        for (int i = 0; i < 3; i++)
        {
            float x = 470f + i * 160f, top = fb - 210f - (i % 2) * 20f;
            Env(d, "Roof", Tri, Hz(terra), x, top - 34f, 186f, 70f, 180f, true);
            Env(d, "Upper", null, Hz(wood), x, top + 50f, 168f, 100f, 0f, true);
            for (int k = 0; k < 4; k++) { Env(d, "Capiz", null, Hz(capiz), x - 60f + k * 40f, top + 50f, 30f, 66f); Env(d, "CapizGrid", null, Hz(trim), x - 60f + k * 40f, top + 50f, 30f, 3f); Env(d, "CapizGridV", null, Hz(trim), x - 60f + k * 40f, top + 50f, 3f, 66f); }
            Env(d, "Lower", null, Hz(stone), x, top + 150f, 156f, 100f, 0f, true);
            Env(d, "LowerArch", MalolosUI.Rounded, Hz(dark), x, top + 168f, 50f, 64f);
            Env(d, "Plant", Circle, Hz(new Color32(230, 90, 140, 255)), x + 56f, top + 102f, 34f, 22f);
        }
        // lamp posts with string lights across
        float[] lamps = { 270f, 600f };
        foreach (float lx in lamps) { Env(d, "Post", MalolosUI.Rounded, Hz(new Color32(40, 70, 60, 255)), lx, G - 110f, 10f, 200f, 0f, true); Env(d, "Lamp", Circle, new Color32(255, 226, 150, 255), lx, G - 214f, 26f, 30f, 0f, true); }
        for (int k = 0; k <= 14; k++)
        {
            float t = k / 14f, x = Mathf.Lerp(lamps[0], lamps[1], t), y = G - 206f + 40f * 4f * t * (1f - t);
            Shape(d, "Bulb", Circle, Festival[k % Festival.Length], x, y, 12f, 14f);
        }
    }

    // Palayok: a barrio yard - two nipa huts on stilts, coconut palms, banana plants, a bamboo fence and a dirt yard
    static void BarrioYard(Transform d, float G, float W, float x0)
    {
        Color dirt = new Color32(222, 178, 124, 255), bamboo = new Color32(214, 182, 110, 255), weave = new Color32(188, 150, 88, 255), thatch = new Color32(206, 160, 72, 255);
        Color thatchD = new Color32(170, 124, 50, 255), trunk = new Color32(150, 110, 70, 255), frond = new Color32(70, 150, 70, 255), banana = new Color32(110, 180, 80, 255);
        Env(d, "Yard", null, Hz(dirt, .08f), x0 + W * .5f, G + 10f, W + 40f, 80f);
        for (int k = 0; k < 10; k++) Shape(d, "Tuft", Tri, Hz(new Color32(96, 160, 70, 255), .1f), x0 + (k + .5f) / 10f * W, G - 22f + (k % 3) * 8f, 26f, 20f, 180f);
        // coconut palms at both sides, leaning out
        foreach (var (px, lean) in new[] { (40f, -8f), (720f, 9f), (300f, -4f) })
        {
            for (int k = 0; k < 7; k++) Env(d, "Trunk", MalolosUI.Rounded, Hz(k % 2 == 0 ? trunk : Color.Lerp(trunk, Color.black, .12f)), px + lean * k * .9f, G - 30f - k * 44f, 22f, 48f, lean, k == 0);
            float topX = px + lean * 6.3f, topY = G - 330f;
            for (int k = 0; k < 7; k++) { var f = MalolosUI.Rect(d, "Frond"); MalolosUI.PlaceC(f, topX, topY, 10f, 10f); f.localRotation = Quaternion.Euler(0f, 0f, -90f + k * 30f); Env(f, "Leaf", MalolosUI.Rounded, Hz(frond), 75f, 5f, 140f, 22f, 8f, true); f.gameObject.AddComponent<PistaSwayUi>().phase = k; }
            foreach (float nx in new[] { -10f, 10f }) Env(d, "Coconut", Circle, Hz(new Color32(110, 140, 50, 255)), topX + nx, topY + 16f, 22f, 22f, 0f, true);
        }
        // nipa huts on stilts (left and right)
        foreach (float hx in new[] { 140f, 600f })
        {
            float floorY = G - 70f;
            foreach (float sx in new[] { -70f, 0f, 70f }) Env(d, "Stilt", null, Hz(bamboo), hx + sx, floorY + 34f, 12f, 70f, 0f, true);
            Env(d, "Walls", null, Hz(bamboo), hx, floorY - 70f, 190f, 130f, 0f, true);
            for (int k = 0; k < 6; k++) Env(d, "Weave", null, Hz(weave), hx, floorY - 125f + k * 22f, 188f, 4f);
            Env(d, "Window", null, Hz(new Color32(90, 60, 40, 255)), hx - 40f, floorY - 84f, 54f, 44f, 0f, true);
            Env(d, "Shutter", null, Hz(weave), hx - 40f, floorY - 116f, 64f, 14f, -6f);
            Env(d, "Door", null, Hz(new Color32(110, 74, 46, 255)), hx + 50f, floorY - 56f, 44f, 80f, 0f, true);
            Env(d, "Roof", Tri, Hz(thatch), hx, floorY - 186f, 250f, 110f, 180f, true);
            for (int k = 0; k < 9; k++) Shape(d, "Fringe", Tri, Hz(thatchD), hx - 112f + k * 28f, floorY - 126f, 26f, 18f);
            for (int k = 0; k < 4; k++) Env(d, "Rung", null, Hz(bamboo), hx + 50f, floorY + 10f + k * 16f, 40f, 5f);
        }
        // banana plants and a bamboo fence in front
        foreach (float bx in new[] { 330f, 450f })
            for (int k = 0; k < 5; k++) Env(d, "Banana", MalolosUI.Rounded, Hz(banana), bx, G - 80f, 30f, 120f, -50f + k * 25f, true);
        for (int k = 0; k < 26; k++) Env(d, "Fence", MalolosUI.Rounded, Hz(bamboo), x0 + (k + .5f) / 26f * W, G - 30f, 12f, 64f, 0f, true);
        foreach (float ry in new[] { G - 50f, G - 22f }) Env(d, "Rail", null, Hz(Color.Lerp(bamboo, Color.black, .12f)), x0 + W * .5f, ry, W + 20f, 7f);
    }

    // Tumbang Preso: a barrio street - a sari-sari store with a striped awning, houses with GI roofs, a basketball ring, bougainvillea
    static void BarrioStreet(Transform d, float G, float W, float x0)
    {
        Color road = new Color32(196, 186, 170, 255), teal = new Color32(72, 160, 168, 255), gi = new Color32(160, 170, 180, 255), giD = new Color32(126, 136, 148, 255);
        Color[] walls = { new Color32(244, 204, 168, 255), new Color32(200, 222, 240, 255), new Color32(236, 230, 160, 255) };
        Env(d, "Street", null, Hz(road, .08f), x0 + W * .5f, G + 10f, W + 40f, 80f);
        Env(d, "Curb", null, Hz(new Color32(230, 224, 214, 255), .08f), x0 + W * .5f, G - 30f, W + 40f, 10f);
        // power posts and wires
        foreach (float px in new[] { 40f, 520f }) { Env(d, "Pole", MalolosUI.Rounded, Hz(new Color32(120, 110, 100, 255)), px, G - 180f, 14f, 340f, 0f, true); Env(d, "Arm", null, Hz(new Color32(90, 84, 80, 255)), px, G - 330f, 70f, 8f); }
        for (int w = 0; w < 3; w++) for (int k = 0; k < 24; k++)
        {
            float t = k / 23f, x = Mathf.Lerp(40f - 40f, 520f + 300f, t), y = G - 330f + w * 10f + 30f * 4f * t * (1f - t);
            Shape(d, "Wire", null, Hz(new Color32(50, 50, 56, 255), .2f), x, y, 40f, 2f);
        }
        // houses (right) with GI roofs
        for (int i = 0; i < 3; i++)
        {
            float x = 450f + i * 150f, top = G - 230f - (i % 2) * 24f;
            Env(d, "Wall", null, Hz(walls[i % 3]), x, top + 100f, 140f, 200f, 0f, true);
            Env(d, "Roof", Tri, Hz(gi), x, top - 20f, 170f, 60f, 180f, true);
            for (int k = 0; k < 5; k++) Env(d, "Rib", null, Hz(giD), x - 50f + k * 25f, top - 6f, 3f, 34f);
            Env(d, "Win", null, Hz(new Color32(110, 150, 190, 255)), x - 30f, top + 70f, 44f, 50f, 0f, true);
            Env(d, "Grille", null, Hz(Color.white), x - 30f, top + 70f, 44f, 3f);
            Env(d, "Door", null, Hz(new Color32(140, 90, 60, 255)), x + 34f, top + 150f, 40f, 90f, 0f, true);
        }
        // the sari-sari store (left)
        float sx = 160f, st = G - 250f;
        Env(d, "Store", null, Hz(teal), sx, st + 120f, 250f, 240f, 0f, true);
        Env(d, "StoreRoof", Tri, Hz(gi), sx, st - 24f, 290f, 70f, 180f, true);
        Env(d, "Counter", null, Hz(new Color32(60, 50, 50, 255)), sx, st + 110f, 190f, 110f, 0f, true);
        for (int r = 0; r < 3; r++) for (int k = 0; k < 7; k++) Shape(d, "Goods", MalolosUI.Rounded, Hz(Festival[(r * 3 + k) % Festival.Length], .1f), sx - 78f + k * 26f, st + 72f + r * 32f, 18f, 24f);
        for (int k = 0; k < 8; k++) Shape(d, "Bar", null, Hz(new Color32(230, 230, 230, 255)), sx - 84f + k * 24f, st + 110f, 3f, 110f);
        for (int k = 0; k < 8; k++) Env(d, "Awning", null, Hz(k % 2 == 0 ? Red : Color.white), sx - 105f + k * 30f, st + 32f, 30f, 40f, 0f);
        for (int k = 0; k < 8; k++) Shape(d, "AwningTip", Circle, Hz(k % 2 == 0 ? Red : Color.white), sx - 105f + k * 30f, st + 52f, 30f, 18f);
        Env(d, "Bench", null, Hz(new Color32(150, 100, 60, 255)), sx, st + 214f, 200f, 12f, 0f, true);
        // a basketball ring on a post (centre right)
        float bx = 340f;
        Env(d, "BBPost", MalolosUI.Rounded, Hz(new Color32(40, 60, 110, 255)), bx, G - 150f, 14f, 290f, 0f, true);
        Env(d, "Board", null, Hz(Color.white), bx, G - 300f, 96f, 64f, 0f, true);
        Env(d, "Square", null, Hz(Red), bx, G - 292f, 36f, 26f); Env(d, "SquareIn", null, Hz(Color.white), bx, G - 292f, 26f, 18f);
        Env(d, "Rim", Circle, Hz(new Color32(240, 120, 40, 255)), bx, G - 268f, 50f, 12f, 0f, true);
        for (int k = 0; k < 4; k++) Shape(d, "Net", null, Hz(Color.white), bx - 18f + k * 12f, G - 250f, 3f, 26f, (k - 1.5f) * 8f);
        // bougainvillea over a low wall (front)
        Env(d, "LowWall", null, Hz(new Color32(236, 228, 214, 255)), x0 + W * .5f, G - 40f, W + 20f, 40f, 0f, true);
        for (int k = 0; k < 30; k++)
        {
            float x = x0 + (k + .5f) / 30f * W, y = G - 66f + Mathf.Sin(k * 1.7f) * 8f;
            Shape(d, "Leafy", Circle, Hz(new Color32(78, 150, 74, 255)), x, y + 6f, 36f, 26f);
            Shape(d, "Bloom", Circle, Hz(k % 3 == 0 ? new Color32(250, 120, 190, 255) : new Color32(226, 60, 150, 255)), x + 6f, y - 4f, 20f, 16f);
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

    readonly List<Texture2D> textures = new List<Texture2D>();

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
    public const float PaloseboStep = 4.6f, PaloseboSlip = 7.5f;
    static float PaloseboSeconds => Mathf.Max(8f, AgeBand.GateAnswerSeconds);

    IEnumerator PaloseboGame(Ui ui)
    {
        var d = ui.design; float h = ui.h;
        var sub = Stamp(ui, "PALOSEBO!", "TAP FAST! Climb up and grab the prize!");
        var fill = TimerBar(ui, out var secs);
        float top = 470f, bottom = h - 250f;
        // the pole: greasy brown with a shine, drips, and a gold prize bag at the top with a spinning star
        var star = MalolosUI.Rect(d, "Star"); MalolosUI.PlaceC(star, 380f, top - 40f, 10f, 10f);
        for (int i = 0; i < 8; i++) Shape(star, "Beam", MalolosUI.Rounded, new Color(1f, .9f, .4f, .55f), 5f, 5f, 26f, 240f, i * 22.5f);
        star.gameObject.AddComponent<PistaSpin>().speed = 50f;
        Shape(d, "Pole", MalolosUI.Rounded, new Color32(110, 68, 34, 255), 380f, (top + bottom) * .5f + 40f, 46f, bottom - top + 80f);
        Shape(d, "Shine", MalolosUI.Rounded, new Color(1f, .85f, .6f, .35f), 372f, (top + bottom) * .5f + 40f, 10f, bottom - top + 60f);
        for (int i = 0; i < 7; i++) Shape(d, "Drip", Circle, new Color32(70, 42, 20, 255), 380f + (i % 2 == 0 ? -20f : 20f), top + 60f + i * (bottom - top) / 7f, 14f, 22f);
        // 30 Nov polish: the pole gets a gold cap and an inked prize sack with a gathered top, a gold cord and a shine
        Shape(d, "PoleCap", Circle, Gold, 380f, top + 22f, 60f, 26f);
        Shape(d, "BagInk", Circle, new Color32(90, 18, 24, 255), 380f, top - 36f, 142f, 140f);
        Shape(d, "BagTopInk", Tri, new Color32(90, 18, 24, 255), 380f, top - 108f, 96f, 62f, 180f);
        Shape(d, "BagTop", Tri, Red, 380f, top - 106f, 82f, 52f, 180f);
        var bag = Shape(d, "Bag", Circle, Red, 380f, top - 40f, 130f, 130f);
        Shape(bag.transform, "BagShade", Circle, new Color32(170, 30, 36, 255), 76f, 78f, 104f, 96f);
        Shape(bag.transform, "BagFace", Circle, Red, 60f, 60f, 104f, 100f);
        Shape(bag.transform, "Tie", MalolosUI.Rounded, Gold, 65f, 12f, 70f, 22f);
        Shape(bag.transform, "BagShine", Circle, new Color(1f, 1f, 1f, .35f), 36f, 40f, 26f, 20f);
        var bagText = MalolosUI.Text(bag.transform, "+40", 40, MalolosUI.TitleFont, Cream); MalolosUI.PlaceC(bagText.rectTransform, 65f, 72f, 120f, 50f);
        // finish line marker
        Shape(d, "Goal", MalolosUI.Rounded, new Color(1f, .9f, .3f, .9f), 380f, top + 70f, 120f, 8f);
        // the climber: a kid hugging the pole
        var kid = MalolosUI.Rect(d, "Kid"); MalolosUI.PlaceC(kid, 380f, bottom, 10f, 10f);
        var climber = DrawKid(kid, .72f, Red, Shorts, 160f, 160f, false, 0).GetComponent<PistaKidLife>();   // arms up round the pole
        var pct = PillLabel(d, "0%", 36, Gold, 530f, bottom, 130f, 56f);
        var hint = PillLabel(d, "TAP! TAP! TAP!", 60, Gold, 380f, h - 175f, 520f, 96f);
        var tap = TapArea(ui);

        yield return ReadyGo(ui);
        tap.count = 0;
        float total = PaloseboSeconds, left = total, height = 0f, squash = 0f, lastTap = -9f; bool won = false;
        while (left > 0f && !won)
        {
            float dt = Time.unscaledDeltaTime; left -= dt;
            int taps = tap.count; tap.count = 0;
            if (taps > 0)
            {
                height += taps * PaloseboStep; squash = 1f; lastTap = Time.unscaledTime; climber.Pulse();
                AudioManager.PlayAccent(.9f + height * .008f, .22f);
                if (Random.value < .5f) Confetti(ui, new Vector2(380f + Random.Range(-40f, 40f), Mathf.Lerp(bottom, top + 125f, height / 100f)), 2, .4f);
            }
            height = Mathf.Max(0f, height - PaloseboSlip * dt);   // the grease: always sliding down
            if (height >= 100f) { height = 100f; won = true; }
            float y = Mathf.Lerp(bottom, top + 125f, height / 100f);
            kid.anchoredPosition = new Vector2(380f + (Time.unscaledTime - lastTap > .35f && height > 1f ? Mathf.Sin(Time.unscaledTime * 30f) * 3f : 0f), -y);
            squash = Mathf.MoveTowards(squash, 0f, dt * 6f);
            kid.localScale = new Vector3(1f + .12f * squash, 1f - .12f * squash, 1f);
            pct.text = Mathf.RoundToInt(height) + "%"; Root(pct).anchoredPosition = new Vector2(530f, -y);
            Root(hint).localScale = Vector3.one * (1f + .08f * Mathf.Sin(Time.unscaledTime * 12f));
            if (Time.unscaledTime - lastTap > .5f && height > 3f) sub.text = "Madulas! Keep tapping!"; else sub.text = "TAP FAST! Climb up and grab the prize!";
            if (left < 3f) ui.shake = Mathf.Max(ui.shake, 2.5f);
            SetTimer(fill, secs, left, total);
            TickUi(ui, dt);
            yield return null;
        }
        Destroy(tap.gameObject); Root(hint).gameObject.SetActive(false); Root(pct).gameObject.SetActive(false);
        if (won)
        {
            ui.shake = 14f; Confetti(ui, new Vector2(380f, top - 40f), 46, 1.2f); Coins(ui, new Vector2(380f, top - 40f), 16);
            bag.rectTransform.localScale = Vector3.one * 1.3f;
            AudioManager.PlayAccent(1.6f, .7f);
            Pay(40, "palosebo");
            RunFun.Fireworks(3);
            yield return Hold(ui, 2f, BigResult(ui, "PANALO! +40", Gold));
        }
        else
        {
            int consolation = Mathf.Max(2, Mathf.RoundToInt(height / 100f * 12f));
            Pay(consolation, "palosebo");
            AudioManager.PlayAccent(.75f, .5f);
            yield return Hold(ui, 1.8f, BigResult(ui, "KONTI NA LANG! +" + consolation, Cream));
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
        var sub = Stamp(ui, "BASAG-PALAYOK!", "TAP when the pot is over the gold ring!");
        float pivotY = 360f, rope = Mathf.Min(560f, h - 760f), swingY = pivotY + rope;
        Shape(d, "Beam", MalolosUI.Rounded, new Color32(200, 160, 90, 255), 380f, pivotY - 8f, 760f + MalolosUI.Bleed(d) * 2f, 26f);
        // the gold target ring where the pot must be when the stick comes down
        var ring = Shape(d, "Ring", Circle, new Color(1f, .85f, .3f, .35f), 380f, swingY, 210f, 210f);
        Shape(ring.transform, "Hole", Circle, new Color(1f, .97f, .85f, .25f), 105f, 105f, 160f, 160f);
        // the blindfolded kid with a stick
        var kid = MalolosUI.Rect(d, "Kid"); MalolosUI.PlaceC(kid, 380f, h - 260f, 10f, 10f);
        var hitter = DrawKid(kid, 1f, new Color32(40, 120, 220, 255), Shorts, 120f, 150f, true, 0).GetComponent<PistaKidLife>();   // blindfolded, both hands up on the stick
        var stickPivot = MalolosUI.Rect(kid, "StickPivot"); MalolosUI.PlaceC(stickPivot, 40f, 0f, 10f, 10f);
        Shape(stickPivot, "Stick", MalolosUI.Rounded, new Color32(150, 100, 50, 255), 5f, -150f, 22f, 300f);
        stickPivot.localRotation = Quaternion.Euler(0f, 0f, -35f);
        var score = PillLabel(d, "", 36, Cream, 380f, h - 150f, 340f, 64f);
        var tap = TapArea(ui);
        yield return ReadyGo(ui);

        int broken = 0, earned = 0;
        for (int p = 0; p < 3; p++)
        {
            // a new pot drops in on its rope
            var arm = MalolosUI.Rect(d, "PotArm"); MalolosUI.PlaceC(arm, 380f, pivotY, 10f, 10f);
            Shape(arm, "Rope", MalolosUI.Rounded, new Color(.95f, .92f, .85f), 5f, 5f + rope * .5f, 6f, rope);
            // 30 Nov polish: an inked outline, belly shading, a rolled clay lip, a painted dotted band and a paper fringe at the neck
            Shape(arm, "PotInk", Circle, new Color32(74, 36, 22, 255), 5f, 5f + rope, 162f, 142f);
            Shape(arm, "LipInk", MalolosUI.Rounded, new Color32(74, 36, 22, 255), 5f, 5f + rope - 62f, 92f, 34f);
            var pot = Shape(arm, "Pot", Circle, new Color32(196, 100, 52, 255), 5f, 5f + rope, 150f, 130f);
            Shape(pot.transform, "Belly", Circle, new Color32(160, 74, 36, 255), 84f, 82f, 128f, 92f);
            Shape(pot.transform, "Body", Circle, new Color32(204, 108, 58, 255), 70f, 58f, 124f, 100f);
            Shape(pot.transform, "Neck", MalolosUI.Rounded, new Color32(150, 72, 36, 255), 75f, 6f, 70f, 30f);
            Shape(pot.transform, "Lip", MalolosUI.Rounded, new Color32(214, 122, 68, 255), 75f, -2f, 84f, 20f);
            var bandC = Festival[p * 2 % Festival.Length];
            Shape(pot.transform, "Band", MalolosUI.Rounded, bandC, 75f, 66f, 146f, 18f);
            for (int k = 0; k < 7; k++) Shape(pot.transform, "Dot", Circle, new Color(1f, .96f, .85f), 21f + k * 18f, 66f, 8f, 8f);
            for (int k = 0; k < 6; k++) { var fr = Shape(pot.transform, "Fringe", MalolosUI.Rounded, Festival[(p + k) % Festival.Length], 48f + k * 11f, 26f, 9f, 26f, (k - 2.5f) * 9f); fr.gameObject.AddComponent<PistaSwayUi>().phase = k; }
            Shape(pot.transform, "Shine", Circle, new Color(1f, 1f, 1f, .32f), 44f, 42f, 30f, 22f);
            Shape(pot.transform, "Glint", Circle, new Color(1f, 1f, 1f, .5f), 36f, 36f, 9f, 9f);
            score.text = "PALAYOK " + (p + 1) + " / 3";
            for (float a = 0f; a < .35f; a += Time.unscaledDeltaTime) { arm.anchoredPosition = new Vector2(380f, -(pivotY - 400f * (1f - a / .35f))); TickUi(ui, Time.unscaledDeltaTime); yield return null; }
            arm.anchoredPosition = new Vector2(380f, -pivotY);
            tap.count = 0;
            float t = Random.Range(0f, 2f), left = 5.5f; bool swung = false, hit = false;
            float amp = 52f, speed = PotSpeed[p] * (AgeBand.Index == 0 ? .8f : 1f), window = PotWindow[p] * (AgeBand.Index == 0 ? 1.3f : 1f);
            while (left > 0f && !swung)
            {
                float dt = Time.unscaledDeltaTime; left -= dt; t += dt;
                float ang = amp * Mathf.Sin(t * speed);
                arm.localRotation = Quaternion.Euler(0f, 0f, ang);
                ring.color = Mathf.Abs(ang) < window ? new Color(.4f, 1f, .45f, .5f) : new Color(1f, .85f, .3f, .35f);
                if (tap.count > 0) { swung = true; hit = Mathf.Abs(ang) < window; }
                TickUi(ui, dt); yield return null;
            }
            tap.count = 0;
            // the stick comes down
            hitter.Pulse(true);
            for (float a = 0f; a < .14f; a += Time.unscaledDeltaTime) { stickPivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-35f, 12f, a / .14f)); TickUi(ui, Time.unscaledDeltaTime); yield return null; }
            if (hit)
            {
                broken++; palayokBroken = broken; earned += PotCoins[p];
                Vector2 c = PotCentre(d, pot.rectTransform);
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
                var res = BigResult(ui, "BASAG! +" + PotCoins[p], Gold);
                sub.text = p < 2 ? "Next pot is faster!" : "";
                yield return Hold(ui, 1.1f, res); Destroy(Root(res).gameObject);
            }
            else
            {
                AudioManager.PlayAccent(.7f, .45f);
                var res = BigResult(ui, swung ? "SABLAY!" : "SAYANG!", Cream);
                for (float a = 0f; a < .8f; a += Time.unscaledDeltaTime)
                {
                    arm.localRotation = Quaternion.Euler(0f, 0f, arm.localEulerAngles.z + 260f * Time.unscaledDeltaTime);
                    Root(res).anchoredPosition = new Vector2(380f + Mathf.Sin(a * 40f) * 12f * (1f - a / .8f), -ui.h * .5f);
                    TickUi(ui, Time.unscaledDeltaTime); yield return null;
                }
                Destroy(Root(res).gameObject);
            }
            Destroy(arm.gameObject);
            stickPivot.localRotation = Quaternion.Euler(0f, 0f, -35f);
        }
        Destroy(tap.gameObject);
        if (broken == 3)
        {
            Pay(20, "palayok"); earned += 20;
            Confetti(ui, new Vector2(380f, ui.h * .4f), 60, 1.3f); ui.shake = 14f; RunFun.Fireworks(3);
            AudioManager.PlayAccent(1.6f, .7f);
            yield return Hold(ui, 2f, BigResult(ui, "PERFECT! +" + earned, Gold));
        }
        else
        {
            if (broken == 0) { Pay(3, "palayok"); earned = 3; }
            yield return Hold(ui, 1.6f, BigResult(ui, (broken == 0 ? "SUBUKAN ULIT! +" : "AYOS! +") + earned, broken == 0 ? Cream : Gold));
        }
    }

    /// <summary>The pot's centre in design coordinates (x from the left, y DOWN from the top), for effects.</summary>
    static Vector2 PotCentre(RectTransform design, RectTransform pot)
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
        var sub = Stamp(ui, "SIPA!", Application.isMobilePlatform ? "TILT your phone to keep the sipa up!" : "TILT (or arrows / drag) to keep it up!");
        var fill = TimerBar(ui, out var secs);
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
        var count = PillLabel(d, "0", 64, Gold, 640f, 420f, 150f, 100f);
        yield return ReadyGo(ui);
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
                if (dropPause <= 0f) { sx = Random.Range(200f, 560f); sy = 420f; vx = Random.Range(-120f, 120f); vy = 0f; sub.text = "Keep it up!"; }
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
                    count.text = kicks.ToString(); Root(count).localScale = Vector3.one * 1.25f;
                    Confetti(ui, new Vector2(sx, sy), kicks % 5 == 0 ? 26 : 6, kicks % 5 == 0 ? 1f : .5f);
                    AudioManager.PlayAccent(1f + Mathf.Min(kicks, 20) * .03f, .35f);
                    if (kicks == 3 || kicks == SipaGood || kicks == SipaGreat) { ui.shake = 6f; sub.text = kicks >= SipaGreat ? "ASTIG!" : kicks >= SipaGood ? "GALING!" : "Nice! Keep it up!"; }
                }
                if (sy > groundY) { dropPause = .7f; sub.text = "Nahulog! Again!"; AudioManager.PlayAccent(.7f, .4f); ui.shake = 6f; }
            }
            // ---- draw
            kickT = Mathf.MoveTowards(kickT, 0f, dt);
            float k = Mathf.Sin(Mathf.Clamp01(kickT / .22f) * Mathf.PI);
            me.anchoredPosition = new Vector2(px, -(groundY - 150f) + k * 26f);
            me.localScale = new Vector3(1f + k * .08f, 1f - k * .06f + .015f * Mathf.Sin(Time.unscaledTime * 9f), 1f);
            me.localRotation = Quaternion.Euler(0f, 0f, -pv * .012f + k * 8f * Mathf.Sign(sx - px));
            shadow.rectTransform.anchoredPosition = new Vector2(px, -(groundY + 8f));
            Root(count).localScale = Vector3.Lerp(Root(count).localScale, Vector3.one, dt * 8f);
            sipa.anchoredPosition = new Vector2(sx, -sy);
            sipa.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(vx * .05f, -30f, 30f));
            marker.enabled = dropPause <= 0f && vy > 0f;
            marker.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(sx + vx * Mathf.Max(0f, (kickY - sy) / Mathf.Max(200f, vy)), SipaMinX - 30f, SipaMaxX + 30f), -(groundY + 8f));
            DebugSipaPlayerX = px; DebugSipaX = sx; DebugSipaKicks = kicks;
            SetTimer(fill, secs, left, total);
            TickUi(ui, dt);
            yield return null;
        }
        DebugSipaPlayerX = DebugSipaX = -1f;
        int coins = Mathf.Max(2, kicks * 2 + (kicks >= SipaGreat ? 20 : kicks >= SipaGood ? 10 : 0));
        Pay(coins, "sipa");
        if (kicks >= SipaGood) { Confetti(ui, new Vector2(380f, h * .4f), 50, 1.2f); ui.shake = 12f; RunFun.Fireworks(3); AudioManager.PlayAccent(1.6f, .7f); }
        else AudioManager.PlayAccent(kicks > 0 ? 1.2f : .75f, .5f);
        yield return Hold(ui, 1.9f, BigResult(ui, kicks >= SipaGood ? "GALING! " + kicks + " SIPA +" + coins : kicks > 0 ? kicks + " SIPA! +" + coins : "SUBUKAN ULIT! +" + coins, kicks >= SipaGood ? Gold : Cream));
    }

    /// <summary>Tests: where the player and the sipa are in the Sipa game (x of each), or -1 when no Sipa game runs.</summary>
    public static float DebugSipaPlayerX = -1f, DebugSipaX = -1f, DebugSipaSteer = float.NaN; public static int DebugSipaKicks;

    // ============================================================================================ TUMBANG PRESO (world cue + screen game)
    // 23 Nov (DON: "build tumbang preso too", from his Singkaban Laro ng Lahi list): a tin can (lata) on a chalk circle beside the road with a
    // guard. The run pauses: an arrow swings from the thrower's hand - TAP when it points at the lata to throw the tsinelas. TUMBA! = the can
    // flies; then TAP FAST to grab the tsinelas back before the guard resets the can (NAKUHA!) or you are tagged (TAYA!, no bonus). 3 throws,
    // each arrow faster. Hits 10/12/15, a grab +5 each, a perfect game +20.
    static readonly float[] PresoSwing = { 1.9f, 2.5f, 3.1f }, PresoWindow = { 9f, 7.5f, 6f };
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
        // 29 Nov polish: the modelled lata (ribbed tin, red label) and tsinelas; the old blocks if the models are missing
        if (PropModel("EP_Lata", p, new Vector3(x, .03f, 4f), Vector3.one) == null)
        {
            Prim(p, PrimitiveType.Cylinder, new Vector3(x, .7f, 4f), new Vector3(.8f, .68f, .8f), new Color(.78f, .8f, .84f), null, true);
            Prim(p, PrimitiveType.Cylinder, new Vector3(x, .75f, 4f), new Vector3(.82f, .25f, .82f), Red, null, true);
        }
        if (PropModel("EP_Tsinelas", p, new Vector3(x - 1.6f, .02f, 2.2f), Vector3.one, 25f) == null)
            Prim(p, PrimitiveType.Cube, new Vector3(x - 1.6f, .06f, 2.2f), new Vector3(.5f, .08f, 1.1f), new Color(.2f, .45f, .9f), Quaternion.Euler(0f, 25f, 0f));
    }

    IEnumerator PresoGame(Ui ui)
    {
        var d = ui.design; float h = ui.h;
        var sub = Stamp(ui, "TUMBANG PRESO!", "TAP when the arrow points at the lata!");
        float canX = 380f, canY = Mathf.Max(560f, h * .42f), handX = 380f, handY = h - 360f;
        // chalk circle, the lata, the guard
        Shape(d, "Chalk", Circle, new Color(1f, 1f, 1f, .85f), canX, canY + 50f, 260f, 90f);
        Shape(d, "ChalkIn", Circle, new Color(.55f, .5f, .45f, .9f), canX, canY + 50f, 236f, 76f);
        var can = MalolosUI.Rect(d, "Can"); MalolosUI.PlaceC(can, canX, canY, 10f, 10f);
        // 30 Nov polish: an inked tin can with ribs, rims, a fiesta label with a star and a soft shadow
        Shape(can, "Shadow", Circle, new Color(0f, 0f, 0f, .25f), 5f, 60f, 100f, 22f);
        Shape(can, "Ink", MalolosUI.Rounded, new Color32(40, 44, 58, 255), 5f, 5f, 86f, 114f);
        Shape(can, "Body", MalolosUI.Rounded, new Color32(204, 210, 222, 255), 5f, 5f, 76f, 104f);
        Shape(can, "Dark", MalolosUI.Rounded, new Color32(160, 168, 184, 255), 28f, 5f, 26f, 100f);
        for (int k = 0; k < 2; k++) Shape(can, "Rib", MalolosUI.Rounded, new Color32(150, 158, 176, 255), 5f, -32f + k * 74f, 76f, 5f);
        Shape(can, "Label", MalolosUI.Rounded, Red, 5f, 5f, 78f, 42f);
        Shape(can, "LabelEdge", MalolosUI.Rounded, Gold, 5f, -15f, 78f, 4f); Shape(can, "LabelEdge2", MalolosUI.Rounded, Gold, 5f, 25f, 78f, 4f);
        Shape(can, "Star", Circle, Cream, 5f, 5f, 22f, 22f);
        Shape(can, "Top", Circle, new Color32(226, 230, 238, 255), 5f, -47f, 80f, 20f);
        Shape(can, "TopIn", Circle, new Color32(170, 176, 190, 255), 5f, -46f, 62f, 12f);
        Shape(can, "Shine", MalolosUI.Rounded, new Color(1f, 1f, 1f, .55f), -18f, 5f, 9f, 88f);
        var guard = MalolosUI.Rect(d, "Guard"); MalolosUI.PlaceC(guard, canX + 170f, canY - 10f, 10f, 10f);
        DrawKid(guard, .78f, new Color32(150, 60, 170, 255), Shorts, 80f, 80f, false, 1, new Color32(205, 146, 104, 255));   // the taya, arms out guarding the lata
        Vector2 guardHome = guard.anchoredPosition;
        // the thrower at the bottom, with the swinging arrow
        var kid = MalolosUI.Rect(d, "Kid"); MalolosUI.PlaceC(kid, handX, h - 250f, 10f, 10f);
        var thrower = DrawKid(kid, 1f, new Color32(40, 160, 110, 255), Shorts, 20f, 150f, false, 0).GetComponent<PistaKidLife>();   // the thrower, right arm up with the tsinelas
        var arrow = MalolosUI.Rect(d, "Arrow"); MalolosUI.PlaceC(arrow, handX, handY, 10f, 10f);
        float reach = handY - canY - 40f;
        var shaft = Shape(arrow, "Shaft", MalolosUI.Rounded, new Color(1f, 1f, 1f, .9f), 5f, 5f - reach * .5f, 14f, reach);
        var tip = Shape(arrow, "Tip", Tri, Gold, 5f, 5f - reach, 46f, 46f, 180f);
        // 30 Nov polish: an inked rubber tsinelas: dark rim, lighter footbed with a heel dent, and a red V strap with its toe plug
        var slipper = Shape(d, "Tsinelas", MalolosUI.Rounded, new Color32(22, 40, 96, 255), handX, handY, 48f, 92f);
        Shape(slipper.transform, "Sole", MalolosUI.Rounded, new Color32(56, 118, 232, 255), 24f, 46f, 40f, 84f);
        Shape(slipper.transform, "Bed", MalolosUI.Rounded, new Color32(120, 170, 250, 255), 24f, 48f, 30f, 72f);
        Shape(slipper.transform, "Heel", Circle, new Color32(96, 150, 240, 255), 24f, 70f, 22f, 20f);
        Shape(slipper.transform, "StrapL", MalolosUI.Rounded, Red, 16f, 36f, 8f, 34f, 35f);
        Shape(slipper.transform, "StrapR", MalolosUI.Rounded, Red, 32f, 36f, 8f, 34f, -35f);
        Shape(slipper.transform, "Plug", Circle, new Color32(150, 20, 24, 255), 24f, 22f, 10f, 10f);
        var score = PillLabel(d, "", 34, Cream, 380f, h - 110f, 340f, 60f);
        var tap = TapArea(ui);
        yield return ReadyGo(ui);
        int hits = 0, grabs = 0;
        for (int r = 0; r < 3; r++)
        {
            score.text = "TIRA " + (r + 1) + " / 3";
            sub.text = "TAP when the arrow points at the lata!";
            can.anchoredPosition = new Vector2(canX, -canY); can.localRotation = Quaternion.identity; can.gameObject.SetActive(true);
            guard.anchoredPosition = guardHome;
            slipper.rectTransform.anchoredPosition = new Vector2(handX, -handY); slipper.rectTransform.localRotation = Quaternion.identity;
            arrow.gameObject.SetActive(true);
            tap.count = 0;
            float t = Random.Range(0f, 2f), left = 6f, speed = PresoSwing[r] * (AgeBand.Index == 0 ? .8f : 1f), window = PresoWindow[r] * (AgeBand.Index == 0 ? 1.35f : 1f), ang = 0f;
            bool thrown = false;
            while (left > 0f && !thrown)
            {
                float dt = Time.unscaledDeltaTime; left -= dt; t += dt;
                ang = 42f * Mathf.Sin(t * speed);
                arrow.localRotation = Quaternion.Euler(0f, 0f, ang);
                bool aimed = Mathf.Abs(ang) < window;
                tip.color = aimed ? new Color(.4f, 1f, .45f) : Gold; shaft.color = aimed ? new Color(.75f, 1f, .78f, .95f) : new Color(1f, 1f, 1f, .9f);
                if (tap.count > 0) thrown = true;
                TickUi(ui, dt); yield return null;
            }
            tap.count = 0;
            arrow.gameObject.SetActive(false);
            bool hit = thrown && Mathf.Abs(ang) < window;
            // the tsinelas flies along the arrow
            Vector2 from = new Vector2(handX, -handY), dir = Quaternion.Euler(0f, 0f, ang) * Vector2.up;
            Vector2 to = from + dir * (reach + 10f);
            thrower.Pulse(true);
            for (float a = 0f; a < .32f; a += Time.unscaledDeltaTime)
            {
                float k = a / .32f;
                slipper.rectTransform.anchoredPosition = Vector2.Lerp(from, to, k) + Vector2.up * (80f * 4f * k * (1f - k));
                slipper.rectTransform.localRotation = Quaternion.Euler(0f, 0f, k * 720f);
                TickUi(ui, Time.unscaledDeltaTime); yield return null;
            }
            if (!thrown) { var miss0 = BigResult(ui, "SAYANG!", Cream); AudioManager.PlayAccent(.7f, .45f); yield return Hold(ui, .9f, miss0); Destroy(Root(miss0).gameObject); continue; }
            if (!hit)
            {
                AudioManager.PlayAccent(.7f, .45f);
                var miss = BigResult(ui, "SABLAY!", Cream);
                yield return Hold(ui, .9f, miss); Destroy(Root(miss).gameObject);
                continue;
            }
            // TUMBA! the can flies off its circle
            hits++;
            Pay(PresoCoins[r], "tumbang preso");
            ui.shake = 10f; AudioManager.PlayAccent(1.3f + r * .1f, .65f);
            Confetti(ui, new Vector2(canX, canY), 24); Coins(ui, new Vector2(canX, canY), 6 + r * 2);
            var res = BigResult(ui, "TUMBA! +" + PresoCoins[r], Gold);
            Vector2 cv = new Vector2(Random.Range(-260f, 260f), 900f); Vector2 cp = can.anchoredPosition;
            for (float a = 0f; a < .7f; a += Time.unscaledDeltaTime)
            {
                float dt = Time.unscaledDeltaTime; cv.y -= 2600f * dt; cp += cv * dt;
                can.anchoredPosition = cp; can.localRotation = Quaternion.Euler(0f, 0f, a * 900f);
                Root(res).localScale = Vector3.one * (1f + .3f * Mathf.Max(0f, 1f - a * 4f));
                TickUi(ui, dt); yield return null;
            }
            Destroy(Root(res).gameObject);
            // the grab: tap fast while the guard runs to put the can back
            int need = AgeBand.Index == 0 ? 5 : 7, got = 0;
            sub.text = "TAP FAST! Kunin ang tsinelas!";
            var barBg = MalolosUI.Img(d, "GrabBg", MalolosUI.Rounded, new Color32(24, 32, 50, 220)); MalolosUI.PlaceC(barBg.rectTransform, 380f, canY + 150f, 420f, 34f);
            var bar = MalolosUI.Img(barBg.transform, "Fill", MalolosUI.Rounded, new Color(.4f, 1f, .45f));
            var brt = bar.rectTransform; brt.anchorMin = new Vector2(0f, 0f); brt.anchorMax = new Vector2(0f, 1f); brt.pivot = new Vector2(0f, .5f); brt.anchoredPosition = new Vector2(4f, 0f);
            float race = 1.7f; tap.count = 0;
            for (float a = 0f; a < race && got < need; a += Time.unscaledDeltaTime)
            {
                got += tap.count; tap.count = 0;
                brt.sizeDelta = new Vector2(412f * Mathf.Clamp01(got / (float)need), -8f);
                guard.anchoredPosition = Vector2.Lerp(guardHome, new Vector2(canX + 40f, -canY), a / race);
                slipper.rectTransform.anchoredPosition = Vector2.Lerp(to, from, Mathf.Clamp01(got / (float)need));
                TickUi(ui, Time.unscaledDeltaTime); yield return null;
            }
            Destroy(barBg.gameObject);
            if (got >= need)
            {
                grabs++; Pay(PresoGrabCoins, "tumbang preso");
                AudioManager.PlayAccent(1.5f, .55f); Confetti(ui, new Vector2(handX, handY), 18, .7f);
                var ok = BigResult(ui, "NAKUHA! +" + PresoGrabCoins, Gold); yield return Hold(ui, .9f, ok); Destroy(Root(ok).gameObject);
            }
            else
            {
                AudioManager.PlayAccent(.65f, .5f); ui.shake = 6f;
                var tag = BigResult(ui, "TAYA!", new Color(1f, .6f, .55f)); yield return Hold(ui, .9f, tag); Destroy(Root(tag).gameObject);
            }
        }
        Destroy(tap.gameObject);
        int earned = 0; for (int r = 0; r < hits; r++) earned += PresoCoins[r];
        earned += grabs * PresoGrabCoins;
        if (hits == 3 && grabs == 3)
        {
            Pay(PresoPerfect, "tumbang preso"); earned += PresoPerfect;
            Confetti(ui, new Vector2(380f, h * .4f), 60, 1.3f); ui.shake = 14f; RunFun.Fireworks(3); AudioManager.PlayAccent(1.6f, .7f);
            yield return Hold(ui, 2f, BigResult(ui, "PERFECT! +" + earned, Gold));
        }
        else
        {
            if (hits == 0) { Pay(3, "tumbang preso"); earned = 3; }
            yield return Hold(ui, 1.7f, BigResult(ui, (hits == 0 ? "SUBUKAN ULIT! +" : "AYOS! +") + earned, hits == 0 ? Cream : Gold));
        }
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
public sealed class PistaKidLife : MonoBehaviour
{   // 30 Nov (DON: mini-game screens polish): the drawn kids breathe, blink and move their arms; Pulse() = a tap / swing / throw
    public readonly System.Collections.Generic.List<RectTransform> eyes = new System.Collections.Generic.List<RectTransform>();
    public bool cheer;
    readonly System.Collections.Generic.List<(RectTransform t, float z)> arms = new System.Collections.Generic.List<(RectTransform, float)>();
    Vector3 baseScale; float phase, nextBlink, blinkT = -1f, kick; int side; bool both;
    void Start()
    {
        baseScale = transform.localScale; phase = Random.value * 6f; nextBlink = Time.unscaledTime + Random.Range(1f, 3f);
        foreach (Transform c in transform) if (c.name == "Shoulder") arms.Add(((RectTransform)c, c.localEulerAngles.z));
    }
    public void Pulse(bool bothArms = false) { kick = 1f; both = bothArms; side = 1 - side; }
    void Update()
    {
        float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;
        transform.localScale = new Vector3(baseScale.x, baseScale.y * (1f + .02f * Mathf.Sin(t * 3f + phase)), baseScale.z);
        if (eyes.Count > 0)
        {
            if (blinkT < 0f && t > nextBlink) blinkT = 0f;
            float open = 1f;
            if (blinkT >= 0f) { blinkT += dt; open = blinkT < .12f ? Mathf.Lerp(1f, .1f, blinkT / .12f) : Mathf.Lerp(.1f, 1f, (blinkT - .12f) / .1f); if (blinkT > .22f) { blinkT = -1f; nextBlink = t + Random.Range(2f, 4.5f); } }
            foreach (var e in eyes) if (e != null) e.localScale = new Vector3(1f, open, 1f);
        }
        kick = Mathf.MoveTowards(kick, 0f, dt * 5f);
        for (int i = 0; i < arms.Count; i++)
        {
            float sign = i == 0 ? -1f : 1f, sway = (cheer ? 14f * Mathf.Sin(t * 7f + phase + i) : 4f * Mathf.Sin(t * 2f + phase + i * 1.7f));
            float k = (both || i == side) ? kick : 0f;
            arms[i].t.localRotation = Quaternion.Euler(0f, 0f, arms[i].z + sway + sign * 26f * k);
        }
    }
}
public sealed class PistaDriftUi : MonoBehaviour
{   // 30 Nov: clouds drifting across the screen games' sky, wrapping round
    public float speed = 8f; float x0; bool set;
    void Update()
    {
        var rt = (RectTransform)transform; if (!set) { x0 = rt.anchoredPosition.x; set = true; }
        float x = Mathf.Repeat(x0 + Time.unscaledTime * speed + 300f, 1460f) - 300f;
        rt.anchoredPosition = new Vector2(x, rt.anchoredPosition.y);
    }
}
public sealed class PistaBob : MonoBehaviour
{
    public float phase; Vector2 basePos; bool set;
    void Update()
    {
        var rt = (RectTransform)transform; if (!set) { basePos = rt.anchoredPosition; set = true; }
        rt.anchoredPosition = basePos + new Vector2(0f, Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f + phase)) * 22f);
    }
}
