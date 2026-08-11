using UnityEngine;

/// <summary>
/// Guard Chase System - matches the approved flowchart:
///   Spawn Guard Behind Player -> Chase -> Distance Check (Far/Normal/Close)
///   Far = score multiplier bonus, Close = Game Over (caught).
///   Guard speed increases over time to raise pressure as the player survives longer.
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
    [Tooltip("Guard's base speed - should generally be slightly slower than the player's initial speed")]
    [SerializeField] private float baseSpeed = 16f;
    [Tooltip("How much guard speed increases per second of survival - creates rising pressure")]
    [SerializeField] private float speedRampRate = 0.15f;
    [SerializeField] private float maxSpeed = 36f;

    [Header("Score Bonus")]
    [Tooltip("Score multiplier applied while guard is Far behind")]
    [SerializeField] private float farBonusMultiplier = 1.5f;

    public enum ProximityState { Far, Normal, Close }
    public ProximityState CurrentProximity { get; private set; } = ProximityState.Normal;
    public float CurrentScoreMultiplier { get; private set; } = 1f;

    private float currentSpeed;
    private float survivalTime;
    private bool isActive = true;
    private bool isBlinded = false;

    /// <summary>Called by PowerUpManager (Crowd Evasion) - guard stops closing the gap while blinded.</summary>
    public void SetBlinded(bool blinded)
    {
        isBlinded = blinded;
    }

    private void Start()
    {
        Instance = this;
        currentSpeed = baseSpeed;

        if (player == null)
        {
            Debug.LogWarning("GuardController: Player reference not assigned.");
        }
    }

    private void Update()
    {
        if (!isActive || player == null || playerController == null) return;
        if (playerController.IsGameOver) return;

        survivalTime += Time.deltaTime;

        // Ramp up guard speed over time (rising pressure)
        currentSpeed = Mathf.Min(baseSpeed + (survivalTime * speedRampRate), maxSpeed);

        ChasePlayer();
        CheckDistance();
    }

    private void ChasePlayer()
    {
        if (isBlinded) return; // Crowd Evasion active - guard stops advancing entirely

        // Guard only needs to move forward (Z) to chase - stays roughly behind on X
        Vector3 targetPosition = new Vector3(player.position.x, transform.position.y, transform.position.z);
        transform.position = new Vector3(
            Mathf.Lerp(transform.position.x, player.position.x, 5f * Time.deltaTime),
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