using UnityEngine;

/// <summary>
/// Attach this to any static environment prop (fences, bridge supports, signage, etc.)
/// that coins/obstacles should never spawn inside or too close to.
///
/// This is separate from gameplay "Obstacle" collision - it's purely a spawn-exclusion
/// marker, so environment artists can protect their props without needing to understand
/// or touch the spawner/pooling scripts at all.
///
/// Setup:
/// 1. Add a Collider to the prop (Box Collider usually works well - size it to cover
///    the area that should stay clear).
/// 2. Attach this script - it will auto-configure the collider as a trigger and
///    set the correct layer.
/// 3. Make sure the "NoSpawn" layer exists in Project Settings > Tags and Layers.
/// 4. On CoinSpawner and ObstacleSpawner, add "NoSpawn" to their Layer Mask field
///    alongside "Obstacle" - both spawners already check LayerMask, no code changes needed.
/// </summary>
[RequireComponent(typeof(Collider))]
public class NoSpawnZone : MonoBehaviour
{
    private const string NO_SPAWN_LAYER_NAME = "NoSpawn";

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }

        int layer = LayerMask.NameToLayer(NO_SPAWN_LAYER_NAME);
        if (layer != -1)
        {
            gameObject.layer = layer;
        }
        else
        {
            Debug.LogWarning(
                "NoSpawnZone: A layer called '" + NO_SPAWN_LAYER_NAME + "' doesn't exist yet. " +
                "Go to Edit > Project Settings > Tags and Layers and add it, then set this object's " +
                "layer to NoSpawn manually."
            );
        }
    }
}
