using UnityEngine;

/// <summary>
/// The guard shows up behind the runner when they stumble, runs on their heels for a couple of seconds, then falls back out of view
/// (DON, 27 Oct 2026 - the Subway Surfers beat). Works while Guard Mode is OFF: it only spawns a cosmetic copy of the guard model,
/// so by itself it cannot catch anyone. With Catch On Second Stumble ON (Subway Surfers rule) a second stumble while he is still there
/// ends the run, like GuardController does in Guard Mode; switch it off for a pure cameo. GuardController keeps owning the real chase when
/// Guard Mode is on; PlayerController calls this only when it is off.
/// </summary>
public class StumbleGuardCameo : MonoBehaviour
{
    [SerializeField] private GameObject guardPrefab;
    [SerializeField] private PlayerController player;
    [Tooltip("Where he starts and where he drops back to - out of view behind the camera (m behind the runner)")]
    [SerializeField] private float farGap = 11f;
    [Tooltip("How close he gets (m behind the runner): head and shoulders at the bottom of the screen, like the start-of-run view")]
    [SerializeField] private float nearGap = 4.4f;
    [SerializeField] private float rushInSeconds = .4f;
    [Tooltip("Seconds he stays on the runner's heels")]
    [SerializeField] private float holdSeconds = 1.6f;
    [SerializeField] private float fallBackSeconds = 1f;

    [Header("Catch (Subway Surfers rule)")]
    [Tooltip("A second stumble while the guard is still there ends the run: he catches the runner. Off = cosmetic cameo only.")]
    [SerializeField] private bool catchOnSecondStumble = true;
    [Tooltip("Breather right after a stumble: another stumble or bump this soon doesn't count (the same bump twice)")]
    [SerializeField] private float graceSeconds = 1f;
    [Tooltip("After a catch he walks up to the fallen runner at this speed and stops this far behind")]
    [SerializeField] private float walkUpSpeed = 4f;
    [SerializeField] private float standBehind = 1.3f;

    private GameObject guard;
    private bool caught;
    private float caughtGap;
    private float lastStumbleTime = -99f;
    private Animator guardAnimator;
    private float clock = -1f;

    private void Awake() { if (player == null) player = GetComponent<PlayerController>(); }

    /// <summary>Call when the runner stumbles. A second stumble while he is still there just restarts his stay.</summary>
    public void Show()
    {
        if (guardPrefab == null || player == null || player.IsGameOver || caught) return;
        bool guardHere = guard != null && guard.activeSelf && clock >= 0f;
        if (catchOnSecondStumble && guardHere && Time.time - lastStumbleTime >= graceSeconds && !player.IsInvincible) { Catch(); return; }
        lastStumbleTime = Time.time;
        if (guard == null)
        {
            guard = Instantiate(guardPrefab);
            guard.name = "StumbleGuardCameo";
            WorldBendRuntimeMaterials.Prepare(guard);   // 10 Dec: follows the world bend
            foreach (var c in guard.GetComponentsInChildren<Collider>(true)) c.enabled = false;   // cosmetic only: can never catch anyone
            guardAnimator = guard.GetComponentInChildren<Animator>();
        }
        float visibleNow = clock >= 0f && clock < rushInSeconds + holdSeconds ? Mathf.Min(clock, rushInSeconds) : 0f;
        clock = visibleNow;           // already close: keep the gap, just extend the stay
        guard.SetActive(true);
        Place(GapAt(clock));
        if (guardAnimator != null) guardAnimator.speed = 1f;
    }

    private void Catch()
    {
        caught = true;
        caughtGap = Vector3.Dot(transform.position - guard.transform.position, player.ForwardDirection);
        player.StopForCatch();
        if (GameManager.Instance != null) GameManager.Instance.EndGame(Mathf.RoundToInt(player.CurrentDistance));
        Debug.Log("Player caught by the guard (second stumble)");
    }

    private float GapAt(float t)
    {
        if (t < rushInSeconds) return Mathf.Lerp(farGap, nearGap, Mathf.SmoothStep(0f, 1f, t / rushInSeconds));
        float afterHold = t - rushInSeconds - holdSeconds;
        if (afterHold <= 0f) return nearGap + Mathf.Sin(t * 9f) * .12f;   // a little bob on his heels
        return Mathf.Lerp(nearGap, farGap, Mathf.SmoothStep(0f, 1f, afterHold / fallBackSeconds));
    }

    private void Place(float gap)
    {
        Vector3 fwd = player.ForwardDirection, right = player.RightDirection;
        Vector3 p = transform.position - fwd * gap;
        // follow the runner's lane, quickly but not instantly
        Vector3 cur = guard.transform.position;
        float lateralNow = Vector3.Dot(cur - transform.position, right);
        float lateral = Mathf.Lerp(lateralNow, 0f, Mathf.Clamp01(Time.deltaTime * 10f));
        if (clock < .01f) lateral = 0f;
        p += right * lateral;
        p.y = transform.position.y;
        guard.transform.SetPositionAndRotation(p, Quaternion.LookRotation(fwd, Vector3.up));
    }

    private void Update()
    {
        if (guard == null) return;
        if (caught)
        {
            if (!player.IsGameOver) { caught = false; Hide(); return; }      // revived: he's gone again
            caughtGap = Mathf.MoveTowards(caughtGap, standBehind, walkUpSpeed * Time.deltaTime);
            clock = 0f; Place(caughtGap);
            if (Mathf.Approximately(caughtGap, standBehind) && guardAnimator != null) guardAnimator.speed = 0f;
            return;
        }
        if (clock < 0f) return;
        if (player.IsGameOver) { Hide(); return; }
        clock += Time.deltaTime;
        if (clock > rushInSeconds + holdSeconds + fallBackSeconds) { Hide(); return; }
        Place(GapAt(clock));
    }

    private void Hide() { clock = -1f; caught = false; lastStumbleTime = -99f; if (guard != null) guard.SetActive(false); }
    private void OnDisable() { if (guard != null) guard.SetActive(false); clock = -1f; }
    private void OnDestroy() { if (guard != null) Destroy(guard); }

    public void ResetForNewRun() { caught = false; lastStumbleTime = -99f; Hide(); }

}
