using UnityEngine;

/// <summary>
/// 8 Nov 2026 (DON: "boring, make it fun"): an oncoming vehicle announces itself. Two headlight glows on its front that flash
/// faster when it is in the runner's lane, and one jeepney "beep-beep" when it is in the runner's lane and about 40 m out.
/// Added by RoadSpawner to incoming vehicles the first time they spawn (pooled objects keep it). The horn is synthesized once
/// (no audio asset) and plays at the player's SFX volume.
/// </summary>
public class OncomingVehicleCue : MonoBehaviour
{
    const float HornDistance = 42f, GlowDistance = 90f, LaneHalfWidth = 1.5f;
    static AudioClip horn;
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    private Transform runner;
    private Vector3 runnerFwd, runnerRight;
    private PlayerController pc;
    private Renderer[] glows;
    private MaterialPropertyBlock mpb;
    private AudioSource source;
    private bool honked;
    private float phase;

    /// <summary>Called by RoadSpawner on every spawn (pooled objects are reused).</summary>
    public void Arm(PlayerController player, Material glowMaterial)
    {
        pc = player; runner = player != null ? player.transform : null;
        honked = false; phase = Random.value * 3f;
        if (glows == null && glowMaterial != null) BuildGlows(glowMaterial);
    }

    private void BuildGlows(Material mat)
    {
        // the front of the vehicle is the end nearest the runner when it spawns (it faces the runner)
        var rends = GetComponentsInChildren<Renderer>();
        if (rends.Length == 0) return;
        Bounds b = rends[0].bounds;
        foreach (var r in rends) b.Encapsulate(r.bounds);
        // "forward" of the vehicle = toward the runner (it is ahead of the runner and drives at them), whatever axis the model uses
        Vector3 fwd = pc != null ? -pc.ForwardDirection : transform.forward; fwd.y = 0f; fwd.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, fwd);
        float halfLen = Mathf.Abs(fwd.x) * b.extents.x + Mathf.Abs(fwd.z) * b.extents.z;
        float halfWide = Mathf.Abs(right.x) * b.extents.x + Mathf.Abs(right.z) * b.extents.z;
        Vector3 front = new Vector3(b.center.x, b.min.y + Mathf.Min(1.0f, b.size.y * .35f), b.center.z) + fwd * (halfLen + .05f);
        glows = new Renderer[2];
        for (int i = 0; i < 2; i++)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = "HeadlightGlow" + i;
            q.transform.SetParent(transform, true);
            q.transform.position = front + right * (i == 0 ? -1f : 1f) * Mathf.Max(.4f, halfWide - .35f);
            q.transform.localScale = Vector3.one * .9f;
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            glows[i] = r;
        }
        mpb = new MaterialPropertyBlock();
    }

    private void Update()
    {
        if (runner == null || pc == null) return;
        runnerFwd = pc.ForwardDirection; runnerRight = pc.RightDirection;
        Vector3 rel = transform.position - runner.position; rel.y = 0f;
        float ahead = Vector3.Dot(rel, runnerFwd), lateral = Mathf.Abs(Vector3.Dot(rel, runnerRight));
        bool inLane = lateral < LaneHalfWidth;

        if (glows != null)
        {
            float k = 0f;
            if (ahead > 0f && ahead < GlowDistance)
                k = inLane ? (Mathf.Sin((Time.time + phase) * 18f) > 0f ? 1.6f : .35f)   // flashing: you are in its way
                           : .8f;
            var cam = Camera.main;
            foreach (var g in glows)
            {
                if (g == null) continue;
                g.enabled = k > 0f;
                if (k <= 0f) continue;
                g.GetPropertyBlock(mpb); mpb.SetColor(BaseColor, new Color(1f, .92f, .6f, 1f) * k); g.SetPropertyBlock(mpb);
                if (cam != null) g.transform.rotation = cam.transform.rotation;
            }
        }

        if (!honked && inLane && ahead > 6f && ahead < HornDistance && !pc.IsGameOver && Time.timeScale > 0f)
        {
            honked = true;
            Honk();
        }
    }

    private void Honk()
    {
        if (horn == null) horn = MakeHorn();
        if (source == null)
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false; source.spatialBlend = 0f;
        }
        float vol = AudioManager.Instance != null ? AudioManager.Instance.EffectiveSfxVolume : 1f;
        if (vol <= 0f) return;   // Mute All / SFX mute
        source.pitch = Random.Range(.94f, 1.06f);
        source.PlayOneShot(horn, .32f * vol);
    }

    /// <summary>A jeepney horn: two short two-tone blasts (about 0.5 s).</summary>
    private static AudioClip MakeHorn()
    {
        const int rate = 22050; const float len = .52f;
        int n = (int)(rate * len);
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / rate;
            bool on = t < .19f || (t > .26f && t < .50f);
            if (!on) continue;
            float local = t < .19f ? t : t - .26f, dur = t < .19f ? .19f : .24f;
            float env = Mathf.Clamp01(local / .012f) * Mathf.Clamp01((dur - local) / .03f);
            // two detuned reedy tones (a rough square-ish wave) like a car horn
            float a = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 415f * t)) * .5f + Mathf.Sin(2f * Mathf.PI * 415f * t) * .5f;
            float b = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 523f * t)) * .5f + Mathf.Sin(2f * Mathf.PI * 523f * t) * .5f;
            data[i] = (a + b) * .22f * env;
        }
        var clip = AudioClip.Create("JeepneyHorn", n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
