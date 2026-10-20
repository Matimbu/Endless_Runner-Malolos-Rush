using UnityEngine;

/// <summary>
/// Drop this on a box collider placed across the road at a landmark transition point
/// (e.g. under the Malolos Flyover). When the player runs through it, the game switches
/// to the target landmark zone.
///
/// The player keeps running straight down +Z the whole time - the "turn" is the road ART
/// bending, and the underpass/overhead cover is what visually hides the environment swap.
/// Nothing here moves or rotates the player.
///
/// Setup:
/// 1. Create an empty GameObject, add a Box Collider, size it to span the full road width.
/// 2. Attach this script - it auto-sets the collider to "Is Trigger".
/// 3. Leave the tag as "Untagged". Do NOT tag it "Obstacle" - PlayerController triggers
///    an instant game over on anything tagged "Obstacle".
/// 4. Set Target Zone Index to the zone this transition leads INTO (0-based, matching the
///    Zones list order on LandmarkZoneManager). Or tick Advance To Next Zone instead.
/// </summary>
[RequireComponent(typeof(Collider))]
public class ZoneTransitionTrigger : MonoBehaviour
{
    /// <summary>Mirrors PlayerController's lane indices: 0 = left, 1 = middle, 2 = right.</summary>
    public enum LaneRequirement { Any = -1, Left = 0, Center = 1, Right = 2 }

    [Header("Target Zone")]
    [Tooltip("Which zone this transition leads INTO - 0-based index into LandmarkZoneManager's Zones list.")]
    [SerializeField] private int targetZoneIndex = 1;
    [Tooltip("Ignore Target Zone Index and just move to the next zone in order.")]
    [SerializeField] private bool advanceToNextZone = false;
    [Tooltip("This trigger is where a lap of the loop begins: zones restart from the first one, and the distance " +
             "fallback measures from here again.")]
    [SerializeField] private bool startsNewLap = false;

    [Header("Lane Requirement")]
    [Tooltip("Which lane the player must be in for this transition to fire. " +
             "Any = fires from any lane (recommended until the transition feels right - " +
             "a lane gate means the player can silently miss the zone change).")]
    [SerializeField] private LaneRequirement requiredLane = LaneRequirement.Any;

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

        // On a corner, PathTurnTrigger calls Fire at the moment of the turn instead: the inner lane
        // turns before it reaches the box, so it would never enter it.
        if (GetComponent<PathTurnTrigger>() != null) return;

        PlayerController playerController = other.GetComponent<PlayerController>();
        bool isPlayer = other.CompareTag("Player") || playerController != null;
        if (!isPlayer) return;

        Fire(playerController);
    }

    public void Fire(PlayerController playerController)
    {
        // Lane gate: if set, the player has to be in that lane to take this transition.
        if (requiredLane != LaneRequirement.Any)
        {
            if (playerController == null)
            {
                Debug.LogWarning($"[ZoneTransitionTrigger] {name} has a lane requirement but no " +
                                 "PlayerController was found on the player collider - firing anyway.");
            }
            else if (playerController.CurrentLaneIndex != (int)requiredLane)
            {
                if (logTriggerHits)
                    Debug.Log($"[ZoneTransitionTrigger] {name} skipped - player was in lane " +
                              $"{playerController.CurrentLaneIndex}, needed {(int)requiredLane} ({requiredLane}).");
                return; // wrong lane, transition just doesn't happen
            }
        }

        if (LandmarkZoneManager.Instance == null)
        {
            Debug.LogWarning($"[ZoneTransitionTrigger] {name} fired but no LandmarkZoneManager " +
                             "exists in the scene - zone will not change.");
            return;
        }

        hasFired = true;

        if (startsNewLap)
            LandmarkZoneManager.Instance.StartNewLap();
        else if (advanceToNextZone)
            LandmarkZoneManager.Instance.AdvanceToNextZone();
        else
            LandmarkZoneManager.Instance.EnterZone(targetZoneIndex);

        // Placeholder transition effect (screen flash + smoke puff) to mask the environment
        // swap - see TransitionEffectManager for details.
        if (TransitionEffectManager.Instance != null)
            TransitionEffectManager.Instance.PlayTransition(transform.position);

        if (logTriggerHits)
            Debug.Log($"[ZoneTransitionTrigger] {name} fired -> now in zone: " +
                      LandmarkZoneManager.Instance.CurrentZoneName);
    }

    // Draws the trigger volume in the Scene view so it's easy to place across the road.
    // Re-arm once the player has left the volume, so this works again on the next lap of the loop.
    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<PlayerController>() != null) hasFired = false;
    }

    private void OnDrawGizmos()
    {
        Collider col = GetComponent<Collider>();
        if (col == null) return;

        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.25f);
        Gizmos.matrix = transform.localToWorldMatrix;

        if (col is BoxCollider box)
        {
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.9f);
            Gizmos.DrawWireCube(box.center, box.size);
        }
    }
}
