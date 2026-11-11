using UnityEngine;

/// <summary>
/// Attached automatically by RoadSpawner to every instance it creates.
/// Remembers which prefab this instance came from so it can be returned
/// to the correct pool queue when despawned, instead of being destroyed
/// or lost track of.
/// </summary>
public class PooledObject : MonoBehaviour
{
    bool visibilityPrepared;
    public GameObject sourcePrefab;
    // Runtime bend hook; no work when no renderer adapter is subscribed.
    public static event System.Action<GameObject> VisualActivated;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetVisualEvents() { VisualActivated = null; }
#if UNITY_EDITOR
    // Optional Editor visual preview hook. Fires on creation/reuse before rendering;
    // absent from player builds and harmless when no preview is subscribed.
    public static event System.Action<GameObject> EditorVisualActivated;
#endif
    private void OnEnable()
    {
        if (!visibilityPrepared)
        {
            // Keep the cheapest mesh visible at distance even when Low reduces lodBias.
            // Only pooled gameplay objects: scenery retains its authored culling distances.
            foreach (var group in GetComponentsInChildren<LODGroup>(true))
            {
                var lods = group.GetLODs();
                if (lods.Length == 0) continue;
                lods[lods.Length - 1].screenRelativeTransitionHeight = Mathf.Min(lods[lods.Length - 1].screenRelativeTransitionHeight, .001f);
                group.SetLODs(lods);
            }
            visibilityPrepared = true;
        }
        VisualActivated?.Invoke(gameObject);
#if UNITY_EDITOR
        EditorVisualActivated?.Invoke(gameObject);
#endif
    }
}
