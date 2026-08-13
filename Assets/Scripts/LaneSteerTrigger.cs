using UnityEngine;

/// <summary>
/// Automatically steers the player into a chosen lane when they run through this trigger,
/// and briefly locks lane input so they can't swipe back out of it.
///
/// Built for scripted landmark transitions: place one of these on the approach to a
/// landmark (e.g. just before the Malolos Flyover) set to Left, so the player is carried
/// into the left lane, then place a ZoneTransitionTrigger further along in that same lane
/// to actually switch zones.
///
/// The player never turns - they keep running down +Z. This only changes which lane
/// (X position) they're in, using the same smooth glide as a normal lane change.
///
/// Setup:
/// 1. Empty GameObject + Box Collider, sized to span the full road width.
/// 2. Attach this script - it auto-sets the collider to "Is Trigger".
/// 3. Leave the tag as "Untagged". Do NOT tag it "Obstacle" - that would kill the player.
/// 4. Place it far enough before the transition that the glide finishes in time. At the
///    default laneChangeSpeed the move takes roughly half a second.
/// </summary>
[RequireComponent(typeof(Collider))]
public class LaneSteerTrigger : MonoBehaviour
{
    /// <summary>Matches PlayerController's lane indices: 0 = left, 1 = middle, 2 = right.</summary>
    public enum TargetLane { Left = 0, Center = 1, Right = 2 }

    [Header("Steering")]
    [Tooltip("Which lane to carry the player into.")]
    [SerializeField] private TargetLane targetLane = TargetLane.Left;

    [Tooltip("Seconds to ignore player lane input after steering, so they can't immediately " +
             "swipe back out of the scripted move. Keep it just long enough to cover the " +
             "glide plus the run into the zone trigger. 0 = player regains control instantly.")]
    [SerializeField] private float laneLockDuration = 1.5f;

    [Header("Debug")]
    [SerializeField] private bool logTriggerHits = false;

    private bool hasFired;

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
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
        playerController.ForceLane((int)targetLane, laneLockDuration);

        if (logTriggerHits)
            Debug.Log($"[LaneSteerTrigger] {name} steered player to {targetLane} lane " +
                      $"(locked {laneLockDuration}s).");
    }

    private void OnDrawGizmos()
    {
        Collider col = GetComponent<Collider>();
        if (col is not BoxCollider box) return;

        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.25f); // amber, distinct from ZoneTransitionTrigger's blue
        Gizmos.DrawCube(box.center, box.size);
        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f);
        Gizmos.DrawWireCube(box.center, box.size);
    }
}
