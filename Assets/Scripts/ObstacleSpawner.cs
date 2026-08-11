using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns obstacles ahead of the player using the ObjectPooler.
/// Difficulty scales with distance traveled: starts by blocking only 1 lane,
/// gradually introduces a chance to block 2 lanes at once as the player survives longer.
/// NEVER blocks all 3 lanes - there is always at least one safe lane to dodge into.
///
/// Setup: Attach to an empty "ObstacleSpawner" GameObject in your GamePlay scene.
/// Requires an ObjectPooler in the scene with pools for each obstacle tag used below.
/// </summary>
public class ObstacleSpawner : MonoBehaviour
{
    [System.Serializable]
    public class ObstacleType
    {
        [Tooltip("Must match a Pool 'tag' set on the ObjectPooler")]
        public string poolTag;
        [Tooltip("Y offset so this obstacle sits correctly on the road (varies per model)")]
        public float heightOffset = 0f;
    }

    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private PlayerController playerController;

    [Header("Obstacle Variety")]
    [Tooltip("List of obstacle types this spawner can pick from - add one entry per obstacle pool")]
    [SerializeField] private List<ObstacleType> obstacleTypes = new List<ObstacleType>();

    [Header("Spawn Settings")]
    [SerializeField] private float spawnInterval = 20f;
    [SerializeField] private float spawnAheadDistance = 45f;
    [Tooltip("Must match PlayerController's Lane Distance value")]
    [SerializeField] private float laneDistance = 1.8f;

    [Header("Difficulty Scaling")]
    [Tooltip("Distance traveled before double-lane blocking starts becoming possible")]
    [SerializeField] private float difficultyRampStartDistance = 300f;
    [Tooltip("Distance at which double-lane blocking reaches its maximum chance")]
    [SerializeField] private float difficultyRampMaxDistance = 1200f;
    [Tooltip("Highest chance (0-1) of blocking 2 lanes at once, reached at max ramp distance")]
    [Range(0f, 1f)]
    [SerializeField] private float maxTwoLaneChance = 0.35f;

    [Header("Collision Avoidance")]
    [Tooltip("Layer(s) to check so obstacles don't spawn on top of coins or each other")]
    [SerializeField] private LayerMask occupiedLayerMask;
    [SerializeField] private float overlapCheckRadius = 1f;

    private float nextSpawnZ;
    private float centerLaneX;

    private void Start()
    {
        if (player != null)
        {
            nextSpawnZ = player.position.z + spawnAheadDistance;
            centerLaneX = player.position.x;
        }
    }

    private void Update()
    {
        if (player == null || playerController == null) return;
        if (playerController.IsGameOver) return;

        while (player.position.z + spawnAheadDistance > nextSpawnZ)
        {
            SpawnObstacleWave(nextSpawnZ);
            nextSpawnZ += spawnInterval;
        }
    }

    private void SpawnObstacleWave(float zPosition)
    {
        if (obstacleTypes.Count == 0) return;

        int lanesToBlock = DecideLanesToBlock();
        List<int> chosenLanes = ChooseRandomLanes(lanesToBlock);

        foreach (int lane in chosenLanes)
        {
            SpawnObstacleAtLane(lane, zPosition);
        }
    }

    private int DecideLanesToBlock()
    {
        float distance = player.position.z;

        // Before the ramp starts, always just 1 lane blocked - keeps early game approachable
        if (distance < difficultyRampStartDistance) return 1;

        float rampProgress = Mathf.InverseLerp(difficultyRampStartDistance, difficultyRampMaxDistance, distance);
        float currentTwoLaneChance = maxTwoLaneChance * rampProgress;

        return (Random.value < currentTwoLaneChance) ? 2 : 1;
    }

    private List<int> ChooseRandomLanes(int count)
    {
        // Lanes: 0 = left, 1 = middle, 2 = right
        List<int> allLanes = new List<int> { 0, 1, 2 };
        List<int> chosen = new List<int>();

        // Never allow blocking all 3 - cap at 2 max regardless of settings, guaranteeing 1 safe lane
        count = Mathf.Clamp(count, 1, 2);

        for (int i = 0; i < count; i++)
        {
            int randomIndex = Random.Range(0, allLanes.Count);
            chosen.Add(allLanes[randomIndex]);
            allLanes.RemoveAt(randomIndex);
        }

        return chosen;
    }

    private void SpawnObstacleAtLane(int lane, float zPosition)
    {
        ObstacleType chosenType = obstacleTypes[Random.Range(0, obstacleTypes.Count)];
        float xPosition = centerLaneX + ((lane - 1) * laneDistance);

        Vector3 spawnPosition = new Vector3(xPosition, chosenType.heightOffset, zPosition);

        if (Physics.CheckSphere(spawnPosition, overlapCheckRadius, occupiedLayerMask))
        {
            return; // something already there (e.g. a coin) - skip this one rather than overlap
        }

        if (ObjectPooler.Instance != null)
        {
            ObjectPooler.Instance.SpawnFromPool(chosenType.poolTag, spawnPosition, Quaternion.identity);
        }
    }
}
