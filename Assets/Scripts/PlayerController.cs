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
    [Tooltip("Old exponential glide speed - no longer used (see Lane Change Duration).")]
    [SerializeField] private float laneChangeSpeed = 14f;
    [Tooltip("Seconds to move one lane. Eased: quick off the mark, soft landing (Subway Surfers is ~0.2 s). " +
             "Coin trails size their curves from this, so coins sit where a swipe actually takes you.")]
    [SerializeField] private float laneChangeDuration = 0.22f;
    [Tooltip("How far the runner turns its body toward a lane change (degrees)")]
    [SerializeField] private float laneChangeLean = 12f;
    private float laneMoveFrom, laneMoveTarget, laneMoveT = 1f;
    public float LaneChangeDuration => laneChangeDuration;
    private int currentLaneIndex = 1; // 0 = left, 1 = middle, 2 = right
    private float targetLaneOffset;   // desired offset along rightDirection
    private float currentLaneOffset;  // eased offset along rightDirection - replaces raw world X
    // While > 0, player lane input is ignored - used by scripted moments like the
    // landmark zone transitions, so the player can't fight the auto-steer.
    private float laneLockTimer;

    // The player always runs "forward" from its own point of view - these two axes define what
    // that means in world space right now. PathTurnTrigger rotates them 90 degrees at a corner;
    // everything else (camera, spawner, guard) reads them instead of assuming world +Z.
    private Vector3 forwardDirection = Vector3.forward;
    private Vector3 rightDirection = Vector3.right;
    // World-space point the CURRENT straight segment is measured from, reset at every corner so
    // SegmentDistance restarts at 0 for the new direction. totalDistanceTraveled never resets -
    // that split is what keeps score/difficulty/zones sane across a turn and the eventual loop.
    private Vector3 segmentOrigin;
    private float totalDistanceTraveled;

    public Vector3 ForwardDirection => forwardDirection;
    public Vector3 RightDirection => rightDirection;
    public Vector3 SegmentOrigin => segmentOrigin;
    // Measured from actual position rather than accumulated, so it self-corrects if a collision
    // ever holds the player back - RoadSpawner places rows off this, and drift would misalign them.
    public float SegmentDistance => Vector3.Dot(transform.position - segmentOrigin, forwardDirection);

    [Header("Jump Settings")]
    [Tooltip("Peak of a jump, feet above the road (m). With Jump Air Time this sets jump force and gravity.")]
    [SerializeField] private float jumpHeight = 1.7f;
    [Tooltip("Seconds from take-off to landing. Coin jump arcs are sized from this x running speed.")]
    [SerializeField] private float jumpAirTime = 0.62f;
    [Tooltip("Swipe down in the air: drop at this many times the jump's take-off speed, then slide on landing")]
    [SerializeField] private float fastDropMultiplier = 1.6f;
    [Tooltip("Derived from Jump Height / Air Time at start - shown for reference")]
    [SerializeField] private float jumpForce = 9f;
    [Tooltip("Derived from Jump Height / Air Time at start - shown for reference")]
    [SerializeField] private float gravity = -28f;
    private bool slideOnLanding;
    public float JumpHeight => jumpHeight;
    public float JumpAirTime => jumpAirTime;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.25f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Slide Settings")]
    [SerializeField] private float slideDuration = 0.8f;
    [SerializeField] private float normalHeight = 2f;
    [SerializeField] private float slideHeight = 1f;

    [Header("Swipe Input")]
    [SerializeField] private float swipeThreshold = 50f;

    [Header("Animation (Malolos Rush School Boy)")]
    [Tooltip("Animator on the character model child. Auto-found in children if left empty. " +
             "Uses triggers: Jump, Caught, Restart (School_Boy.controller).")]
    [SerializeField] private Animator animator;

    [Header("Hit Feedback (Motorcycle shield)")]
    [Tooltip("How long the model flickers after surviving a hit while invincible - visual cue that the hit was absorbed")]
    [SerializeField] private float hitFlickerDuration = 1.5f;
    [SerializeField] private float hitFlickerInterval = 0.1f;

    [Header("Stumble (potholes)")]
    [Tooltip("Speed while stumbling, as a fraction of normal speed")]
    [SerializeField, Range(0.2f, 1f)] private float stumbleSpeedFactor = 0.6f;
    [Tooltip("How long the stumble slow-down lasts (seconds)")]
    [SerializeField] private float stumbleDuration = 0.7f;
    private float stumbleTimer;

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
    public bool IsMotorcycleRiding { get; private set; }
    public float ActiveSpeedMultiplier => speedMultiplier;
    public Animator CharacterAnimator => animator;

    public void SetMotorcycleRiding(bool riding) => IsMotorcycleRiding = riding;

    // Skin changes update the existing animation and hit-feedback references.
    public void SetCharacterAnimator(Animator next)
    {
        if (flickerRoutine != null)
        {
            StopCoroutine(flickerRoutine);
            if (renderers != null) foreach (var r in renderers) if (r != null) r.enabled = true;
            flickerRoutine = null;
        }
        animator = next;
        var visible = new System.Collections.Generic.List<Renderer>();
        foreach (var r in GetComponentsInChildren<Renderer>()) if (r.enabled) visible.Add(r);
        renderers = visible.ToArray();
    }

    public void ResumeRunAnimation()
    {
        if (animator == null || !animator.enabled || isGameOver) return;
        animator.ResetTrigger("Jump");
        int run = Animator.StringToHash("Base Layer.Run");
        if (animator.HasState(0, run)) animator.CrossFadeInFixedTime(run, 0.12f);
    }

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
        JuiceManager.PlaySurvivedHit();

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
    // Total path distance traveled - NOT world position. Stays monotonically increasing through
    // corner turns and the eventual loop-back, so score/difficulty/zone triggers never need to
    // care which way the player happens to be facing in world space right now.
    public float CurrentDistance => totalDistanceTraveled;
    public bool IsGameOver => isGameOver;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        // a jump is designed by its height and air time; take-off speed and gravity follow from them
        if (jumpHeight > 0.1f && jumpAirTime > 0.1f)
        {
            jumpForce = 4f * jumpHeight / jumpAirTime;
            gravity = -8f * jumpHeight / (jumpAirTime * jumpAirTime);
        }

        // Path state is initialized in Awake, not Start, because RoadSpawner/LandmarkZoneManager
        // read SegmentDistance/SegmentOrigin in their own Start() and script order isn't guaranteed.
        currentLaneIndex = 1;
        targetLaneOffset = 0f;
        currentLaneOffset = 0f;
        forwardDirection = Vector3.forward;
        rightDirection = Vector3.right;
        segmentOrigin = new Vector3(transform.position.x, 0f, transform.position.z);
        totalDistanceTraveled = 0f;

        // Only track renderers that are visible by default, so flicker never
        // exposes a normally-hidden renderer (e.g. a placeholder collider mesh).
        var visibleRenderers = new System.Collections.Generic.List<Renderer>();
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            if (r.enabled) visibleRenderers.Add(r);
        }
        renderers = visibleRenderers.ToArray();

        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    /// <summary>Plays the stumble-backwards fall that holds on the ground (guard catch / crash).
    /// Safe to call more than once - only the first call triggers the animation.</summary>
    public void PlayCaughtAnimation()
    {
        if (caughtAnimationPlayed) return;
        var ride = GetComponent<MotorcycleRideController>();
        if (ride != null) ride.EndRide();
        if (animator == null) return;
        caughtAnimationPlayed = true;
        animator.ResetTrigger("Jump");
        animator.SetTrigger("Caught");
    }

    private bool caughtAnimationPlayed;

    /// <summary>Called by GuardController when the guard catches the player: stops the run and
    /// plays the fall, without the obstacle-crash sound/score path (the guard ends the game).</summary>
    public void StopForCatch()
    {
        if (isGameOver) return;
        isGameOver = true;
        currentForwardSpeed = 0f;
        PlayCaughtAnimation();
    }

    private void Start()
    {
        currentForwardSpeed = initialForwardSpeed;

        controller.height = normalHeight;
        controller.center = new Vector3(0f, normalHeight / 2f, 0f);
    }

    private void Update()
    {
        if (isGameOver)
        {
            // Keep falling after a crash/catch - otherwise clipping an obstacle mid-jump freezes
            // the player in the air and the fall animation plays while levitating.
            CheckGrounded();
            if (isGrounded && verticalVelocity < 0f) verticalVelocity = -3f;
            else verticalVelocity += gravity * Time.deltaTime;
            controller.Move(Vector3.up * (verticalVelocity * Time.deltaTime));
            return;
        }
        // Time.timeScale = 0 alone doesn't stop Input.GetKeyDown from registering, so lane
        // changes/jumps/slides need an explicit pause guard too, not just the movement math.
        if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;

        CheckGrounded();
        if (slideOnLanding && isGrounded) { slideOnLanding = false; Slide(); }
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
        targetLaneOffset = (currentLaneIndex - 1) * laneDistance;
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
        targetLaneOffset = (currentLaneIndex - 1) * laneDistance;
        laneLockTimer = Mathf.Max(laneLockTimer, lockDuration);
    }

    // ---------------- CORNER TURN (Temple Run-style snap) ----------------
    /// <summary>
    /// Called by PathTurnTrigger when the player reaches a fixed corner in the level. Snaps
    /// forwardDirection/rightDirection 90 degrees - an instant turn, not a smooth curve, matching
    /// the reference (Temple Run) and masked by TransitionEffectManager's flash/smoke so the pop
    /// isn't seen directly. Position doesn't jump: segmentOrigin is recomputed so the player's
    /// world position is unchanged the instant this fires, only the facing direction changes.
    /// </summary>
    /// <param name="turnAngleDegrees">Clockwise seen from above: positive turns right, negative
    /// turns left. Any angle works, not just 90 - the real Malolos route's corners are 72-103
    /// degrees, and lanes/spawning/the guard all derive from the direction vector rather than
    /// assuming an axis-aligned grid.</param>
    /// <param name="cornerPoint">Where the new leg's centre line actually starts, in world space,
    /// taken from the authored corner rather than inferred from the player.</param>
    public void TurnAtCorner(float turnAngleDegrees, Vector3 cornerPoint)
    {
        Vector3 currentXZ = new Vector3(transform.position.x, 0f, transform.position.z);

        Quaternion turn = Quaternion.AngleAxis(turnAngleDegrees, Vector3.up);
        forwardDirection = (turn * forwardDirection).normalized;
        rightDirection = (turn * rightDirection).normalized;

        // Re-anchor on the authored corner, and re-measure how far off the new centre line the
        // player physically is.
        //
        // This matters because movement is incremental - controller.Move() accumulates and nothing
        // ever reconciles the player against a centre line. On a 90 degree turn the new "right" axis
        // is the old "forward" axis, so however far past the corner the player happened to be when
        // the trigger fired becomes their sideways offset on the new road. The capsule trips the
        // trigger up to its own radius early, plus a frame of travel at speed, and previously that
        // offset was baked into segmentOrigin and never corrected - so the player ran the whole next
        // leg off-centre. Small from the middle lane, obvious from the outer ones, which is what
        // made it look intermittent.
        //
        // Writing the real offset into currentLaneOffset lets MovePlayer's existing lerp toward
        // targetLaneOffset ease the player back onto the true lane over the next half-second. No
        // teleport, and the error can't accumulate from corner to corner.
        cornerPoint.y = 0f;
        Vector3 relativeToCorner = currentXZ - cornerPoint;

        segmentOrigin = cornerPoint;
        currentLaneOffset = Vector3.Dot(relativeToCorner, rightDirection);

        if (RoadSpawner.Instance != null)
            RoadSpawner.Instance.NotifyDirectionChanged();

        // The guard has to come round the corner too, or its old chase position reads as a massive
        // sideways offset in the new frame and it ends up stranded off the road. Pivot on the
        // authored corner for the same reason the player does - pivoting on the player's arrival
        // position would inherit that position's error.
        if (GuardController.Instance != null)
            GuardController.Instance.RotateAroundCorner(cornerPoint, turn);
    }

    /// <summary>
    /// Places the player at an arbitrary point on the route facing an arbitrary direction, and sets
    /// the distance already "traveled". Used by LandmarkZoneManager's Debug Start At Zone so a single
    /// zone can be tested without running the whole route to reach it.
    /// </summary>
    /// <param name="distanceAlreadyTraveled">Seeds CurrentDistance, so score, difficulty ramps and
    /// the Guard's leash behave as if the player genuinely ran here.</param>
    public void TeleportToPathStart(Vector3 position, Vector3 forward, float distanceAlreadyTraveled)
    {
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
        forwardDirection = forward.normalized;
        rightDirection = Vector3.Cross(Vector3.up, forwardDirection).normalized;

        currentLaneIndex = 1;
        targetLaneOffset = 0f;
        currentLaneOffset = 0f;

        // The CharacterController caches its own position and will fight a direct transform write,
        // so it has to be off for the move.
        bool controllerWasEnabled = controller.enabled;
        controller.enabled = false;
        transform.position = position;
        transform.rotation = Quaternion.LookRotation(forwardDirection, Vector3.up);
        controller.enabled = controllerWasEnabled;

        segmentOrigin = new Vector3(position.x, 0f, position.z);
        totalDistanceTraveled = distanceAlreadyTraveled;

        if (RoadSpawner.Instance != null)
            RoadSpawner.Instance.NotifyDirectionChanged();

        if (GuardController.Instance != null)
            GuardController.Instance.SnapBehindPlayer(transform.position, forwardDirection);
    }

    // ---------------- JUMP ----------------
    private void Jump()
    {
        if (!isGrounded || isSliding) return;
        verticalVelocity = jumpForce;
        AudioManager.Play(AudioManager.Sfx.Jump);
        if (animator != null && !IsMotorcycleRiding) animator.SetTrigger("Jump");
    }

    // ---------------- SLIDE ----------------
    private void Slide()
    {
        // in the air: drop fast and slide the moment the feet touch down (Subway Surfers style)
        if (!isGrounded && !isSliding)
        {
            verticalVelocity = Mathf.Min(verticalVelocity, -jumpForce * fastDropMultiplier);
            slideOnLanding = true;
            return;
        }
        if (isSliding || !isGrounded) return;

        isSliding = true;
        slideTimer = slideDuration;
        AudioManager.Play(AudioManager.Sfx.Slide);
        if (animator != null && animator.enabled && !IsMotorcycleRiding)
        {
            animator.ResetTrigger("Jump");
            animator.SetTrigger("Slide");
        }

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
        float stumbleSlow = 1f;
        if (stumbleTimer > 0f)
        {
            stumbleTimer -= Time.deltaTime;
            stumbleSlow = stumbleSpeedFactor;
        }
        float forwardStep = currentForwardSpeed * speedMultiplier * stumbleSlow * Time.deltaTime;
        totalDistanceTraveled += forwardStep;

        // Smoothly interpolate toward the target lane's offset (measured along rightDirection, not
        // raw world X - after a corner turn those are no longer the same axis).
        float previousLaneOffset = currentLaneOffset;
        // timed, eased lane move (any writer of targetLaneOffset - swipes, auto-steer, resets - restarts it)
        if (!Mathf.Approximately(targetLaneOffset, laneMoveTarget))
        {
            laneMoveFrom = currentLaneOffset;
            laneMoveTarget = targetLaneOffset;
            laneMoveT = 0f;
        }
        if (laneMoveT < 1f)
        {
            float span = Mathf.Max(1f, Mathf.Abs(laneMoveTarget - laneMoveFrom) / Mathf.Max(laneDistance, .01f));
            laneMoveT = Mathf.Min(1f, laneMoveT + Time.deltaTime / (laneChangeDuration * span));
            float e = 1f - Mathf.Pow(1f - laneMoveT, 3f);                 // ease-out cubic
            currentLaneOffset = Mathf.LerpUnclamped(laneMoveFrom, laneMoveTarget, e);
        }
        else currentLaneOffset = targetLaneOffset;
        float lateralStep = currentLaneOffset - previousLaneOffset;

        // Gravity handling
        if (isGrounded && verticalVelocity < 0f)
            verticalVelocity = -3f; // small downward force to keep the controller grounded

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 displacement = forwardDirection * forwardStep
                               + rightDirection * lateralStep
                               + Vector3.up * (verticalVelocity * Time.deltaTime);

        controller.Move(displacement);

        // Face the current path direction - snaps the instant forwardDirection changes at a corner,
        // matching the hard Temple Run-style turn rather than easing into it. During a lane change the
        // body turns a little toward the move and back, so the switch reads as a step, not a teleport.
        float lean = laneMoveT < 1f ? Mathf.Sign(laneMoveTarget - laneMoveFrom) * laneChangeLean * Mathf.Sin(laneMoveT * Mathf.PI) : 0f;
        transform.rotation = Quaternion.LookRotation(forwardDirection, Vector3.up) * Quaternion.Euler(0f, lean, 0f);
    }

    // ---------------- COLLISION / GAME OVER ----------------
    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (!hit.collider.CompareTag("Obstacle")) return;
        if (HandleStumble(hit.collider)) return;

        if (isInvincible)
        {
            PlayHitFeedback(); // Motorcycle absorbed the hit - flicker as feedback, run continues
            RemoveObstacle(hit.collider); // clear it out of the way so the player isn't physically blocked by it
            return;
        }

        if (IsAvoidedBySliding(hit.collider)) return;

        StopCrashedVehicle(hit.collider);
        TriggerGameOver();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Obstacle")) return;
        if (HandleStumble(other)) return;

        if (isInvincible)
        {
            PlayHitFeedback(); // Motorcycle absorbed the hit - flicker as feedback, run continues
            RemoveObstacle(other);
            return;
        }

        if (IsAvoidedBySliding(other)) return;

        StopCrashedVehicle(other);
        TriggerGameOver();
    }

    /// <summary>Potholes (StumbleHazard) trip the player instead of ending the run: a short slow-down and the
    /// guard closes right in. Stumbling again while he is still that close gets you caught.
    /// Returns true when the collider was a stumble hazard (handled here, no Game Over).</summary>
    private bool HandleStumble(Collider hitCollider)
    {
        var hazard = hitCollider.GetComponentInParent<StumbleHazard>();
        if (hazard == null) return false;
        if (isGameOver || !hazard.TryUse()) return true;

        if (isInvincible)
        {
            PlayHitFeedback();
            return true;
        }

        stumbleTimer = stumbleDuration;
        PlayHitFeedback();
        if (GuardController.Instance != null) GuardController.Instance.OnPlayerStumbled();
        return true;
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

    /// <summary>The vehicle the player ran into stops, and the traffic behind it piles up.</summary>
    private void StopCrashedVehicle(Collider hitCollider)
    {
        var vehicle = hitCollider.GetComponentInParent<VehicleMover>();
        if (vehicle != null) vehicle.CrashStop();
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

        AudioManager.Play(AudioManager.Sfx.Crash);
        JuiceManager.PlayCrash();
        PlayCaughtAnimation();

        int finalScore = Mathf.RoundToInt(totalDistanceTraveled);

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