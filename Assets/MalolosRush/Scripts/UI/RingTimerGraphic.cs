using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>1 Dec 2026 (DON: "the timer bar around the question - polish it, it's not consistent"): a timer drawn as a rounded-rectangle
/// ring that follows a card's own shape. Even thickness, round caps at both ends, and it drains at the same speed all the way round
/// (by path length, not by angle). The path starts at the top centre and runs clockwise; 'fill' is the share still showing.
/// Sizes are in the rect's local units; the ring is centred on the rect.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class RingTimerGraphic : MaskableGraphic
{
    public float pathWidth = 700f, pathHeight = 270f, cornerRadius = 30f, thickness = 10f;
    /// <summary>1 Dec (DON: "the timer is from right to left"): false = the ring runs counter-clockwise from the top centre, so it drains the other way.</summary>
    public bool clockwise = false;
    [Range(0f, 1f)] public float fill = 1f;

    readonly List<Vector2> path = new List<Vector2>(256);
    readonly List<float> along = new List<float>(256);

    public void SetFill(float f)
    {
        f = Mathf.Clamp01(f);
        if (Mathf.Abs(f - fill) < .0005f) return;
        fill = f; SetVerticesDirty();
    }

    void BuildPath()
    {
        path.Clear(); along.Clear();
        float hx = pathWidth * .5f, hy = pathHeight * .5f, r = Mathf.Clamp(cornerRadius, 0f, Mathf.Min(hx, hy));
        Add(new Vector2(0f, hy)); Add(new Vector2(hx - r, hy));
        Arc(new Vector2(hx - r, hy - r), r, 90f, 0f);
        Add(new Vector2(hx, -hy + r));
        Arc(new Vector2(hx - r, -hy + r), r, 0f, -90f);
        Add(new Vector2(-hx + r, -hy));
        Arc(new Vector2(-hx + r, -hy + r), r, -90f, -180f);
        Add(new Vector2(-hx, hy - r));
        Arc(new Vector2(-hx + r, hy - r), r, 180f, 90f);
        Add(new Vector2(0f, hy));
        if (!clockwise) for (int i = 0; i < path.Count; i++) path[i] = new Vector2(-path[i].x, path[i].y);   // mirrored: same lengths, other way round
    }

    void Add(Vector2 p)
    {
        if (path.Count > 0 && (p - path[path.Count - 1]).sqrMagnitude < .0001f) return;
        along.Add(path.Count == 0 ? 0f : along[along.Count - 1] + Vector2.Distance(path[path.Count - 1], p));
        path.Add(p);
    }

    void Arc(Vector2 c, float r, float from, float to)
    {
        const int steps = 12;
        for (int i = 0; i <= steps; i++)
        {
            float a = Mathf.Lerp(from, to, i / (float)steps) * Mathf.Deg2Rad;
            Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (fill <= .0005f) return;
        BuildPath();
        float total = along[along.Count - 1], stop = total * fill;
        // the visible part of the path
        var pts = new List<Vector2>(path.Count);
        for (int i = 0; i < path.Count; i++)
        {
            if (along[i] <= stop) { pts.Add(path[i]); continue; }
            float seg = along[i] - along[i - 1];
            pts.Add(Vector2.Lerp(path[i - 1], path[i], seg > 0f ? (stop - along[i - 1]) / seg : 0f));
            break;
        }
        if (pts.Count < 2) return;
        float half = thickness * .5f;
        var c = (Color32)color;
        var v = UIVertex.simpleVert; v.color = c;
        for (int i = 0; i < pts.Count; i++)
        {
            Vector2 tan = i == 0 ? pts[1] - pts[0] : i == pts.Count - 1 ? pts[i] - pts[i - 1] : pts[i + 1] - pts[i - 1];
            tan.Normalize();
            var n = new Vector2(-tan.y, tan.x) * half;
            v.position = pts[i] + n; vh.AddVert(v);
            v.position = pts[i] - n; vh.AddVert(v);
            if (i > 0) { int b = (i - 1) * 2; vh.AddTriangle(b, b + 2, b + 1); vh.AddTriangle(b + 1, b + 2, b + 3); }
        }
        // round caps at both ends (a full ring closes on itself, so no caps then)
        if (fill < .999f)
        {
            Cap(vh, pts[0], (pts[0] - pts[1]).normalized, half, c);
            Cap(vh, pts[pts.Count - 1], (pts[pts.Count - 1] - pts[pts.Count - 2]).normalized, half, c);
        }
    }

    static void Cap(VertexHelper vh, Vector2 at, Vector2 outward, float r, Color32 c)
    {
        const int steps = 10;
        var v = UIVertex.simpleVert; v.color = c;
        int centre = vh.currentVertCount;
        v.position = at; vh.AddVert(v);
        float baseAng = Mathf.Atan2(outward.y, outward.x);
        for (int i = 0; i <= steps; i++)
        {
            float a = baseAng - Mathf.PI * .5f + Mathf.PI * i / steps;
            v.position = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; vh.AddVert(v);
            if (i > 0) vh.AddTriangle(centre, centre + i, centre + i + 1);
        }
    }
}
