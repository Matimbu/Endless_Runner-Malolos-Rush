using UnityEngine;

/// <summary>
/// Attached automatically by RoadSpawner to every instance it creates.
/// Remembers which prefab this instance came from so it can be returned
/// to the correct pool queue when despawned, instead of being destroyed
/// or lost track of.
/// </summary>
public class PooledObject : MonoBehaviour
{
    public GameObject sourcePrefab;
}
