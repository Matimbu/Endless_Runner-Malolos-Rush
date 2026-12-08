using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// The temporary college-lobby set for the opening cutscene: a raised lobby (reception desk, TV board, clocks, plants, glass wall),
/// a blue glass entrance, and a short stair run down to the road. Built from primitives in Rounded Style 03 colours, only while the intro
/// plays, and destroyed with it. Everything is placed in road space: s metres along the run direction, lat metres to the right, y above the road.
/// </summary>
public sealed class OpeningStage
{
    // lobby floor height and stair layout (road space, relative to the start line)
    public const float LobbyY = 1.2f, StairTop = -45f, TreadDepth = 1.125f, Rise = 0.15f, LobbyBack = -58f, Half = 6.5f;
    public const int Treads = 7;
    public const float DoorS = StairTop;                      // glass entrance frame sits on the top stair edge
    public static string SchoolName = "STI COLLEGE MALOLOS";

    public GameObject Root { get; private set; }
    readonly Vector3 O, F, R; readonly float groundY;
    readonly Dictionary<Color, Material> mats = new();
    static Shader shader;

    public OpeningStage(Vector3 origin, Vector3 forward, Vector3 right, float ground) { O = origin; F = forward; R = right; groundY = ground; }

    /// <summary>Height of the walking surface at s (lobby floor, stair treads, then the road). Treads step down with a short eased drop.</summary>
    public static float FloorY(float s)
    {
        if (s <= StairTop) return LobbyY;
        float u = (s - StairTop) / TreadDepth;
        if (u >= Treads) return 0f;
        int n = Mathf.FloorToInt(u); float frac = u - n;
        float top = LobbyY - Rise * (n + 1), prev = LobbyY - Rise * n;
        return Mathf.Lerp(top, prev, 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(frac / .3f)));
    }

    public Vector3 W(float s, float lat, float y) => O + F * s + R * lat + Vector3.up * (groundY + y);

    Material Mat(Color c, float smooth = .12f)
    {
        if (mats.TryGetValue(c, out var m)) return m;
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        m = new Material(shader) { color = c };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        return mats[c] = m;
    }

    GameObject Prim(PrimitiveType type, string name, Color c, float smooth = .12f)
    {
        var g = GameObject.CreatePrimitive(type); g.name = name; g.transform.SetParent(Root.transform, true);
        Object.Destroy(g.GetComponent<Collider>());
        var r = g.GetComponent<Renderer>(); r.sharedMaterial = Mat(c, smooth); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        return g;
    }

    GameObject Box(string name, float s0, float s1, float l0, float l1, float y0, float y1, Color c, float smooth = .12f)
    {
        var g = Prim(PrimitiveType.Cube, name, c, smooth);
        g.transform.SetPositionAndRotation(W((s0 + s1) * .5f, (l0 + l1) * .5f, (y0 + y1) * .5f), Quaternion.LookRotation(F));
        g.transform.localScale = new Vector3(Mathf.Abs(l1 - l0), Mathf.Abs(y1 - y0), Mathf.Abs(s1 - s0));
        return g;
    }

    void Bar(string name, float sa, float ya, float sb, float yb, float lat, float thick, Color c)
    {
        var a = W(sa, lat, ya); var b = W(sb, lat, yb);
        var g = Prim(PrimitiveType.Cube, name, c, .3f);
        g.transform.SetPositionAndRotation((a + b) * .5f, Quaternion.LookRotation((b - a).normalized, Vector3.up));
        g.transform.localScale = new Vector3(thick, thick, (b - a).magnitude);
    }

    void Plant(float s, float lat, float y, float scale = 1f)
    {
        var pot = Prim(PrimitiveType.Cylinder, "PlantPot", new Color(.8f, .78f, .72f)); pot.transform.position = W(s, lat, y + .18f * scale);
        pot.transform.localScale = new Vector3(.42f, .18f, .42f) * scale;
        var leaf = new Color(.22f, .6f, .25f);
        for (int i = 0; i < 4; i++)
        {
            var l = Prim(PrimitiveType.Sphere, "Leaf", i % 2 == 0 ? leaf : new Color(.3f, .72f, .3f));
            float a = i * 1.57f; l.transform.position = W(s + Mathf.Cos(a) * .16f * scale, lat + Mathf.Sin(a) * .16f * scale, y + (.55f + i * .1f) * scale);
            l.transform.localScale = new Vector3(.4f, .5f, .4f) * scale;
        }
    }

    TextMeshPro Label(string text, float size, Color c, Vector3 pos, Vector3 facing, float width = 3f)
    {
        var go = new GameObject("Label_" + text, typeof(RectTransform)); go.transform.SetParent(Root.transform, true);
        var t = go.AddComponent<TextMeshPro>();
        t.font = MalolosUI.TitleFont; t.text = text; t.fontSize = size; t.color = c; t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap; t.rectTransform.sizeDelta = new Vector2(width, .6f);
        go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(-facing, Vector3.up));      // TMP text reads on its back-facing side, so look away from the viewer
        return t;
    }

    public void Build()
    {
        Root = new GameObject("Intro_Stage");
        Color yellow = new(1f, .8f, .12f), blue = new(.1f, .27f, .72f), navy = new(.07f, .13f, .3f), cream = new(.86f, .85f, .82f),
              glass = new(.62f, .82f, .96f), white = new(.96f, .96f, .97f), grey = new(.62f, .64f, .68f), darkGrey = new(.28f, .3f, .35f);
        float top = LobbyY + 4f;

        // ---- raised lobby floor and walls
        Box("Floor", LobbyBack, StairTop, -Half, Half, 0f, LobbyY, cream, .55f);
        for (float s = LobbyBack + 1.5f; s < StairTop; s += 3f) Box("FloorLine", s, s + .06f, -Half, Half, LobbyY + .005f, LobbyY + .012f, new Color(.7f, .7f, .72f), .4f);
        Box("BackWall", LobbyBack - .3f, LobbyBack, -Half, Half, LobbyY, top, yellow);
        Box("BackBand", LobbyBack, LobbyBack + .05f, -Half, Half, LobbyY, LobbyY + .9f, blue);
        Box("LeftWall", LobbyBack, StairTop, -Half - .3f, -Half, LobbyY, top, yellow);
        Box("LeftBand", LobbyBack, StairTop, -Half, -Half + .05f, LobbyY, LobbyY + .9f, blue);
        // right wall: blue glass with white mullions
        Box("RightGlass", LobbyBack, StairTop, Half, Half + .1f, LobbyY, top, glass, .85f);
        for (float s = LobbyBack; s <= StairTop + .01f; s += 2.5f) Box("Mullion", s - .08f, s + .08f, Half - .05f, Half + .15f, LobbyY, top, white);
        Box("RightBase", LobbyBack, StairTop, Half - .05f, Half + .15f, LobbyY, LobbyY + .8f, blue);

        // ---- entrance: blue frame, wide open doorway, glass side panels, name sign
        Box("DoorHeader", StairTop - .35f, StairTop + .25f, -2.6f, 2.6f, LobbyY + 3.1f, top, blue);
        Box("DoorPillarL", StairTop - .35f, StairTop + .25f, -2.6f, -1.9f, LobbyY, LobbyY + 3.1f, blue);
        Box("DoorPillarR", StairTop - .35f, StairTop + .25f, 1.9f, 2.6f, LobbyY, LobbyY + 3.1f, blue);
        Box("GlassL", StairTop - .1f, StairTop, -Half, -2.6f, LobbyY, top, glass, .85f);
        Box("GlassR", StairTop - .1f, StairTop, 2.6f, Half, LobbyY, top, glass, .85f);
        Box("DoorLeaf1", StairTop - .6f, StairTop - .55f, -1.9f, -.9f, LobbyY, LobbyY + 3f, glass, .85f).transform.Rotate(0, 70f, 0);
        Box("DoorLeaf2", StairTop - .6f, StairTop - .55f, .9f, 1.9f, LobbyY, LobbyY + 3f, glass, .85f).transform.Rotate(0, -70f, 0);
        Label(SchoolName, 2.2f, white, W(StairTop - .37f, 0, LobbyY + 3.75f), -F, 5f);          // reads from inside the lobby
        Label(SchoolName, 2.2f, white, W(StairTop + .27f, 0, LobbyY + 3.75f), F, 5f);           // and from the stairs

        // ---- reception along the yellow wall: desk, TV board, clocks
        Box("DeskBody", LobbyBack + 2.5f, LobbyBack + 8.5f, -Half + .9f, -Half + 2.2f, LobbyY, LobbyY + 1.05f, navy);
        Box("DeskTop", LobbyBack + 2.4f, LobbyBack + 8.6f, -Half + .8f, -Half + 2.3f, LobbyY + 1.05f, LobbyY + 1.15f, white, .5f);
        Box("Monitor", LobbyBack + 4.5f, LobbyBack + 5.1f, -Half + 1.3f, -Half + 1.4f, LobbyY + 1.15f, LobbyY + 1.6f, darkGrey);
        Box("TVBoard", LobbyBack + 2.5f, LobbyBack + 7.5f, -Half + .02f, -Half + .12f, LobbyY + 2.2f, LobbyY + 3.4f, new Color(.08f, .3f, .85f), .6f);
        string[] lines = { "CASHIER", "ACCOUNTING", "ADMISSION", "ADMIN" };
        for (int i = 0; i < lines.Length; i++) Label(lines[i], 1.6f, white, W(LobbyBack + 5f, -Half + .14f, LobbyY + 3.15f - i * .28f), R, 3.6f);
        string[] cities = { "Manila", "Tokyo", "New York" };
        for (int i = 0; i < 3; i++)
        {
            var clock = Prim(PrimitiveType.Cylinder, "Clock", white, .4f);
            clock.transform.SetPositionAndRotation(W(LobbyBack + 3.2f + i * 1.7f, -Half + .1f, LobbyY + 3.95f), Quaternion.LookRotation(R) * Quaternion.Euler(90, 0, 0));
            clock.transform.localScale = new Vector3(.8f, .05f, .8f);
            Box("ClockHand", LobbyBack + 3.15f + i * 1.7f, LobbyBack + 3.25f + i * 1.7f, -Half + .16f, -Half + .2f, LobbyY + 3.95f, LobbyY + 4.3f, navy);
            Label(cities[i], .9f, navy, W(LobbyBack + 3.2f + i * 1.7f, -Half + .14f, LobbyY + 3.4f), R, 1.4f);
        }

        // ---- greenery and a bench
        Plant(LobbyBack + 1f, Half - 1f, LobbyY, 1.2f); Plant(StairTop - 1.2f, -Half + 1f, LobbyY, 1.2f); Plant(StairTop - 1.2f, Half - 1f, LobbyY, 1.2f);
        Box("BenchSeat", LobbyBack + 4f, LobbyBack + 7f, Half - 1.5f, Half - .9f, LobbyY + .45f, LobbyY + .55f, new Color(.55f, .36f, .2f));
        Box("BenchLegA", LobbyBack + 4.1f, LobbyBack + 4.3f, Half - 1.4f, Half - 1f, LobbyY, LobbyY + .45f, darkGrey);
        Box("BenchLegB", LobbyBack + 6.7f, LobbyBack + 6.9f, Half - 1.4f, Half - 1f, LobbyY, LobbyY + .45f, darkGrey);

        // ---- the stairs down to the road: treads, low side walls, handrails, planters
        for (int n = 0; n < Treads; n++)
        {
            float s0 = StairTop + n * TreadDepth, s1 = s0 + TreadDepth, ty = LobbyY - Rise * (n + 1);
            Box("Tread" + n, s0, s1, -3.4f, 3.4f, 0f, ty, grey, .25f);
            Box("SideL" + n, s0, s1, -3.9f, -3.4f, 0f, ty + .55f, new Color(.5f, .52f, .56f));
            Box("SideR" + n, s0, s1, 3.4f, 3.9f, 0f, ty + .55f, new Color(.5f, .52f, .56f));
        }
        float yTop = LobbyY + .55f + .3f, yBot = LobbyY - Rise * Treads + .85f, sEnd = StairTop + Treads * TreadDepth;
        foreach (float lat in new[] { -3.65f, 3.65f, 0f })
            Bar("Rail", StairTop, yTop, sEnd, yBot, lat, .09f, darkGrey);
        Plant(StairTop + 1f, -4.5f, LobbyY, 1.4f); Plant(StairTop + 1f, 4.5f, LobbyY, 1.4f);
        Plant(sEnd + .6f, -4.5f, 0f, 1.4f); Plant(sEnd + .6f, 4.5f, 0f, 1.4f);

        // a soft warm light so the interior is not just sun and shadow
        var lightGo = new GameObject("LobbyLight", typeof(Light)); lightGo.transform.SetParent(Root.transform, true);
        lightGo.transform.position = W(-51.5f, 0, LobbyY + 4.2f);
        var l = lightGo.GetComponent<Light>(); l.type = LightType.Point; l.range = 14f; l.intensity = 2.2f; l.color = new Color(1f, .96f, .88f); l.shadows = LightShadows.None;
    }

    public void Destroy() { if (Root != null) Object.Destroy(Root); foreach (var m in mats.Values) if (m != null) Object.Destroy(m); mats.Clear(); }
}
