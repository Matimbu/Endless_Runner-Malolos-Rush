using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>30 Nov 2026 (Claude Code, DON: landmarks "arrival moment"): as the runner comes up to a landmark showcase, a welcome arch
/// stands over the road ~35 m before it - bamboo posts, a cream board "MALIGAYANG PAGDATING!" with the landmark's name, two Philippine
/// flags and flag-colour bunting - and the cheering crowd (RunFun) lines the street when no event is using it. Decoration only: no colliders,
/// nothing saved in the scene, removed once passed. Built at runtime on GamePlay load (finds the LandmarkShowcaseTriggers).</summary>
public sealed class LandmarkArrival : MonoBehaviour
{
    static readonly Dictionary<string, string> Names = new Dictionary<string, string>
    {
        ["Showcase_Barasoain"] = "BARASOAIN CHURCH", ["Showcase_CasaReal"] = "CASA REAL DE MALOLOS", ["Showcase_MalolosCathedral"] = "MALOLOS CATHEDRAL",
        ["Showcase_BahayPaaralan"] = "BAHAY PAARALAN", ["Showcase_BautistaHouse"] = "BAHAY NI BAUTISTA",
    };
    readonly List<(Transform t, string title)> marks = new List<(Transform, string)>();
    public const bool RoadArch = false;   // true = the 3D welcome arch over the road (kept, switched off)
    PlayerController player; GameObject arch; Transform archFor; float archAlong; Material lit; MaterialPropertyBlock mpb;
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly Color Blue = new Color(.0f, .22f, .66f), RedF = new Color(.81f, .07f, .15f), White = new Color(.97f, .97f, .95f), Sun = new Color(.99f, .82f, .09f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnLoaded; SceneManager.sceneLoaded += OnLoaded;
        OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }
    static void OnLoaded(Scene s, LoadSceneMode m)
    {
        if (s.name != "GamePlay" || FindFirstObjectByType<LandmarkArrival>() != null) return;
        var go = new GameObject("LandmarkArrival"); SceneManager.MoveGameObjectToScene(go, s); go.AddComponent<LandmarkArrival>();
    }

    void Start()
    {
        foreach (var trig in FindObjectsByType<LandmarkShowcaseTrigger>(FindObjectsSortMode.None))
            if (Names.TryGetValue(trig.name, out var title)) marks.Add((trig.transform, title));
    }

    void Update()
    {
        if (player == null) { player = FindFirstObjectByType<PlayerController>(); if (player == null) return; }
        Vector3 pp = player.transform.position, f = player.ForwardDirection;
        if (arch != null)
        {   // gone once passed (or the run turned away / restarted)
            float a = Vector3.Dot(arch.transform.position - pp, f);
            if (a < -12f || a > 220f || player.IsGameOver) { Destroy(arch); arch = null; archFor = null; }
            return;
        }
        if (archFor != null && Vector3.Dot(archFor.position - pp, f) < -30f) archFor = null;   // passed: it can show again next run
        foreach (var (t, title) in marks)
        {
            if (t == null || t == archFor) continue;
            Vector3 d = t.position - pp; float ahead = Vector3.Dot(d, f), side = Vector3.Dot(d, player.RightDirection);
            if (ahead < 70f || ahead > 140f || Mathf.Abs(side) > 14f) continue;
            float at = Mathf.Max(ahead - 35f, 45f);
            Vector3 centre = pp + f * at; centre -= player.RightDirection * Vector3.Dot(pp - player.SegmentOrigin, player.RightDirection); centre.y = player.SegmentOrigin.y;
            archFor = t;
            // 30 Nov (DON: "not arch in the road, just a HUD like an arch design"): the landmark name shows as the ZoneBanner HUD
            if (RoadArch) Build(centre, f, title); else ZoneBanner.Show(title, "PAMANA NG MALOLOS");
            RunHighlights.Reached(title);
            if (!ThemedEvents.Busy && !RunMechanics.Busy && !PistaGames.Busy)
                RunFun.CrowdAlong(centre - f * 14f, f, player.RightDirection, player.LaneDistance * 1.5f + 2.6f, 0f, 5f);
            break;
        }
    }

    GameObject Prim(PrimitiveType type, Transform parent, Vector3 lp, Vector3 s, Color c, Quaternion? rot = null)
    {
        if (lit == null) { lit = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true }; }
        if (mpb == null) mpb = new MaterialPropertyBlock();
        var g = GameObject.CreatePrimitive(type); Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false); g.transform.localPosition = lp; g.transform.localScale = s; if (rot.HasValue) g.transform.localRotation = rot.Value;
        var mr = g.GetComponent<MeshRenderer>(); mr.sharedMaterial = lit; mpb.SetColor(BaseColorId, c); mr.SetPropertyBlock(mpb);
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }

    void Build(Vector3 centre, Vector3 f, string title)
    {
        arch = new GameObject("LandmarkArrivalArch"); var t = arch.transform; t.SetPositionAndRotation(centre, Quaternion.LookRotation(f, Vector3.up));
        arch.AddComponent<PooledObject>(); arch.SetActive(false);
        float half = player.LaneDistance * 1.5f + 2.6f;
        Color bamboo = new Color(.78f, .68f, .32f), cream = new Color(.98f, .94f, .82f);
        foreach (float x in new[] { -half, half })
        {
            Prim(PrimitiveType.Cylinder, t, new Vector3(x, 3.4f, 0f), new Vector3(.36f, 3.4f, .36f), bamboo);
            for (int k = 0; k < 5; k++) Prim(PrimitiveType.Cylinder, t, new Vector3(x, .9f + k * 1.25f, 0f), new Vector3(.42f, .04f, .42f), Color.Lerp(bamboo, Color.black, .25f));
            Prim(PrimitiveType.Sphere, t, new Vector3(x, 6.95f, 0f), Vector3.one * .55f, Sun);
            // a Philippine flag on each post: blue over red, white triangle with the golden sun
            var flag = new GameObject("Flag").transform; flag.SetParent(t, false); flag.localPosition = new Vector3(x + Mathf.Sign(x) * .2f, 6.1f, 0f);
            flag.localRotation = Quaternion.Euler(0f, x > 0f ? 180f : 0f, 0f);
            Prim(PrimitiveType.Cube, flag, new Vector3(.75f, .25f, 0f), new Vector3(1.4f, .5f, .04f), Blue);
            Prim(PrimitiveType.Cube, flag, new Vector3(.75f, -.25f, 0f), new Vector3(1.4f, .5f, .04f), RedF);
            Prim(PrimitiveType.Cube, flag, new Vector3(.22f, 0f, -.01f), new Vector3(.5f, .5f, .05f), White, Quaternion.Euler(0f, 0f, 45f));
            Prim(PrimitiveType.Sphere, flag, new Vector3(.18f, 0f, -.04f), new Vector3(.16f, .16f, .04f), Sun);
            flag.gameObject.AddComponent<PistaBreathe>();
        }
        Prim(PrimitiveType.Cylinder, t, new Vector3(0f, 6.3f, 0f), new Vector3(.32f, half + .3f, .32f), bamboo, Quaternion.Euler(0f, 0f, 90f));
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 5.35f, -.05f), new Vector3(7.4f, 1.55f, .14f), cream);
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 5.35f, -.02f), new Vector3(7.7f, 1.8f, .1f), Blue);
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 4.42f, -.03f), new Vector3(7.7f, .12f, .1f), RedF);
        // the lettering is baked into a texture on the board (a lit quad), so it bends with the world like the board itself
        var face = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(face.GetComponent<Collider>());
        face.transform.SetParent(t, false); face.transform.localPosition = new Vector3(0f, 5.35f, -.13f); face.transform.localScale = new Vector3(7.2f, 1.45f, 1f);
        if (faceMat != null) Destroy(faceMat);
        faceMat = new Material(Shader.Find("Universal Render Pipeline/Lit")); faceMat.SetTexture("_BaseMap", BoardTexture(title)); faceMat.SetColor("_BaseColor", Color.white); faceMat.SetFloat("_Smoothness", .1f);
        var fr = face.GetComponent<MeshRenderer>(); fr.sharedMaterial = faceMat; fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        // bunting in the flag colours under the board
        for (int k = 0; k <= 14; k++)
        {
            float x = -half + k * (half * 2f / 14f), sag = .45f * (1f - Mathf.Pow(x / half, 2f));
            Color c = k % 4 == 0 ? Blue : k % 4 == 1 ? RedF : k % 4 == 2 ? White : Sun;
            Prim(PrimitiveType.Cube, t, new Vector3(x, 4.05f - sag, 0f), new Vector3(.34f, .34f, .03f), c, Quaternion.Euler(0f, 0f, 45f));
        }
        arch.SetActive(true);   // the bend adapter swaps the materials now
        WorldBendRuntimeMaterials.Prepare(arch);   // 10 Dec: explicit too
        RunFx.Shout(title + "!", MalolosUI.Yellow);
    }

    Material faceMat;
    readonly Dictionary<string, Texture2D> boards = new Dictionary<string, Texture2D>();
    /// <summary>Renders the two lines of the board once per landmark (a hidden orthographic camera on an unused layer) into a texture.</summary>
    Texture2D BoardTexture(string title)
    {
        if (boards.TryGetValue(title, out var cached) && cached != null) return cached;
        const int Layer = 29, W = 1440, H = 290;
        var root = new GameObject("BoardBake"); root.transform.position = new Vector3(0f, -4000f, 0f);
        Line(root.transform, "MALIGAYANG PAGDATING!", new Vector3(0f, .36f, 0f), RedF, new Vector2(7.0f, .55f), Layer);
        Line(root.transform, title, new Vector3(0f, -.22f, 0f), Blue, new Vector2(7.0f, .78f), Layer);
        var cam = new GameObject("BoardBakeCam").AddComponent<Camera>(); cam.transform.SetParent(root.transform, false); cam.transform.localPosition = new Vector3(0f, 0f, -5f);
        cam.orthographic = true; cam.orthographicSize = .725f; cam.aspect = 7.2f / 1.45f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.98f, .94f, .82f);
        cam.cullingMask = 1 << Layer; cam.nearClipPlane = .1f; cam.farClipPlane = 20f; cam.enabled = false;
        var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt; cam.Render();
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(true, true);
        RenderTexture.active = prev; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt);
        Destroy(root);
        boards[title] = tex;
        return tex;
    }
    static void Line(Transform parent, string text, Vector3 lp, Color c, Vector2 box, int layer)
    {
        var go = new GameObject("Line", typeof(RectTransform)); go.layer = layer; go.transform.SetParent(parent, false); go.transform.localPosition = lp;
        var tm = go.AddComponent<TextMeshPro>(); tm.text = text; tm.font = MalolosUI.TitleFont; tm.color = c; tm.alignment = TextAlignmentOptions.Center;
        tm.rectTransform.sizeDelta = box; tm.enableAutoSizing = true; tm.fontSizeMin = 1f; tm.fontSizeMax = 12f; tm.ForceMeshUpdate();
    }
    void OnDestroy() { if (faceMat != null) Destroy(faceMat); foreach (var b in boards.Values) if (b != null) Destroy(b); }
}
