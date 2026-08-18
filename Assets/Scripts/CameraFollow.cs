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

    private void Start()
    {
        if (player != null) playerController = player.GetComponent<PlayerController>();
    }

    private void LateUpdate()
    {
        if (player == null) return; // safety check in case Player isn't assigned yet

        Vector3 forward = playerController != null ? playerController.ForwardDirection : Vector3.forward;
        Quaternion pathRotation = Quaternion.LookRotation(forward, Vector3.up);

        // Target camera position behind the player, along the CURRENT path direction
        Vector3 desiredPosition = player.position + pathRotation * offset;

        // Smoothly move the camera toward that position - this lerp is what sells the corner
        // turn cinematically: the player itself snaps instantly, the camera eases into the swing.
        transform.position = Vector3.Lerp(
            transform.position,
            desiredPosition,
            followSmoothness * Time.deltaTime
        );

        // Camera looks slightly ahead of the player, not directly at them
        Vector3 lookTarget = player.position + forward * lookAheadDistance;
        lookTarget.y += lookHeight;

        // During a landmark showcase, blend that look point onto the building. Unscaled time so the
        // swing takes the same wall-clock duration whatever the slow motion is doing.
        if (focusTarget != null) lastFocusPosition = focusTarget.position;
        float desiredWeight = focusTarget != null ? 1f : 0f;
        focusWeight = Mathf.MoveTowards(focusWeight, desiredWeight, focusBlendSpeed * Time.unscaledDeltaTime);
        if (focusWeight > 0f)
            lookTarget = Vector3.Lerp(lookTarget, lastFocusPosition, focusWeight);

        Quaternion desiredRotation = Quaternion.LookRotation(lookTarget - transform.position);

        // Smoothly rotate the camera toward that look direction
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            desiredRotation,
            lookSmoothness * Time.deltaTime
        );
    }
}