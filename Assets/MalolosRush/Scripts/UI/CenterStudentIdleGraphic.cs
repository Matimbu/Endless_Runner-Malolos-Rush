using UnityEngine;
using UnityEngine.UI;

/// <summary>Menu-only 2D mesh animation. Uses the original group pixels and a localized blink frame.
/// This is not a 3D rig, lip sync, or an animation of the six surrounding friends.</summary>
[AddComponentMenu("")]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class CenterStudentIdleGraphic : MaskableGraphic
{
    Sprite artwork;
    Material ownedMaterial;
    float time;
    float nextUpdate;
    const int Columns = 32, Rows = 80;

    public override Texture mainTexture => artwork != null ? artwork.texture : Texture2D.whiteTexture;
    public float CurrentTime => time;

    public void Configure(Sprite original, Material template)
    {
        artwork = original;
        if (ownedMaterial != null) ReleaseMaterial();
        ownedMaterial = new Material(template) { name = "CenterStudentIdle_Instance", hideFlags = HideFlags.HideAndDontSave };
        material = ownedMaterial;
        raycastTarget = false;
        SetAllDirty();
    }

    void Update()
    {
        if (!Application.isPlaying || Time.unscaledTime < nextUpdate) return;
        nextUpdate = Time.unscaledTime + 1f / 30f;
        Evaluate(Time.unscaledTime);
    }

    public void Evaluate(float seconds)
    {
        time = seconds;
        if (ownedMaterial != null) ownedMaterial.SetFloat("_Blink", BlinkAt(seconds));
        SetVerticesDirty();
    }

    public static float BlinkAt(float seconds)
    {
        // Two blinks in a 10-second loop, with an asymmetric close/open envelope.
        float phase = Mathf.Repeat(seconds, 10f);
        return Mathf.Max(BlinkPulse(phase, 2.4f), BlinkPulse(phase, 7.15f));
    }

    static float BlinkPulse(float t, float center)
    {
        float d = t - center;
        if (d < -.10f || d > .16f) return 0f;
        return d < 0f ? Mathf.SmoothStep(0, 1, (d + .10f) / .10f) : 1f - Mathf.SmoothStep(0, 1, d / .16f);
    }

    static float Window(float value, float min, float max, float feather)
    {
        return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(min, min + feather, value)) *
               (1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(max - feather, max, value)));
    }

    public static Vector2 OffsetAt(Vector2 uv, float seconds)
    {
        // Coordinates are normalized against the registered 887x1774 group artwork.
        // Below the waist is fixed; head and chest have smooth, local deformation weights.
        float head = Window(uv.x, .382f, .604f, .025f) * Window(uv.y, .410f, .493f, .012f);
        float chest = Window(uv.x, .345f, .635f, .035f) * Window(uv.y, .294f, .423f, .025f);
        float breath = Mathf.Sin(seconds * Mathf.PI * 2f / 4.2f);
        Vector2 delta = new Vector2((uv.x - .50f) * .008f * breath * chest, .0013f * breath * Mathf.Max(chest, head));

        // Pixel-aspect-aware rotation about the neck. Small glance/tilt, not a 3D head turn.
        float angle = Mathf.Sin(seconds * Mathf.PI * 2f / 9f) * 1.7f * Mathf.Deg2Rad;
        float x = uv.x - .50f, y = (uv.y - .417f) * 2f;
        delta += new Vector2(Mathf.Cos(angle) * x - Mathf.Sin(angle) * y - x,
                            (Mathf.Sin(angle) * x + Mathf.Cos(angle) * y - y) * .5f) * head;
        float hand = Window(uv.x, .555f, .679f, .022f) * Window(uv.y, .395f, .448f, .018f);
        delta.y += Mathf.Sin(seconds * 1.7f + .5f) * .0007f * hand;
        return delta;
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (artwork == null) return;
        Rect rect = GetPixelAdjustedRect();
        Rect texRect = artwork.textureRect;
        var texture = artwork.texture;
        for (int y = 0; y <= Rows; y++)
        for (int x = 0; x <= Columns; x++)
        {
            var uv = new Vector2((float)x / Columns, (float)y / Rows);
            var pos = uv + OffsetAt(uv, time);
            vh.AddVert(new Vector3(rect.xMin + pos.x * rect.width, rect.yMin + pos.y * rect.height), color,
                new Vector2((texRect.x + uv.x * texRect.width) / texture.width, (texRect.y + uv.y * texRect.height) / texture.height));
        }
        for (int y = 0; y < Rows; y++)
        for (int x = 0; x < Columns; x++)
        {
            int a = y * (Columns + 1) + x, b = a + Columns + 1;
            vh.AddTriangle(a, b, a + 1);
            vh.AddTriangle(a + 1, b, b + 1);
        }
    }

    protected override void OnDestroy()
    {
        ReleaseMaterial();
        base.OnDestroy();
    }
    void ReleaseMaterial()
    {
        if (ownedMaterial == null) return;
        if (Application.isPlaying) Destroy(ownedMaterial); else DestroyImmediate(ownedMaterial);
        ownedMaterial = null;
    }
}
