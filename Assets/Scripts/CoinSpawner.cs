using UnityEngine;

/// <summary>
/// Spawns coins ahead of the player at set distance intervals, using the ObjectPooler
/// (no Instantiate/Destroy at runtime - important for mobile performance).
/// Randomly picks 1 of the 3 lanes each interval - controlled randomness, not chaotic.
///
/// Setup: Attach to an empty "CoinSpawner" GameObject in your GamePlay scene.
/// Requires an ObjectPooler in the scene with a pool tagged "Coin".
/// </summary>
public class CoinSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;

    [Header("Spawn Settings")]
    [Tooltip("Distance between each coin spawn point along the track")]
    [SerializeField] private float spawnInterval = 15f;
    [Tooltip("How far ahead of the player to spawn (should be beyond camera view)")]
    [SerializeField] private float spawnAheadDistance = 40f;
    [Tooltip("Matches PlayerController's Lane Distance value")]
    [SerializeField] private float laneDistance = 1.8f;
    [SerializeField] private float coinHeightOffset = 1f;

    [Tooltip("Chance (0-1) that a coin spawns in a given interval at all - lets some intervals stay empty")]
    [Range(0f, 1f)]
    [SerializeField] private float spawnChance = 0.7f;

    [Header("Collision Avoidance")]
    [Tooltip("Layers considered 'occupied' - coin won't spawn if something on these layers is already there")]
    [SerializeField] private LayerMask obstacleLayerMask;
    [Tooltip("Radius checked around the spawn point before placing a coin")]
    [SerializeField] private float overlapCheckRadius = 1f;

    private float nextSpawnZ;
    private float centerLaneX;

    private void Start()
    {
        if (player != null)
        {
            nextSpawnZ = player.position.z + spawnAheadDistance;

            // Auto-detect the real world-space center line from the player's actual
            // starting X position, instead of assuming world X = 0 is the center.
            // This makes lane math immune to any parent object offsets in the hierarchy.
            centerLaneX = player.position.x;
        }
    }

    private void Update()
    {
        if (player == null) return;

        // Keep spawning ahead as the player advances
        while (player.position.z + spawnAheadDistance > nextSpawnZ)
        {
            TrySpawnCoin(nextSpawnZ);
            nextSpawnZ += spawnInterval;
        }
    }

    private void TrySpawnCoin(float zPosition)
    {
        if (Random.value > spawnChance) return; // controlled randomness - some gaps stay empty

        int lane = Random.Range(0, 3); // 0 = left, 1 = middle, 2 = right
        float xPosition = centerLaneX + ((lane - 1) * laneDistance);

        Vector3 spawnPosition = new Vector3(xPosition, coinHeightOffset, zPosition);

        // Skip this spawn if an obstacle (or anything on the obstacle layer) already occupies this spot
        if (Physics.CheckSphere(spawnPosition, overlapCheckRadius, obstacleLayerMask))
        {
            return;
        }

        if (ObjectPooler.Instance != null)
        {
            ObjectPooler.Instance.SpawnFromPool("Coin", spawnPosition, Quaternion.identity);
        }
    }
}