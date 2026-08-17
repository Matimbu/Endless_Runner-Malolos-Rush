using UnityEngine;

/// <summary>
/// Main player controller for the endless runner.
/// Handles lane switching, jumping, sliding, and forward speed ramp-up.
/// Supports keyboard (for Editor testing) and touch swipe (for mobile build).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Forward Movement")]
    [SerializeField] private float initialForwardSpeed = 18f;
    [SerializeField] private float maxForwardSpeed = 38f;
    [Tooltip("Distance (world Z units traveled) at which currentForwardSpeed smoothly reaches maxForwardSpeed")]
    [SerializeField] private float distanceToReachMaxSpeed = 5000f;

    [Header("Debug")]
    [SerializeField] private bool showDebugInfo = false;

    [Header("Three-Lane System")]
    [SerializeField] private float laneDistance = 3f;
    [SerializeField] private float laneChangeSpeed = 14f;
    private int currentLaneIndex = 1; // 0 = left, 1 = middle, 2 = right
    private float targetX;
    // While > 0, player lane input is ignored - used by scripted moments like the
    // landmark zone transitions, so the player can't fight the auto-steer.
    private float laneLockTimer;

    [Header("Jump Settings")]
    [SerializeField] private float jumpForce = 9f;
    [SerializeField] private float gravity = -28f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.25f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Slide Settings")]
    [SerializeField] private float slideDuration = 0.55f;
    [SerializeField] private float normalHeight = 2f;
    [SerializeField] private float slideHeight = 1f;

    [Header("Swipe Input")]
    [SerializeField] private float swipeThreshold = 50f;

    [Header("Hit Feedback (Motorcycle shield)")]
    [Tooltip("How long the model flickers after surviving a hit while invincible - visual cue that the hit was absorbed")]
    [SerializeField] private float hitFlickerDuration = 1.5f;
    [SerializeField] private float hitFlickerInterval = 0.1f;

    private CharacterController controller;
    private Vector2 touchStartPosition;

    private float currentForwardSpeed;
    private float verticalVelocity;
    private float slideTimer;

    private bool isGrounded;
    private bool isSliding;
    private bool isGameOver;

    // ---------------- POWER-UP HOOKS ----------------
    private float speedMultiplier = 1f;
    private bool isInvincible = false;
    private Renderer[] renderers;
    private Coroutine flickerRoutine;

    public bool IsInvincible => isInvincible;

    /// <summary>Called by PowerUpManager to boost/restore forward speed (e.g. Cobra Energy Drink, Motorcycle).</summary>
    public void SetSpeedMultiplier(float multiplier)
    {
        speedMultiplier = multiplier;
    }

    /// <summary>Called by PowerUpManager to grant/remove invincibility (e.g. Motorcycle).</summary>
    public void SetInvincible(bool invincible)
    {
        isInvincible = invincible;
    }

    /// <summary>Called when an invincible hit (obstacle or Guard) is absorbed - flickers the model briefly
    /// so the player can see that hit was survived ("one more chance"), without changing invincibility itself.</summary>
    public void PlayHitFeedback()
    {
        if (flickerRoutine != null) StopCoroutine(flickerRoutine);
        flickerRoutine = StartCoroutine(FlickerRoutine());
    }

    private System.Collections.IEnumerator FlickerRoutine()
    {
        float elapsed = 0f;
        while (elapsed < hitFlickerDuration)
        {
            foreach (Renderer r in renderers)
            {
                if (r != null) r.enabled = !r.enabled;
            }

            yield return new WaitForSeconds(hitFlickerInterval);
            elapsed += hitFlickerInterval;
        }

        foreach (Renderer r in renderers)
        {
            if (r != null) r.enabled = true;
        }

        flickerRoutine = null;
    }

    // Public read-only access for other scripts (UI, GameManager, etc.)
    public float CurrentForwardSpeed => currentForwardSpeed;
    public int CurrentLaneIndex => currentLaneIndex;
    public float CurrentDistance => transform.position.z;
    public bool IsGameOver => isGameOver;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        // Only track renderers that are visible by default, so flicker never
        // exposes a normally-hidden renderer (e.g. a placeholder collider mesh).
        var visibleRenderers = new System.Collections.Generic.List<Renderer>();
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            if (r.enabled) visibleRenderers.Add(r);
        }
        renderers = visibleRenderers.ToArray();
    }

    private void Start()
    {
        currentForwardSpeed = initialForwardSpeed;
        currentLaneIndex = 1;
        targetX = (currentLaneIndex - 1) * laneDistance;

        controller.height = normalHeight;
        controller.center = new Vector3(0f, normalHeight / 2f, 0f);
    }

    private void Update()
    {
        if (isGameOver) return;
        // Time.timeScale = 0 alone doesn't stop Input.GetKeyDown from registering, so lane
        // changes/jumps/slides need an explicit pause guard too, not just the movement math.
        if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;

        CheckGrounded();
        HandleLaneLockTimer();
        HandleInput();
        HandleSpeedIncrease();
        HandleSlideTimer();
        MovePlayer();
    }

    // ---------------- GROUND CHECK ----------------
    private void CheckGrounded()
    {
        if (groundCheck == null)
        {
            isGrounded = controller.isGrounded;
            return;
        }

        isGrounded = Physics.CheckSphere(
            groundCheck.position,
            groundCheckRadius,
            groundLayer,
            QueryTriggerInteraction.Ignore
        );
    }

    // ---------------- INPUT ----------------
    private void HandleInput()
    {
        // Keyboard controls (Editor testing)
        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
            ChangeLane(-1);

        if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
            ChangeLane(1);

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            Jump();

        if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
            Slide();

        // Mobile swipe controls
        if (Input.touchCount <= 0) return;

        Touch touch = Input.GetTouch(0);

        if (touch.phase == TouchPhase.Began)
        {
            touchStartPosition = touch.position;
        }
        else if (touch.phase == TouchPhase.Ended)
        {
            Vector2 swipeDelta = touch.position - touchStartPosition;

            if (swipeDelta.magnitude < swipeThreshold) return;

            if (Mathf.Abs(swipeDelta.x) > Mathf.Abs(swipeDelta.y))
            {
                ChangeLane(swipeDelta.x > 0 ? 1 : -1);
            }
            else
            {
                if (swipeDelta.y > 0)
                    Jump();
                else
                    Slide();
            }
        }
    }

    // ---------------- LANE CHANGE ----------------
    private void ChangeLane(int direction)
    {
        if (laneLockTimer > 0f) return; // scripted transition in progress - ignore player input

        int nextLaneIndex = currentLaneIndex + direction;

        if (nextLaneIndex < 0 || nextLaneIndex > 2)
            return;

        currentLaneIndex = nextLaneIndex;
        targetX = (currentLaneIndex - 1) * laneDistance;
    }

    private void HandleLaneLockTimer()
    {
        if (laneLockTimer > 0f)
            laneLockTimer -= Time.deltaTime;
    }

    /// <summary>
    /// Steers the player into a specific lane (0 = left, 1 = middle, 2 = right) without
    /// player input - used by LaneSteerTrigger for scripted landmark zone transitions.
    /// The move still glides at laneChangeSpeed rather than snapping, because MovePlayer()
    /// lerps toward targetX.
    /// </summary>
    /// <param name="lockDuration">Seconds to ignore player lane input afterward, so they
    /// can't immediately swipe back out of the scripted move. 0 = no lock.</param>
    public void ForceLane(int laneIndex, float lockDuration = 0f)
    {
        currentLaneIndex = Mathf.Clamp(laneIndex, 0, 2);
        targetX = (currentLaneIndex - 1) * laneDistance;
        laneLockTimer = Mathf.Max(laneLockTimer, lockDuration);
    }

    // ---------------- JUMP ----------------
    private void Jump()
    {
        if (!isGrounded || isSliding) return;
        verticalVelocity = jumpForce;
    }

    // ---------------- SLIDE ----------------
    private void Slide()
    {
        if (isSliding || !isGrounded) return;

        isSliding = true;
        slideTimer = slideDuration;

        controller.height = slideHeight;
        controller.center = new Vector3(0f, slideHeight / 2f, 0f);
    }

    private void StopSlide()
    {
        isSliding = false;

        controller.height = normalHeight;
        controller.center = new Vector3(0f, normalHeight / 2f, 0f);
    }

    private void HandleSlideTimer()
    {
        if (!isSliding) return;

        slideTimer -= Time.deltaTime;

        if (slideTimer <= 0f)
            StopSlide();
    }

    // ---------------- SPEED RAMP-UP ----------------
    // Distance-based curve: currentForwardSpeed rises smoothly from initialForwardSpeed to
    // maxForwardSpeed as CurrentDistance approaches distanceToReachMaxSpeed, instead of a
    // flat per-second acceleration.
    private void HandleSpeedIncrease()
    {
        float progress = Mathf.Clamp01(CurrentDistance / distanceToReachMaxSpeed);
        currentForwardSpeed = Mathf.Lerp(initialForwardSpeed, maxForwardSpeed, progress);
    }

    // ---------------- MOVEMENT ----------------
    private void MovePlayer()
    {
        // Smoothly interpolate toward the target lane's X position
        float newX = Mathf.Lerp(transform.position.x, targetX, laneChangeSpeed * Time.deltaTime);
        float xDisplacement = newX - transform.position.x;

        // Gravity handling
        if (isGrounded && verticalVelocity < 0f)
            verticalVelocity = -3f; // small downward force to keep the controller grounded

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 displacement = new Vector3(
            xDisplacement,
            verticalVelocity * Time.deltaTime,
            currentForwardSpeed * speedMultiplier * Time.deltaTime
        );

        controller.Move(displacement);
    }

    // ---------------- COLLISION / GAME OVER ----------------
    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (!hit.collider.CompareTag("Obstacle")) return;

        if (isInvincible)
        {
            PlayHitFeedback(); // Motorcycle absorbed the hit - flicker as feedback, run continues
            RemoveObstacle(hit.collider); // clear it out of the way so the player isn't physically blocked by it
            return;
        }

        if (IsAvoidedBySliding(hit.collider)) return;

        TriggerGameOver();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Obstacle")) return;

        if (isInvincible)
        {
            PlayHitFeedback(); // Motorcycle absorbed the hit - flicker as feedback, run continues
            RemoveObstacle(other);
            return;
        }

        if (IsAvoidedBySliding(other)) return;

        TriggerGameOver();
    }

    /// <summary>
    /// Clears an obstacle the invincible player just smashed through, so its solid collider
    /// doesn't keep physically blocking the CharacterController afterward. Returns it to
    /// RoadSpawner's pool (or destroys it if it wasn't spawned by RoadSpawner).
    /// </summary>
    private void RemoveObstacle(Collider hitCollider)
    {
        if (RoadSpawner.Instance == null) return;

        PooledObject pooled = hitCollider.GetComponentInParent<PooledObject>();
        RoadSpawner.Instance.CollectObject(pooled != null ? pooled.gameObject : hitCollider.gameObject);
    }

    /// <summary>
    /// Low vehicles (motorcycle, tricycle) can be passed under while sliding.
    /// Tall vehicles and static obstacles always trigger game over on contact.
    /// </summary>
    private bool IsAvoidedBySliding(Collider hitCollider)
    {
        var vehicle = hitCollider.GetComponent<VehicleMover>();
        return vehicle != null && vehicle.IsLowVehicle && isSliding;
    }

    public void TriggerGameOver()
    {
        if (isGameOver) return;

        isGameOver = true;
        currentForwardSpeed = 0f;

        int finalScore = Mathf.RoundToInt(transform.position.z);

        Debug.Log("Game Over: Player hit an obstacle. Score: " + finalScore);

        // Notify GameManager to show the Game Over panel and save high score
        if (GameManager.Instance != null)
        {
            GameManager.Instance.EndGame(finalScore);
        }
        else
        {
            Debug.LogWarning("GameManager not found in scene - Game Over UI will not appear.");
        }
    }

    // ---------------- DEBUG GIZMOS ----------------
    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }

    // ---------------- DEBUG OVERLAY ----------------
    private void OnGUI()
    {
        if (!showDebugInfo) return;

        GUI.Label(new Rect(Screen.width - 260, 10, 250, 20), $"Distance: {CurrentDistance:F0}m");
        GUI.Label(new Rect(Screen.width - 260, 30, 250, 20), $"Player Speed: {currentForwardSpeed:F1}");
    }
}