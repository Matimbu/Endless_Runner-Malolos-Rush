using UnityEngine;

/// <summary>
/// 8 Nov 2026 (DON: "visualize the effect on every pickup, make them bigger, gold shine or their own colour"): a sunburst behind a
/// pickup. Two ray layers turning opposite ways and a pulsing bright core, all facing the camera, tinted with the pickup's colour,
/// placed just behind the model so the shine frames it instead of washing over it. Burst() is the collect flash: a short expanding
/// ray flash left in the world where the pickup was taken. Textures and materials live in Resources/PickupFx (built by
/// Tools > Malolos Rush > Pickups: Build Shine FX). Additive quads only: no lights, no particles. Low graphics keeps one ray layer.
/// </summary>
public sealed class PickupShine : MonoBehaviour
{
    static Material raysMat, coreMat;
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    Color color = new Color(1f, .82f, .3f);
    float size = 2.6f;
    Transform follow;
    Transform raysA, raysB, core;
    Renderer ra, rb, rc;
    MaterialPropertyBlock mpb;
    Camera cam;
    float phase;

    /// <summary>Adds (or re-tints) the shine. `follow` = the moving visual to stay centred on (null = this transform). `size` = ray diameter (m).</summary>
    public static PickupShine Attach(GameObject go, Color c, Transform follow = null, float size = 2.6f)
    {
        var s = go.GetComponent<PickupShine>();
        if (s == null) s = go.AddComponent<PickupShine>();
        s.color = c; s.follow = follow; s.size = size;
        s.Build();
        return s;
    }

    static bool LoadMaterials()
    {
        if (raysMat == null) raysMat = Resources.Load<Material>("PickupFx/M_ShineRays");
        if (coreMat == null) coreMat = Resources.Load<Material>("PickupFx/M_ShineCore");
        return raysMat != null && coreMat != null;
    }

    void Build()
    {
        if (raysA != null || !LoadMaterials()) return;
        mpb = new MaterialPropertyBlock();
        phase = Random.value * 10f;
        raysA = Quad("Shine_RaysA", raysMat, out ra);
        raysB = Quad("Shine_RaysB", raysMat, out rb);
        core = Quad("Shine_Core", coreMat, out rc);
        ApplyQuality();
    }

    void OnEnable() { if (raysA != null) { Show(true); ApplyQuality(); } }
    void OnDisable() { if (raysA != null) Show(false); }
    void Show(bool on) { raysA.gameObject.SetActive(on); raysB.gameObject.SetActive(on); core.gameObject.SetActive(on); }

    void ApplyQuality()
    {
        if (rb != null) rb.gameObject.SetActive(GraphicsQuality.Level != GraphicsQuality.Low);
    }

    Transform Quad(string n, Material m, out Renderer r)
    {
        var g = new GameObject(n);   // a bare quad, no collider
        g.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        g.transform.SetParent(transform, false);
        r = g.AddComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return g.transform;
    }

    void Tint(Renderer r, Color c, float k)
    {
        if (r == null) return;
        if (mpb == null) mpb = new MaterialPropertyBlock();   // not kept across a script reload in Play mode
        r.GetPropertyBlock(mpb);
        mpb.SetColor(BaseColor, new Color(c.r * k, c.g * k, c.b * k, 1f));
        r.SetPropertyBlock(mpb);
    }

    void LateUpdate()
    {
        if (raysA == null) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        Vector3 centre = (follow != null ? follow.position : transform.position);
        Vector3 away = (centre - cam.transform.position).normalized;
        Quaternion face = Quaternion.LookRotation(away);
        float t = Time.time + phase;
        float world = 1f / Mathf.Max(transform.lossyScale.x, 1e-4f);
        float pulse = 1f + .08f * Mathf.Sin(t * 5f);

        raysA.position = centre + away * .45f;
        raysA.rotation = face * Quaternion.AngleAxis(t * 40f, Vector3.forward);
        raysA.localScale = Vector3.one * size * pulse * world;
        raysB.position = centre + away * .5f;
        raysB.rotation = face * Quaternion.AngleAxis(-t * 25f + 13f, Vector3.forward);
        raysB.localScale = Vector3.one * size * .8f * world;
        core.position = centre + away * .4f;
        core.rotation = face;
        core.localScale = Vector3.one * size * .55f * (1f + .12f * Mathf.Sin(t * 6f)) * world;

        Tint(ra, color, .95f);
        Tint(rb, Color.Lerp(color, Color.white, .35f), .7f);
        Tint(rc, Color.Lerp(color, Color.white, .5f), 1.1f + .2f * Mathf.Sin(t * 6f));
    }

    // ---------------- collect flash ----------------

    /// <summary>A short flash where a pickup was taken: rays expand to about 4.5 m and fade in a third of a second.</summary>
    public static void Burst(Vector3 position, Color c)
    {
        if (!LoadMaterials()) return;
        var host = BurstHost.Get();
        if (host != null) host.Play(position, c);
    }

    sealed class BurstHost : MonoBehaviour
    {
        static BurstHost instance;
        const int Count = 4; const float Life = .34f;
        readonly Transform[] rays = new Transform[Count], cores = new Transform[Count];
        readonly Renderer[] rr = new Renderer[Count], cr = new Renderer[Count];
        readonly float[] born = new float[Count];
        readonly Vector3[] at = new Vector3[Count];
        readonly Color[] col = new Color[Count];
        MaterialPropertyBlock mpb;
        int next;

        public static BurstHost Get()
        {
            if (instance != null) return instance;
            var g = new GameObject("PickupShine_Bursts");
            instance = g.AddComponent<BurstHost>();
            instance.Init();
            return instance;
        }

        void Init()
        {
            mpb = new MaterialPropertyBlock();
            var mesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            for (int i = 0; i < Count; i++)
            {
                rays[i] = Make("BurstRays" + i, raysMat, mesh, out rr[i]);
                cores[i] = Make("BurstCore" + i, coreMat, mesh, out cr[i]);
                born[i] = -99f;
            }
        }

        Transform Make(string n, Material m, Mesh mesh, out Renderer r)
        {
            var g = new GameObject(n);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.transform.SetParent(transform, false);
            r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = m; r.enabled = false;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return g.transform;
        }

        public void Play(Vector3 p, Color c)
        {
            if (rr[0] == null) Init();
            int i = next; next = (next + 1) % Count;
            born[i] = Time.time; at[i] = p; col[i] = c;
            rr[i].enabled = cr[i].enabled = true;
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            for (int i = 0; i < Count; i++)
            {
                if (rr[i] == null || cr[i] == null || !rr[i].enabled) continue;   // (a script reload in Play mode drops the pool)
                float k = (Time.time - born[i]) / Life;
                if (k >= 1f || cam == null) { rr[i].enabled = cr[i].enabled = false; continue; }
                Vector3 away = (at[i] - cam.transform.position).normalized;
                Quaternion face = Quaternion.LookRotation(away);
                float grow = Mathf.Lerp(1.2f, 4.5f, 1f - (1f - k) * (1f - k));
                float fade = 1f - k * k;
                rays[i].position = at[i] + away * .3f;
                rays[i].rotation = face * Quaternion.AngleAxis(k * 90f, Vector3.forward);
                rays[i].localScale = Vector3.one * grow;
                cores[i].position = at[i] + away * .25f;
                cores[i].rotation = face;
                cores[i].localScale = Vector3.one * grow * .6f;
                Set(rr[i], col[i], 1.3f * fade);
                Set(cr[i], Color.Lerp(col[i], Color.white, .6f), 1.6f * fade);
            }
        }

        void Set(Renderer r, Color c, float k)
        {
            if (mpb == null) mpb = new MaterialPropertyBlock();
            r.GetPropertyBlock(mpb);
            mpb.SetColor(BaseColor, new Color(c.r * k, c.g * k, c.b * k, 1f));
            r.SetPropertyBlock(mpb);
        }
    }
}
