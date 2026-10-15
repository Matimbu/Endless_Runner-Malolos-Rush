using UnityEngine;

/// <summary>
/// Drop this on a box collider placed across the road at a fixed corner in the level (e.g. the
/// Malolos Flyover junction, where the real route turns left into Paseo del Congreso). When the
/// player runs through it, PlayerController snaps its forward direction 90 degrees - a hard,
/// instant turn like Temple Run, not a smooth curve. Camera, RoadSpawner, and GuardController all
/// pick up the new direction automatically since they read PlayerController.ForwardDirection each
/// frame instead of assuming world +Z.
///
/// The snap itself isn't smoothed, so place the trigger somewhere the pop can be masked - behind
/// a flyover, a building corner, or (cheaply, for now) right as TransitionEffectManager's screen
/// flash + smoke puff fires. This can sit on the same GameObject as a ZoneTransitionTrigger when a
/// landmark change and a turn happen at the same real-world corner.
///
/// Setup:
/// 1. Create an empty GameObject, add a Box Collider, size it to span the full road width.
/// 2. Attach this script - it auto-sets the collider to "Is Trigger".
/// 3. Leave the tag as "Untagged". Do NOT tag it "Obstacle".
/// 4. Set Turn Right to match the real-world turn direction at this corner.
/// </summary>
[RequireComponent(typeof(Collider))]
public class PathTurnTrigger : MonoBehaviour
{
    [Header("Turn")]
    [Tooltip("How far to turn, clockwise seen from above: positive = right, negative = left. " +
             "Does not have to be 90 - the real Malolos loop's four corners are roughly -90, -103, " +
             "-95 and -72 degrees (all left turns, summing to -360 so the circuit closes).")]
    [SerializeField] private float turnAngle = -90f;

    [Header("Debug")]
    [SerializeField] private bool logTriggerHits = false;

    private bool hasFired;

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    /// <summary>
    /// The exact point the new leg's centre line starts from: the middle of this volume's leading
    /// edge, i.e. where the road actually bends. The player crosses somewhere inside the volume
    /// depending on speed and frame timing, so their own position can't be used for this - see
    /// PlayerController.TurnAtCorner.
    /// </summary>
    private Vector3 GetCornerPoint()
    {
        if (GetComponent<Collider>() is BoxCollider box)
        {
            Vector3 centre = transform.TransformPoint(box.center);
            float halfDepth = box.size.z * 0.5f * Mathf.Abs(transform.lossyScale.z);
            return centre - transform.forward * halfDepth;
        }
        return transform.position;
    }

    private void OnEnable()
    {
        hasFired = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasFired) return;

        PlayerController playerController = other.GetComponent<PlayerController>();
        if (playerController == null && other.CompareTag("Player"))
            playerController = other.GetComponentInParent<PlayerController>();

        if (playerController == null) return;

        hasFired = true;
        playerController.TurnAtCorner(turnAngle, GetCornerPoint());

        // Reuse the same placeholder flash/smoke as ZoneTransitionTrigger to mask the snap.
        if (TransitionEffectManager.Instance != null)
            TransitionEffectManager.Instance.PlayTransition(transform.position);

        if (logTriggerHits)
            Debug.Log($"[PathTurnTrigger] {name} fired - turned {turnAngle:F0} degrees " +
                      $"({(turnAngle >= 0f ? "right" : "left")}).");
    }

    // Re-arm once the player has left the volume, so this works again on the next lap of the loop.
    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<PlayerController>() != null) hasFired = false;
    }

    // Draws the trigger volume in the Scene view so it's easy to place across the road.
    private void OnDrawGizmos()
    {
        Collider col = GetComponent<Collider>();
        if (col == null) return;

        Gizmos.matrix = transform.localToWorldMatrix;

        if (col is BoxCollider box)
        {
            Gizmos.color = new Color(1f, 0.3f, 0.9f, 0.25f); // magenta, distinct from Zone (blue) and LaneSteer (amber)
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.color = new Color(1f, 0.3f, 0.9f, 0.9f);
            Gizmos.DrawWireCube(box.center, box.size);
        }
    }
}
