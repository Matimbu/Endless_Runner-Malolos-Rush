using UnityEngine;

/// <summary>
/// Cheap "alive" motion for the set dressing (the game should feel like a living town): a blinking arrow board,
/// a dump truck that backs and fills, swinging cranes. Plain transform / emission changes only - no Animator, no
/// physics - and nothing runs while the piece is off screen, so dozens of these cost less than one traffic car.
/// Pieces are set up by Tools > Malolos Rush > Worksite Life (which also clears their static flag).
/// </summary>
public class WorksiteLife : MonoBehaviour
{
    public enum Mode { Blink, Shuttle, Swing, Bob, Nod }

    /// <summary>Global kill switch (e.g. for low-end phones).</summary>
    public static bool Enabled = true;

    [SerializeField] private Mode mode = Mode.Blink;
    [Tooltip("Blink: seconds per on/off cycle. Swing/Bob: seconds per full back-and-forth.")]
    [SerializeField] private float period = 1f;
    [Tooltip("Shuttle: world offset from the start spot to the far spot.")]
    [SerializeField] private Vector3 travel = new Vector3(0, 0, -20f);
    [Tooltip("Shuttle: metres per second. Swing/Nod: degrees each way. Bob: metres up and down.")]
    [SerializeField] private float amount = 2.5f;
    [Tooltip("Shuttle: seconds parked at each end.")]
    [SerializeField] private float pause = 4f;

    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
    private Renderer[] rends;
    private MaterialPropertyBlock block;
    private Vector3 homePos;
    private Quaternion homeRot;
    private float clock;
    private int lastBlink = -1;

    private void Awake()
    {
        rends = GetComponentsInChildren<Renderer>();
        homePos = transform.localPosition;
        homeRot = transform.localRotation;
        clock = Random.value * 10f;                     // copies don't move in lockstep
    }

    private bool OnScreen()
    {
        for (int i = 0; i < rends.Length; i++) if (rends[i].isVisible) return true;
        return false;
    }

    private void Update()
    {
        if (!Enabled || !OnScreen()) return;
        clock += Time.deltaTime;
        switch (mode)
        {
            case Mode.Blink:
            {
                int on = Mathf.Repeat(clock, period) < period * .55f ? 1 : 0;
                if (on == lastBlink) return;            // only touch the renderers when it flips
                lastBlink = on;
                if (block == null) block = new MaterialPropertyBlock();
                block.SetColor(EmissionId, on == 1 ? Color.white : Color.black);
                for (int i = 0; i < rends.Length; i++) rends[i].SetPropertyBlock(block);
                break;
            }
            case Mode.Shuttle:
            {
                float move = travel.magnitude / Mathf.Max(.1f, amount);
                float c = Mathf.Repeat(clock, 2f * (move + pause)), f;
                if (c < pause) f = 0f;
                else if (c < pause + move) f = Mathf.SmoothStep(0f, 1f, (c - pause) / move);
                else if (c < 2f * pause + move) f = 1f;
                else f = 1f - Mathf.SmoothStep(0f, 1f, (c - 2f * pause - move) / move);
                transform.localPosition = homePos + (transform.parent ? transform.parent.InverseTransformVector(travel) : travel) * f;
                break;
            }
            case Mode.Swing:
                transform.localRotation = homeRot * Quaternion.Euler(0f, Mathf.Sin(clock * 6.2832f / period) * amount, 0f);
                break;
            case Mode.Nod:                              // tip about local X (an excavator arm digging)
                transform.localRotation = homeRot * Quaternion.Euler(Mathf.Sin(clock * 6.2832f / period) * amount, 0f, 0f);
                break;
            case Mode.Bob:
                transform.localPosition = homePos + Vector3.up * (Mathf.Sin(clock * 6.2832f / period) * .5f + .5f) * amount;
                break;
        }
    }
}
