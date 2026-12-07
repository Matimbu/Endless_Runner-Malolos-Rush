using UnityEngine;

/// <summary>
/// 7 Dec 2026 (DON: "adjust the arch and sign, it's hiding the coins and numbers in the HUD"): a big sign over the road grows into the top of
/// the screen as the runner comes up to it and covers the score / coins / keys. Once the sign's top reaches the HUD band it shrinks away
/// (and comes back if it drops out of it again). Its top is measured once at full size, so shrinking never feeds back into the check.
/// </summary>
public sealed class HudClearSign : MonoBehaviour
{
    /// <summary>Viewport height where the sign starts to shrink / is gone (the HUD rows sit above about 0.87).</summary>
    public float startY = .78f, goneY = .87f;
    Vector3 baseScale; float topOffset = -1f; Camera cam; float k = 1f;

    public static HudClearSign Add(Transform t) { var c = t.GetComponent<HudClearSign>(); return c != null ? c : t.gameObject.AddComponent<HudClearSign>(); }

    /// <summary>Gathers the top board of an arch (children of 'root' at or above minY, within maxHalfX of the middle; the full-width beam
    /// and the posts stay) under one node that shrinks around (0, pivotY) as a single sign.</summary>
    public static HudClearSign GroupTop(Transform root, float minY, float maxHalfX, float pivotY)
    {
        var g = new GameObject("HudSign").transform; g.SetParent(root, false); g.localPosition = new Vector3(0f, pivotY, 0f);
        var pick = new System.Collections.Generic.List<Transform>();
        foreach (Transform c in root)
        {
            if (c == g) continue;
            var lp = c.localPosition;
            if (lp.y < minY || Mathf.Abs(lp.x) > maxHalfX) continue;
            if (c.GetComponent<MeshFilter>() != null && c.localScale.x * .5f > maxHalfX) continue;   // the beam across the road
            pick.Add(c);
        }
        foreach (var c in pick) c.SetParent(g, true);
        return Add(g);
    }

    void Start()
    {
        baseScale = transform.localScale;
        var rs = GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) { enabled = false; return; }
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        topOffset = b.max.y - transform.position.y;
    }

    void LateUpdate()
    {
        if (topOffset < 0f) return;
        if (cam == null) { var f = FindFirstObjectByType<CameraFollow>(); cam = f != null ? f.GetComponent<Camera>() : Camera.main; if (cam == null) return; }
        Vector3 vp = cam.WorldToViewportPoint(transform.position + Vector3.up * topOffset);
        float target = vp.z <= 0f ? 0f : 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(startY, goneY, vp.y));
        k = Mathf.MoveTowards(k, target, Time.deltaTime * 6f);
        transform.localScale = baseScale * Mathf.Max(k, .001f);
    }
}
