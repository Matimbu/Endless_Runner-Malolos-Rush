using UnityEngine;

/// <summary>
/// 23 Nov 2026 (DON's VFX sheet for the Singkaban jump pad): the chevrons glow warm gold with a soft halo, and the glow travels from the low edge
/// toward the launch edge (chevron 0 -> 2) so the direction reads at running speed. Drives the additive chevron overlays the prefab builder
/// (Editor/JumpPadMeshyBuilder.cs) placed on the Meshy mat. Own file so the prefab keeps the script link. Visual only.
/// </summary>
public class JumpPadGlow : MonoBehaviour
{
    public Renderer[] chevrons;
    public Renderer halo;
    public float cycle = .9f;
    static readonly Color Gold = new Color(1f, .78f, .28f);
    static readonly int ColorId = Shader.PropertyToID("_BaseColor");
    MaterialPropertyBlock mpb;

    void OnEnable() { if (mpb == null) mpb = new MaterialPropertyBlock(); }

    void Update()
    {
        if (chevrons == null || mpb == null) return;
        float t = Time.time / cycle;
        for (int i = 0; i < chevrons.Length; i++)
        {
            if (chevrons[i] == null) continue;
            // a wave that runs low -> launch: each chevron peaks a third of a cycle after the one before it
            float w = Mathf.Repeat(t - i / (float)chevrons.Length, 1f);
            float pulse = Mathf.Exp(-w * 6f);
            Color c = Gold * (.45f + 1.1f * pulse); c.a = Mathf.Clamp01(.55f + .45f * pulse);
            mpb.SetColor(ColorId, c);
            chevrons[i].SetPropertyBlock(mpb);
        }
        if (halo != null)
        {
            Color h = Gold * (.22f + .08f * Mathf.Sin(Time.time * 4f)); h.a = .5f;
            mpb.SetColor(ColorId, h);
            halo.SetPropertyBlock(mpb);
        }
    }
}
