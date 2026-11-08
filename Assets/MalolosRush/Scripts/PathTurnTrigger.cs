using UnityEngine;

/// <summary>
/// Drop this on a box collider placed across the road at a fixed corner in the level (e.g. the
/// Malolos Flyover junction, where the real route turns left into Paseo del Congreso). The box's
/// near face marks the corner (where the centre lines meet). Arm Distance before it, the player is
/// armed, and each lane then snaps its forward direction at its own turn point - inner lane early,
/// outer lane late - a hard, instant turn like Temple Run, not a smooth curve. See
/// PlayerController.ArmCorner. Camera, RoadSpawner, and GuardController all pick up the new
/// direction automatically since they read PlayerController.ForwardDirection each frame instead of
/// assuming world +Z.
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

    [Tooltip("How far before the corner (the box's near face) the player is armed, in metres. The inner " +
             "lane turns before the corner - about 3.8 m on a 103 degree turn - so this must cover that " +
             "plus a frame of travel at top speed.")]
    [SerializeField, Min(0f)] private float armDistance = 8f;

    [Header("Debug")]
    [SerializeField] private bool logTriggerHits = false;

    private bool hasFired;
    private PlayerController player;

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

    private static readonly System.Collections.Generic.List<PathTurnTrigger> instances = new();

    private void OnEnable()
    {
        hasFired = false;
        instances.Add(this);
    }

    private void OnDisable() => instances.Remove(this);

    /// <summary>
    /// Distance, along the player's current leg (same scale as PlayerController.SegmentDistance), to the nearest
    /// corner still ahead on this road. RoadSpawner stops building coins and obstacles short of it, because
    /// anything placed past it on the old straight line would sit off the bent road until the turn happens.
    /// Returns float.MaxValue when no corner is ahead.
    /// </summary>
    /// <summary>How far past a corner point the runner can still be before turning (outer lane on a sharp corner, plus margin).</summary>
    private const float PassedNotTurnedTolerance = 10f;

    public static float NextCornerSegmentDistance(PlayerController pc)
    {
        float best = float.MaxValue;
        foreach (var t in instances)
        {
            if (t == null || !t.isActiveAndEnabled || !t.IsHeadingThisWay(pc)) continue;
            Vector3 corner = t.GetCornerPoint();
            Vector3 right = Vector3.Cross(Vector3.up, t.ApproachDirection());
            float halfWidth = t.GetComponent<Collider>() is BoxCollider box ? box.size.x * 0.5f * Mathf.Abs(t.transform.lossyScale.x) : 15f;
            Vector3 rel = corner - pc.transform.position; rel.y = 0f;
            if (Mathf.Abs(Vector3.Dot(rel, right)) > halfWidth + 1f) continue;   // a different road
            float along = Vector3.Dot(corner - pc.SegmentOrigin, pc.ForwardDirection);
            // 8 Nov: the outer lane turns a few metres PAST the corner point (PlayerController.LaneTurnPoint). A corner just passed
            // but not yet turned at still counts, or the spawner sees no corner for those frames and plans ~120 m of rows down
            // the old straight, which are all thrown away at the turn (6 rows at South Street in one pass).
            if (along > pc.SegmentDistance - PassedNotTurnedTolerance && along < best) best = along;
        }
        return best;
    }

    // Arms the player once they're running toward this corner within armDistance of it. Polled, not a
    // trigger event: the inner lane has to turn before it would ever touch the box.
    private void Update()
    {
        if (player == null)
        {
            player = FindFirstObjectByType<PlayerController>();
            if (player == null) return;
        }

        // Re-arm once the player is off this approach (turned, or reset to the start), so this works
        // again on the next lap of the loop.
        if (!IsApproaching(player)) { hasFired = false; return; }
        if (!hasFired) Arm(player);
    }

    // Fallback if the player lands inside the box without passing through the arming window
    // (e.g. a debug teleport). Arming late just means the turn happens straight away.
    private void OnTriggerEnter(Collider other)
    {
        if (hasFired) return;

        PlayerController playerController = other.GetComponent<PlayerController>();
        if (playerController == null && other.CompareTag("Player"))
            playerController = other.GetComponentInParent<PlayerController>();

        if (playerController == null || !IsHeadingThisWay(playerController)) return;
        Arm(playerController);
    }

    private void Arm(PlayerController playerController)
    {
        hasFired = true;
        playerController.ArmCorner(turnAngle, GetCornerPoint(), () => OnTurned(playerController));
    }

    private void OnTurned(PlayerController playerController)
    {
        // A zone change at this same corner happens with the turn (see ZoneTransitionTrigger.OnTriggerEnter).
        if (TryGetComponent(out ZoneTransitionTrigger zone))
            zone.Fire(playerController);

        // Reuse the same placeholder flash/smoke as ZoneTransitionTrigger to mask the snap.
        if (TransitionEffectManager.Instance != null)
            TransitionEffectManager.Instance.PlayTransition(transform.position);

        if (logTriggerHits)
            Debug.Log($"[PathTurnTrigger] {name} fired - turned {turnAngle:F0} degrees " +
                      $"({(turnAngle >= 0f ? "right" : "left")}).");
    }

    private Vector3 ApproachDirection()
    {
        Vector3 fwd = transform.forward;
        fwd.y = 0f;
        return fwd.normalized;
    }

    // Running along this corner's incoming road (the box faces the way the player arrives).
    private bool IsHeadingThisWay(PlayerController pc) =>
        Vector3.Dot(pc.ForwardDirection, ApproachDirection()) > 0.7f;

    // Heading this way, on this road, between armDistance before the corner and the far side of the box.
    private bool IsApproaching(PlayerController pc)
    {
        if (!IsHeadingThisWay(pc)) return false;

        Vector3 fwd = ApproachDirection();
        Vector3 rel = pc.transform.position - GetCornerPoint();
        rel.y = 0f;
        float along = Vector3.Dot(rel, fwd);

        float depth = 0f, halfWidth = 15f;
        if (GetComponent<Collider>() is BoxCollider box)
        {
            depth = box.size.z * Mathf.Abs(transform.lossyScale.z);
            halfWidth = box.size.x * 0.5f * Mathf.Abs(transform.lossyScale.x);
        }
        if (along < -armDistance || along > depth) return false;

        Vector3 right = Vector3.Cross(Vector3.up, fwd);
        return Mathf.Abs(Vector3.Dot(rel, right)) <= halfWidth + 1f;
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
