using UnityEngine;

/// <summary>Shared art for the Heritage Relic (3 Nov 2026): DON's blue-and-gold Heritage Key (Tripo model, 2,886 tris, 512 px texture)
/// and its HUD icon, all under Art/Relics/HeritageKey_v01/Resources/HeritageRelic. Builds the pooled pickup template once per session:
///   HeritageRelic (trigger + HeritageKeyPickup)
///     VisualRoot (float + spin)  > KeyMesh, GoldAura, GoldSparkles, OrbitTrail0/1
///     PickupEffect (gold burst)
/// Materials are shared assets (no per-pickup material copies). Returns null if the model has not been imported, so the
/// spawner simply places no keys.</summary>
public static class HeritageRelicArt
{
    const string Folder = "HeritageRelic/";
    public const float KeyHeight = 1.1f;   // metres; 3 Nov Play check: .95 read a little small next to the coins from the runner camera

    static Sprite icon;
    static bool iconTried;
    static GameObject template;

    /// <summary>The key as a UI sprite (HUD pill, Run Over row, Museum pill).</summary>
    public static Sprite Icon
    {
        get
        {
            if (icon != null || iconTried) return icon;
            iconTried = true;
            icon = Resources.Load<Sprite>(Folder + "HeritageKey_Icon");
            if (icon == null)
            {
                var tex = Resources.Load<Texture2D>(Folder + "HeritageKey_Icon");
                if (tex != null) icon = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100f);
            }
            return icon;
        }
    }

    public static Material KeyMaterial => Resources.Load<Material>(Folder + "M_HeritageKey");
    public static Material SparkleMaterial => Resources.Load<Material>(Folder + "M_HeritageKey_Sparkle");
    public static Material GlowMaterial => Resources.Load<Material>(Folder + "M_HeritageKey_Glow");

    /// <summary>Inactive template for RoadSpawner's pool (instances are moved into the gameplay scene by the pool).</summary>
    public static GameObject Template
    {
        get
        {
            if (template == null) template = Build();
            return template;
        }
    }

    static GameObject Build()
    {
        var model = Resources.Load<GameObject>(Folder + "HeritageKey_v01");
        if (model == null) return null;

        var root = new GameObject("HeritageRelic");
        root.SetActive(false);
        if (Application.isPlaying) Object.DontDestroyOnLoad(root);   // outlives scene swaps; the pool clones it into the gameplay scene
        var trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = .62f;
        trigger.center = new Vector3(0, .1f, 0);

        var visual = new GameObject("VisualRoot").transform;
        visual.SetParent(root.transform, false);

        // KeyMesh: the imported model, turned so its tallest side is up and its thin side faces the runner, scaled to KeyHeight.
        var key = Object.Instantiate(model, visual, false).transform;
        key.name = "KeyMesh";
        var keyMat = KeyMaterial;
        foreach (var r in key.GetComponentsInChildren<Renderer>(true))
        {
            if (keyMat != null) r.sharedMaterial = keyMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // a floating pickup's shadow is noise on the road
            r.receiveShadows = false;
        }
        foreach (var c in key.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
        FitKey(key);

        var glow = GlowMaterial;
        var sparkle = SparkleMaterial;
        // DON's 3 Nov VFX reference: soft warm halo hugging the key, a few crisp 4-point gold stars twinkling in place, tiny glowing
        // dots, thin golden light arcs sweeping round the key, and a soft glow on the road below. No lights, shared materials only.
        if (glow != null) Aura(visual, glow);
        if (glow != null) GroundGlow(root.transform, glow);
        if (sparkle != null) Stars(visual, sparkle);
        if (sparkle != null) Dots(visual, sparkle);
        if (glow != null) for (int i = 0; i < 2; i++) Orbit(visual, glow, i);
        if (sparkle != null) Burst(root.transform, sparkle);

        root.AddComponent<HeritageKeyPickup>();
        return root;
    }

    static void FitKey(Transform key)
    {
        key.localPosition = Vector3.zero; key.localRotation = Quaternion.identity; key.localScale = Vector3.one;
        var renderers = key.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;
        Bounds b = Local(key.parent, renderers);
        Vector3 s = b.size;
        int up = s.y >= s.x && s.y >= s.z ? 1 : s.x >= s.z ? 0 : 2;
        int thin = s.x <= s.y && s.x <= s.z ? 0 : s.y <= s.z ? 1 : 2;
        if (up != 1 || thin != 2)
        {
            var axes = new[] { Vector3.right, Vector3.up, Vector3.forward };
            if (up == thin) thin = (up + 1) % 3;
            key.localRotation = Quaternion.Inverse(Quaternion.LookRotation(axes[thin], axes[up]));
            b = Local(key.parent, renderers);
        }
        float scale = KeyHeight / Mathf.Max(.01f, b.size.y);
        key.localScale = Vector3.one * scale;
        b = Local(key.parent, renderers);
        key.localPosition -= b.center;   // centred on VisualRoot so the spin stays on the spot
    }

    static Bounds Local(Transform space, Renderer[] renderers)
    {
        bool any = false; var b = new Bounds();
        foreach (var r in renderers)
        {
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            var mb = mf.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                var corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var p = space.InverseTransformPoint(r.transform.TransformPoint(corner));
                if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
            }
        }
        return b;
    }

    static void Aura(Transform parent, Material glow)
    {
        var g = new GameObject("GoldAura");
        g.transform.SetParent(parent, false);
        g.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var r = g.AddComponent<MeshRenderer>();
        r.sharedMaterial = glow;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        g.transform.localScale = Vector3.one * 1.9f;
    }

    // Flat soft glow on the road under the key (positioned per spawn by HeritageKeyPickup).
    static void GroundGlow(Transform parent, Material glow)
    {
        var g = new GameObject("GroundGlow");
        g.transform.SetParent(parent, false);
        g.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var r = g.AddComponent<MeshRenderer>();
        r.sharedMaterial = glow;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        g.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        g.transform.localScale = new Vector3(1.8f, 1f, 1f);
    }

    static ParticleSystemRenderer Particles(Transform parent, string name, Material mat, out ParticleSystem ps)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.maxParticleSize = .2f;
        return r;
    }

    static readonly Color WarmGold = new Color(1f, .78f, .32f, 1f);
    static readonly Color PaleGold = new Color(1f, .92f, .6f, 1f);

    static Gradient FadeInOut(float peak)
    {
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                  new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, peak), new GradientAlphaKey(0, 1) });
        return g;
    }

    // Crisp 4-point stars around the key's outline that grow, flash and shrink almost in place (the reference's big sparkles).
    // At most 5 alive. Rate per graphics level is set by HeritageKeyPickup.
    static void Stars(Transform parent, Material mat)
    {
        var r = Particles(parent, "GoldStars", mat, out var ps);
        r.maxParticleSize = .3f;
        var main = ps.main;
        main.playOnAwake = true; main.loop = true;
        main.duration = 2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.55f, .9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0f, .06f);
        main.startSize = new ParticleSystem.MinMaxCurve(.3f, .48f);
        main.startColor = new ParticleSystem.MinMaxGradient(Color.white, PaleGold);
        main.maxParticles = 6;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        var emission = ps.emission; emission.rateOverTime = 4f;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(1.05f, 1.15f, .25f);
        var col = ps.colorOverLifetime; col.enabled = true; col.color = FadeInOut(.35f);
        var size = ps.sizeOverLifetime; size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0), new Keyframe(.35f, 1f), new Keyframe(1, 0)));
    }

    // Tiny glowing dots drifting slowly up and fading (the reference's small specks). At most 7 alive.
    static void Dots(Transform parent, Material mat)
    {
        Particles(parent, "GoldDots", mat, out var ps);
        var main = ps.main;
        main.playOnAwake = true; main.loop = true;
        main.duration = 2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1f, 1.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.08f, .22f);
        main.startSize = new ParticleSystem.MinMaxCurve(.05f, .09f);
        main.startColor = new ParticleSystem.MinMaxGradient(WarmGold, PaleGold);
        main.maxParticles = 7;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.gravityModifier = -.04f;
        var emission = ps.emission; emission.rateOverTime = 4f;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = .6f;
        var col = ps.colorOverLifetime; col.enabled = true; col.color = FadeInOut(.3f);
    }

    // Thin golden light arc that spirals round the key (the curves in DON's reference); tapered at both ends. Moved by HeritageKeyPickup.
    static void Orbit(Transform parent, Material mat, int index)
    {
        var go = new GameObject("OrbitTrail" + index);
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TrailRenderer>();
        t.sharedMaterial = mat;
        t.time = .5f;
        t.minVertexDistance = .035f;
        t.widthCurve = new AnimationCurve(new Keyframe(0, .01f), new Keyframe(.2f, .08f), new Keyframe(1, 0));
        t.textureMode = LineTextureMode.Stretch;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(PaleGold, 0), new GradientColorKey(WarmGold, 1) },
                  new[] { new GradientAlphaKey(1f, 0), new GradientAlphaKey(.8f, .3f), new GradientAlphaKey(0, 1) });
        t.colorGradient = g;
        t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        t.receiveShadows = false;
        t.numCapVertices = 0; t.numCornerVertices = 0;
        t.alignment = LineAlignment.View;
    }

    // Collect: one burst of ~14 gold sparkles in world space, so it stays where the key was taken.
    static void Burst(Transform parent, Material mat)
    {
        var r = Particles(parent, "PickupEffect", mat, out var ps);
        r.maxParticleSize = .3f;
        var main = ps.main;
        main.playOnAwake = false; main.loop = false;
        main.duration = .3f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.3f, .5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.6f, 3.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(.12f, .28f);
        main.startColor = new ParticleSystem.MinMaxGradient(WarmGold, PaleGold);
        main.maxParticles = 16;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = .4f;
        var emission = ps.emission; emission.rateOverTime = 0;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 14) });
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = .25f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                  new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, .5f), new GradientAlphaKey(0, 1) });
        col.color = g;
    }
}
