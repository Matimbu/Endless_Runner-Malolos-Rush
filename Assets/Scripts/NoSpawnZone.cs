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

    // Draws the exclusion volume in the Scene view, same as the trigger scripts do, so it's easy to
    // see which stretch of road is being kept clear for hand-placed props. Red to read as "keep out",
    // distinct from ZoneTransitionTrigger (blue), LaneSteerTrigger (amber) and PathTurnTrigger (magenta).
    private void OnDrawGizmos()
    {
        Collider col = GetComponent<Collider>();
        if (col == null) return;

        Gizmos.matrix = transform.localToWorldMatrix;

        if (col is BoxCollider box)
        {
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.18f);
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.color = new Color(1f, 0.25f, 0.25f, 0.9f);
            Gizmos.DrawWireCube(box.center, box.size);
        }
        else if (col is SphereCollider sphere)
        {
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.18f);
            Gizmos.DrawSphere(sphere.center, sphere.radius);
            Gizmos.color = new Color(1f, 0.25f, 0.25f, 0.9f);
            Gizmos.DrawWireSphere(sphere.center, sphere.radius);
        }
        else
        {
            // Any other collider shape - fall back to its world bounds so it's still visible.
            Gizmos.matrix = Matrix4x4.identity;
            Gizmos.color = new Color(1f, 0.25f, 0.25f, 0.9f);
            Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
        }
    }

    // Label it in the Scene view only when selected, so the viewport doesn't get noisy.
    private void OnDrawGizmosSelected()
    {
        Collider col = GetComponent<Collider>();
        if (col == null) return;

        Gizmos.matrix = Matrix4x4.identity;
        Gizmos.color = new Color(1f, 0.5f, 0.2f, 1f);
        Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
    }
}
