using UnityEngine;

/// <summary>
/// Guard Chase System - matches the approved flowchart:
///   Spawn Guard Behind Player -> Chase -> Distance Check (Far/Normal/Close)
///   Far = score multiplier bonus, Close = still just the score state (actual catch is
///   physical collision - see CatchPlayer()).
///   Guard speed is a proportional "leash" that settles at currentTargetGap behind the
///   player (self-stabilizing, not a runaway ramp) - the leash tightens a little at each
///   Zone Transition (every zoneTransitionInterval units traveled), so later parts of the
///   run get harder instead of the whole run feeling uniformly easy or uniformly brutal.
///
/// Setup: Attach to a Guard character GameObject placed behind the Player in the scene.
/// Assign the Player reference in the Inspector.
/// </summary>
public class GuardController : MonoBehaviour
{
    public static GuardController Instance { get; private set; }

    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private PlayerController playerController;

    [Header("Distance Thresholds")]
    [Tooltip("Beyond this distance behind the player = 'Far' (bonus multiplier)")]
    [SerializeField] private float farDistance = 12f;
    [Tooltip("Within this distance = 'Close' (catch/Game Over)")]
    [SerializeField] private float closeDistance = 3f;

    [Header("Guard Speed")]
    [SerializeField] private float maxSpeed = 36f;
    [Tooltip("How fast the guard can shift sideways to match the player's lane - must exceed the player's lane-change speed or lane-juking becomes a permanent dodge")]
    [SerializeField] private float lateralTrackingSpeed = 20f;
    [Tooltip("Farther back than this the guard is behind the camera, out of view: he lines up with the player's " +
             "lane at once instead of visibly sliding across the street (which looked like he came from the side).")]
    [SerializeField] private float outOfViewGap = 5f;

    [Header("Chase Leash (proportional catch-up)")]
    [Tooltip("The gap (m) the guard settles into and holds while the player runs clean - far enough back that he's " +
             "out of view (he's visible at ~5 m and closer). Fails pull him in from here; see Pressure.")]
    [SerializeField] private float targetGap = 7.5f;
    [Tooltip("How much the target gap shrinks at each Zone Transition. 0 = he never comes into view by distance " +
             "alone, only through fails (user, 19 Oct).")]
    [SerializeField] private float gapShrinkPerZone = 0f;
    [Tooltip("Target gap never shrinks past this floor, so late-game is dangerous but not an instant, " +
             "unavoidable catch the moment a zone transition lands.")]
    [SerializeField] private float minTargetGap = 2f;
    [Tooltip("How aggressively the guard corrects toward the target gap - speed correction = gap error * this. " +
             "Higher = snaps to the target gap faster; lower = drifts toward it more gently.")]
    [SerializeField] private float catchUpGain = 0.4f;
    [Tooltip("Clamp on the correction itself so a huge gap error (e.g. right after spawn) can't produce an " +
             "absurd instantaneous speed spike.")]
    [SerializeField] private float maxSpeedCorrection = 15f;

    [Header("Start Show")]
    [Tooltip("At the start of a run the guard is in shot, so the player sees who's chasing them: head and shoulders " +
             "at the bottom of the screen at ~5 m. He's placed at this gap on the first frame (not measured from the " +
             "scene - that read anything from 1.5 to 9 m depending on frame order, and 1.5 caught the player at once).")]
    [SerializeField] private float introGap = 5f;
    [Tooltip("Seconds he holds the start gap, then drops back out of view to the Target Gap. 0 = no start show.")]
    [SerializeField] private float introHoldSeconds = 1.5f;
    [Tooltip("Seconds to drop back from the start gap to the normal chase gap afterwards")]
    [SerializeField] private float introEaseSeconds = 1.5f;
    private float introClock;
    private bool introPlaced;

    [Header("Pressure (he shows up when the player keeps failing)")]
    [Tooltip("Each stumble or side bump brings the guard this much closer, and it stays until earned back - " +
             "a few fails in a row bring him into view")]
    [SerializeField] private float failCloseIn = 1.5f;
    [Tooltip("Ground given back on its own while running clean (m per second)")]
    [SerializeField] private float pressureRecoverPerSecond = 0.15f;
    [Tooltip("A power-up or relic pickup pushes the guard back this much")]
    [SerializeField] private float pickupPushBack = 3f;
    [Tooltip("Closest the pressure alone brings him - about the start-of-run view")]
    [SerializeField] private float pressureMinGap = 4.5f;
    [Tooltip("The chase never brings him closer than this, so he can't run into the player by himself (his catch box " +
             "touches at ~1.85 m) - the catch comes from the stumble rule")]
    [SerializeField] private float minChaseGap = 2.5f;
    [Tooltip("A trigger touch only counts as a catch when he's really this close (m) - filters out phantom touches")]
    [SerializeField] private float touchCatchGap = 1.3f;
    private float pressure;

    [Header("Stumble (potholes)")]
    [Tooltip("After the player stumbles or bumps, the guard comes back into view at this gap - the same view as the " +
             "start of the run (head and shoulders at the bottom of the screen)...")]
    [SerializeField] private float stumbleGap = 4.8f;
    [Tooltip("...and stays there this many seconds. A second stumble inside this window = caught.")]
    [SerializeField] private float stumbleWindow = 5f;
    [Tooltip("Breather right after a fail, while the runner flickers: another stumble or bump in this time doesn't " +
             "count (e.g. bouncing off the same bus twice). The catch window only bites after it.")]
    [SerializeField] private float failGraceSeconds = 1.5f;
    [Tooltip("Catch-up gain while closing in after a stumble (normal chase uses Catch Up Gain)")]
    [SerializeField] private float stumbleCatchUpGain = 1.6f;
    private float stumbleTimer;

    [Header("Score Bonus")]
    [Tooltip("Score multiplier applied while guard is Far behind")]
    [SerializeField] private float farBonusMultiplier = 1.5f;

    [Header("Caught Moment (after game over)")]
    [Tooltip("Guard model Animator. Auto-found in children if empty. If its controller has a 'Caught' " +
             "trigger (head-shake), it fires when the guard reaches the fallen player.")]
    [SerializeField] private Animator animator;
    [Tooltip("Walking speed while the guard closes in on the fallen player")]
    [SerializeField] private float walkUpSpeed = 4f;
    [Tooltip("How far behind the player's position the guard stops")]
    [SerializeField] private float standBehindDistance = 1.3f;

    private bool caughtSequence;
    private bool arrivedAtPlayer;

    [Header("Zone Transition")]
    [Tooltip("Distance (in player Z units traveled) between zone transitions")]
    [SerializeField] private float zoneTransitionInterval = 200f;

    public enum ProximityState { Far, Normal, Close }
    public ProximityState CurrentProximity { get; private set; } = ProximityState.Normal;
    public float CurrentScoreMultiplier { get; private set; } = 1f;

    private float currentSpeed;
    private bool isActive = true;
    private bool isBlinded = false;
    private float nextZoneTransitionDistance;
    private float currentTargetGap;

    /// <summary>Called by PowerUpManager (Crowd Evasion) - guard stops closing the gap while blinded.</summary>
    public void SetBlinded(bool blinded)
    {
        isBlinded = blinded;
    }

    // Set in Awake, not Start: LandmarkZoneManager's debug zone-jump runs in its own Start() and
    // needs both Instance and currentTargetGap already valid - Start order between components isn't
    // guaranteed, and a zero currentTargetGap would place the guard right on top of the player.
    private void Awake()
    {
        if (!GameManager.IsGuardModeEnabled) { gameObject.SetActive(false); return; }
        Instance = this;
        nextZoneTransitionDistance = zoneTransitionInterval;
        currentTargetGap = targetGap;
        if (animator == null) animator = GetComponentInChildren<Animator>();

        // The kinematic Rigidbody is only there so the catch trigger fires. With interpolation on, it keeps
        // pulling the transform back to its own interpolated pose, undoing the moves Update makes - the guard
        // only covered about half the distance it asked for and fell ~10 m further behind every second.
        if (TryGetComponent(out Rigidbody body)) body.interpolation = RigidbodyInterpolation.None;
    }

    private void OnEnable() { if (GameManager.IsGuardModeEnabled) Instance = this; }
    private void OnDisable() { if (Instance == this) Instance = null; }

    private void Start()
    {
        if (player == null)
        {
            Debug.LogWarning("GuardController: Player reference not assigned.");
        }
    }

    private void Update()
    {
        if (!GameManager.IsGuardModeEnabled) { gameObject.SetActive(false); return; }
        if (player == null || playerController == null) return;

        // Game over (guard catch OR obstacle crash): stop chasing and walk up to the fallen player.
        if (caughtSequence || playerController.IsGameOver)
        {
            caughtSequence = true;
            isActive = false;
            WalkUpToPlayer();
            return;
        }
        if (!isActive) return;

        // start show: on the runner's heels at the start-show gap (in shot), then drop back
        if (!introPlaced)
        {
            introPlaced = true;
            if (introHoldSeconds > 0f)
            {
                Vector3 f = playerController.ForwardDirection;
                Vector3 target = player.position - f * introGap;
                transform.position = new Vector3(target.x, transform.position.y, target.z);
                transform.rotation = Quaternion.LookRotation(f, Vector3.up);
            }
        }
        if (playerController.CurrentForwardSpeed > 0f)
        {
            introClock += Time.deltaTime;
            pressure = Mathf.Max(0f, pressure - pressureRecoverPerSecond * Time.deltaTime);
        }

        CheckZoneTransition();
        ChasePlayer();
        CheckDistance();
    }

    // Zone Transition: every zoneTransitionInterval units the player travels, tighten the
    // leash a little - the guard settles into a closer steady-state gap, harder to escape.
    private void CheckZoneTransition()
    {
        if (playerController.CurrentDistance >= nextZoneTransitionDistance)
        {
            currentTargetGap = Mathf.Max(minTargetGap, currentTargetGap - gapShrinkPerZone);
            nextZoneTransitionDistance += zoneTransitionInterval;
        }
    }

    private void ChasePlayer()
    {
        if (isBlinded)
        {
            currentSpeed = 0f;
            return; // Crowd Evasion active - guard stops advancing entirely
        }

        // All chase math works along the player's CURRENT path direction, not world Z/X - after a
        // corner turn the guard keeps chasing "forward" from the player's point of view instead of
        // charging off in the old world direction.
        Vector3 forward = playerController.ForwardDirection;
        Vector3 right = playerController.RightDirection;

        // Proportional "leash" chase: speed is the player's current speed plus a correction
        // toward currentTargetGap. Gap too large -> speed up to close it. Gap too small ->
        // slow down and let it open back up. Self-stabilizes at the target gap instead of
        // compounding into a runaway chase, and only needs re-tuning currentTargetGap (via
        // zone transitions) to make later parts of the run harder.
        // the runner's real pace (stumble slow-down and boosts included): pacing on the base speed made him overshoot
        // into the runner every time they stumbled
        float playerSpeed = playerController.EffectiveForwardSpeed;
        float currentGap = Vector3.Dot(player.position - transform.position, forward);
        bool onHeels = stumbleTimer > 0f;
        if (onHeels) stumbleTimer -= Time.deltaTime;
        float gapError = currentGap - (onHeels ? Mathf.Min(stumbleGap, ChaseGap()) : ChaseGap());
        // during the start show the leash is held tight, so the drop back follows the eased gap instead of
        // drifting out over several seconds
        float gain = onHeels ? stumbleCatchUpGain : InStartShow ? Mathf.Max(catchUpGain, 2f) : catchUpGain;
        float speedCorrection = Mathf.Clamp(gapError * gain, -maxSpeedCorrection, maxSpeedCorrection);
        // a hitch frame (the load at the start of a run) would apply a whole third of a second of catch-up in one jump -
        // just keep pace with the runner through it
        if (Time.deltaTime > 0.1f) speedCorrection = 0f;
        currentSpeed = Mathf.Clamp(playerSpeed + speedCorrection, 0f, maxSpeed);

        // Guard moves forward to chase and tracks the player's lane at a fixed lateral speed fast
        // enough to actually catch up to a lane-switching player, not just asymptotically trail
        // behind it (which let lane-juking dodge the catch collider indefinitely).
        float playerLateral = Vector3.Dot(player.position, right);
        float guardLateral = Vector3.Dot(transform.position, right);
        float lateralStep = Mathf.MoveTowards(guardLateral, playerLateral, lateralTrackingSpeed * Time.deltaTime) - guardLateral;
        if (currentGap > outOfViewGap) lateralStep = playerLateral - guardLateral;   // unseen: just be right behind

        // never ahead of the player (e.g. after a corner or a lap jump): drop back in straight behind them
        if (currentGap < 0f)
        {
            SnapBehindPlayer(player.position, forward);
            return;
        }

        // The chase itself never closes the last metre and a half - catching is the stumble rule's job. Without
        // this, rushing in after a stumble (while the runner is slowed) overshot to ~1.1 m, a hair off the collider catch.
        float forwardStep = Mathf.Min(currentSpeed * Time.deltaTime, Mathf.Max(0f, currentGap - minChaseGap));
        transform.position += forward * forwardStep + right * lateralStep;
        transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
    }

    // The gap the leash aims for: the normal chase gap (out of view), pulled in by pressure from fails. At the start
    // of a run it holds the scene-placed start gap for introHoldSeconds, then eases out to that over introEaseSeconds.
    private bool InStartShow => introHoldSeconds > 0f && introClock < introHoldSeconds + introEaseSeconds + 0.5f;

    private float ChaseGap()
    {
        float gap = Mathf.Max(Mathf.Min(pressureMinGap, currentTargetGap), currentTargetGap - pressure);
        if (introHoldSeconds <= 0f || introClock >= introHoldSeconds + introEaseSeconds) return gap;
        float k = introEaseSeconds > 0f ? Mathf.Clamp01((introClock - introHoldSeconds) / introEaseSeconds) : 1f;
        return Mathf.Lerp(introGap, gap, Mathf.SmoothStep(0f, 1f, k));
    }

    /// <summary>Called when the player picks up a power-up or relic: the guard loses ground.</summary>
    public void PushBack()
    {
        pressure = Mathf.Max(0f, pressure - pickupPushBack);
    }

    private void CheckDistance()
    {
        float distanceBehindPlayer = Vector3.Dot(player.position - transform.position, playerController.ForwardDirection);

        // Catch is no longer decided here - only actual physical collision (OnTriggerEnter)
        // triggers a catch now, so this purely handles the Far/Normal proximity score bonus.
        if (distanceBehindPlayer >= farDistance)
        {
            CurrentProximity = ProximityState.Far;
            CurrentScoreMultiplier = farBonusMultiplier;
        }
        else if (distanceBehindPlayer <= closeDistance)
        {
            CurrentProximity = ProximityState.Close;
            CurrentScoreMultiplier = 1f;
        }
        else
        {
            CurrentProximity = ProximityState.Normal;
            CurrentScoreMultiplier = 1f;
        }
    }

    // Real catch detection - requires the Guard to have a Collider (set to "Is Trigger")
    // and the Player to have a Collider + be tagged "Player".
    // This guarantees the catch only fires when the models actually visually touch,
    // regardless of any pivot/origin offset between the two character rigs.
    //
    // The touch has to be real: the Player's extra BoxCollider is synced to physics a step late, so after a long
    // frame (the load hitch at the start of a run) it can sit metres behind the runner and "touch" the guard while
    // he's still 2.5 m+ back. That caught players the instant they pressed Play. Check the actual gap.
    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (player != null && playerController != null &&
            Vector3.Dot(player.position - transform.position, playerController.ForwardDirection) > touchCatchGap) return;
        CatchPlayer();
    }

    private void CatchPlayer()
    {
        if (!GameManager.IsGuardModeEnabled) return;
        if (!isActive || caughtSequence) return;
        if (playerController != null && playerController.IsGameOver) return; // already crashed into an obstacle

        if (playerController != null && playerController.IsInvincible)
        {
            playerController.PlayHitFeedback(); // Motorcycle absorbed the catch - flicker as feedback, chase continues
            return;
        }

        isActive = false;
        caughtSequence = true;
        if (playerController != null) playerController.StopForCatch();

        Debug.Log("Player caught by guard!");

        if (GameManager.Instance != null)
        {
            int finalScore = Mathf.RoundToInt(playerController.CurrentDistance);
            GameManager.Instance.EndGame(finalScore);
        }
    }

    // Caught moment: close the remaining gap at walking speed, stop just behind the player, then
    // play the head-shake ('Caught' trigger) if the guard's Animator has one; otherwise just stand.
    private void WalkUpToPlayer()
    {
        if (arrivedAtPlayer) return;
        Vector3 forward = playerController.ForwardDirection;
        Vector3 target = player.position - forward * standBehindDistance;
        target.y = transform.position.y;
        // Already closer than the stand-off (physical catch): don't step backwards, just stop here.
        if (Vector3.Dot(player.position - transform.position, forward) <= standBehindDistance) target = transform.position;
        transform.position = Vector3.MoveTowards(transform.position, target, walkUpSpeed * Time.deltaTime);
        transform.rotation = Quaternion.LookRotation(forward, Vector3.up);

        if ((transform.position - target).sqrMagnitude < 0.0025f)
        {
            arrivedAtPlayer = true;
            if (animator == null) return;
            bool hasCaught = false;
            foreach (var p in animator.parameters) if (p.name == "Caught") hasCaught = true;
            if (hasCaught) animator.SetTrigger("Caught");
            else animator.speed = 0f; // no head-shake clip yet: freeze rather than run on the spot
        }
    }

    /// <summary>
    /// Returns a 0-1 value representing how close the guard is (for HUD proximity bar/indicator).
    /// 0 = far away, 1 = right on top of the player.
    /// </summary>
    public float GetProximityRatio()
    {
        if (player == null || playerController == null) return 0f;
        float distanceBehindPlayer = Vector3.Dot(player.position - transform.position, playerController.ForwardDirection);
        float ratio = 1f - Mathf.InverseLerp(closeDistance, farDistance, distanceBehindPlayer);
        return Mathf.Clamp01(ratio);
    }

    /// <summary>
    /// Called by PlayerController.TurnAtCorner. Swings the guard around the corner with the player
    /// so its chase gap and lane offset survive the turn unchanged. Without this the guard keeps the
    /// world position it held while chasing down the OLD direction, which after the turn reads as a
    /// huge sideways offset - it ends up stranded off the road, sliding in at lateralTrackingSpeed
    /// for several seconds instead of rounding the corner behind the player.
    /// </summary>
    public void RotateAroundCorner(Vector3 pivot, Quaternion turn)
    {
        transform.position = pivot + turn * (transform.position - pivot);
    }

    /// <summary>
    /// Drops the guard straight into its normal chase position behind the player. Used when the
    /// player is placed somewhere other than the usual start (LandmarkZoneManager's Debug Start At
    /// Zone) - otherwise the guard keeps its scene spawn point and spends the first ~20 seconds
    /// sliding in from off the road, which makes a mid-route zone impossible to test honestly.
    /// </summary>
    /// <summary>True while the guard is chasing (not caught, not idle) - for tests and the HUD.</summary>
    public bool IsChasing => isActive && !caughtSequence;

    /// <summary>After a revive: stop the caught walk-up, drop back behind the runner and chase again.</summary>
    public void ResetAfterRevive(float extraGap)
    {
        caughtSequence = false;
        arrivedAtPlayer = false;
        isActive = true;
        stumbleTimer = 0f;
        if (animator != null) animator.speed = 1f;     // the caught moment froze the run animation; let it run again
        Vector3 forward = playerController.ForwardDirection;
        Vector3 target = player.position - forward * (currentTargetGap + extraGap);
        transform.position = new Vector3(target.x, transform.position.y, target.z);
        transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
    }

    public void SnapBehindPlayer(Vector3 playerPosition, Vector3 forward)
    {
        Vector3 target = playerPosition - forward * currentTargetGap;
        transform.position = new Vector3(target.x, transform.position.y, target.z);
        transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
    }

    /// <summary>Called by PlayerController when the player trips on a pothole. First stumble: the guard
    /// rushes up right behind for stumbleWindow seconds. Another stumble inside that window: caught.</summary>
    public void OnPlayerStumbled()
    {
        if (!isActive || caughtSequence) return;
        if (stumbleTimer > 0f)
        {
            if (stumbleWindow - stumbleTimer < failGraceSeconds) return;   // still in the breather after the last fail
            CatchPlayer();
            return;
        }
        stumbleTimer = stumbleWindow;
        pressure = Mathf.Min(pressure + failCloseIn, Mathf.Max(0f, currentTargetGap - pressureMinGap));
    }

    // Call this if a power-up like "Crowd Evasion" or "Ambulance" should push the guard back / delay it
    public void ApplySetback(float distanceToPushBack)
    {
        Vector3 forward = playerController != null ? playerController.ForwardDirection : Vector3.forward;
        transform.position -= forward * distanceToPushBack;
    }

    public void ResetForNewRun()
    {
        StopAllCoroutines(); pressure = stumbleTimer = introClock = 0;
        introPlaced = caughtSequence = arrivedAtPlayer = isBlinded = false; isActive = true;
        currentSpeed = 0; currentTargetGap = targetGap; nextZoneTransitionDistance = zoneTransitionInterval;
        CurrentProximity = ProximityState.Normal; CurrentScoreMultiplier = 1;
        if (GameManager.IsGuardModeEnabled && player != null) SnapBehindPlayer(player.position, playerController.ForwardDirection);
        if (animator != null) { animator.Rebind(); animator.Update(0); }
    }

}