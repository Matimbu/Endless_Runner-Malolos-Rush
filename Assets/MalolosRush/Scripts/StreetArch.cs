using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>30 Nov 2026 (Claude Code; a panelist: "an arch or something so the player knows where we are when running, be fancy"):
/// a street gateway at the start of each named street (Resources/StreetArch_Layout.json, Tools > Malolos Rush > Street Arches: Place):
/// cream pillars on brick bases with gold finials, a red beam under an arched crest with a golden sun, a navy and gold name board
/// (lettering baked into its texture so it bends with the world), hanging parol lanterns and bunting. Built when the runner is
/// 25-150 m away on the same street, removed once passed. Decoration only: no colliders, nothing saved in the scene.</summary>
public sealed class StreetArch : MonoBehaviour
{
    [System.Serializable] class Gate { public float x, z, dx, dz; public string title, sub; }
    [System.Serializable] class Layout { public List<Gate> gates = new List<Gate>(); }

    const float Half = 9.3f;   // pillars stand just past the road edge
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly Color Cream = new Color(.96f, .91f, .80f), Brick = new Color(.66f, .30f, .22f), Gold = new Color(1f, .78f, .22f),
        Red = new Color(.74f, .12f, .14f), Navy = new Color(.09f, .14f, .30f), Shade = new Color(.82f, .76f, .64f);
    Layout layout; PlayerController player; GameObject arch; Gate built; Material lit, face; MaterialPropertyBlock mpb;
    readonly Dictionary<string, Texture2D> boards = new Dictionary<string, Texture2D>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnLoaded; SceneManager.sceneLoaded += OnLoaded;
        OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }
    static void OnLoaded(Scene s, LoadSceneMode m)
    {
        if (s.name != "GamePlay" || FindFirstObjectByType<StreetArch>() != null) return;
        var json = Resources.Load<TextAsset>("StreetArch_Layout"); if (json == null) return;
        var go = new GameObject("StreetArches"); SceneManager.MoveGameObjectToScene(go, s);
        go.AddComponent<StreetArch>().layout = JsonUtility.FromJson<Layout>(json.text);
    }

    /// <summary>30 Nov (DON: "not arch in the road, just a HUD like an arch design"): false = the street name shows as the ZoneBanner HUD
    /// when the runner enters the street; true = the 3D road gateway below.</summary>
    public const bool RoadGateways = false;
    Gate current;

    void Update()
    {
        if (layout == null) return;
        if (player == null) { player = FindFirstObjectByType<PlayerController>(); if (player == null) return; }
        Vector3 pp = player.transform.position, f = player.ForwardDirection;
        if (!RoadGateways)
        {   // the street the runner is on = the named street whose start lies closest behind, along the same direction
            if (player.IsGameOver) { current = null; return; }
            Gate best = null; float bestAhead = -1e9f;
            foreach (var g in layout.gates)
            {
                var dir = new Vector3(g.dx, 0f, g.dz); if (Vector3.Dot(dir, f) < .92f) continue;
                Vector3 d = new Vector3(g.x, pp.y, g.z) - pp; float ahead = Vector3.Dot(d, f), side = Vector3.Dot(d, player.RightDirection);
                if (ahead > 4f || ahead < -900f || Mathf.Abs(side) > 12f) continue;
                if (ahead > bestAhead) { bestAhead = ahead; best = g; }
            }
            if (best != null && best != current) { current = best; ZoneBanner.Show(best.title, best.sub); RunHighlights.Reached(best.title); }
            return;
        }
        if (arch != null)
        {
            float a = Vector3.Dot(arch.transform.position - pp, f);
            if (a < -12f || a > 260f || player.IsGameOver) { Destroy(arch); arch = null; }
            return;
        }
        foreach (var g in layout.gates)
        {
            var dir = new Vector3(g.dx, 0f, g.dz); if (Vector3.Dot(dir, f) < .92f) continue;
            var pos = new Vector3(g.x, player.SegmentOrigin.y, g.z); Vector3 d = pos - pp;
            float ahead = Vector3.Dot(d, f), side = Vector3.Dot(d, player.RightDirection);
            if (g == built && ahead > -5f) continue;
            if (ahead < 25f || ahead > 150f || Mathf.Abs(side) > 10f) continue;
            Build(pos, dir, g); built = g; break;
        }
    }

    /// <summary>Tests: builds gateway i where it stands (any runner position) and returns its position and street direction.</summary>
    public bool DebugShow(int i, out Vector3 pos, out Vector3 dir)
    {
        pos = dir = Vector3.zero;
        if (layout == null || i < 0 || i >= layout.gates.Count) return false;
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (arch != null) Destroy(arch);
        var g = layout.gates[i]; dir = new Vector3(g.dx, 0f, g.dz); pos = new Vector3(g.x, 0f, g.z);
        Build(pos, dir, g); built = g; return true;
    }
    public int DebugCount => layout != null ? layout.gates.Count : 0;

    GameObject Prim(PrimitiveType type, Transform parent, Vector3 lp, Vector3 s, Color c, Quaternion? rot = null)
    {
        if (lit == null) lit = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
        if (mpb == null) mpb = new MaterialPropertyBlock();
        var g = GameObject.CreatePrimitive(type); Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false); g.transform.localPosition = lp; g.transform.localScale = s; if (rot.HasValue) g.transform.localRotation = rot.Value;
        var mr = g.GetComponent<MeshRenderer>(); mr.sharedMaterial = lit; mpb.SetColor(BaseColorId, c); mr.SetPropertyBlock(mpb);
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }

    void Build(Vector3 pos, Vector3 dir, Gate g)
    {
        arch = new GameObject("StreetGateway"); var t = arch.transform; t.SetPositionAndRotation(pos, Quaternion.LookRotation(dir, Vector3.up));
        arch.AddComponent<PooledObject>(); arch.SetActive(false);
        foreach (float x in new[] { -Half, Half })
        {
            Prim(PrimitiveType.Cube, t, new Vector3(x, .6f, 0f), new Vector3(1.5f, 1.2f, 1.5f), Brick);                  // brick base
            Prim(PrimitiveType.Cube, t, new Vector3(x, 1.25f, 0f), new Vector3(1.6f, .14f, 1.6f), Shade);
            Prim(PrimitiveType.Cube, t, new Vector3(x, 4.1f, 0f), new Vector3(1.05f, 5.6f, 1.05f), Cream);               // pillar
            for (int k = 0; k < 3; k++) Prim(PrimitiveType.Cube, t, new Vector3(x, 2.4f + k * 1.6f, -.54f), new Vector3(.7f, .08f, .04f), Shade);
            Prim(PrimitiveType.Cube, t, new Vector3(x, 7f, 0f), new Vector3(1.4f, .3f, 1.4f), Shade);                     // capital
            Prim(PrimitiveType.Cube, t, new Vector3(x, 7.45f, 0f), new Vector3(.7f, .7f, .7f), Gold, Quaternion.Euler(45f, 45f, 0f));
            Prim(PrimitiveType.Sphere, t, new Vector3(x, 8.05f, 0f), Vector3.one * .42f, Gold);                           // finial
            // a parol lantern hanging off the inner side of each pillar
            float lx = x - Mathf.Sign(x) * 1.1f;
            Prim(PrimitiveType.Cube, t, new Vector3(lx, 5.6f, -.2f), new Vector3(.04f, .6f, .04f), Navy);
            var star = new GameObject("Parol").transform; star.SetParent(t, false); star.localPosition = new Vector3(lx, 4.95f, -.2f);
            Color pc = x < 0f ? Gold : new Color(.95f, .35f, .55f);
            for (int k = 0; k < 4; k++) Prim(PrimitiveType.Cube, star, Vector3.zero, new Vector3(.75f, .16f, .07f), pc, Quaternion.Euler(0f, 0f, k * 45f));
            Prim(PrimitiveType.Sphere, star, Vector3.zero, new Vector3(.26f, .26f, .1f), new Color(1f, .96f, .75f));
            star.gameObject.AddComponent<PistaBreathe>();
        }
        // red beam and an arched cream crest with a golden sun in the middle
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 6.75f, 0f), new Vector3(Half * 2f + 1.2f, .55f, .9f), Red);
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 6.43f, -.46f), new Vector3(Half * 2f + 1.2f, .1f, .04f), Gold);
        for (int k = 0; k <= 20; k++)
        {
            float u = k / 20f, x = Mathf.Lerp(-Half + .6f, Half - .6f, u), y = 7.15f + 1.05f * Mathf.Sin(Mathf.PI * u);
            Prim(PrimitiveType.Cube, t, new Vector3(x, (7.05f + y) * .5f, 0f), new Vector3(Half * 2f / 20f + .05f, y - 7.05f + .2f, .6f), Cream);
        }
        var sun = new GameObject("Sun").transform; sun.SetParent(t, false); sun.localPosition = new Vector3(0f, 8.05f, -.35f);
        Prim(PrimitiveType.Cylinder, sun, Vector3.zero, new Vector3(.95f, .06f, .95f), Gold, Quaternion.Euler(90f, 0f, 0f));
        for (int k = 0; k < 8; k++) Prim(PrimitiveType.Cube, sun, Vector3.zero, new Vector3(1.75f, .16f, .05f), Gold, Quaternion.Euler(0f, 0f, k * 22.5f));
        // the name board: navy with a gold frame, lettering baked into a lit texture (bends with the world)
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 5.45f, -.05f), new Vector3(9.4f, 1.85f, .16f), Gold);
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>());
        q.transform.SetParent(t, false); q.transform.localPosition = new Vector3(0f, 5.45f, -.14f); q.transform.localScale = new Vector3(9.1f, 1.6f, 1f);
        if (face != null) Destroy(face);
        face = new Material(Shader.Find("Universal Render Pipeline/Lit")); face.SetTexture("_BaseMap", Board(g.title, g.sub)); face.SetColor("_BaseColor", Color.white); face.SetFloat("_Smoothness", .15f);
        var fr = q.GetComponent<MeshRenderer>(); fr.sharedMaterial = face; fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        foreach (float sx in new[] { -1f, 1f }) Prim(PrimitiveType.Cube, t, new Vector3(sx * 3.2f, 6.15f, -.05f), new Vector3(.06f, .5f, .06f), Gold);
        // bunting under the board
        for (int k = 0; k <= 18; k++)
        {
            float x = -Half + .7f + k * ((Half - .7f) * 2f / 18f), sag = .5f * (1f - Mathf.Pow(x / Half, 2f));
            Color c = k % 3 == 0 ? Red : k % 3 == 1 ? Gold : new Color(.2f, .45f, .85f);
            Prim(PrimitiveType.Cube, t, new Vector3(x, 4.1f - sag, 0f), new Vector3(.36f, .36f, .03f), c, Quaternion.Euler(0f, 0f, 45f));
        }
        arch.SetActive(true);   // the bend adapter swaps the materials now
        WorldBendRuntimeMaterials.Prepare(arch);   // 10 Dec: explicit too
    }

    /// <summary>The board's two lines, rendered once per street by a hidden orthographic camera on an unused layer.</summary>
    Texture2D Board(string title, string sub)
    {
        if (boards.TryGetValue(title, out var cached) && cached != null) return cached;
        const int Layer = 29, W = 1820, H = 320;
        var root = new GameObject("GateBoardBake"); root.transform.position = new Vector3(0f, -4100f, 0f);
        Line(root.transform, title, new Vector3(0f, .16f, 0f), Cream, new Vector2(8.8f, .82f), Layer);
        Line(root.transform, sub, new Vector3(0f, -.5f, 0f), Gold, new Vector2(6f, .4f), Layer);
        var cam = new GameObject("GateBoardCam").AddComponent<Camera>(); cam.transform.SetParent(root.transform, false); cam.transform.localPosition = new Vector3(0f, 0f, -5f);
        cam.orthographic = true; cam.orthographicSize = .8f; cam.aspect = 9.1f / 1.6f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Navy;
        cam.cullingMask = 1 << Layer; cam.nearClipPlane = .1f; cam.farClipPlane = 20f; cam.enabled = false;
        var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt; cam.Render();
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(true, true);
        RenderTexture.active = prev; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt);
        Destroy(root);
        boards[title] = tex; return tex;
    }
    static void Line(Transform parent, string text, Vector3 lp, Color c, Vector2 box, int layer)
    {
        var go = new GameObject("Line", typeof(RectTransform)); go.layer = layer; go.transform.SetParent(parent, false); go.transform.localPosition = lp;
        var tm = go.AddComponent<TextMeshPro>(); tm.text = text; tm.font = MalolosUI.TitleFont; tm.color = c; tm.alignment = TextAlignmentOptions.Center;
        tm.rectTransform.sizeDelta = box; tm.enableAutoSizing = true; tm.fontSizeMin = 1f; tm.fontSizeMax = 14f; tm.ForceMeshUpdate();
    }
    void OnDestroy() { if (face != null) Destroy(face); if (lit != null) Destroy(lit); foreach (var b in boards.Values) if (b != null) Destroy(b); }
}
