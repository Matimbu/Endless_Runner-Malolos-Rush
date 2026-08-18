using UnityEngine;

/// <summary>
/// Drives movement for any vehicle spawned by RoadSpawner. Same script works
/// for both lane types — configure per-prefab in the Inspector:
///   Jeepney (tall, same-direction lane)  -> Behavior: SameDirection, Is Low Vehicle: false
///   Motorcycle (low, either lane)        -> Behavior: matches its lane,  Is Low Vehicle: true
///   Oncoming bus/jeepney (incoming lane) -> Behavior: Incoming
///
/// Collision is NOT handled here — PlayerController already listens for anything
/// tagged "Obstacle" and calls TriggerGameOver(). This prefab just needs the
/// "Obstacle" tag. IsLowVehicle is read by PlayerController to allow sliding under.
/// </summary>
public class VehicleMover : MonoBehaviour
{
    public enum MovementBehavior { SameDirection, Incoming }

    [Header("Movement")]
    [Tooltip("SameDirection: moves same way as player, slower, player catches up to it. " +
             "Incoming: moves toward the player, high closing speed.")]
    [SerializeField] private MovementBehavior behavior = MovementBehavior.SameDirection;
    [SerializeField] private float speed = 4f;

    [Header("Vehicle Type")]
    [Tooltip("Low vehicles (motorcycle, tricycle) can be avoided by sliding under — " +
             "checked by PlayerController.IsAvoidedBySliding(). " +
             "Tall vehicles (jeepney, bus) can only be avoided by lane-switching.")]
    [SerializeField] private bool isLowVehicle = false;

    public bool IsLowVehicle => isLowVehicle;

    [Header("Self-Cleanup Fallback")]
    [Tooltip("Only applies to vehicles NOT spawned by RoadSpawner (e.g. hand-placed " +
             "in the scene for testing). Spawner-managed vehicles are already handled " +
             "by RoadSpawner's pooling and this is skipped for them.")]
    [SerializeField] private float selfDespawnDistanceBehindPlayer = 20f;

    private Transform player;
    private bool isSpawnerManaged;

    // Which way "down the road" is, in world space. Set by RoadSpawner at spawn time so it survives
    // a corner turn. NOT transform.forward: these prefabs bake in corrective rotations (the jeepneys
    // sit at Y 90/270 to face the right way), so their own forward axis is not the travel direction.
    private Vector3 pathForward = Vector3.forward;

    /// <summary>Called by RoadSpawner right after spawning, so the vehicle drives along the road's
    /// current direction rather than assuming world +Z.</summary>
    public void SetPathDirection(Vector3 forward)
    {
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) return;
        pathForward = forward.normalized;
    }

    private void Start()
    {
        // If RoadSpawner spawned this, it already tagged it with PooledObject —
        // in that case, RoadSpawner owns despawn logic and this script backs off.
        isSpawnerManaged = GetComponent<PooledObject>() != null;

        if (!isSpawnerManaged)
        {
            var playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
        }
    }

    private void Update()
    {
        float direction = behavior == MovementBehavior.SameDirection ? 1f : -1f;
        transform.position += pathForward * direction * speed * Time.deltaTime;

        if (!isSpawnerManaged && player != null)
        {
            // "Behind" measured along the road's direction, so this still works after a corner turn.
            if (Vector3.Dot(transform.position - player.position, pathForward) < -selfDespawnDistanceBehindPlayer)
            {
                Destroy(gameObject); // not pooled, so nothing to return — just clean it up
            }
        }
    }

    /// <summary>
    /// Called by RoadSpawner right after spawning, so difficulty scaling can
    /// vary vehicle speed without needing a separate prefab per speed tier.
    /// </summary>
    public void SetSpeed(float newSpeed)
    {
        speed = newSpeed;
    }
}