using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Defines a sequence of track tile spawn points for the endless runner.
/// Attach this to an empty "TrackManager" GameObject and assign your
/// track tile prefabs (straight paths, turns, obstacle sections, etc.).
///
/// This is a starting point — expand SpawnNextTile() to pull from your
/// obstacle/tile pool once that system exists.
/// </summary>
public class RoutePath : MonoBehaviour
{
    [Header("Track Tiles")]
    [Tooltip("Prefabs for track segments (straight road, obstacle sections, etc.)")]
    [SerializeField] private List<GameObject> tilePrefabs = new List<GameObject>();

    [Header("Spawn Settings")]
    [Tooltip("Length of each tile along the Z axis")]
    [SerializeField] private float tileLength = 20f;

    [Tooltip("How many tiles to keep active ahead of the player at once")]
    [SerializeField] private int tilesOnScreen = 5;

    [Header("Player Reference")]
    [SerializeField] private Transform player;

    private readonly Queue<GameObject> activeTiles = new Queue<GameObject>();
    private float nextSpawnZ = 0f;

    private void Start()
    {
        if (tilePrefabs.Count == 0)
        {
            Debug.LogWarning("RoutePath: No tile prefabs assigned. Track will not spawn.");
            return;
        }

        // Fill the initial set of tiles ahead of the player
        for (int i = 0; i < tilesOnScreen; i++)
        {
            SpawnNextTile();
        }
    }

    private void Update()
    {
        if (player == null || tilePrefabs.Count == 0) return;

        // When the player gets close to the end of the spawned track, add another tile
        if (player.position.z > nextSpawnZ - (tilesOnScreen * tileLength))
        {
            SpawnNextTile();
            RemoveOldestTileIfNeeded();
        }
    }

    private void SpawnNextTile()
    {
        int randomIndex = Random.Range(0, tilePrefabs.Count);
        GameObject tilePrefab = tilePrefabs[randomIndex];

        GameObject newTile = Instantiate(
            tilePrefab,
            new Vector3(0f, 0f, nextSpawnZ),
            Quaternion.identity,
            transform
        );

        activeTiles.Enqueue(newTile);
        nextSpawnZ += tileLength;
    }

    private void RemoveOldestTileIfNeeded()
    {
        // Keep only a fixed number of tiles alive behind/ahead of the player
        if (activeTiles.Count > tilesOnScreen + 1)
        {
            GameObject oldTile = activeTiles.Dequeue();
            Destroy(oldTile);
        }
    }
}