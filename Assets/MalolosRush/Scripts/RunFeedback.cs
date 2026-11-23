using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Small, cheap run feedback (DON, 29 Oct 2026): a soft chime when the runner clears a hazard with the right move (a jump over a low one,
/// a slide under a bar), a quieter cue for a close lane-change dodge past something tall, and a very slight field-of-view widening as the
/// run speeds up. No particles, no camera shake. Sits on the player; reads obstacles with one small overlap box per frame.
/// </summary>
public class RunFeedback : MonoBehaviour
{
    [Header("Clean pass chime")]
    [SerializeField] private bool cleanPassChime = true;
    [SerializeField, Range(0f, 1f)] private float chimeVolume = .55f;
    [SerializeField, Range(.8f, 2f)] private float chimePitch = 1.4f;
    [SerializeField] private float chimeCooldown = .35f;

    [Header("Near miss (a quick lane change past something tall)")]
    [SerializeField] private bool nearMissCue = true;
    [Tooltip("The dodge only counts if the obstacle was still this close (m) ahead in the runner's own lane when they moved - a late, hard move")]
    [SerializeField] private float nearMissWithin = 15f;
    [Tooltip("The runner must have changed lane this recently (seconds) - an obstacle in a lane you were never going to use is not a dodge")]
    [SerializeField] private float laneChangeWindow = .7f;
    [SerializeField, Range(0f, 1f)] private float nearMissVolume = .3f;
    [SerializeField, Range(.8f, 2f)] private float nearMissPitch = 1.15f;
    [Tooltip("8 Nov (DON: 'make it fun'): coins paid for a near miss (a late dodge past something tall). 0 = chime only")]
    [SerializeField, Range(0, 10)] private int nearMissCoins = 3;

    [Header("Speed sensation")]
    [SerializeField] private bool speedFov = true;
    [Tooltip("Extra field of view (degrees) at full speed")]
    [SerializeField, Range(0f, 10f)] private float maxFovBoost = 4.5f;
    [SerializeField] private float fovSmoothing = 2.5f;

    [Header("Debug")]
    [SerializeField] private bool logEvents;

    private PlayerController pc;
    private Camera cam;
    private readonly Collider[] hits = new Collider[32];
    private struct Track { public bool acted, near, done, tripped, wasInPath; public float lastSeen, lastInPathAhead; }
    /// <summary>23 Nov (DON: "slow-mo only for a super tight gap"): true when the last near miss was dodged in the final TightSeconds before impact.</summary>
    public static bool LastNearMissTight { get; private set; }
    /// <summary>Seconds of running left to the obstacle when the runner left its lane, for the last near miss (for tuning TightSeconds).</summary>
    public static float LastNearMissSeconds { get; private set; }
    public const float TightSeconds = .22f;
    private readonly Dictionary<int, Track> tracks = new Dictionary<int, Track>();
    private readonly List<int> prune = new List<int>();
    private float lastChime = -9f, fovBoost, baseFov, lastSetFov = -1f;

    /// <summary>21 Nov: true = a late dodge past something tall (close call), false = a clean jump over / slide under. RunFun listens.</summary>
    public static event System.Action<bool> Trick;
    /// <summary>21 Nov: a quick field-of-view kick (negative = zoom in) that eases back in about 0.4 s. Used by the close-call slow-mo.</summary>
    public static void FovPunch(float degrees) { punch = degrees; }
    private static float punch;

    public int CleanPasses { get; private set; }
    public int NearMisses { get; private set; }

    private void Awake() { pc = GetComponent<PlayerController>(); }

    private void Update()
    {
        if (pc == null || pc.IsGameOver || Time.timeScale <= 0f) return;
        Vector3 fwd = pc.ForwardDirection, right = pc.RightDirection;
        Vector3 pos = transform.position;
        if (fwd.sqrMagnitude < .01f) return;
        int n = Physics.OverlapBoxNonAlloc(pos + fwd * 6f + Vector3.up, new Vector3(3.8f, 2.4f, 11.5f), hits, Quaternion.LookRotation(fwd, Vector3.up), ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < n; i++)
        {
            var c = hits[i];
            Transform root = ObstacleRoot(c.transform);
            if (root == null) continue;
            int id = root.GetInstanceID();
            tracks.TryGetValue(id, out var t);
            if (t.done) { t.lastSeen = Time.time; tracks[id] = t; continue; }
            t.lastSeen = Time.time;
            Bounds b = c.bounds;
            Vector3 to = b.center - pos;
            float ahead = Vector3.Dot(to, fwd), lateral = Vector3.Dot(to, right);
            float halfDepth = Mathf.Abs(fwd.x) * b.extents.x + Mathf.Abs(fwd.z) * b.extents.z;
            float halfWide = Mathf.Abs(right.x) * b.extents.x + Mathf.Abs(right.z) * b.extents.z;
            float gap = Mathf.Abs(lateral) - halfWide;         // clearance between the runner's centre line and the edge
            bool inLane = gap < .45f;
            bool tall = b.max.y > 1.3f;
            if (pc.IsStumbling) t.tripped = true;
            if (inLane && Mathf.Abs(ahead) <= halfDepth + 1.0f)
            {
                if ((pc.IsAirborne && !tall) || (pc.IsSliding && b.min.y >= .9f)) t.acted = true;
            }
            // a dodge: this was in the runner's own path (close ahead, so a late move), and the runner has since moved out of it
            if (inLane && ahead > 1.5f && ahead < nearMissWithin) t.wasInPath = true;
            if (inLane && ahead > 0f) t.lastInPathAhead = Mathf.Max(0f, ahead - halfDepth);   // how close its FRONT was when the runner finally left its lane (a bus is 12 m long)
            if (!inLane && t.wasInPath && tall && Mathf.Abs(ahead) <= halfDepth + 1.0f && pc.SecondsSinceLaneChange < laneChangeWindow) t.near = true;

            if (ahead < -(halfDepth + 1.2f))                     // it is behind the runner now
            {
                t.done = true;
                if (!t.tripped && !pc.IsGameOver)
                {
                    if (t.acted && cleanPassChime) { CleanPasses++; Chime(chimePitch, chimeVolume, "clean pass"); Trick?.Invoke(false); }
                    else if (t.near && nearMissCue)
                    {
                        NearMisses++; Chime(nearMissPitch, nearMissVolume, "near miss");
                        LastNearMissSeconds = t.lastInPathAhead / Mathf.Max(5f, pc.EffectiveForwardSpeed);
                        LastNearMissTight = LastNearMissSeconds < TightSeconds;
                        Trick?.Invoke(true);
                        if (nearMissCoins > 0 && GameManager.Instance != null) GameManager.Instance.AddCoins(nearMissCoins);   // the coin counter punches
                    }
                }
            }
            tracks[id] = t;
        }
        if (tracks.Count > 24)
        {
            prune.Clear();
            foreach (var kv in tracks) if (Time.time - kv.Value.lastSeen > 1.5f) prune.Add(kv.Key);
            foreach (var k in prune) tracks.Remove(k);
        }
    }

    private void Chime(float pitch, float volume, string what)
    {
        if (Time.time - lastChime < chimeCooldown) return;
        lastChime = Time.time;
        AudioManager.PlayAccent(pitch, volume);
        if (logEvents) Debug.Log("[RunFeedback] " + what);
    }

    private static Transform ObstacleRoot(Transform t)
    {
        for (; t != null; t = t.parent) if (t.CompareTag("Obstacle")) return t;
        return null;
    }

    private void LateUpdate()
    {
        if (!speedFov || pc == null) return;
        if (cam == null) { cam = Camera.main; if (cam == null) return; baseFov = cam.fieldOfView; lastSetFov = -1f; }
        // if anything else (a cutscene, the landmark showcase) changed the field of view since we last set it, treat that as the new base
        if (lastSetFov >= 0f && Mathf.Abs(cam.fieldOfView - lastSetFov) > .05f) baseFov = cam.fieldOfView;
        float speed = pc.CurrentForwardSpeed * pc.ActiveSpeedMultiplier;
        float target = pc.IsGameOver ? 0f : Mathf.Clamp01(Mathf.InverseLerp(18f, 38f, speed)) * maxFovBoost;
        fovBoost = Mathf.Lerp(fovBoost, target, 1f - Mathf.Exp(-fovSmoothing * Time.unscaledDeltaTime));
        punch = Mathf.MoveTowards(punch, 0f, Time.unscaledDeltaTime * 18f);
        lastSetFov = baseFov + fovBoost + punch;
        cam.fieldOfView = lastSetFov;
    }

    private void OnDisable()
    {
        if (cam != null && lastSetFov >= 0f && Mathf.Abs(cam.fieldOfView - lastSetFov) < .05f) cam.fieldOfView = baseFov;
        lastSetFov = -1f; tracks.Clear();
    }
}
