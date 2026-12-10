using UnityEngine;
using UnityEngine.Playables;

/// <summary>
/// Main player controller for the endless runner.
/// Handles lane switching, jumping, sliding, and forward speed ramp-up.
/// Supports keyboard (for Editor testing) and touch swipe (for mobile build).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Forward Movement")]
    [Tooltip("DON's 29 Oct pace adjustment. Multiplies the authored start and top speeds once when a run is initialized.")]
    [SerializeField, Min(0.1f)] private float forwardPaceMultiplier = 1.08f;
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
    /// <summary>15 Nov (DON: during the Tanong Gate slow-mo the lane change must NOT be slow, "it's unfair"). TanongGate sets this while it slows time:
    /// sideways moves then run on real time while the world and the forward run stay slowed.</summary>
    public static bool LaneIgnoresSlowMo;
    float LaneDelta => LaneIgnoresSlowMo ? Mathf.Min(Time.unscaledDeltaTime, .05f) : Time.deltaTime;
    public float LaneDistance => laneDistance;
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

    // A corner PathTurnTrigger has warned us about but we haven't reached yet - see ArmCorner.
    private bool cornerPending;
    private float pendingTurnAngle;
    private Vector3 pendingCornerPoint;
    private System.Action pendingOnTurn;
    // The short glide onto the lane line right after a turn. Not a swipe, so no body lean and no side bump.
    private bool cornerSettle;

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
    public float SlideDuration => slideDuration;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.25f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Slide Settings")]
    [SerializeField] private float slideDuration = 1.0f;
    [SerializeField] private float normalHeight = 2f;
    [SerializeField] private float slideHeight = 1f;

    [Header("Swipe Input")]
    [Tooltip("Fallback swipe distance in pixels, used only if the screen DPI is unknown")]
    [SerializeField] private float swipeThreshold = 50f;
    [Tooltip("Swipe distance as a physical length (inches), so it feels the same on every phone. ~0.18 in = about 4.5 mm")]
    [SerializeField] private float swipeDistanceInches = 0.18f;
    [Tooltip("Backward travel needed to re-arm a same-direction swipe (fallback pixels). Scales with the DPI-adjusted swipe distance.")]
    [SerializeField, Min(1f)] private float swipeRearmDistance = 20f;
#if UNITY_EDITOR
    [Tooltip("Test the same swipe detector with a left mouse drag in the Editor Game view.")]
    [SerializeField] private bool editorMouseSwipes = true;
    private bool mouseSwipeHeld;
#endif
    private int swipeFingerId = -1;
    private readonly MalolosRush.Controls.SwipeGestureTracker swipeGesture = new MalolosRush.Controls.SwipeGestureTracker();
    public int RecognizedSwipeCount { get; private set; }
    public MalolosRush.Controls.SwipeDirection LastRecognizedSwipe { get; private set; }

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

    [Header("Side Bumps")]
    [Tooltip("Clipping the SIDE of a vehicle or obstacle while changing lanes is a bump, not a crash: the runner bounces " +
             "back to the lane it came from and stumbles (the guard closes in). Head-on hits still end the run.")]
    [SerializeField] private bool sideBumps = true;
    [Tooltip("How far the obstacle may reach ahead of the runner's centre and still count as a side hit (m)")]
    [SerializeField] private float sideBumpAheadTolerance = 0.6f;
    private int laneBeforeChange = 1;
    private float normalStepOffset = -1f;
    [Tooltip("How fast the runner is pulled back onto its lane line after being pushed off it by a collision (m/s)")]
    [SerializeField] private float realignSpeed = 8f;
    private float bumpCooldown;

    private CharacterController controller;

    private float currentForwardSpeed;
    private float verticalVelocity;
    private float slideTimer;
    [SerializeField, Range(0f, .6f), Tooltip("A swipe down during a slide starts the next slide as soon as the runner stands, if it came within this many seconds before the end.")]
    private float slideBufferSeconds = .45f;
    private float slideBufferedUntil;
    /// <summary>Time.time when the current slide began; lets animation tell back-to-back slides apart.</summary>
    public float SlideStartedAt { get; private set; } = -9f;

    private bool isGrounded;
    private bool isSliding;
    private bool isGameOver;

    // ---------------- POWER-UP HOOKS ----------------
    private float speedMultiplier = 1f;
    private bool isInvincible = false;
    private Renderer[] renderers;
    private Coroutine flickerRoutine;

    private float reviveProtectedUntil = -1;
    public bool IsInvincible => isInvincible || Time.time < reviveProtectedUntil || showcaseSafe || Time.unscaledTime < showcaseSafeUntil;

    // 3 Nov (DON: "I must not die when the camera comes back"): while a landmark showcase has the camera, and for a short
    // grace after it hands the road back, nothing the runner couldn't see can end the run. Real time, so slow motion doesn't stretch it.
    private bool showcaseSafe;
    private float showcaseSafeUntil = -1f;
    public void SetShowcaseSafe(bool on, float graceAfter = 0f)
    {
        showcaseSafe = on;
        if (!on) showcaseSafeUntil = Time.unscaledTime + Mathf.Max(0f, graceAfter);
    }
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
        StopStumbleClip();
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

    // 15 Nov 2026 (pack 1): Tsinelas Boots. Same gravity, bigger take-off speed: height grows by the multiplier,
    // air time by its square root (1.5x height = ~1.22x air time). Normal jumps are untouched when this is 1.
    private float jumpHeightBoost = 1f;
    public float JumpHeightBoost => jumpHeightBoost;
    public void SetJumpHeightBoost(float heightMultiplier) { jumpHeightBoost = Mathf.Clamp(heightMultiplier, 1f, 2.5f); }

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
    /// <summary>How fast the runner is actually moving forward right now: boosts and the stumble slow-down included.</summary>
    public float EffectiveForwardSpeed => currentForwardSpeed * speedMultiplier * (stumbleTimer > 0f ? stumbleSpeedFactor : 1f);
    public int CurrentLaneIndex => currentLaneIndex;
    // Total path distance traveled - NOT world position. Stays monotonically increasing through
    // corner turns and the eventual loop-back, so score/difficulty/zone triggers never need to
    // care which way the player happens to be facing in world space right now.
    public float CurrentDistance => totalDistanceTraveled;
    public bool IsGameOver => isGameOver;
    public bool IsAirborne => !isGrounded;
    /// <summary>7 Dec 2026: up/down speed (m/s, + = rising), for the motorcycle's ramp-style pitch.</summary>
    public float VerticalVelocity => verticalVelocity;
    public bool IsSliding => isSliding;
    public bool IsStumbling => stumbleTimer > 0f;
    public float SecondsSinceLaneChange => Time.time - lastLaneChangeTime;
    [Header("Input feel")]
    [Tooltip("A jump swipe made this soon before landing is remembered and happens on landing (seconds). 0 = off.")]
    [SerializeField, Range(0f, .3f)] private float jumpBufferSeconds = .14f;
    private float jumpBufferedUntil, lastLaneChangeTime = -9f;

    private void Awake()
    {
        initialForwardSpeed *= forwardPaceMultiplier;
        maxForwardSpeed *= forwardPaceMultiplier;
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
        // 10 Nov 2026 (tester #15): the revive card freezes time 1 s after the crash, which stopped the 1.77 s fall half way.
        // The runner's animator keeps real time until revive / the next run, so the fall always finishes behind the card.
        if (animator.updateMode != AnimatorUpdateMode.UnscaledTime) animatorModeBeforeCrash = animator.updateMode;
        animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        animator.ResetTrigger("Jump");
        // Revive sets Restart, then cross-fades straight to Run, so the trigger is never consumed. Left set, it
        // fires Caught -> Run the instant the next fall starts and the fall never plays.
        animator.ResetTrigger("Restart");
        animator.SetTrigger("Caught");
    }

    private bool caughtAnimationPlayed;
    private AnimatorUpdateMode animatorModeBeforeCrash = AnimatorUpdateMode.Normal;
    private float speedBeforeStop;

    /// <summary>Revive (coins spent at the "Continue?" card): back on the feet at the speed the run had, with a few
    /// seconds of invincibility to get clear. Called by GameManager.</summary>
    public void Revive(float graceSeconds)
    {
        isGameOver = false;
        caughtAnimationPlayed = false;
        if (animator != null) animator.updateMode = animatorModeBeforeCrash;
        currentForwardSpeed = Mathf.Max(speedBeforeStop, initialForwardSpeed);
        verticalVelocity = 0f;
        stumbleTimer = 0f;
        if (isSliding) StopSlide();
        if (animator != null)
        {
            animator.speed = 1f;
            animator.ResetTrigger("Caught");
            foreach (var p in animator.parameters) if (p.name == "Restart") { animator.SetTrigger("Restart"); break; }
        }
        ResumeRunAnimation();
        StartCoroutine(ReviveGrace(graceSeconds));
    }

    private System.Collections.IEnumerator ReviveGrace(float seconds)
    {
        reviveProtectedUntil = Mathf.Max(reviveProtectedUntil, Time.time + Mathf.Max(0, seconds));
        PlayHitFeedback();                        // the flicker shows the grace period
        yield return new WaitForSeconds(seconds);
        // Revive grace and ride invincibility expire independently.
    }

    /// <summary>Called by GuardController when the guard catches the player: stops the run and
    /// plays the fall, without the obstacle-crash sound/score path (the guard ends the game).</summary>
    public void StopForCatch()
    {
        if (isGameOver) return;
        GameHaptics.Pulse();
        isGameOver = true;
        speedBeforeStop = currentForwardSpeed;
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
        if (SceneLoader.IsGameplaySuspended) { ResetTouchSwipe(); return; }
        if (LandmarkShowcaseManager.Instance != null && LandmarkShowcaseManager.Instance.ReadingPaused) { ResetTouchSwipe(); return; }
        if (isGameOver)
        {
            ResetTouchSwipe();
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
        if (GameManager.Instance != null && GameManager.Instance.IsPaused)
        {
            ResetTouchSwipe();
            return;
        }

        CheckGrounded();
        UpdateHop();
        UpdateSquashStretch();
        if (slideOnLanding && isGrounded) { slideOnLanding = false; Slide(); }
        else if (jumpBufferedUntil > 0f && isGrounded) { bool fresh = Time.time <= jumpBufferedUntil; jumpBufferedUntil = 0f; if (fresh) Jump(); }
        if (bumpCooldown > 0f) bumpCooldown -= Time.deltaTime;
        HandleLaneLockTimer();
        HandleInput();
        HandleSpeedIncrease();
        HandleSlideTimer();
        MovePlayer();
    }

    // ---------------- RUN FEEL (squash and stretch, 28 Oct) ----------------
    [Header("Run feel")]
    [Tooltip("Squash and stretch on the runner's body while jumping and landing. Volume is kept (wider when squashed). 0 turns it off.")]
    [SerializeField, Range(0f, 2f)] private float squashStretchAmount = 1f;
    private bool fxWasGrounded = true; private float fxAirVy, fxLandT = 1f, fxLandPower, fxY = 1f; private Transform fxModel; private Vector3 fxModelBase;
    private void UpdateSquashStretch()
    {
        if (squashStretchAmount <= 0f || animator == null || IsMotorcycleRiding || isGameOver) { RestoreSquash(); return; }
        if (fxModel != animator.transform) { RestoreSquash(); fxModel = animator.transform; fxModelBase = fxModel.localScale; }
        if (!isGrounded) fxAirVy = verticalVelocity;
        if (isGrounded && !fxWasGrounded)
        {
            float fall = Mathf.Max(0f, -fxAirVy);
            if (fall > 4f)
            {
                fxLandT = 0f; fxLandPower = Mathf.Clamp01(fall / Mathf.Max(6f, jumpForce));
                PoofFx.Dust(transform.position + Vector3.up * .05f, .55f + .35f * fxLandPower);
            }
        }
        fxWasGrounded = isGrounded;
        float y = 1f;
        if (!isGrounded) y = 1f + .06f * squashStretchAmount * Mathf.Clamp01(Mathf.Abs(verticalVelocity) / Mathf.Max(6f, jumpForce));   // stretch while travelling fast in the air
        if (fxLandT < 1f)
        {
            fxLandT = Mathf.Min(1f, fxLandT + Time.deltaTime / .26f);
            // squash first (about 10%), then a small stretch back up, then rest - no snapping
            y = 1f - .10f * squashStretchAmount * fxLandPower * Mathf.Sin(fxLandT * Mathf.PI * 2f) * (1f - fxLandT);
        }
        // 3 Nov: the air stretch switched on/off in one frame at take-off and touch-down (a 6% pop DON saw as a hitch); ease it
        fxY = Mathf.Lerp(fxY, y, 1f - Mathf.Exp(-30f * Time.deltaTime));
        y = fxY;
        float xz = 1f / Mathf.Sqrt(Mathf.Max(.5f, y));   // keep volume: shorter = wider
        fxModel.localScale = new Vector3(fxModelBase.x * xz, fxModelBase.y * y, fxModelBase.z * xz);
    }
    private void RestoreSquash() { fxY = 1f; if (fxModel != null) { fxModel.localScale = fxModelBase; fxModel = null; } }

    // ---------------- GROUND CHECK ----------------
    private void CheckGrounded()
    {
        if (groundCheck == null)
        {
            isGrounded = controller.isGrounded;
            if (isGrounded) airJumpsUsed = 0;
            return;
        }

        isGrounded = Physics.CheckSphere(
            groundCheck.position,
            groundCheckRadius,
            groundLayer,
            QueryTriggerInteraction.Ignore
        );
        if (isGrounded) airJumpsUsed = 0;
    }

    // 15 Nov 2026 (DON: "like the Subway Surfers hoverboard: a MOTORCYCLE (not the Kalesa) with a double jump to jump over the top of the vehicles").
    // While the Motorcycle power-up is active one extra jump is allowed in mid-air, stronger than the first (1.35x height).
    [Header("Motorcycle double jump (15 Nov)")]
    [SerializeField, Range(1f, 2f)] private float airJumpHeightMultiplier = 1.35f;
    private int airJumpsUsed;
    private bool airJumpEnabled;
    /// <summary>On while the Motorcycle power-up (PowerUpType.Motorbike, not the Kalesa) is active.</summary>
    public void SetAirJumpEnabled(bool on) { airJumpEnabled = on; if (!on) airJumpsUsed = 0; }
    public bool CanAirJump => airJumpEnabled && !isGameOver && airJumpsUsed < 1 && !isGrounded;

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

        // React at the distance threshold, then require a deliberate return or direction change.
        HandleTouchSwipes();
#if UNITY_EDITOR
        HandleEditorMouseSwipes();
#endif
    }

    private float SwipeDistancePixels =>
        Screen.dpi > 0f ? Mathf.Max(20f, Screen.dpi * swipeDistanceInches) : Mathf.Max(1f, swipeThreshold);

    private void ResetTouchSwipe()
    {
        swipeFingerId = -1;
        swipeGesture.Reset();
#if UNITY_EDITOR
        mouseSwipeHeld = false;
#endif
    }

    private void OnDisable() => ResetTouchSwipe();
    private void OnApplicationFocus(bool focused) { if (!focused) ResetTouchSwipe(); }
    private void OnApplicationPause(bool paused) { if (paused) ResetTouchSwipe(); }

    private void HandleTouchSwipes()
    {
        bool trackedFingerPresent = false;
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            if (touch.phase == TouchPhase.Began && swipeFingerId < 0)
            {
                swipeFingerId = touch.fingerId;
                swipeGesture.Begin(touch.position.x, touch.position.y);
            }
            if (touch.fingerId != swipeFingerId) continue;
            trackedFingerPresent = true;

            if (touch.phase == TouchPhase.Canceled)
            {
                ResetTouchSwipe();
                continue;
            }

            if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Ended)
            {
                float need = SwipeDistancePixels;
                float rearm = swipeRearmDistance * need / Mathf.Max(1f, swipeThreshold);
                var direction = swipeGesture.Move(touch.position.x, touch.position.y, need, rearm);
                ApplySwipeDirection(direction);
            }

            // Ended also samples the final position, so a fast flick between frames is not lost.
            if (touch.phase == TouchPhase.Ended) ResetTouchSwipe();
        }
        // Missing/canceled touches, focus changes and pause must not leave a stale finger lock.
        if (!trackedFingerPresent && swipeFingerId >= 0) ResetTouchSwipe();
    }

    private void ApplySwipeDirection(MalolosRush.Controls.SwipeDirection direction)
    {
        if (direction == MalolosRush.Controls.SwipeDirection.None) return;
        RecognizedSwipeCount++;
        LastRecognizedSwipe = direction;
        switch (direction)
        {
            case MalolosRush.Controls.SwipeDirection.Left: ChangeLane(-1); break;
            case MalolosRush.Controls.SwipeDirection.Right: ChangeLane(1); break;
            case MalolosRush.Controls.SwipeDirection.Up: Jump(); break;
            case MalolosRush.Controls.SwipeDirection.Down: Slide(); break;
        }
    }

#if UNITY_EDITOR
    private void HandleEditorMouseSwipes()
    {
        // Real/simulated touches already own this gesture: never double-dispatch mouse emulation.
        if (!editorMouseSwipes || Input.touchCount > 0 || swipeFingerId >= 0) return;
        Vector3 p = Input.mousePosition;
        if (Input.GetMouseButtonDown(0))
        {
            mouseSwipeHeld = true;
            swipeGesture.Begin(p.x, p.y);
        }
        if (!mouseSwipeHeld) return;
        if (Input.GetMouseButton(0) || Input.GetMouseButtonUp(0))
        {
            float need = SwipeDistancePixels;
            ApplySwipeDirection(swipeGesture.Move(p.x, p.y, need,
                swipeRearmDistance * need / Mathf.Max(1f, swipeThreshold)));
        }
        if (Input.GetMouseButtonUp(0) || !Input.GetMouseButton(0)) ResetTouchSwipe();
    }
#endif

    // ---------------- LANE CHANGE ----------------
    private void ChangeLane(int direction)
    {
        if (laneLockTimer > 0f) return; // scripted transition in progress - ignore player input
        lastLaneChangeTime = Time.time;

        int nextLaneIndex = currentLaneIndex + direction;

        if (nextLaneIndex < 0 || nextLaneIndex > 2)
            return;

        laneBeforeChange = currentLaneIndex;
        currentLaneIndex = nextLaneIndex;
        targetLaneOffset = (currentLaneIndex - 1) * laneDistance;
        AudioManager.Play(AudioManager.Sfx.LaneSwitch);
        if (laneAnimation == null) laneAnimation = GetComponent<GameplayRunnerAnimation>();
        if (laneAnimation != null) laneAnimation.LaneChange(direction);
        TryRoofHop(direction);
    }
    private GameplayRunnerAnimation laneAnimation;

    private void HandleLaneLockTimer()
    {
        if (laneLockTimer > 0f)
            laneLockTimer -= LaneDelta;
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
    /// Called by PathTurnTrigger a few metres before a corner. The turn doesn't happen here: each
    /// lane turns at its own point, where its line on this road meets the same lane's line on the
    /// next one - on a left turn the left lane turns early and the right lane late, like a car taking
    /// the corner in lane. Turning every lane on the centre line left the outer lanes 2-4 m off their
    /// new lane (more on the sharp corners), and that gap closed in a single frame: the corner "teleport".
    /// </summary>
    /// <param name="onTurn">Run the moment the turn actually happens (the trigger's flash/smoke).</param>
    public void ArmCorner(float turnAngleDegrees, Vector3 cornerPoint, System.Action onTurn = null)
    {
        cornerPending = true;
        pendingTurnAngle = turnAngleDegrees;
        pendingCornerPoint = cornerPoint;
        pendingOnTurn = onTurn;
    }

    // Turns once the runner reaches the armed corner's turn point for the lane they're heading to.
    // Uses the target lane, not the eased one, so a late swipe moves the turn point with it.
    private void TryTakePendingCorner()
    {
        if (!cornerPending) return;
        Vector3 turnPoint = LaneTurnPoint(pendingTurnAngle, pendingCornerPoint, targetLaneOffset);
        Vector3 pos = new Vector3(transform.position.x, 0f, transform.position.z);
        if (Vector3.Dot(pos - turnPoint, forwardDirection) < 0f) return;

        cornerPending = false;
        System.Action onTurn = pendingOnTurn;
        pendingOnTurn = null;
        TurnAtCorner(pendingTurnAngle, pendingCornerPoint);
        onTurn?.Invoke();
    }

    // Where the lane at laneOffset on the current road crosses the same lane on the road after the corner.
    private Vector3 LaneTurnPoint(float turnAngleDegrees, Vector3 cornerPoint, float laneOffset)
    {
        cornerPoint.y = 0f;
        Quaternion turn = Quaternion.AngleAxis(turnAngleDegrees, Vector3.up);
        Vector3 newForward = turn * forwardDirection;
        Vector3 newRight = turn * rightDirection;
        Vector3 here = segmentOrigin + rightDirection * laneOffset;   // this lane, on the road we're on
        Vector3 there = cornerPoint + newRight * laneOffset;          // the same lane, on the next road

        float denom = Cross2D(forwardDirection, newForward);
        if (Mathf.Abs(denom) < 0.05f)   // near-straight "corner": no crossing to find, turn level with the corner
            return here + forwardDirection * Vector3.Dot(cornerPoint - here, forwardDirection);
        return here + forwardDirection * (Cross2D(there - here, newForward) / denom);
    }

    private static float Cross2D(Vector3 a, Vector3 b) => a.x * b.z - a.z * b.x;

    /// <summary>
    /// Called when the player reaches their lane's turn point at an armed corner. Snaps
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
        // Writing the real offset into currentLaneOffset, and restarting the lane glide from it, eases
        // the player onto the true lane over laneChangeDuration and stops the error accumulating from
        // corner to corner. The restart matters: with no lane change in progress MovePlayer just set
        // currentLaneOffset = targetLaneOffset, covering the whole gap in one frame. ArmCorner keeps
        // the gap down to a frame's travel; this glide hides what's left (and covers direct callers).
        cornerPoint.y = 0f;
        Vector3 relativeToCorner = currentXZ - cornerPoint;

        segmentOrigin = cornerPoint;
        currentLaneOffset = Vector3.Dot(relativeToCorner, rightDirection);
        laneMoveFrom = currentLaneOffset;
        laneMoveTarget = targetLaneOffset;
        laneMoveT = Mathf.Abs(targetLaneOffset - currentLaneOffset) < 0.01f ? 1f : 0f;
        cornerSettle = laneMoveT < 1f;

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
        cornerPending = false;   // a corner armed on the road we just left no longer applies
        pendingOnTurn = null;
        cornerSettle = false;

        if (RoadSpawner.Instance != null)
            RoadSpawner.Instance.NotifyDirectionChanged();

        if (GuardController.Instance != null)
            GuardController.Instance.SnapBehindPlayer(transform.position, forwardDirection);
    }

    // ---------------- JUMP ----------------
    private void Jump()
    {
        CancelStumbleClip();
        // a swipe up just before landing (or while a bar is still overhead) is kept for a moment instead of being thrown away
        if (!isGrounded && CanAirJump)
        {
            airJumpsUsed++;
            RunGoals.Add(RunGoals.Kind.Jump);   // 15 Nov: run goals
            verticalVelocity = jumpForce * Mathf.Sqrt(jumpHeightBoost * airJumpHeightMultiplier);   // the second jump starts from wherever the first one is
            AudioManager.Play(AudioManager.Sfx.Jump);
            PickupShine.Burst(transform.position + Vector3.up * .2f, new Color(1f, .85f, .35f));   // a little puff under the wheels
            return;
        }
        if (!isGrounded) { jumpBufferedUntil = Time.time + jumpBufferSeconds; return; }
        if (isSliding)
        {
            // jump straight out of a slide to escape a tight spot - unless something is still overhead
            if (ObstacleOverhead()) { jumpBufferedUntil = Time.time + jumpBufferSeconds; return; }
            StopSlide();
        }
        verticalVelocity = jumpForce * Mathf.Sqrt(jumpHeightBoost);
        RunGoals.Add(RunGoals.Kind.Jump);   // 15 Nov: run goals
        AudioManager.Play(AudioManager.Sfx.Jump);
        if (animator != null && !IsMotorcycleRiding) animator.SetTrigger("Jump");
    }

    // 15 Nov 2026 (pack 1): Jump Pad launch. Seconds from take-off to landing for a launch reaching 'height' metres.
    public float PadAirTime(float height) => 2f * Mathf.Sqrt(2f * Mathf.Max(.5f, height) / Mathf.Max(1f, Mathf.Abs(gravity)));
    public void LaunchFromPad(float height)
    {
        if (isGameOver) return;
        CancelStumbleClip();
        if (isSliding) StopSlide();
        slideOnLanding = false;
        verticalVelocity = Mathf.Sqrt(2f * Mathf.Abs(gravity) * Mathf.Max(.5f, height));
        AudioManager.Play(AudioManager.Sfx.Jump);
        if (animator != null && !IsMotorcycleRiding) animator.SetTrigger("Jump");
    }

    /// <summary>27 Nov (CarRoofHop): in the air above a parked car's roof, drop onto it at this speed so the runner lands on top
    /// (and runs across) instead of sailing over a car only 4 m long.</summary>
    public void SnapDown(float speed)
    {
        if (isGameOver || isGrounded) return;
        verticalVelocity = Mathf.Min(verticalVelocity, -Mathf.Abs(speed));
    }

    // ---------------- SLIDE ----------------
    private void Slide()
    {
        CancelStumbleClip();
        // in the air: drop fast and slide the moment the feet touch down (Subway Surfers style)
        if (!isGrounded && !isSliding)
        {
            verticalVelocity = Mathf.Min(verticalVelocity, -jumpForce * fastDropMultiplier);
            slideOnLanding = true;
            return;
        }
        if (isSliding && isGrounded)
        {
            // a swipe during a slide is kept for a moment, so a new slide starts the instant the runner stands up
            slideBufferedUntil = Time.time + slideBufferSeconds;
            return;
        }
        if (isSliding || !isGrounded) return;

        isSliding = true;
        slideTimer = slideDuration;
        SlideStartedAt = Time.time;
        AudioManager.Play(AudioManager.Sfx.Slide);
        if (animator != null && animator.enabled && !IsMotorcycleRiding)
        {
            animator.ResetTrigger("Jump");
            animator.SetTrigger("Slide");
        }

        controller.height = slideHeight;
        controller.center = new Vector3(0f, slideHeight / 2f, 0f);
        // the CharacterController lifts itself by stepOffset to climb kerbs while moving - that lift raised the sliding
        // runner straight into slide-under bars. No stepping while sliding.
        normalStepOffset = controller.stepOffset;
        controller.stepOffset = 0f;
    }

    private void StopSlide()
    {
        isSliding = false;

        controller.height = normalHeight;
        controller.center = new Vector3(0f, normalHeight / 2f, 0f);
        if (normalStepOffset >= 0f) controller.stepOffset = normalStepOffset;
    }

    private void HandleSlideTimer()
    {
        if (!isSliding) return;

        slideTimer -= Time.deltaTime;

        // never stand up into something: stay low while an obstacle is still above the runner's head
        if (slideTimer <= 0f && !ObstacleOverhead())
        {
            StopSlide();
            // swiped down again during the slide: slide again straight away
            if (Time.time < slideBufferedUntil && isGrounded) { slideBufferedUntil = 0f; Slide(); }
        }
    }

    /// <summary>True if a solid obstacle is in the space the runner would fill standing up (between slide height
    /// and full height) - e.g. still under a slide-under barrier.</summary>
    private bool ObstacleOverhead()
    {
        float r = controller.radius * .9f;
        Vector3 bottom = transform.position + Vector3.up * (slideHeight + r + .02f);
        Vector3 top = transform.position + Vector3.up * (normalHeight - r);
        foreach (var c in Physics.OverlapCapsule(bottom, top, r, ~0, QueryTriggerInteraction.Ignore))
            if (c != controller && !c.transform.IsChildOf(transform) && IsObstacle(c)) return true;
        // ...or about to be: standing up takes a moment, so also look a short way ahead along the run
        float ahead = currentForwardSpeed * speedMultiplier * .2f + .3f;
        foreach (var h in Physics.CapsuleCastAll(bottom, top, r, forwardDirection, ahead, ~0, QueryTriggerInteraction.Ignore))
            if (h.collider != controller && !h.collider.transform.IsChildOf(transform) && IsObstacle(h.collider)) return true;
        return false;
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
        TryTakePendingCorner();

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
            cornerSettle = false;   // a real lane change takes over from the post-corner glide
        }
        if (laneMoveT < 1f)
        {
            float span = Mathf.Max(1f, Mathf.Abs(laneMoveTarget - laneMoveFrom) / Mathf.Max(laneDistance, .01f));
            laneMoveT = Mathf.Min(1f, laneMoveT + LaneDelta / (laneChangeDuration * span));
            float e = 1f - Mathf.Pow(1f - laneMoveT, 3f);                 // ease-out cubic
            currentLaneOffset = Mathf.LerpUnclamped(laneMoveFrom, laneMoveTarget, e);
        }
        else currentLaneOffset = targetLaneOffset;
        float lateralStep = currentLaneOffset - previousLaneOffset;
        // Re-aim at the true lane line every frame. A collision (brushing a bus, a side bump) can shove the
        // CharacterController sideways; adding only the planned step never undid that, so the runner kept running
        // between lanes. Measure where the body really is and pull it back, smoothly (at most realignSpeed m/s).
        float actualOffset = Vector3.Dot(transform.position - segmentOrigin, rightDirection);
        float drift = previousLaneOffset - actualOffset;
        lateralStep += Mathf.Clamp(drift, -realignSpeed * LaneDelta, realignSpeed * LaneDelta);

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
        float lean = laneMoveT < 1f && !cornerSettle ?Mathf.Sign(laneMoveTarget - laneMoveFrom) * laneChangeLean * Mathf.Sin(laneMoveT * Mathf.PI) : 0f;
        transform.rotation = Quaternion.LookRotation(forwardDirection, Vector3.up) * Quaternion.Euler(0f, lean, 0f);
    }

    // ---------------- COLLISION / GAME OVER ----------------
    // ---------------- ROOFTOP RUN (15 Nov 2026, prototype) ----------------
    [Header("Rooftop run (prototype)")]
    [Tooltip("A STOPPED vehicle no taller than Max Roof Height can be landed on and run along. Front and side hits still end the run. Off = vehicles always crash")]
    [SerializeField] private bool rideableRoofs = true;
    [SerializeField] private float roofHeightLimit = 4.2f;
    [Tooltip("Roof hop (DON's idea, 15 Nov): swiping while on a roof hops onto the stopped vehicle's roof in the next lane if it is at most this much higher (any lower)")]
    [SerializeField] private float maxHopRise = 2.0f;
    [Tooltip("Feet this far below the roof still count as 'on top' (CharacterController step-up covers the rest)")]
    [SerializeField] private float roofForgiveness = .45f;
    private float lastRoofContactTime = -9f;
    public bool IsOnRoof => Time.time - lastRoofContactTime < .2f;

    // ---- roof hop: while the runner is on a roof, a lane swipe toward another stopped vehicle's roof becomes a short arc onto it ----
    private Collider hopTarget; private float hopTop, hopUntil;
    private readonly RaycastHit[] hopHits = new RaycastHit[12];

    private void TryRoofHop(int direction)
    {
        if (!rideableRoofs || !IsOnRoof || isGameOver) return;
        Vector3 side = rightDirection * (direction * laneDistance);
        foreach (float lead in new[] { 1.2f, 0f, 2.6f })   // a little ahead first: that is where the runner will be mid-hop
        {
            Vector3 origin = transform.position + side + forwardDirection * lead + Vector3.up * 7f;
            int n = Physics.RaycastNonAlloc(origin, Vector3.down, hopHits, 9f, ~0, QueryTriggerInteraction.Ignore);
            Collider best = null; float bestDist = 1e9f;
            for (int i = 0; i < n; i++)
            {
                var h = hopHits[i];
                if (h.collider == null || h.collider.transform.IsChildOf(transform)) continue;
                var v = h.collider.GetComponentInParent<VehicleMover>();
                if (v == null || !v.IsParked) continue;
                if (h.distance < bestDist) { bestDist = h.distance; best = h.collider; }
            }
            if (best == null) continue;
            float top = best.bounds.max.y;
            if (top > roofHeightLimit || top - transform.position.y > maxHopRise) continue;   // too tall to climb from here
            StartHop(best, top);
            return;
        }
    }

    private void StartHop(Collider target, float top)
    {
        EndHop();
        float rise = top - transform.position.y;
        if (rise < -.05f)
        {
            // a LOWER roof: snap down onto it (about 0.13 s for 1.4 m) so the runner lands on it instead of sailing past a short roof
            verticalVelocity = -9f;
        }
        else
        {
            hopTarget = target; hopTop = top; hopUntil = Time.time + 1f;
            Physics.IgnoreCollision(controller, target, true);   // its side wall must not stop the climb; collisions come back once the runner is above the roof
            verticalVelocity = Mathf.Sqrt(2f * Mathf.Abs(gravity) * (rise + .35f));   // apex .35 m above the roof
        }
        lastRoofContactTime = Time.time;
    }

    private void EndHop()
    {
        if (hopTarget != null && controller != null) Physics.IgnoreCollision(controller, hopTarget, false);
        hopTarget = null;
    }

    private void UpdateHop()
    {
        if (hopTarget == null) return;
        if (isGameOver || Time.time > hopUntil || (laneMoveT >= 1f && transform.position.y >= hopTop - .05f && verticalVelocity <= .5f)) EndHop();
    }

    private bool IsRoofContact(Collider c)
    {
        if (!rideableRoofs || c == null) return false;
        var v = c.GetComponentInParent<VehicleMover>();
        if (v == null || !v.IsParked) return false;
        float top = c.bounds.max.y;
        if (top > roofHeightLimit) return false;
        if (transform.position.y < top - roofForgiveness) return false;   // feet well below the roof: a real front/side hit
        lastRoofContactTime = Time.time;
        return true;
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (!IsObstacle(hit.collider)) return;
        if (IsRoofContact(hit.collider)) return;
        if (HandleStumble(hit.collider)) return;
        if (HandleSideBump(hit.collider)) return;

        if (IsInvincible)
        {
            PlayHitFeedback(); // Motorcycle absorbed the hit - flicker as feedback, run continues
            RemoveObstacle(hit.collider); // clear it out of the way so the player isn't physically blocked by it
            return;
        }

        if (IsAvoidedBySliding(hit.collider)) return;

        if (TryAbsorbObstacleHit(hit.collider)) return;
        StopCrashedVehicle(hit.collider);
        TriggerGameOver();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsObstacle(other)) return;
        if (IsRoofContact(other)) return;
        if (HandleStumble(other)) return;
        if (HandleSideBump(other)) return;

        if (IsInvincible)
        {
            PlayHitFeedback(); // Motorcycle absorbed the hit - flicker as feedback, run continues
            RemoveObstacle(other);
            return;
        }

        if (IsAvoidedBySliding(other)) return;

        if (TryAbsorbObstacleHit(other)) return;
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

        if (IsInvincible)
        {
            PlayHitFeedback();
            return true;
        }

        if (TryAbsorbObstacleHit(hitCollider)) return true;
        Stumble(pothole: true);
        return true;
    }

    /// <summary>The shared "stumble, not a crash" reaction (potholes, side hits): a short slow-down and the guard
    /// rushes in; a second stumble while he is still close gets you caught. A side hit looks like a bump (knock +
    /// flicker); a pothole looks like a lubak - the runner drops into it and bounces out, the view jolts up and down.</summary>
    private void Stumble(bool pothole = false)
    {
        GameHaptics.Pulse();
        stumbleTimer = stumbleDuration;
        if (pothole) { PlayPotholeJolt(); PlayStumbleClip(); }
        else PlayHitFeedback();
        if (GameManager.IsGuardModeEnabled && GuardController.Instance != null) GuardController.Instance.OnPlayerStumbled();
        else if (stumbleGuardCameo != null) stumbleGuardCameo.Show();   // guard mode off: he only shows up for a moment
    }


    [Header("Stumble guard cameo")]
    [Tooltip("Shows the guard behind the runner for a couple of seconds after a stumble when Guard Mode is off (no catch)")]
    [SerializeField] private StumbleGuardCameo stumbleGuardCameo;

    [Header("Stumble animation (pothole barrier)")]
    [Tooltip("Mixamo stumble clip played over the run animation when the runner trips on the pothole barrier. Humanoid, so it fits every skin.")]
    [SerializeField] private AnimationClip stumbleClip;
    [Tooltip("Playback speed of that clip (the clip is ~5 s long; the run goes on while it plays)")]
    [SerializeField] private float stumbleClipSpeed = 2.2f;
    [SerializeField] private float stumbleClipFadeIn = .08f;
    [SerializeField] private float stumbleClipFadeOut = .3f;
    [Tooltip("28 Oct: the trip clip is 5 s with ~1 s lying and then a long kneel. Playback runs the fall, skips the lying part fast, plays the get-up and stops, so control returns quickly. Times are seconds inside the clip.")]
    [SerializeField] private float stumbleLyingStart = 1.55f, stumbleLyingEnd = 2.6f, stumbleClipEnd = 1.8f, stumbleLyingSpeed = 9f;
    [Tooltip("Extra speed on top of Stumble Clip Speed for the fall and get-up (1 = the old pace).")]
    [SerializeField, Range(1f, 2.5f)] private float stumbleClipSpeedBoost = 1.4f;
    private bool stumbleCancel;
    private Coroutine stumbleClipRoutine;
    /// <summary>Jump/Slide input ends the trip animation at once, so the runner pops back to running when you need to react.</summary>
    private void CancelStumbleClip() { if (stumbleClipRoutine != null) stumbleCancel = true; }
    private UnityEngine.Playables.PlayableGraph stumbleGraph;

    private void PlayStumbleClip()
    {
        if (stumbleClip == null || animator == null || IsMotorcycleRiding || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null) return;
        StopStumbleClip();
        stumbleClipRoutine = StartCoroutine(StumbleClipRoutine());
    }

    private void StopStumbleClip()
    {
        if (stumbleClipRoutine != null) { StopCoroutine(stumbleClipRoutine); stumbleClipRoutine = null; }
        if (stumbleGraph.IsValid()) stumbleGraph.Destroy();
    }

    private System.Collections.IEnumerator StumbleClipRoutine()
    {
        // the animator controller keeps running underneath (so Run / Jump state carries on); the clip is mixed over it
        stumbleGraph = UnityEngine.Playables.PlayableGraph.Create("StumbleClip");
        stumbleGraph.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.GameTime);
        var output = UnityEngine.Animations.AnimationPlayableOutput.Create(stumbleGraph, "out", animator);
        var mixer = UnityEngine.Animations.AnimationMixerPlayable.Create(stumbleGraph, 2);
        var ctrl = UnityEngine.Animations.AnimatorControllerPlayable.Create(stumbleGraph, animator.runtimeAnimatorController);
        var clip = UnityEngine.Animations.AnimationClipPlayable.Create(stumbleGraph, stumbleClip);
        clip.SetSpeed(0f);   // time is stepped by hand below so the lying part can be skipped
        stumbleCancel = false;
        stumbleGraph.Connect(ctrl, 0, mixer, 0); stumbleGraph.Connect(clip, 0, mixer, 1);
        mixer.SetInputWeight(0, 1f); mixer.SetInputWeight(1, 0f);
        output.SetSourcePlayable(mixer);
        stumbleGraph.Play();
        float end = Mathf.Min(stumbleClipEnd, stumbleClip.length), src = 0f, real = 0f, cancelAt = -1f;
        const float fadeSrc = .32f;                       // clip seconds spent blending back into running
        while (src < end && !isGameOver)
        {
            if (stumbleCancel && cancelAt < 0f) cancelAt = real;
            float dt = Time.deltaTime; real += dt;
            float speed = src >= stumbleLyingStart && src < stumbleLyingEnd ? stumbleLyingSpeed : stumbleClipSpeed * stumbleClipSpeedBoost;
            src += dt * speed;
            clip.SetTime(Mathf.Min(src, end));
            float w = Mathf.Min(Mathf.Clamp01(real / Mathf.Max(.01f, stumbleClipFadeIn)), Mathf.Clamp01((end - src) / fadeSrc));
            if (cancelAt >= 0f) w = Mathf.Min(w, 1f - Mathf.Clamp01((real - cancelAt) / .09f));   // quick blend out on input
            mixer.SetInputWeight(0, 1f - w); mixer.SetInputWeight(1, w);
            if (cancelAt >= 0f && real - cancelAt >= .09f) break;
            yield return null;
        }
        stumbleClipRoutine = null;
        if (stumbleGraph.IsValid()) stumbleGraph.Destroy();
    }

    [Header("Pothole Jolt")]
    [Tooltip("How far the runner's body drops into a pothole (m)")]
    [SerializeField] private float potholeBodyDip = 0.18f;
    [Tooltip("How far the camera dips with it (m)")]
    [SerializeField] private float potholeCameraDip = 0.12f;
    [Tooltip("Seconds for the drop, bounce and settle")]
    [SerializeField] private float potholeJoltDuration = 0.45f;
    private Coroutine potholeRoutine;

    private void PlayPotholeJolt()
    {
        var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (cam != null) cam.AddJolt(potholeCameraDip, potholeJoltDuration);
        if (animator == null || IsMotorcycleRiding) return;   // the bike has its own model rig
        Transform model = animator.transform;
        if (potholeRoutine != null) { StopCoroutine(potholeRoutine); model.localPosition = potholeModelRest; }
        else potholeModelRest = model.localPosition;   // only read the rest spot when not mid-jolt
        potholeRoutine = StartCoroutine(PotholeBodyRoutine(model));
    }

    private Vector3 potholeModelRest;

    private System.Collections.IEnumerator PotholeBodyRoutine(Transform model)
    {
        for (float t = 0f; t < potholeJoltDuration; t += Time.deltaTime)
        {
            model.localPosition = potholeModelRest + Vector3.up * CameraFollow.LubakCurve(t / potholeJoltDuration, potholeBodyDip);
            yield return null;
        }
        model.localPosition = potholeModelRest;
        potholeRoutine = null;
    }

    /// <summary>Obstacle tag on the collider or anywhere above it (some vehicle colliders sit on untagged children,
    /// which used to let the runner scrape along a vehicle's side with no reaction at all).</summary>
    private static bool IsObstacle(Collider c)
    {
        if (c.CompareTag("Obstacle")) return true;
        if (c.GetComponentInParent<VehicleMover>() != null) return true;
        for (var t = c.transform.parent; t != null; t = t.parent) if (t.CompareTag("Obstacle")) return true;
        return false;
    }

    /// <summary>
    /// Clipping the side of something while changing lanes: bounce back to the lane we came from and stumble
    /// instead of crashing (Subway Surfers style). It is a side hit when we are moving sideways TOWARD it and it
    /// is beside us rather than in front (its nearest point is level with the runner, not ahead).
    /// </summary>
    private bool HandleSideBump(Collider c)
    {
        if (!sideBumps || isGameOver || IsInvincible) return false;
        if (bumpCooldown > 0f) return true;                                  // already bouncing off this one
        if (laneMoveT >= 1f || cornerSettle) return false;                   // not changing lanes: head-on
        Vector3 me = transform.position + Vector3.up * .8f;
        Vector3 d = c.bounds.ClosestPoint(me) - me;
        float ahead = Vector3.Dot(d, forwardDirection);
        float side = Vector3.Dot(d, rightDirection);
        float moving = Mathf.Sign(laneMoveTarget - laneMoveFrom);
        if (ahead > sideBumpAheadTolerance) return false;                    // it is in front of us: a real crash
        if (Mathf.Abs(side) > .02f && Mathf.Sign(side) != moving) return false;

        if (TryAbsorbObstacleHit(c)) return true;
        // bounce back where we came from
        currentLaneIndex = laneBeforeChange;
        targetLaneOffset = (currentLaneIndex - 1) * laneDistance;
        bumpCooldown = .6f;
        Stumble();
        return true;
    }

    /// <summary>
    /// Clears an obstacle the invincible player just smashed through, so its solid collider
    /// doesn't keep physically blocking the CharacterController afterward. Returns it to
    /// RoadSpawner's pool (or destroys it if it wasn't spawned by RoadSpawner).
    /// </summary>
    public bool TryAbsorbObstacleHit(Collider hitCollider)
    {
        if (isGameOver) return false;
        bool protectedHit = IsInvincible || (PowerUpManager.Instance != null && PowerUpManager.Instance.TryAbsorbObstacle(hitCollider));
        if (!protectedHit) return false;
        PlayHitFeedback();
        if (hitCollider != null) RemoveObstacle(hitCollider);
        return true;
    }

    private void RemoveObstacle(Collider hitCollider)
    {
        var poofPooled = hitCollider.GetComponentInParent<PooledObject>();
        var poofVehicle = hitCollider.GetComponentInParent<VehicleMover>();
        PoofFx.PlayFor(poofPooled != null ? poofPooled.gameObject : poofVehicle != null ? poofVehicle.gameObject : hitCollider.gameObject);   // soft poof instead of a silent vanish
        if (RoadSpawner.Instance == null)
        {
            var vehicle = hitCollider.GetComponentInParent<VehicleMover>();
            (vehicle != null ? vehicle.gameObject : hitCollider.gameObject).SetActive(false);
            return;
        }

        PooledObject pooled = hitCollider.GetComponentInParent<PooledObject>();
        // 9 Dec (DON on the phone: "boom, disappear, awkward"): knocked away (flies, tumbles, shrinks out, then pooled) instead of vanishing
        var target = pooled != null ? pooled.gameObject : poofVehicle != null ? poofVehicle.gameObject : hitCollider.gameObject;
        var hand = target.GetComponentInParent<HandPlacedItem>();
        if (hand == null && target.activeInHierarchy)
        {
            KnockAway.Launch(target, transform.position, ForwardDirection, currentForwardSpeed * ActiveSpeedMultiplier);
            RunFx.Burst(hitCollider.bounds.center, new Color(1f, .85f, .3f), 18);
            RunFeedback.FovPunch(2.5f);
            return;
        }
        RoadSpawner.Instance.CollectObject(target);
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
        GameHaptics.Pulse();

        isGameOver = true;
        speedBeforeStop = currentForwardSpeed;
        currentForwardSpeed = 0f;

        AudioManager.Play(AudioManager.Sfx.Crash);
        JuiceManager.PlayCrash();
        // 9 Dec (DON: "fix all visuals and VFX ... the hit, the crash"): an impact you can see - a dust poof and a ring of stars at the
        // point of contact (just ahead of the runner at chest height) and a quick camera punch
        Vector3 impact = transform.position + forwardDirection * .6f + Vector3.up * 1.1f;
        PoofFx.Play(impact, 1.6f);
        RunFx.Burst(impact, new Color(1f, .9f, .35f), 26);
        RunFeedback.FovPunch(4f);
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

    public void ResetForNewRun(Vector3 position, Quaternion facing)
    {
        if (potholeRoutine != null && animator != null) animator.transform.localPosition = potholeModelRest;
        StopAllCoroutines(); StopStumbleClip();
        flickerRoutine = potholeRoutine = stumbleClipRoutine = null;
        if (renderers != null) foreach (var r in renderers) if (r != null) r.enabled = true;
        StopSlide(); slideTimer = verticalVelocity = stumbleTimer = bumpCooldown = laneLockTimer = 0;
        slideOnLanding = isGameOver = isSliding = cornerPending = cornerSettle = false;
        // 10 Nov 2026 (tester #15: "a death animation plays, but not for every obstacle"): Retry reuses this runner, and the flag
        // stayed true, so every crash after the first run skipped the fall entirely.
        caughtAnimationPlayed = false;
        if (animator != null) animator.updateMode = animatorModeBeforeCrash;
        pendingOnTurn = null; isInvincible = false; reviveProtectedUntil = -1; showcaseSafe = false; showcaseSafeUntil = -1f; speedMultiplier = 1;
        IsMotorcycleRiding = false; currentForwardSpeed = speedBeforeStop = initialForwardSpeed;
        laneMoveT = 1; laneMoveFrom = laneMoveTarget = 0; laneBeforeChange = 1;
        TeleportToPathStart(position, facing * Vector3.forward, 0);
        ResetTouchSwipe(); RecognizedSwipeCount = 0; LastRecognizedSwipe = default;
        if (animator != null) { animator.Rebind(); animator.Update(0); ResumeRunAnimation(); }
    }

}

