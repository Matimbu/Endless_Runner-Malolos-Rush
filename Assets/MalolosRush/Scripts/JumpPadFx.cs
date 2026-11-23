using UnityEngine;

/// <summary>
/// 23 Nov 2026 (DON's VFX sheet, "launch FX"): when a jump pad fires - a quick gold flash at the lip, a few gold sparkles around the takeoff,
/// and a short curved gold light trail that follows the runner into the jump (about 0.6 s). One shared object, made on first use; uses the
/// pickup-shine materials from Resources/PickupFx so nothing new has to survive shader stripping. The jump itself is untouched.
/// </summary>
public sealed class JumpPadFx : MonoBehaviour
{
    static JumpPadFx inst;
    static readonly Color Gold = new Color(1f, .8f, .3f);
    static readonly int ColorId = Shader.PropertyToID("_BaseColor");
    TrailRenderer trail; Transform flash; Renderer flashR; MaterialPropertyBlock mpb;
    float flashAge = 9f, trailOff = -1f;
    const float FlashTime = .3f, TrailSeconds = .6f;

    public static void Launch(Vector3 lip, PlayerController runner)
    {
        if (inst == null)
        {
            var core = Resources.Load<Material>("PickupFx/M_ShineCore");
            if (core == null) return;
            inst = new GameObject("JumpPadFx").AddComponent<JumpPadFx>();
            inst.Build(core);
        }
        inst.Play(lip, runner);
    }

    void Build(Material core)
    {
        mpb = new MaterialPropertyBlock();
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>());
        q.name = "PadFlash"; q.transform.SetParent(transform, false);
        flash = q.transform; flashR = q.GetComponent<Renderer>(); flashR.sharedMaterial = core;
        flashR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        q.SetActive(false);
        var tgo = new GameObject("PadTrail"); tgo.transform.SetParent(transform, false);
        trail = tgo.AddComponent<TrailRenderer>();
        trail.sharedMaterial = core; trail.time = .35f; trail.minVertexDistance = .2f; trail.emitting = false;
        trail.widthCurve = new AnimationCurve(new Keyframe(0f, .55f), new Keyframe(1f, 0f));
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(1f, .95f, .7f), 0f), new GradientColorKey(Gold, .4f), new GradientColorKey(new Color(1f, .55f, .15f), 1f) },
                  new[] { new GradientAlphaKey(.9f, 0f), new GradientAlphaKey(.55f, .5f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = g;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.textureMode = LineTextureMode.Stretch;
    }

    void Play(Vector3 lip, PlayerController runner)
    {
        // flash at the lip
        flash.gameObject.SetActive(true);
        flash.position = lip + Vector3.up * .35f;
        flashAge = 0f;
        // sparkles around the takeoff (the shared pickup burst: rays + core, gold)
        PickupShine.Burst(lip + Vector3.up * .5f, Gold);
        PickupShine.Burst(lip + Vector3.up * 1.2f + (runner != null ? runner.RightDirection * .8f : Vector3.right * .8f), Gold);
        PickupShine.Burst(lip + Vector3.up * 1.2f - (runner != null ? runner.RightDirection * .8f : Vector3.right * .8f), Gold);
        // the light trail rides on the runner's chest for a moment
        if (runner != null)
        {
            trail.transform.SetParent(runner.transform, false);
            trail.transform.localPosition = new Vector3(0f, 1f, -.2f);
            trail.Clear(); trail.emitting = true;
            trailOff = Time.time + TrailSeconds;
        }
    }

    void LateUpdate()
    {
        if (flash != null && flash.gameObject.activeSelf)
        {
            flashAge += Time.deltaTime;
            var cam = Camera.main;
            if (cam != null) flash.rotation = Quaternion.LookRotation(flash.position - cam.transform.position, Vector3.up);
            float k = flashAge / FlashTime;
            flash.localScale = Vector3.one * Mathf.Lerp(.6f, 2.6f, Mathf.Sqrt(Mathf.Clamp01(k)));
            Color c = Gold * 1.6f; c.a = Mathf.Clamp01(1f - k);
            mpb.SetColor(ColorId, c); flashR.SetPropertyBlock(mpb);
            if (flashAge >= FlashTime) flash.gameObject.SetActive(false);
        }
        if (trailOff > 0f && Time.time > trailOff)
        {
            trailOff = -1f; trail.emitting = false;
        }
        if (trailOff < 0f && trail != null && trail.transform.parent != transform && !trail.emitting && trail.positionCount == 0)
            trail.transform.SetParent(transform, false);   // home again once the trail has faded
    }
}
