using UnityEngine;

/// <summary>
/// Attach to a power-up item in the world (needs a trigger Collider).
/// Set the Power Up Type in the Inspector to match which of the 5 power-ups this is.
/// Tag this prefab "PowerUp" â€” NOT "Obstacle" (PlayerController triggers instant
/// game-over on anything tagged "Obstacle").
/// </summary>
[RequireComponent(typeof(Collider))]
public class PowerUpPickup : MonoBehaviour
{
    [SerializeField] private PowerUpType powerUpType;

    private bool collected = false;
    public PowerUpType Type => powerUpType;
    void Awake()
    {
        // 8 Nov (DON: "there's an inipit used in the reels, use that model with the green plate"): the Inipit Rush pickup is the reel's
        // three-stack inipit on its banana-leaf plate (Art/Reels/Resources/ReelModels), fitted to the pickup size below
        string path = powerUpType == PowerUpType.CobraEnergyDrink ? "ReelModels/inipit_three_stack/Reel_Inipit_ThreeStack"
            : powerUpType == PowerUpType.Motorcycle ? "KalesaCore/Kalesa_Visual_v01"
            : powerUpType == PowerUpType.Ambulance ? "SingkabanParade_v01/Singkaban_Pickup" // old band pickup kept at PowerUpThemes_v01/4
            : "PowerUpThemes_v01/" + (int)powerUpType;
        var prefab = Resources.Load<GameObject>(path);
        if (prefab == null)
        {
            // 15 Nov 2026 (pack 1): Boots and Double Pera have no art yet - a simple built-in placeholder until DON's own art arrives
            if (powerUpType == PowerUpType.JumpBoots || powerUpType == PowerUpType.DoublePera || powerUpType == PowerUpType.SiestaTime || powerUpType == PowerUpType.Motorbike || powerUpType == PowerUpType.HintCandle) BuildPlaceholder();
            return;
        }
        foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            if (renderer is MeshRenderer || renderer is SkinnedMeshRenderer) renderer.enabled = false;
        var visual = Instantiate(prefab, transform, false); visual.name = "Malolos_ThemedVisual";
        if (powerUpType == PowerUpType.Motorcycle) visual.transform.localScale = Vector3.one * .3f;
        if (powerUpType == PowerUpType.CobraEnergyDrink) FitInipit(visual.transform);
        // 8 Nov (DON: "make the pickups bigger, with a gold shine"): the model 1.6x (the trigger keeps its size, so no grabbing from the
        // next lane) and a sunburst in its own warm colour behind it
        visual.transform.localScale *= VisualScale;
        PickupShine.Attach(gameObject, ShineColor(powerUpType), null, ShineSize);
    }

    // 10 Nov 2026 (DON + tester: power-ups on the road too small to tell apart): 1.6 -> 2.2, shine 2.8 -> 3.6 m
    const float VisualScale = 2.2f, ShineSize = 3.6f;

    /// <summary>Placeholder look for the two pack-1 pickups. Reuses the pickup's own material (so the shader exists in builds), tinted.
    /// Boots = two green blocks (sole + shaft) on a pad; Double Pera = a gold coin with "x2" text. Replace with real art via Resources
    /// "PowerUpThemes_v01/5" (boots) and "/6" (pera): any prefab there is used instead of this.</summary>
    void BuildPlaceholder()
    {
        Material baseMat = null;
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (baseMat == null && r.sharedMaterial != null) baseMat = r.sharedMaterial;
            if (r is MeshRenderer || r is SkinnedMeshRenderer) r.enabled = false;
        }
        var root = new GameObject("Malolos_ThemedVisual").transform;
        root.SetParent(transform, false);
        bool boots = powerUpType == PowerUpType.JumpBoots;
        Color col = ShineColor(powerUpType);
        if (boots)
        {
            MakePart(root, PrimitiveType.Cube, new Vector3(0f, -.18f, .12f), new Vector3(.34f, .16f, .6f), baseMat, new Color(.2f, .75f, .35f));
            MakePart(root, PrimitiveType.Cube, new Vector3(0f, .08f, -.06f), new Vector3(.3f, .42f, .26f), baseMat, new Color(.2f, .75f, .35f));
            MakePart(root, PrimitiveType.Cube, new Vector3(0f, .32f, -.06f), new Vector3(.34f, .08f, .3f), baseMat, new Color(1f, .9f, .4f));
        }
        else if (powerUpType == PowerUpType.HintCandle)
        {
            // Hint Candle: a cream candle on a small brass dish with a golden flame
            MakePart(root, PrimitiveType.Cylinder, new Vector3(0f, -.2f, 0f), new Vector3(.36f, .03f, .36f), baseMat, new Color(.85f, .65f, .25f));
            MakePart(root, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0f), new Vector3(.2f, .18f, .2f), baseMat, new Color(.98f, .95f, .86f));
            MakePart(root, PrimitiveType.Sphere, new Vector3(0f, .27f, 0f), new Vector3(.13f, .2f, .13f), baseMat, new Color(1f, .8f, .2f));
        }
        else if (powerUpType == PowerUpType.Motorbike)
        {
            // Motorcycle: a simple red bike (DON will bring his own model: put a prefab at Resources "PowerUpThemes_v01/8" and it is used instead)
            // matches DON's reference picture: red bike, cream middle, long black seat, black tyres with grey rims, red mudguards, round headlight
            Color red = new Color(.85f, .1f, .1f), cream = new Color(.96f, .91f, .84f), dark = new Color(.1f, .1f, .12f), grey = new Color(.55f, .57f, .6f);
            MakePart(root, PrimitiveType.Cube, new Vector3(0f, .05f, .12f), new Vector3(.2f, .16f, .34f), baseMat, red);           // tank / front body
            MakePart(root, PrimitiveType.Cube, new Vector3(0f, -.02f, -.12f), new Vector3(.18f, .14f, .26f), baseMat, cream);      // cream middle
            MakePart(root, PrimitiveType.Cube, new Vector3(0f, .1f, -.2f), new Vector3(.22f, .07f, .48f), baseMat, dark);          // long seat
            var w1 = MakePart(root, PrimitiveType.Cylinder, new Vector3(0f, -.13f, .33f), new Vector3(.3f, .035f, .3f), baseMat, dark); w1.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var w2 = MakePart(root, PrimitiveType.Cylinder, new Vector3(0f, -.13f, -.34f), new Vector3(.3f, .035f, .3f), baseMat, dark); w2.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var r1 = MakePart(root, PrimitiveType.Cylinder, new Vector3(0f, -.13f, .33f), new Vector3(.17f, .045f, .17f), baseMat, grey); r1.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var r2 = MakePart(root, PrimitiveType.Cylinder, new Vector3(0f, -.13f, -.34f), new Vector3(.17f, .045f, .17f), baseMat, grey); r2.localRotation = Quaternion.Euler(0f, 0f, 90f);
            MakePart(root, PrimitiveType.Cube, new Vector3(0f, -.02f, .36f), new Vector3(.2f, .03f, .24f), baseMat, red);          // front mudguard
            MakePart(root, PrimitiveType.Cube, new Vector3(0f, -.02f, -.4f), new Vector3(.2f, .03f, .24f), baseMat, red);          // rear mudguard
            MakePart(root, PrimitiveType.Cube, new Vector3(0f, .2f, .26f), new Vector3(.36f, .035f, .035f), baseMat, dark);        // handlebar
            MakePart(root, PrimitiveType.Sphere, new Vector3(0f, .13f, .38f), new Vector3(.1f, .1f, .08f), baseMat, cream);        // headlight
        }
        else if (powerUpType == PowerUpType.SiestaTime)
        {
            // Siesta Time: a lavender pillow with a sleeping cap tassel and a "Zzz" floating above it
            MakePart(root, PrimitiveType.Cube, new Vector3(0f, -.08f, 0f), new Vector3(.62f, .2f, .46f), baseMat, new Color(.62f, .66f, 1f));
            MakePart(root, PrimitiveType.Sphere, new Vector3(-.3f, -.08f, .22f), new Vector3(.12f, .12f, .12f), baseMat, new Color(1f, .9f, .4f));
            MakePart(root, PrimitiveType.Sphere, new Vector3(.3f, -.08f, .22f), new Vector3(.12f, .12f, .12f), baseMat, new Color(1f, .9f, .4f));
            var tz = new GameObject("Zzz").AddComponent<TextMesh>();
            tz.transform.SetParent(root, false); tz.transform.localPosition = new Vector3(0f, .3f, 0f);
            tz.text = "Zzz"; tz.anchor = TextAnchor.MiddleCenter; tz.alignment = TextAlignment.Center;
            tz.characterSize = .14f; tz.fontSize = 64; tz.fontStyle = FontStyle.Bold; tz.color = new Color(.75f, .8f, 1f);
        }
        else
        {
            var coin = MakePart(root, PrimitiveType.Cylinder, Vector3.zero, new Vector3(.62f, .05f, .62f), baseMat, col);
            coin.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var tm = new GameObject("x2").AddComponent<TextMesh>();
            tm.transform.SetParent(root, false); tm.transform.localPosition = new Vector3(0f, 0f, -.04f);
            tm.text = "x2"; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            tm.characterSize = .16f; tm.fontSize = 64; tm.fontStyle = FontStyle.Bold; tm.color = new Color(.35f, .2f, 0f);
        }
        root.localScale = Vector3.one * VisualScale;
        PickupShine.Attach(gameObject, ShineColor(powerUpType), null, ShineSize);
        root.gameObject.AddComponent<PlaceholderSpin>();
    }

    static Transform MakePart(Transform parent, PrimitiveType shape, Vector3 pos, Vector3 scale, Material mat, Color tint)
    {
        var go = GameObject.CreatePrimitive(shape);
        var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);   // pickups collect on the root trigger only
        go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localScale = scale;
        var rend = go.GetComponent<Renderer>();
        if (mat != null) { var m = new Material(mat); m.color = tint; rend.sharedMaterial = m; }
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rend.receiveShadows = false;
        return go.transform;
    }

    /// <summary>Gentle turn so the placeholder reads as a pickup (the real themed pickups use their own hover scripts).</summary>
    sealed class PlaceholderSpin : MonoBehaviour
    {
        void Update() { transform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.Self); }
    }

    /// <summary>The reel inipit is a real-size 0.34 m plate: grow it to about 1 m across, centred, tipped a little toward the camera
    /// so the three pieces and the green leaf read from behind the runner.</summary>
    void FitInipit(Transform v)
    {
        var rends = v.GetComponentsInChildren<Renderer>(true);
        if (rends.Length == 0) return;
        v.localScale = Vector3.one; v.localPosition = Vector3.zero;
        Bounds b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
        float size = Mathf.Max(b.size.x, b.size.z) / Mathf.Max(transform.lossyScale.x, 1e-4f);
        float k = size > 1e-4f ? 1.05f / size : 1f;
        v.localScale = Vector3.one * k;
        Vector3 c = transform.InverseTransformPoint(b.center);
        v.localPosition = -c * k;
        v.localRotation = Quaternion.Euler(-28f, 0f, 0f) * v.localRotation;
    }

    /// <summary>8 Nov: each power-up's shine, a warm gold family taken from its HUD icon (Singkaban keeps its festive pink).</summary>
    public static Color ShineColor(PowerUpType t)
    {
        switch (t)
        {
            case PowerUpType.CoinMagnet: return new Color(1f, .82f, .28f);         // ensaymada: gold
            case PowerUpType.CobraEnergyDrink: return new Color(1f, .58f, .18f);   // inipit rush: orange gold
            case PowerUpType.Motorcycle: return new Color(1f, .7f, .22f);          // kalesa: amber
            case PowerUpType.CrowdEvasion: return new Color(1f, .72f, .5f);        // salakot: peach gold
            case PowerUpType.JumpBoots: return new Color(.45f, 1f, .55f);          // tsinelas boots: fresh green
            case PowerUpType.DoublePera: return new Color(1f, .86f, .2f);          // double pera: bright gold
            case PowerUpType.SiestaTime: return new Color(.62f, .7f, 1f);          // siesta: calm lavender
            case PowerUpType.Motorbike: return new Color(1f, .38f, .3f);           // motorcycle: hot red
            case PowerUpType.HintCandle: return new Color(1f, .9f, .45f);          // hint candle: candle-light yellow
            default: return new Color(1f, .45f, .62f);                             // Singkaban festival: pink gold
        }
    }

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnEnable()
    {
        collected = false;
        var shine = GetComponent<PickupShine>(); if (shine != null) shine.enabled = true;   // pooled: the sunburst comes back with the next spawn
    }

    private void OnTriggerEnter(Collider other)
    {
        TryCollect(other);
    }

    // Pooled pickups may activate while already overlapping the runner. Also
    // accept colliders on the player's children, not just the tagged root.
    private void OnTriggerStay(Collider other) => TryCollect(other);

    private void TryCollect(Collider other)
    {
        if (collected || other == null || Time.timeScale <= 0f || SceneLoader.IsGameplaySuspended) return;
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null || player.IsGameOver) return;
        Collect();
    }

    private void Collect()
    {
        collected = true;
        var shine = GetComponent<PickupShine>(); if (shine != null) shine.enabled = false;   // 15 Nov (DON): the pickup's sunburst vanishes the moment it is taken
        PickupShine.Burst(transform.position, ShineColor(powerUpType));   // 8 Nov: the collect flash

        if (PowerUpManager.Instance != null)
        {
            PowerUpManager.Instance.ActivatePowerUp(powerUpType);
        }
        if (GameManager.IsGuardModeEnabled && GuardController.Instance != null) GuardController.Instance.PushBack();

        // Return to RoadSpawner's pool (the system that actually spawned this),
        // not the old ObjectPooler â€” that mismatch was causing this object to be
        // destroyed while RoadSpawner still held a reference to it, risking a
        // null-reference crash next despawn pass.
        if (RoadSpawner.Instance != null)
        {
            RoadSpawner.Instance.CollectObject(gameObject);
        }
        else
        {
            // Not spawned by RoadSpawner (e.g. hand-placed in scene for testing) â€”
            // nothing to return it to, so just clean it up.
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
