using UnityEngine;

/// <summary>
/// Smoothly follows the player from behind, with a slight look-ahead
/// so the camera anticipates the player's forward motion.
/// Attach this to your Main Camera and assign the Player's Transform.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform player;

    [Header("Camera Offset")]
    [Tooltip("Offset behind/above the player, relative to the player's CURRENT path direction - " +
             "not a fixed world-space offset. This is what makes the camera swing through a corner " +
             "turn instead of staying locked facing world +Z.")]
    public Vector3 offset = new Vector3(0f, 4.5f, -7f);

    [Header("Smooth Settings")]
    public float followSmoothness = 6f;
    public float lookSmoothness = 8f;

    [Header("Look Ahead")]
    public float lookAheadDistance = 5f;
    public float lookHeight = 1.5f;

    [Header("Landmark Focus")]
    [Tooltip("How fast the camera swings onto a landmark and back. Uses unscaled time so the swing " +
             "feels the same regardless of the showcase's slow motion.")]
    public float focusBlendSpeed = 2f;

    [Header("Duck Under Low Ceilings (CameraDuckZone)")]
    [Tooltip("Gap kept between the camera and a ceiling's underside (m)")]
    public float ceilingClearance = 0.7f;
    [Tooltip("Smallest the framing may shrink to when ducking, as a fraction of the normal offset. Offset, " +
             "look-ahead and look height all shrink together, so the runner stays in the same spot on screen.")]
    [Range(0.3f, 1f)] public float minDuckScale = 0.5f;
    [Tooltip("How far the camera ducks under ANY duck zone, even one it would clear - the Subway Surfers tunnel " +
             "dip, so passing under reads as a move. 1 = only duck as far as the ceiling forces.")]
    [Range(0.3f, 1f)] public float duckUnderScale = 0.5f;
    [Tooltip("How far the look point rises at the bottom of a duck (m), tilting the camera up a little so the " +
             "underside of the flyover is in view. Eases in and out with the duck.")]
    public float duckLookUp = 1.1f;
    [Tooltip("Seconds to drop into a duck")]
    public float duckSmoothTime = 0.15f;
    [Tooltip("Seconds to rise back after the ceiling - slower than the drop, so the move is felt")]
    public float duckReturnTime = 0.4f;
    [Tooltip("How far ahead to look for a low ceiling, in seconds of running, so the camera is already down when it gets there")]
    public float duckLookAheadTime = 0.5f;
    private float duckScale = 1f;
    private float duckVelocity;

    private PlayerController playerController;

    // Set by LandmarkShowcaseManager while a landmark moment is playing.
    private Transform focusTarget;
    private float focusWeight;
    // Remembered so the camera can ease back off the building after the target is cleared -
    // reading focusTarget directly would snap the moment it went null.
    private Vector3 lastFocusPosition;

    /// <summary>Turn the camera onto a landmark. Null clears it.</summary>
    public void SetFocus(Transform target) => focusTarget = target;

    public void ClearFocus() => focusTarget = null;

    [Header("Showcase View Point")]
    [Tooltip("At a showcase view point: how far the camera turns from the authored facing toward the runner " +
             "(0 = holds the authored shot, 1 = locks onto the runner)")]
    [Range(0f, 1f)] public float viewPointFollowRunner = 0.7f;
    [Tooltip("How quickly the view point camera pans after the runner")]
    public float viewPointPanSpeed = 4f;
    // Set by LandmarkShowcaseManager: a fixed spot beside the road the camera watches the runner from.
    private Transform viewPoint;
    private bool viewPointJustCut;

    [Tooltip("3 Nov (DON): slow push-in along the authored facing while holding a showcase angle, metres per second")]
    public float viewPointDrift = 0.8f;
    private float viewPointFollowOverride = -1f, viewPointDriftTime;

    public void SetViewPoint(Transform point, float followRunner = -1f)
    {
        returningFromShowcase = false; snapBack = false;
        viewPoint = point; viewPointJustCut = true;
        viewPointFollowOverride = followRunner; viewPointDriftTime = 0f;
    }

    /// <summary>Back to following. The normal follow lerp glides the camera from the view point to the runner.</summary>
    public void ClearViewPoint(bool smoothReturn = false)
    {
        if (viewPoint != null)
        {
            if (smoothReturn)
            {
                returnFromPosition = transform.position; returnFromRotation = transform.rotation;
                returnElapsed = 0f; returningFromShowcase = true; snapBack = false; returnFollowInitialized = false;
                focusWeight = 0f;
            }
            else { returningFromShowcase = false; snapBack = true; }
        }
        viewPoint = null;
    }

    // Landmark showcases blend back to the moving run camera.
    private bool snapBack;
    private bool returningFromShowcase;
    private float returnElapsed;
    private Vector3 returnFromPosition;
    private Vector3 returnFollowPosition;
    private bool returnFollowInitialized;
    private Quaternion returnFromRotation;
    public const float ShowcaseReturnSeconds = .9f;
    public bool IsReturningFromShowcase => returningFromShowcase;
    [Tooltip("Most the slow push-in may travel from the authored spot, metres (it used to walk into the walls)")]
    public float viewPointDriftMax = 1.0f;

    // ---------------- JOLT (potholes) ----------------
    private float joltTimeLeft;
    private float joltDuration;
    private float joltDepth;

    /// <summary>A lubak jolt: the view drops a little, bounces back up and settles - vertical only, unlike the
    /// side-to-side knock of a bump.</summary>
    public void AddJolt(float depth, float duration)
    {
        joltDepth = depth;
        joltDuration = Mathf.Max(0.05f, duration);
        joltTimeLeft = joltDuration;
    }

    private float appliedJolt;   // last frame's jolt offset, taken back off before the follow lerp so it can't stack up

    private void RemoveJolt()
    {
        transform.position -= Vector3.up * appliedJolt;
        appliedJolt = 0f;
    }

    private void ApplyJolt()
    {
        if (joltTimeLeft <= 0f) return;
        joltTimeLeft -= Time.deltaTime;
        appliedJolt = LubakCurve(1f - Mathf.Clamp01(joltTimeLeft / joltDuration), joltDepth);
        transform.position += Vector3.up * appliedJolt;
    }

    /// <summary>Drop into the hole, bounce out, settle: a damped down-up-down wobble over t = 0..1.</summary>
    public static float LubakCurve(float t, float depth) => -depth * Mathf.Exp(-3.5f * t) * Mathf.Sin(t * Mathf.PI * 3f);

    // ---------------- SHAKE ----------------
    private float shakeTimeLeft;
    private float shakeDuration;
    private float shakeMagnitude;

    /// <summary>
    /// Knock the camera about briefly - used on a crash. Lives here rather than in its own component
    /// because CameraFollow writes transform.position in LateUpdate; a separate shake component would
    /// have to fight it for ordering, whereas applying the offset at the end of this method can't lose.
    /// </summary>
    public void AddShake(float duration, float magnitude)
    {
        // Don't let a weaker shake cut short a stronger one already running.
        if (shakeTimeLeft > 0f && magnitude < shakeMagnitude) return;

        shakeDuration = duration;
        shakeTimeLeft = duration;
        shakeMagnitude = magnitude;
    }

    private void Start()
    {
        if (player != null) playerController = player.GetComponent<PlayerController>();
    }

    private void LateUpdate()
    {
        if ((GameManager.Instance != null && GameManager.Instance.IsPaused)
            || (LandmarkShowcaseManager.Instance != null && LandmarkShowcaseManager.Instance.ReadingPaused)) return;
        if (player == null) return; // safety check in case Player isn't assigned yet
        RemoveJolt();

        if (viewPoint != null)
        {
            WatchFromViewPoint();
            ApplyShake();
            return;
        }

        Vector3 forward = playerController != null ? playerController.ForwardDirection : Vector3.forward;
        Quaternion pathRotation = Quaternion.LookRotation(forward, Vector3.up);

        // Under a low flyover/footbridge the whole framing shrinks toward the runner - lower and closer,
        // same angles - so the camera passes under and the runner doesn't move on screen.
        float duckTarget = CeilingDuckScale(forward, pathRotation);
        duckScale = Mathf.SmoothDamp(duckScale, duckTarget, ref duckVelocity, duckTarget < duckScale ? duckSmoothTime : duckReturnTime);

        // Target camera position behind the player, along the CURRENT path direction
        Vector3 desiredPosition = player.position + pathRotation * (offset * duckScale);

        // Smoothly move the camera toward that position - this lerp is what sells the corner
        // turn cinematically: the player itself snaps instantly, the camera eases into the swing.
        transform.position = Vector3.Lerp(
            transform.position,
            desiredPosition,
            followSmoothness * Time.deltaTime
        );
        KeepUnderCeiling();

        // Camera looks slightly ahead of the player, not directly at them
        Vector3 lookTarget = player.position + forward * (lookAheadDistance * duckScale);
        lookTarget.y += lookHeight * duckScale;
        // tilt up under the deck: 0 when not ducking, full duckLookUp at the bottom of the duck
        if (duckUnderScale < 1f)
            lookTarget.y += duckLookUp * Mathf.Clamp01(Mathf.InverseLerp(1f, duckUnderScale, duckScale));

        // During a landmark showcase, blend that look point onto the building. Unscaled time so the
        // swing takes the same wall-clock duration whatever the slow motion is doing.
        if (focusTarget != null) lastFocusPosition = focusTarget.position;
        float desiredWeight = focusTarget != null ? 1f : 0f;
        focusWeight = Mathf.MoveTowards(focusWeight, desiredWeight, focusBlendSpeed * Time.unscaledDeltaTime);
        if (focusWeight > 0f)
            lookTarget = Vector3.Lerp(lookTarget, lastFocusPosition, focusWeight);

        Quaternion desiredRotation = Quaternion.LookRotation(lookTarget - transform.position);

        if (snapBack)
        {
            snapBack = false; focusWeight = 0f; focusTarget = null;
            transform.position = desiredPosition;
            lookTarget = player.position + forward * (lookAheadDistance * duckScale);
            lookTarget.y += lookHeight * duckScale;
            desiredRotation = Quaternion.LookRotation(lookTarget - transform.position);
            transform.rotation = desiredRotation;
        }

        // Smoothly rotate the camera toward that look direction
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            desiredRotation,
            lookSmoothness * Time.deltaTime
        );

        if (returningFromShowcase)
        {
            if (!returnFollowInitialized) { returnFollowPosition = desiredPosition; returnFollowInitialized = true; }
            else returnFollowPosition = Vector3.Lerp(returnFollowPosition, desiredPosition, followSmoothness * Time.deltaTime);
            returnElapsed += Time.unscaledDeltaTime;
            // Ease from the exact showcase frame into the moving runner camera.
            float k = Mathf.Clamp01(returnElapsed / ShowcaseReturnSeconds);
            k = k * k * (3f - 2f * k);
            transform.position = Vector3.Lerp(returnFromPosition, returnFollowPosition, k);
            KeepUnderCeiling();
            Vector3 runLook = player.position + forward * (lookAheadDistance * duckScale);
            runLook.y += lookHeight * duckScale;
            if (duckUnderScale < 1f) runLook.y += duckLookUp * Mathf.Clamp01(Mathf.InverseLerp(1f, duckUnderScale, duckScale));
            Vector3 direction = runLook - returnFollowPosition;
            if (direction.sqrMagnitude > .0001f)
                transform.rotation = Quaternion.Slerp(returnFromRotation, Quaternion.LookRotation(direction), k);
            if (returnElapsed >= ShowcaseReturnSeconds) returningFromShowcase = false;
        }

        ApplyJolt();
        ApplyShake();
    }

    /// <summary>
    /// Showcase shot from a fixed spot: the authored framing of the building, turned part of the way toward
    /// the runner so they (and the guard on their heels) are seen going past. Cuts in rather than flying
    /// over, so the camera can't pass through anything on the way. Unscaled time - the showcase is in slow motion.
    /// </summary>
    private void WatchFromViewPoint()
    {
        if (LandmarkShowcaseManager.Instance != null && LandmarkShowcaseManager.Instance.ReadingPaused) return;
        viewPointDriftTime += Time.unscaledDeltaTime;
        float push = viewPoint.name == "Cathedral_SelectedReadingView" || viewPoint.name == "Women_SelectedReadingView" ? 0f : Mathf.Min(viewPointDriftMax, viewPointDrift * viewPointDriftTime);
        transform.position = viewPoint.position + viewPoint.forward * push;
        float follow = viewPointFollowOverride >= 0f ? viewPointFollowOverride : viewPointFollowRunner;
        Vector3 toRunner = (player.position + Vector3.up * 1.2f) - transform.position;
        Vector3 dir = toRunner.sqrMagnitude > 0.01f
            ? Vector3.Slerp(viewPoint.forward, toRunner.normalized, follow)
            : viewPoint.forward;
        Quaternion want = Quaternion.LookRotation(dir, Vector3.up);
        transform.rotation = viewPointJustCut ? want : Quaternion.Slerp(transform.rotation, want, viewPointPanSpeed * Time.unscaledDeltaTime);
        viewPointJustCut = false;
    }

    /// <summary>
    /// How far to shrink the framing (1 = normal) so the camera clears every CameraDuckZone it's under or
    /// about to reach: where it is now, and where it will be over the next duckLookAheadTime of running.
    /// </summary>
    private float CeilingDuckScale(Vector3 forward, Quaternion pathRotation)
    {
        if (!CameraDuckZone.AnyActive || offset.y <= 0.01f) return 1f;

        float speed = playerController != null
            ? playerController.CurrentForwardSpeed * playerController.ActiveSpeedMultiplier : 0f;
        float ahead = speed * duckLookAheadTime;
        Vector3 cameraSpot = player.position + pathRotation * offset;   // where it sits when not ducking

        float lowest = CameraDuckZone.LowestCeilingOver(transform.position);
        for (float a = 0f; a <= ahead + 0.01f; a += 1f)
            lowest = Mathf.Min(lowest, CameraDuckZone.LowestCeilingOver(cameraSpot + forward * a));
        if (float.IsInfinity(lowest)) return 1f;

        float allowedHeight = lowest - ceilingClearance - player.position.y;
        return Mathf.Clamp(Mathf.Min(allowedHeight / offset.y, duckUnderScale), minDuckScale, 1f);
    }

    // Safety net under the eased duck: never let the camera itself sit in a ceiling, e.g. when a corner
    // swing carries it under one the look-ahead along the path didn't see.
    private void KeepUnderCeiling()
    {
        float ceiling = CameraDuckZone.LowestCeilingOver(transform.position);
        if (float.IsInfinity(ceiling)) return;
        Vector3 p = transform.position;
        p.y = Mathf.Min(p.y, ceiling - ceilingClearance);
        transform.position = p;
    }

    /// <summary>
    /// Offsets the camera after it has been positioned, so the shake rides on top of the follow
    /// rather than being smoothed away by it. Unscaled time throughout: a crash sets timeScale to 0,
    /// which would otherwise freeze the shake on its first frame.
    /// </summary>
    private void ApplyShake()
    {
        if (shakeTimeLeft <= 0f) return;

        shakeTimeLeft -= Time.unscaledDeltaTime;
        if (shakeTimeLeft <= 0f) return;

        // Falls off toward the end so it settles instead of stopping dead.
        float strength = shakeMagnitude * (shakeTimeLeft / shakeDuration);
        transform.position += new Vector3(
            (UnityEngine.Random.value - 0.5f) * 2f * strength,
            (UnityEngine.Random.value - 0.5f) * 2f * strength,
            0f);
    }

    public void ResetForNewRun()
    {
        focusTarget = viewPoint = null; focusWeight = 0; viewPointJustCut = false; snapBack = false; returningFromShowcase = false;
        duckScale = 1; duckVelocity = joltTimeLeft = appliedJolt = shakeTimeLeft = 0;
        if (player == null) return;
        playerController = player.GetComponent<PlayerController>();
        var frame = Quaternion.LookRotation(playerController != null ? playerController.ForwardDirection : Vector3.forward, Vector3.up);
        transform.position = player.position + frame * offset;
        var look = player.position + frame * new Vector3(0, lookHeight, lookAheadDistance);
        transform.rotation = Quaternion.LookRotation(look - transform.position, Vector3.up);
    }

}
