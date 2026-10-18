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
    [Tooltip("The gap (world Z units) the guard settles into and holds, early in the run. " +
             "~5.7 units lands proximity around 70% with default Close=3/Far=12 thresholds - close and " +
             "tense, but self-stabilizing instead of closing in indefinitely.")]
    [SerializeField] private float targetGap = 5.7f;
    [Tooltip("How much the target gap shrinks at each Zone Transition, tightening the leash as the run " +
             "progresses so later zones genuinely get harder instead of the whole run feeling uniform.")]
    [SerializeField] private float gapShrinkPerZone = 0.2f;
    [Tooltip("Target gap never shrinks past this floor, so late-game is dangerous but not an instant, " +
             "unavoidable catch the moment a zone transition lands.")]
    [SerializeField] private float minTargetGap = 2f;
    [Tooltip("How aggressively the guard corrects toward the target gap - speed correction = gap error * this. " +
             "Higher = snaps to the target gap faster; lower = drifts toward it more gently.")]
    [SerializeField] private float catchUpGain = 0.4f;
    [Tooltip("Clamp on the correction itself so a huge gap error (e.g. right after spawn) can't produce an " +
             "absurd instantaneous speed spike.")]
    [SerializeField] private float maxSpeedCorrection = 15f;

    [Header("Stumble (potholes)")]
    [Tooltip("After the player stumbles the guard closes to this gap behind them...")]
    [SerializeField] private float stumbleGap = 2.4f;
    [Tooltip("...and stays there this many seconds. A second stumble inside this window = caught.")]
    [SerializeField] private float stumbleWindow = 5f;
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
        Instance = this;
        nextZoneTransitionDistance = zoneTransitionInterval;
        currentTargetGap = targetGap;
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    private void Start()
    {
        if (player == null)
        {
            Debug.LogWarning("GuardController: Player reference not assigned.");
        }
    }

    private void Update()
    {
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
        float playerSpeed = playerController.CurrentForwardSpeed;
        float currentGap = Vector3.Dot(player.position - transform.position, forward);
        bool onHeels = stumbleTimer > 0f;
        if (onHeels) stumbleTimer -= Time.deltaTime;
        float gapError = currentGap - (onHeels ? Mathf.Min(stumbleGap, currentTargetGap) : currentTargetGap);
        float speedCorrection = Mathf.Clamp(gapError * (onHeels ? stumbleCatchUpGain : catchUpGain), -maxSpeedCorrection, maxSpeedCorrection);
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

        transform.position += forward * (currentSpeed * Time.deltaTime) + right * lateralStep;
        transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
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
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            CatchPlayer();
        }
    }

    private void CatchPlayer()
    {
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
        if (stumbleTimer > 0f) { CatchPlayer(); return; }
        stumbleTimer = stumbleWindow;
    }

    // Call this if a power-up like "Crowd Evasion" or "Ambulance" should push the guard back / delay it
    public void ApplySetback(float distanceToPushBack)
    {
        Vector3 forward = playerController != null ? playerController.ForwardDirection : Vector3.forward;
        transform.position -= forward * distanceToPushBack;
    }
}