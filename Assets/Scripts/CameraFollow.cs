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
    public Vector3 offset = new Vector3(0f, 4.5f, -7f);

    [Header("Smooth Settings")]
    public float followSmoothness = 6f;
    public float lookSmoothness = 8f;

    [Header("Look Ahead")]
    public float lookAheadDistance = 5f;
    public float lookHeight = 1.5f;

    private void LateUpdate()
    {
        if (player == null) return; // safety check in case Player isn't assigned yet

        // Target camera position behind the player
        Vector3 desiredPosition = player.position + offset;

        // Smoothly move the camera toward that position
        transform.position = Vector3.Lerp(
            transform.position,
            desiredPosition,
            followSmoothness * Time.deltaTime
        );

        // Camera looks slightly ahead of the player, not directly at them
        Vector3 lookTarget = player.position + Vector3.forward * lookAheadDistance;
        lookTarget.y += lookHeight;

        Quaternion desiredRotation = Quaternion.LookRotation(lookTarget - transform.position);

        // Smoothly rotate the camera toward that look direction
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            desiredRotation,
            lookSmoothness * Time.deltaTime
        );
    }
}