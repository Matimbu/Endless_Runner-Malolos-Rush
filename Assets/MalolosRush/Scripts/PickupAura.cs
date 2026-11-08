using UnityEngine;

/// <summary>
/// Makes a power-up or relic read as "special, not a coin" from a distance: a soft glowing halo that always
/// faces the camera, a ripple ring on the road underneath, a springy bounce, and (relics) a tall light beam.
/// The pieces are built once in Awake from two shared additive materials, so pooled pickups keep theirs.
/// Set up by Tools > Malolos Rush > Setup Pickups.
/// </summary>
public class PickupAura : MonoBehaviour
{
    [SerializeField] private Material glowMaterial;   // soft radial glow, additive
    [SerializeField] private Material ringMaterial;   // thin ring, additive
    [SerializeField] private Color color = new Color(0.35f, 0.9f, 1f, 1f);
    [Tooltip("Halo diameter in metres")]
    [SerializeField] private float haloSize = 2.2f;
    [SerializeField] private bool lightBeam = false;
    [SerializeField] private float beamHeight = 14f;
    [Tooltip("The model to bounce (leave empty to skip the bounce)")]
    [SerializeField] private Transform bounceTarget;
    [SerializeField] private float bounceHeight = 0.3f;
    [SerializeField] private float bounceSpeed = 2.6f;

    private Transform halo, ring, beam;
    private Renderer haloR, ringR;
    private MaterialPropertyBlock mpb;
    private Vector3 bounceBase;
    private Camera cam;
    private float phase;
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    public void Configure(Material glow, Material ringMat, Color c, bool beamOn, Transform bounce)
    {
        glowMaterial = glow; ringMaterial = ringMat; color = c; lightBeam = beamOn; bounceTarget = bounce;
    }

    private void Awake()
    {
        mpb = new MaterialPropertyBlock();
        phase = Random.value * 10f;
        if (bounceTarget != null) bounceBase = bounceTarget.localPosition;
        if (glowMaterial == null) return;

        halo = Quad("Aura_Halo", glowMaterial, out haloR);
        halo.localPosition = Vector3.zero;

        // the ring lies on the road under the pickup
        float down = 1f;
        if (Physics.Raycast(transform.position + Vector3.up * .2f, Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore))
            down = transform.position.y - hit.point.y - .05f;
        ring = Quad("Aura_Ring", ringMaterial != null ? ringMaterial : glowMaterial, out ringR);
        ring.position = transform.position + Vector3.down * down;
        ring.rotation = Quaternion.Euler(90f, 0f, 0f);

        if (lightBeam)
        {
            beam = new GameObject("Aura_Beam").transform;
            beam.SetParent(transform, false);
            beam.position = transform.position + Vector3.down * down + Vector3.up * beamHeight * .5f;
            for (int i = 0; i < 2; i++)
            {
                var q = Quad("Beam" + i, glowMaterial, out var br);
                q.SetParent(beam, false);
                q.localPosition = Vector3.zero;
                q.localRotation = Quaternion.Euler(0f, i * 90f, 0f);
                q.localScale = new Vector3(1.1f, beamHeight, 1f);
                Tint(br, color, .55f);
            }
        }
    }

    private Transform Quad(string n, Material m, out Renderer r)
    {
        var g = new GameObject(n);                              // a bare quad: no collider to get in the way of pickup
        g.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        g.transform.SetParent(transform, false);
        r = g.AddComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return g.transform;
    }

    private void Tint(Renderer r, Color c, float alpha)
    {
        if (r == null) return;
        c.a = alpha;
        r.GetPropertyBlock(mpb);
        mpb.SetColor(BaseColor, c);
        r.SetPropertyBlock(mpb);
    }

    private bool shineChecked;

    private void LateUpdate()
    {
        float t = Time.time + phase;
        // 8 Nov: a pickup with the new PickupShine (gold sunburst) drops this halo and ring. Under the world bend their soft glow drew
        // as a solid cyan square, and cyan fights the gold shine. The bounce stays.
        if (!shineChecked)
        {
            shineChecked = true;
            if (GetComponent<PickupShine>() != null)
            {
                if (haloR != null) haloR.enabled = false;
                if (ringR != null) ringR.enabled = false;
                halo = ring = null;
            }
        }
        if (halo != null)
        {
            if (cam == null) cam = Camera.main;
            if (cam != null) halo.rotation = Quaternion.LookRotation(halo.position - cam.transform.position);
            float pulse = 1f + .12f * Mathf.Sin(t * 4f);
            halo.localScale = Vector3.one * haloSize * pulse / Mathf.Max(transform.lossyScale.x, 1e-4f);
            Tint(haloR, color, .75f + .25f * Mathf.Sin(t * 4f));
        }
        if (ring != null)
        {
            float k = Mathf.Repeat(t * .8f, 1f);                     // ripple outward and fade
            ring.localScale = Vector3.one * Mathf.Lerp(.6f, 2.4f, k) / Mathf.Max(transform.lossyScale.x, 1e-4f);
            Tint(ringR, color, 1f - k);
        }
        if (bounceTarget != null)
            bounceTarget.localPosition = bounceBase + Vector3.up * Mathf.Abs(Mathf.Sin(t * bounceSpeed)) * bounceHeight
                                         / Mathf.Max(transform.lossyScale.y, 1e-4f);
    }
}
