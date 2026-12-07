using UnityEngine;

/// <summary>
/// 7 Dec 2026 (DON: "what other animations ... so it's not awkward"): the Marching Band event's musicians march in place, in step:
/// each one (a piece cut by Editor/BandSplitBuilder, pivoted at its feet) bobs on every step, shifts its weight left / right, and leans
/// into the beat. 120 steps a minute like a real band; a tiny offset per musician so it never looks like one block.
/// </summary>
public sealed class BandMarch : MonoBehaviour
{
    Transform[] men; Vector3[] pos; Quaternion[] rot; float[] lag;
    public float stepsPerSecond = 2f;

    /// <summary>Swaps a band model's single static mesh (child "Visual") for its split musicians; false when the split is missing.</summary>
    public static bool Apply(GameObject band)
    {
        var vis = band.transform.Find("Visual"); if (vis == null) return false;
        var mf = vis.GetComponent<MeshFilter>(); var mr = vis.GetComponent<MeshRenderer>();
        if (mf == null || mr == null || mf.sharedMesh == null) return false;
        var split = Resources.Load<GameObject>("BandSplit/" + mf.sharedMesh.name);
        if (split == null) return false;
        var g = Instantiate(split, vis, false); g.name = "Musicians";
        mr.enabled = false;
        g.AddComponent<BandMarch>();
        return true;
    }

    void Awake() => Recache();

    /// <summary>Takes the musicians' current places as their rest poses (after ThemedEvents re-forms the band).</summary>
    public void Recache()
    {
        int n = transform.childCount;
        men = new Transform[n]; pos = new Vector3[n]; rot = new Quaternion[n]; lag = new float[n];
        for (int i = 0; i < n; i++)
        {
            men[i] = transform.GetChild(i); pos[i] = men[i].localPosition; rot[i] = men[i].localRotation;
            lag[i] = ((i * 37) % 7) * .012f;
        }
    }

    void Update()
    {
        for (int i = 0; i < men.Length; i++)
        {
            float step = (Time.time - lag[i]) * stepsPerSecond * Mathf.PI;   // one step = half a sine
            float lift = Mathf.Abs(Mathf.Sin(step));
            men[i].localPosition = pos[i] + Vector3.up * (.05f * lift);
            men[i].localRotation = rot[i] * Quaternion.Euler(2.5f * lift, 3f * Mathf.Sin(step * .25f + i), 3.5f * Mathf.Cos(step));
        }
    }
}
