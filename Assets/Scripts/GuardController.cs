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

    [Header("Score Bonus")]
    [Tooltip("Score multiplier applied while guard is Far behind")]
    [SerializeField] private float farBonusMultiplier = 1.5f;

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

    private void Start()
    {
        Instance = this;
        nextZoneTransitionDistance = zoneTransitionInterval;
        currentTargetGap = targetGap;

        if (player == null)
        {
            Debug.LogWarning("GuardController: Player reference not assigned.");
        }
    }

    private void Update()
    {
        if (!isActive || player == null || playerController == null) return;
        if (playerController.IsGameOver) return;

        CheckZoneTransition();
        ChasePlayer();
        CheckDistance();
    }

    // Zone Transition: every zoneTransitionInterval units the player travels, tighten the
    // leash a little - the guard settles into a closer steady-state gap, harder to escape.
    private void CheckZoneTransition()
    {
        if (player.position.z >= nextZoneTransitionDistance)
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

        // Proportional "leash" chase: speed is the player's current speed plus a correction
        // toward currentTargetGap. Gap too large -> speed up to close it. Gap too small ->
        // slow down and let it open back up. Self-stabilizes at the target gap instead of
        // compounding into a runaway chase, and only needs re-tuning currentTargetGap (via
        // zone transitions) to make later parts of the run harder.
        float playerSpeed = playerController.CurrentForwardSpeed;
        float currentGap = player.position.z - transform.position.z;
        float gapError = currentGap - currentTargetGap;
        float speedCorrection = Mathf.Clamp(gapError * catchUpGain, -maxSpeedCorrection, maxSpeedCorrection);
        currentSpeed = Mathf.Clamp(playerSpeed + speedCorrection, 0f, maxSpeed);

        // Guard moves forward (Z) to chase and tracks the player's lane (X) at a fixed speed
        // fast enough to actually catch up to a lane-switching player, not just asymptotically
        // trail behind it (which let lane-juking dodge the catch collider indefinitely).
        transform.position = new Vector3(
            Mathf.MoveTowards(transform.position.x, player.position.x, lateralTrackingSpeed * Time.deltaTime),
            transform.position.y,
            transform.position.z + (currentSpeed * Time.deltaTime)
        );
    }

    private void CheckDistance()
    {
        float distanceBehindPlayer = player.position.z - transform.position.z;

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
        if (!isActive) return;

        if (playerController != null && playerController.IsInvincible)
        {
            playerController.PlayHitFeedback(); // Motorcycle absorbed the catch - flicker as feedback, chase continues
            return;
        }

        isActive = false;

        Debug.Log("Player caught by guard!");

        if (GameManager.Instance != null)
        {
            int finalScore = Mathf.RoundToInt(player.position.z);
            GameManager.Instance.EndGame(finalScore);
        }
    }

    /// <summary>
    /// Returns a 0-1 value representing how close the guard is (for HUD proximity bar/indicator).
    /// 0 = far away, 1 = right on top of the player.
    /// </summary>
    public float GetProximityRatio()
    {
        if (player == null) return 0f;
        float distanceBehindPlayer = player.position.z - transform.position.z;
        float ratio = 1f - Mathf.InverseLerp(closeDistance, farDistance, distanceBehindPlayer);
        return Mathf.Clamp01(ratio);
    }

    // Call this if a power-up like "Crowd Evasion" or "Ambulance" should push the guard back / delay it
    public void ApplySetback(float distanceToPushBack)
    {
        transform.position -= new Vector3(0f, 0f, distanceToPushBack);
    }
}