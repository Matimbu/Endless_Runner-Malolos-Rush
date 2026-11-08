using UnityEngine;

/// <summary>One Heritage Relic on the road (3 Nov 2026 relic economy). Gameplay: the root's trigger collects it once per spawn and
/// adds exactly one to GameManager's run count. Presentation (float, spin, aura, sparkles, orbit trails, pickup pop and burst) moves
/// only VisualRoot and its children, never the collider. Built by HeritageRelicArt and pooled by RoadSpawner.</summary>
public sealed class HeritageKeyPickup : MonoBehaviour
{
    const float FloatAmplitude = .15f, FloatHz = 1f, SpinDegPerSec = 55f;
    const float PopUp = .12f, PopTotal = .4f, ReturnAfter = .55f;
    // 8 Nov (DON: "make the pickups bigger"): the key model 1.35x; the trigger keeps its size
    const float KeyScale = 1.35f;
    // 8 Nov, later (DON: "make the shine blue to be special"): the key is the one blue pickup on a road of gold coins
    static readonly Color KeyBlue = new Color(.3f, .62f, 1f);
    const float OrbitRadius = .56f, OrbitDegPerSec = 230f, OrbitRise = .42f, OrbitRiseHz = .45f;
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    Transform visual, key, aura, ground;
    TrailRenderer[] trails;
    ParticleSystem stars, dots, burst;
    Collider trigger;
    Renderer auraRenderer, groundRenderer;
    MaterialPropertyBlock mpb;
    Camera cam;
    float phase, collectedAt = -1;
    bool collected;

    void Awake()
    {
        visual = transform.Find("VisualRoot");
        key = visual != null ? visual.Find("KeyMesh") : null;
        aura = visual != null ? visual.Find("GoldAura") : null;
        auraRenderer = aura != null ? aura.GetComponent<Renderer>() : null;
        trails = GetComponentsInChildren<TrailRenderer>(true);
        stars = Child<ParticleSystem>(visual, "GoldStars");
        dots = Child<ParticleSystem>(visual, "GoldDots");
        ground = transform.Find("GroundGlow");
        groundRenderer = ground != null ? ground.GetComponent<Renderer>() : null;
        var b = transform.Find("PickupEffect");
        burst = b != null ? b.GetComponent<ParticleSystem>() : null;
        trigger = GetComponent<Collider>();
        mpb = new MaterialPropertyBlock();
        // 8 Nov (DON: "bigger, gold shine"): a gold sunburst behind the key, following its float
        if (visual != null) PickupShine.Attach(gameObject, KeyBlue, visual, 3f);
        if (auraRenderer != null)
        {
            mpb.SetColor(BaseColorId, new Color(.45f, .72f, 1f, .6f));   // 8 Nov: soft blue halo (was warm gold), soft enough that the key's silhouette stays clear
            auraRenderer.SetPropertyBlock(mpb);
        }
        if (groundRenderer != null)
        {
            mpb.SetColor(BaseColorId, new Color(.35f, .62f, 1f, .55f));   // 8 Nov: soft blue pool of light on the road (was warm gold)
            groundRenderer.SetPropertyBlock(mpb);
        }
    }

    static T Child<T>(Transform parent, string name) where T : Component
    {
        var t = parent != null ? parent.Find(name) : null;
        return t != null ? t.GetComponent<T>() : null;
    }

    /// <summary>Lays the ground glow flat on the road under the key (one raycast per spawn).</summary>
    void PlaceGround()
    {
        if (ground == null) return;
        float down = 1.05f;
        if (Physics.Raycast(transform.position + Vector3.up * .2f, Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore))
            down = transform.position.y - hit.point.y - .03f;
        ground.localPosition = new Vector3(0, -down, 0);
        ground.gameObject.SetActive(true);
    }

    /// <summary>Keys placed on the road this session (balance checks only).</summary>
    public static int SpawnedCount { get; private set; }

    void OnEnable()
    {
        SpawnedCount++;
        collected = false; collectedAt = -1;
        phase = Random.value * 10f;
        if (trigger != null) trigger.enabled = true;
        if (visual != null) { visual.gameObject.SetActive(true); visual.localScale = Vector3.one * KeyScale; visual.localPosition = Vector3.zero; }
        if (burst != null) burst.Clear(true);
        PlaceGround();
        ApplyQuality();
        var shine = GetComponent<PickupShine>(); if (shine != null) shine.enabled = true;   // switched off at the last collect
        Animate(0f);
        foreach (var t in trails) if (t != null) { t.Clear(); t.emitting = true; }   // no streak from where the pooled key was last time
    }

    /// <summary>Low: sparkles thinned and no trails. Medium: one trail. High: full effect. Read on every spawn, so Settings changes apply.</summary>
    void ApplyQuality()
    {
        int level = GraphicsQuality.Level;
        if (stars != null)
        {
            var e = stars.emission; e.rateOverTime = level == GraphicsQuality.Low ? 2f : 4f;
            stars.Play(true);
        }
        if (dots != null)
        {
            dots.gameObject.SetActive(level != GraphicsQuality.Low);
            var e = dots.emission; e.rateOverTime = level == GraphicsQuality.Medium ? 3f : 4f;
            if (level != GraphicsQuality.Low) dots.Play(true);
        }
        for (int i = 0; i < trails.Length; i++)
            if (trails[i] != null) trails[i].gameObject.SetActive(i < (level == GraphicsQuality.Low ? 0 : level == GraphicsQuality.Medium ? 1 : 2));
    }

    void OnTriggerEnter(Collider other)
    {
        if (collected) return;
        if (!other.CompareTag("Player") && other.GetComponentInParent<PlayerController>() == null) return;
        Collect();
    }

    void Collect()
    {
        var game = GameManager.Instance;
        if (game != null && (game.IsGameOver || game.HasFinalizedScore)) return;
        collected = true;   // set before anything else: a second trigger callback in the same frame does nothing
        if (trigger != null) trigger.enabled = false;
        if (game != null) game.AddHeritageRelic();
        AudioManager.Play(AudioManager.Sfx.RelicPiece3);
        if (GameManager.IsGuardModeEnabled && GuardController.Instance != null) GuardController.Instance.PushBack();
        collectedAt = Time.time;
        if (stars != null) stars.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (dots != null) dots.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (ground != null) ground.gameObject.SetActive(false);
        if (burst != null) burst.Play(true);
        PickupShine.Burst(visual != null ? visual.position : transform.position, KeyBlue);   // 8 Nov: the collect flash
        // 8 Nov, later (DON: "when hit, the key must disappear"): the key and its trails go at once; the burst and flash stay where it was
        foreach (var t in trails) if (t != null) { t.Clear(); t.emitting = false; }
        if (visual != null) visual.gameObject.SetActive(false);
        var shine = GetComponent<PickupShine>(); if (shine != null) shine.enabled = false;
    }

    void Update()
    {
        if (!collected) { Animate(Time.time + phase); return; }

        // Pickup pop: grow to 1.15 for .12 s, then shrink away and rise; the burst keeps playing in world space.
        float age = Time.time - collectedAt;
        if (visual != null)
        {
            float s = age < PopUp ? Mathf.Lerp(1f, 1.15f, age / PopUp)
                : Mathf.Lerp(1.15f, 0f, Mathf.SmoothStep(0f, 1f, (age - PopUp) / (PopTotal - PopUp)));
            visual.localScale = Vector3.one * s * KeyScale;
            visual.localPosition += Vector3.up * Time.deltaTime * 1.2f;
            // Spin about VisualRoot's up (the model's own Y is not "up" after FitKey turned it, which tipped the key over).
            if (key != null) key.localRotation = Quaternion.AngleAxis(600f * Time.deltaTime, Vector3.up) * key.localRotation;
            if (age >= PopTotal) visual.gameObject.SetActive(false);
        }
        if (age >= ReturnAfter)
        {
            if (RoadSpawner.Instance != null) RoadSpawner.Instance.CollectObject(gameObject);
            else gameObject.SetActive(false);
        }
    }

    void Animate(float t)
    {
        if (visual == null) return;
        visual.localPosition = new Vector3(0, FloatAmplitude * Mathf.Sin(t * FloatHz * 2f * Mathf.PI), 0);
        if (key != null) key.localRotation = Quaternion.AngleAxis(t * SpinDegPerSec % 360f, Vector3.up) * KeyBaseRotation;
        for (int i = 0; i < trails.Length; i++)
        {
            if (trails[i] == null || !trails[i].gameObject.activeSelf) continue;
            // A spiral: round the key while slowly rising and falling, so the trail draws the reference's sweeping S-curves
            // (passing behind the key, then across its front). The two arcs run half a turn and half a rise apart.
            float a = (t * OrbitDegPerSec + i * 180f) * Mathf.Deg2Rad;
            float y = OrbitRise * Mathf.Sin((t * OrbitRiseHz + i * .5f) * 2f * Mathf.PI);
            trails[i].transform.localPosition = new Vector3(Mathf.Cos(a) * OrbitRadius, y, Mathf.Sin(a) * OrbitRadius * .75f);
        }
        if (aura != null)
        {
            if (cam == null) cam = Camera.main;
            if (cam != null)
            {
                Vector3 away = (visual.position - cam.transform.position).normalized;
                aura.position = visual.position + away * .25f;   // just behind the key so the halo frames it instead of washing over it
                aura.rotation = Quaternion.LookRotation(away);
            }
            aura.localScale = Vector3.one * 2.1f * (1f + .05f * Mathf.Sin(t * 3f));
        }
    }

    // FitKey may have turned the imported model; the spin is applied on top of that.
    Quaternion keyBase; bool keyBaseRead;
    Quaternion KeyBaseRotation
    {
        get
        {
            if (!keyBaseRead && key != null) { keyBase = key.localRotation; keyBaseRead = true; }
            return keyBase;
        }
    }
}
