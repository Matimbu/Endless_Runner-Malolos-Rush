using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 21 Nov 2026 (DON: "an event zone after the first loop, maybe a baha"): the BAHA (flood) event.
/// Every lap after the first one (LandmarkZoneManager.OnLapCompleted), it starts to rain and a "BAHA!" banner warns the runner. LeadIn metres later
/// brown flood water rises over the streets for FloodLength metres:
///  - the runner wades (a little slower, SpeedFactor) and splashes at every step, lane change and landing;
///  - moving traffic planned inside the flood is stalled ("tirik") with its hazard lights blinking (RoadSpawner.Plan asks Floods());
///  - jump pads come much more often, so the run turns into hopping over and onto the stalled cars (RoadSpawner.JumpPadStep);
///  - after the flood the water drains, the rain stops and "HUMUPA NA ANG BAHA!" pays a bonus with fireworks and the cheering crowd.
/// The water is one disc mesh that follows the runner (Resources/Baha/M_BahaWater, BentLit: it curves with the world and needs no new shader).
/// Created once per run scene by RelicSetHUD (Baha.Ensure).
/// </summary>
public sealed class Baha : MonoBehaviour
{
    public static Baha Instance { get; private set; }
    public const float LeadIn = 140f, FloodLength = 450f, WadeSpeed = .9f;
    const float Depth = .3f, Below = -.45f, Radius = 150f;

    public static void Ensure()
    {
        if (Instance != null) return;
        var go = new GameObject("Baha");
        Instance = go.AddComponent<Baha>();
        var cv = ShowcaseQuiz.MakeCanvas(go); cv.sortingOrder = 184;   // under the run effects (190) and the Lakas meter (186)
        var gr = go.GetComponent<GraphicRaycaster>(); if (gr != null) gr.enabled = false;   // never eats a swipe or a tap
        Instance.BuildUi();
    }

    /// <summary>True when a row at this run distance (PlayerController.CurrentDistance units) lies in the flooded stretch.</summary>
    public static bool Floods(float runDistance) => Instance != null && Instance.floodFrom >= 0f && runDistance >= Instance.floodFrom - 10f && runDistance <= Instance.floodTo;
    /// <summary>The runner's speed factor while wading (1 outside the flood).</summary>
    public static float SpeedFactor => Instance != null && Instance.wading ? WadeSpeed : 1f;
    public static bool Active => Instance != null && Instance.floodFrom >= 0f;

    PlayerController player; LandmarkZoneManager zones;
    float floodFrom = -1f, floodTo = -1f, lastDistance, level, rain, baseY;
    bool wading, warned, ended;

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (zones != null) zones.OnLapCompleted -= OnLap;
        if (waterMat != null) Destroy(waterMat);
    }

    void OnLap(int completed) { if (completed >= 1) StartNow(LeadIn); }

    /// <summary>Starts a flood 'leadIn' metres ahead (the lap event uses LeadIn). Public for tests.</summary>
    public void StartNow(float leadIn)
    {
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (player == null || player.IsGameOver) return;
        floodFrom = player.CurrentDistance + leadIn; floodTo = floodFrom + FloodLength;
        warned = false; ended = false;
        baseY = player.transform.position.y;
    }

    void Update()
    {
        if (player == null) { player = FindFirstObjectByType<PlayerController>(); if (player == null) return; baseY = player.transform.position.y; }
        if (zones == null && LandmarkZoneManager.Instance != null) { zones = LandmarkZoneManager.Instance; zones.OnLapCompleted += OnLap; }
        if (player.CurrentDistance + 5f < lastDistance) ResetRun();   // a new run: the distance dropped
        lastDistance = player.CurrentDistance;
        float dt = Time.deltaTime, d = player.CurrentDistance;
        bool live = !player.IsGameOver && Time.timeScale > 0f && !SceneLoader.IsGameplaySuspended;

        // the phases
        float waterTarget = 0f, rainTarget = 0f;
        if (floodFrom >= 0f)
        {
            if (!warned && live) { warned = true; ShowBanner("BAHA!", "Tirik ang mga sasakyan, tumalon sa bubong!"); RunFx.FlashScreen(new Color(.55f, .7f, .9f), .18f); AudioManager.PlayAccent(.7f, .6f); }
            rainTarget = d < floodTo + 40f ? 1f : 0f;
            waterTarget = d >= floodFrom - 30f && d <= floodTo ? 1f : 0f;   // starts rising just before the stretch, so it is up when the runner gets there
            if (d > floodTo && !ended && live)
            {
                ended = true;
                int bonus = 300 * Lakas.Multiplier;
                GameManager.Instance?.AddBonusScore(bonus);
                ShowBanner("HUMUPA NA ANG BAHA!", "Nakaligtas ka! +" + bonus);
                RunFun.Fireworks(4); RunFun.Crowd();
                AudioManager.PlayAccent(1.3f, .6f);
            }
            if (ended && level <= 0f && rain <= 0f) { floodFrom = floodTo = -1f; }
        }
        level = Mathf.MoveTowards(level, waterTarget, dt / 3f);   // rises and drains over 3 s
        rain = Mathf.MoveTowards(rain, rainTarget, dt / 2.5f);

        bool wade = live && level > .6f && waterTarget > 0f;
        if (wade != wading) { wading = wade; PowerUpManager.Instance?.RefreshSpeed(); }

        TickWater(dt);
        TickRain(Time.unscaledDeltaTime, live);
        TickBanner(Time.unscaledDeltaTime);
        if (live && level > .6f) TickSplashes();
    }

    void ResetRun()
    {
        floodFrom = floodTo = -1f; level = 0f; rain = 0f; ended = false; warned = false;
        if (wading) { wading = false; PowerUpManager.Instance?.RefreshSpeed(); }
        bannerT = -1f; if (banner != null) banner.gameObject.SetActive(false);
        if (water != null) water.enabled = false;
    }

    // ===================================================================================  WATER
    MeshRenderer water; Material waterMat; bool waterTried;
    static readonly int BaseMapST = Shader.PropertyToID("_BaseMap_ST");

    bool InitWater()
    {
        if (waterTried) return water != null;
        waterTried = true;
        var asset = Resources.Load<Material>("Baha/M_BahaWater");
        if (asset == null) { Debug.LogWarning("[Baha] Resources/Baha/M_BahaWater missing: run Malolos Rush > Gameplay > Build Baha Water"); return false; }
        waterMat = new Material(asset) { name = "M_BahaWater (run)" };
        var go = new GameObject("BahaWater");
        go.AddComponent<MeshFilter>().sharedMesh = Disc();
        water = go.AddComponent<MeshRenderer>(); water.sharedMaterial = waterMat;
        water.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; water.receiveShadows = true;
        water.enabled = false;
        return true;
    }

    /// <summary>A flat disc, dense near the centre (the bend and the ripples need vertices there), sparse at the rim.</summary>
    static Mesh Disc()
    {
        float[] rings = { 0f, 2f, 4f, 6f, 9f, 12f, 16f, 20f, 25f, 30f, 36f, 43f, 51f, 60f, 70f, 82f, 95f, 110f, 130f, Radius };
        const int seg = 48;
        var v = new Vector3[1 + (rings.Length - 1) * seg]; var uv = new Vector2[v.Length]; var nrm = new Vector3[v.Length];
        var tris = new int[seg * 3 + (rings.Length - 2) * seg * 6];
        v[0] = Vector3.zero; uv[0] = Vector2.zero; nrm[0] = Vector3.up;
        for (int r = 1; r < rings.Length; r++)
        for (int s = 0; s < seg; s++)
        {
            float a = s * Mathf.PI * 2f / seg; int i = 1 + (r - 1) * seg + s;
            v[i] = new Vector3(Mathf.Cos(a) * rings[r], 0f, Mathf.Sin(a) * rings[r]);
            uv[i] = new Vector2(v[i].x, v[i].z) / 6f; nrm[i] = Vector3.up;
        }
        int t = 0;
        for (int s = 0; s < seg; s++) { tris[t++] = 0; tris[t++] = 1 + (s + 1) % seg; tris[t++] = 1 + s; }
        for (int r = 1; r < rings.Length - 1; r++)
        for (int s = 0; s < seg; s++)
        {
            int a = 1 + (r - 1) * seg + s, b = 1 + (r - 1) * seg + (s + 1) % seg, c = a + seg, e = b + seg;
            tris[t++] = a; tris[t++] = b; tris[t++] = c;
            tris[t++] = b; tris[t++] = e; tris[t++] = c;
        }
        var m = new Mesh { name = "BahaDisc" }; m.vertices = v; m.uv = uv; m.normals = nrm; m.triangles = tris;
        m.RecalculateTangents();
        m.bounds = new Bounds(Vector3.zero, new Vector3(Radius * 2f, 20f, Radius * 2f));
        return m;
    }

    void TickWater(float dt)
    {
        if (level <= 0f) { if (water != null && water.enabled) water.enabled = false; return; }
        if (!InitWater()) return;
        if (!water.enabled) water.enabled = true;
        // the surface follows the road under the runner (not a roof, not a jump)
        Vector3 p = player.transform.position;
        if (!player.IsAirborne && !player.IsOnRoof) baseY = Mathf.Lerp(baseY, p.y, Mathf.Clamp01(dt * 2f));
        float ease = level * level * (3f - 2f * level);
        water.transform.position = new Vector3(p.x, baseY + Mathf.Lerp(Below, Depth, ease), p.z);
        // the ripples stay put in the world while the disc follows the runner, and drift slowly with the current
        float tx = p.x / 6f + Time.time * .02f, tz = p.z / 6f + Time.time * .035f;
        waterMat.SetVector(BaseMapST, new Vector4(1f, 1f, tx, tz));
    }

    // ===================================================================================  SPLASHES
    float nextStep; int lastLane = -1; bool wasAir;

    void TickSplashes()
    {
        Vector3 feet = player.transform.position;
        bool inWater = !player.IsOnRoof && feet.y < (water != null ? water.transform.position.y + .15f : baseY + .5f);
        bool air = player.IsAirborne;
        if (!air && wasAir && inWater) RunFx.Splash(feet, 16, true);       // landing in the water
        else if (air && !wasAir && inWater) RunFx.Splash(feet, 8, false);  // take-off
        wasAir = air;
        int lane = player.CurrentLaneIndex;
        if (lastLane >= 0 && lane != lastLane && inWater && !air) RunFx.Splash(feet, 10, false);
        lastLane = lane;
        if (!air && inWater && Time.time >= nextStep) { nextStep = Time.time + .1f; RunFx.Splash(feet, 2, false); }
    }

    // ===================================================================================  RAIN (screen streaks + a grey storm tint)
    struct Drop { public RectTransform rt; public Image img; public Vector2 pos; public float speed, life; public bool on; }
    Drop[] drops; Image tint; RectTransform rainRoot; float rainCarry;
    static readonly Vector2 RainDir = new Vector2(-.26f, -1f).normalized;

    void TickRain(float dt, bool live)
    {
        tint.color = new Color(.22f, .28f, .36f, .16f * rain);
        tint.gameObject.SetActive(rain > .01f);
        if (!live && rain > 0f) return;   // paused: the streaks freeze with the game
        float w = rainRoot.rect.width, h = rainRoot.rect.height;
        if (rain > .01f)
        {
            rainCarry += dt * rain * (GraphicsQuality.Level == GraphicsQuality.Low ? 45f : 90f);
            while (rainCarry >= 1f)
            {
                rainCarry -= 1f;
                int i = System.Array.FindIndex(drops, x => !x.on); if (i < 0) break;
                var dr = drops[i];
                dr.on = true; dr.pos = new Vector2(Random.Range(-w * .5f, w * .7f), h * .5f + Random.Range(0f, 200f));
                dr.speed = Random.Range(2200f, 3000f); dr.life = 1.2f;
                float len = Random.Range(70f, 130f);
                dr.rt.sizeDelta = new Vector2(Random.Range(3f, 5f), len);
                dr.img.color = new Color(.82f, .9f, 1f, Random.Range(.22f, .4f));
                dr.img.gameObject.SetActive(true);
                drops[i] = dr;
            }
        }
        for (int i = 0; i < drops.Length; i++)
        {
            if (!drops[i].on) continue;
            var dr = drops[i]; dr.life -= dt; dr.pos += RainDir * dr.speed * dt;
            if (dr.life <= 0f || dr.pos.y < -h * .5f - 150f) { dr.on = false; dr.img.gameObject.SetActive(false); drops[i] = dr; continue; }
            dr.rt.anchoredPosition = dr.pos; drops[i] = dr;
        }
    }

    // ===================================================================================  BANNER
    RectTransform banner; TMP_Text bannerTitle, bannerSub; float bannerT = -1f;
    const float BannerHold = 3.4f;

    void BuildUi()
    {
        var root = MalolosUI.Rect(transform, "Root"); MalolosUI.Stretch(root);
        tint = MalolosUI.Img(root, "StormTint", null, new Color(0, 0, 0, 0)); MalolosUI.Stretch(tint.rectTransform); tint.gameObject.SetActive(false);
        rainRoot = MalolosUI.Rect(root, "Rain"); MalolosUI.Stretch(rainRoot); rainRoot.gameObject.AddComponent<Canvas>();   // its own canvas: falling streaks rebuild only this layer
        var streak = Streak();
        drops = new Drop[GraphicsQuality.Level == GraphicsQuality.Low ? 40 : 80];
        for (int i = 0; i < drops.Length; i++)
        {
            var img = MalolosUI.Img(rainRoot, "d" + i, streak, Color.white); img.preserveAspect = false;
            var rt = img.rectTransform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(RainDir.y, RainDir.x) * Mathf.Rad2Deg + 90f);
            img.gameObject.SetActive(false);
            drops[i] = new Drop { rt = rt, img = img };
        }
        // the banner: navy card, gold edge, big yellow title (the Tanong Gate banner's look)
        var gold = MalolosUI.Img(root, "Banner", MalolosUI.Rounded, MalolosUI.Yellow);
        banner = gold.rectTransform; banner.anchorMin = banner.anchorMax = banner.pivot = new Vector2(.5f, 1f); banner.sizeDelta = new Vector2(940f, 230f);
        var face = MalolosUI.Img(banner, "Face", MalolosUI.Rounded, new Color32(20, 34, 66, 245)); MalolosUI.Stretch(face.rectTransform, 7f);
        bannerTitle = MalolosUI.Text(banner, "", 104, MalolosUI.TitleFont, MalolosUI.Yellow); MalolosUI.Outlined(bannerTitle, .24f, .8f);
        MalolosUI.PlaceC(bannerTitle.rectTransform, 470f, 88f, 900f, 120f);
        bannerSub = MalolosUI.Text(banner, "", 40, MalolosUI.BodyFont != null ? MalolosUI.BodyFont : MalolosUI.TitleFont, MalolosUI.Cream);
        MalolosUI.PlaceC(bannerSub.rectTransform, 470f, 176f, 900f, 50f);
        foreach (var g in root.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        banner.gameObject.SetActive(false);
    }

    static Sprite Streak()
    {
        const int w = 4, h = 32; var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Sin(Mathf.PI * (y + .5f) / h)));   // soft at both ends
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 100f);
    }

    void ShowBanner(string title, string sub)
    {
        bannerTitle.text = title; bannerSub.text = sub;
        bannerTitle.fontSize = title.Length > 10 ? 76f : 104f;
        bannerT = 0f; banner.gameObject.SetActive(true);
    }

    void TickBanner(float dt)
    {
        if (bannerT < 0f) return;
        bannerT += dt;
        float total = BannerHold + .7f;
        if (bannerT >= total) { bannerT = -1f; banner.gameObject.SetActive(false); return; }
        // drops in with a little overshoot, holds, slides back up
        float y = bannerT < .35f ? Mathf.Lerp(260f, -380f, Back(bannerT / .35f)) : bannerT < BannerHold ? -380f : Mathf.Lerp(-380f, 260f, (bannerT - BannerHold) / .7f);
        banner.anchoredPosition = new Vector2(0f, y);
    }

    static float Back(float t) { const float s = 1.6f; t -= 1f; return t * t * ((s + 1f) * t + s) + 1f; }
}
