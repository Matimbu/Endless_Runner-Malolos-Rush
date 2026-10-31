using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A soft "poof" (cream puff cloud + a few gold sparkles) played where an obstacle is cleared by the Salakot shield, the
/// Singkaban parade or a ride, so things no longer just vanish. Built in code from a procedural soft dot and the always-included
/// Sprites/Default shader; a small pool is reused, so there are no per-poof allocations. Tweak the values below to taste.
/// </summary>
public sealed class PoofFx : MonoBehaviour
{
    // ---- tweak here ---------------------------------------------------------------------------------------------
    public static bool Enabled = true;
    public static Color PuffColor = new Color(1f, .95f, .86f, .85f);
    public static Color SparkColor = new Color(1f, .8f, .25f, 1f);
    public static int PuffCount = 9, SparkCount = 9;
    public static float Lifetime = .55f;
    public static float MinSize = .9f, MaxSize = 3.2f;
    const int PoolSize = 8;
    // -------------------------------------------------------------------------------------------------------------

    static PoofFx instance;
    readonly List<ParticleSystem[]> pool = new List<ParticleSystem[]>();
    int next;
    Material material;
    Texture2D softDot;

    /// <summary>Poof at the centre of this object's visible bounds, sized to it. Call just before it is hidden/pooled.</summary>
    public static void PlayFor(GameObject target)
    {
        if (!Enabled || target == null) return;
        var rs = target.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) { Play(target.transform.position + Vector3.up * .6f, 1.2f); return; }
        Bounds b = default; bool any = false;
        foreach (var r in rs)
        {
            if (!r.enabled || r is ParticleSystemRenderer) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        if (!any) return;
        Play(b.center, Mathf.Clamp(b.size.magnitude * .55f, MinSize, MaxSize));
    }

    /// <summary>A few small tan dust puffs, no sparkles - for landings and similar footfalls.</summary>
    public static void Dust(Vector3 position, float size = .7f)
    {
        if (!Enabled || !Application.isPlaying) return;
        if (instance == null) { Play(position, size); return; }
        dustNext = true; instance.Emit(position, size); dustNext = false;
    }
    static bool dustNext;

    public static void Play(Vector3 position, float size)
    {
        if (!Enabled || !Application.isPlaying) return;
        if (instance == null)
        {
            var go = new GameObject("PoofFx") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<PoofFx>();
            instance.Build();
        }
        instance.Emit(position, size);
    }

    void Build()
    {
        softDot = new Texture2D(32, 32, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(16, 16)) / 16f;
                float a = Mathf.Clamp01(1f - d); a = a * a * (3f - 2f * a);
                softDot.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        softDot.Apply();
        material = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave, mainTexture = softDot };
        for (int i = 0; i < PoolSize; i++) pool.Add(MakeSystem(i));
    }

    ParticleSystem[] MakeSystem(int index)
    {
        var root = new GameObject("Poof_" + index) { hideFlags = HideFlags.HideAndDontSave };
        root.transform.SetParent(transform, false);
        var puffs = root.AddComponent<ParticleSystem>();
        var sparks = new GameObject("Sparks").AddComponent<ParticleSystem>();
        sparks.gameObject.hideFlags = HideFlags.HideAndDontSave;
        sparks.transform.SetParent(root.transform, false);
        Configure(puffs, true);
        Configure(sparks, false);
        return new[] { puffs, sparks };
    }

    void Configure(ParticleSystem ps, bool puff)
    {
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false; main.loop = false; main.duration = .1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.useUnscaledTime = false;
        main.maxParticles = 24;
        var em = ps.emission; em.enabled = true; em.rateOverTime = 0;
        var shape = ps.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = puff ? .35f : .2f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .12f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var size = ps.sizeOverLifetime; size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, puff ? AnimationCurve.EaseInOut(0, .35f, 1, 1.25f) : AnimationCurve.EaseInOut(0, 1f, 1, .2f));
        var vel = ps.limitVelocityOverLifetime; vel.enabled = true; vel.dampen = .25f; vel.limit = puff ? 1.4f : 3f;
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = material; r.renderMode = ParticleSystemRenderMode.Billboard; r.sortingFudge = -2f;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
    }

    public static int PlayCount;   // test counter
    public static System.Action<Vector3> Played;   // test hook

    void Emit(Vector3 position, float size)
    {
        PlayCount++; Played?.Invoke(position);
        var set = pool[next]; next = (next + 1) % pool.Count;
        var puffs = set[0]; var sparks = set[1];
        puffs.transform.position = position; puffs.transform.localScale = Vector3.one * size;
        var m = puffs.main;
        m.startLifetime = new ParticleSystem.MinMaxCurve(Lifetime * .75f, Lifetime);
        m.startSpeed = new ParticleSystem.MinMaxCurve(.6f * size, 1.6f * size);
        m.startSize = new ParticleSystem.MinMaxCurve(.55f, .95f);
        m.startColor = dustNext ? new Color(.78f, .7f, .56f, .6f) : PuffColor;
        if (dustNext) m.startLifetime = new ParticleSystem.MinMaxCurve(.25f, .4f);
        puffs.Clear(true); puffs.Emit(dustNext ? 4 : PuffCount);
        var ms = sparks.main;
        ms.startLifetime = new ParticleSystem.MinMaxCurve(Lifetime * .6f, Lifetime);
        ms.startSpeed = new ParticleSystem.MinMaxCurve(1.6f * size, 3.6f * size);
        ms.startSize = new ParticleSystem.MinMaxCurve(.22f, .36f);
        ms.startColor = SparkColor;
        sparks.Clear(true); if (!dustNext) sparks.Emit(SparkCount);
    }

    void OnDestroy()
    {
        if (material != null) Destroy(material);
        if (softDot != null) Destroy(softDot);
    }
}
