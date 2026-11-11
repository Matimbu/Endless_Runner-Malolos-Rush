using UnityEngine;

/// <summary>Decides which visuals bend as one rigid piece (the _MR_RIGID shader keyword): vehicles, buses, hazards and pooled obstacles.
/// Everything else (road, buildings, ground) keeps the per-vertex bend. Static-batched meshes have no pivot, so they never qualify.</summary>
public static class WorldBendRigid
{
    public const string Keyword = "_MR_RIGID";
    /// <summary>The bend only moves geometry DOWN, by about 0.00085 x (distance-30)^2 (37 m at 240 m). Culling bounds need only that much padding;
    /// the old +-160 m padding made every object within 160 m count as visible/shadow-casting (1,971 shadow casters, 2.4 M triangles in the Editor).</summary>
    public const float BoundsPad = 80f;
    /// <summary>The shader displaces along world Y only. Include that sweep in local bounds,
    /// including rotated/nonuniformly scaled models, without padding horizontal visibility.</summary>
    public static Bounds BendBounds(Renderer renderer, Bounds original)
    {
        Vector3 drop = renderer.transform.InverseTransformVector(Vector3.down * BoundsPad);
        var shifted = new Bounds(original.center + drop, original.size);
        original.Encapsulate(shifted);
        return original;
    }
    /// <summary>Fog hides everything past ~240 m, so nothing needs drawing beyond this.</summary>
    public const float MaxFarClip = 260f;
    /// <summary>Far clip follows the (quality-scaled) fog end: nothing beyond the fog is drawn.</summary>
    public static void LimitFarClip(Camera camera, float fogEnd = 240f)
    {
        if (camera == null) return;
        float far = Mathf.Min(MaxFarClip, fogEnd * GraphicsQuality.ViewScale + 20f);
        if (!Mathf.Approximately(camera.farClipPlane, far)) camera.farClipPlane = far;
    }
    static readonly string[] Names =
    {
        "Parked", "Karatig", "Bus", "Jeep", "Tricycle", "Ambulance", "Coach", "Kalesa", "Hazard", "_Game(Clone)", "Obs_", "Incoming", "Commuter", "Hauler", "Saraya", "Kalayaan", "Kismi", "Biliwak", "Dyamante", "Coin", "PowerUp", "Truck", "Vehicle_"
    };

    public static bool IsRigid(Renderer r)
    {
        if (r == null || r.isPartOfStaticBatch || r.gameObject.isStatic) return false;
        if (r.GetComponentInParent<PooledObject>() != null) return true;
        // A name match only counts for vehicle-sized pieces, so a building with "Bus" in its name still bends normally.
        var size = r.localBounds.size; var s = r.transform.lossyScale;
        if (Mathf.Max(Mathf.Abs(size.x * s.x), Mathf.Abs(size.y * s.y), Mathf.Abs(size.z * s.z)) > 16f) return false;
        for (var t = r.transform; t != null; t = t.parent)
            foreach (var key in Names)
                if (t.name.Contains(key)) return true;
        return false;
    }

    public const string LitName = "Universal Render Pipeline/Lit", UnlitName = "Universal Render Pipeline/Unlit";

    /// <summary>Anything that glows (lamps, halos, steam) uses an Unlit or Particle-Unlit material, which the Lit bend never touched,
    /// so it floated off its mesh. These get the bent Unlit twin instead.</summary>
    public static bool IsGlow(Material m)
    {
        if (m == null || m.shader == null) return false;
        string n = m.shader.name;
        return n == UnlitName || n == "Universal Render Pipeline/Particles/Unlit" || n.StartsWith("Legacy Shaders/Particles/");
    }

    /// <summary>Cached bent-Unlit copy. rigid = drop the whole piece by its pivot (meshes); false = per-vertex (particles, batched meshes).</summary>
    public static Material GlowCopy(System.Collections.Generic.Dictionary<(Material, bool), Material> cache, Material original, Shader bentUnlit, bool rigid)
    {
        if (!cache.TryGetValue((original, rigid), out var copy))
        {
            copy = new Material(original) { shader = bentUnlit, name = original.name + (rigid ? " (bend glow rigid)" : " (bend glow)") };
            copy.renderQueue = original.renderQueue;
            Mark(copy, rigid);
            cache.Add((original, rigid), copy);
        }
        return copy;
    }

    /// <summary>Applies the keyword to a bent material copy (call on the copy, never on the authored material).</summary>
    public static void Mark(Material copy, bool rigid)
    {
        if (rigid) copy.EnableKeyword(Keyword); else copy.DisableKeyword(Keyword);
    }
}
