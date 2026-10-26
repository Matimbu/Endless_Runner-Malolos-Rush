using UnityEngine;

/// <summary>
/// Light and glow for the Malolos Bayan heritage obstacles (DON, 26 Oct 2026). Pulses the lantern halos and sweeps the floor cue
/// chevrons (jump = yellow, slide = blue) toward the obstacle. Cheap: a handful of quads, no per-frame allocations, and it only
/// runs while the object is enabled (pooled objects are disabled off screen). Halos face the camera.
/// </summary>
public class HeritageFx : MonoBehaviour
{
    [SerializeField] private Renderer[] halos;
    [SerializeField] private Color haloColor = new Color(.75f, .5f, .22f, 1f);
    [SerializeField] private float haloPulseSpeed = 2.2f;
    [SerializeField] private Renderer[] chevrons;
    [SerializeField] private Color chevronColor = new Color(1f, .85f, .2f, 1f);
    [SerializeField] private float chevronSpeed = 1.6f;
    [SerializeField] private float chevronStagger = .22f;

    private MaterialPropertyBlock mpb;
    private float phase;
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private Transform cam;

    private void OnEnable()
    {
        if (mpb == null) mpb = new MaterialPropertyBlock();
        phase = Random.value * 10f;
        var c = Camera.main; cam = c != null ? c.transform : null;
    }

    private void Update()
    {
        float t = Time.time + phase;
        if (halos != null)
            for (int i = 0; i < halos.Length; i++)
            {
                var r = halos[i]; if (r == null) continue;
                float k = .78f + .22f * Mathf.Sin(t * haloPulseSpeed + i * 1.7f) + .06f * Mathf.Sin(t * 7.3f + i);
                r.GetPropertyBlock(mpb); mpb.SetColor(BaseColor, haloColor * k); r.SetPropertyBlock(mpb);
                if (cam != null) r.transform.rotation = cam.rotation;
            }
        if (chevrons != null)
            for (int i = 0; i < chevrons.Length; i++)
            {
                var r = chevrons[i]; if (r == null) continue;
                // a wave running toward the obstacle: the nearest chevron lights first
                float w = Mathf.Repeat(t * chevronSpeed - i * chevronStagger * chevronSpeed, 1.6f);
                float k = Mathf.Clamp01(1f - Mathf.Abs(w - .5f) * 2.2f);
                r.GetPropertyBlock(mpb); mpb.SetColor(BaseColor, chevronColor * (.18f + .82f * k)); r.SetPropertyBlock(mpb);
            }
    }
}
