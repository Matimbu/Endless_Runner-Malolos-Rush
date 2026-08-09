using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Generic Object Pool - reuses GameObjects instead of constantly Instantiate/Destroy,
/// which is expensive on mobile. Works for coins, obstacles, or any repeated prefab.
///
/// Usage from another script:
///   GameObject coin = ObjectPooler.Instance.SpawnFromPool("Coin", position, rotation);
///   ObjectPooler.Instance.ReturnToPool("Coin", coin);
///
/// Setup: Attach to an empty "ObjectPooler" GameObject in your GamePlay scene.
/// Define pools in the Inspector (tag name + prefab + how many to pre-create).
/// </summary>
public class ObjectPooler : MonoBehaviour
{
    public static ObjectPooler Instance { get; private set; }

    [System.Serializable]
    public class Pool
    {
        public string tag;          // identifier used to spawn from this pool, e.g. "Coin", "Barrier"
        public GameObject prefab;
        public int size;            // how many to pre-create at Start
    }

    [SerializeField] private List<Pool> pools = new List<Pool>();

    private Dictionary<string, Queue<GameObject>> poolDictionary;
    private Dictionary<string, GameObject> prefabLookup;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        poolDictionary = new Dictionary<string, Queue<GameObject>>();
        prefabLookup = new Dictionary<string, GameObject>();

        foreach (Pool pool in pools)
        {
            Queue<GameObject> objectQueue = new Queue<GameObject>();

            for (int i = 0; i < pool.size; i++)
            {
                GameObject obj = Instantiate(pool.prefab, transform);
                obj.SetActive(false);
                objectQueue.Enqueue(obj);
            }

            poolDictionary.Add(pool.tag, objectQueue);
            prefabLookup.Add(pool.tag, pool.prefab);
        }
    }

    /// <summary>
    /// Gets an inactive object from the pool (or grows the pool if empty), positions it, and activates it.
    /// </summary>
    public GameObject SpawnFromPool(string tag, Vector3 position, Quaternion rotation)
    {
        if (!poolDictionary.ContainsKey(tag))
        {
            Debug.LogWarning("ObjectPooler: Pool with tag '" + tag + "' doesn't exist.");
            return null;
        }

        Queue<GameObject> objectQueue = poolDictionary[tag];
        GameObject objectToSpawn;

        if (objectQueue.Count > 0)
        {
            objectToSpawn = objectQueue.Dequeue();
        }
        else
        {
            // Pool ran out - grow it dynamically rather than failing to spawn
            objectToSpawn = Instantiate(prefabLookup[tag], transform);
        }

        objectToSpawn.transform.SetPositionAndRotation(position, rotation);
        objectToSpawn.SetActive(true);

        return objectToSpawn;
    }

    /// <summary>
    /// Deactivates an object and returns it to its pool for reuse.
    /// Call this instead of Destroy() when a coin is collected or an obstacle is behind the player.
    /// </summary>
    public void ReturnToPool(string tag, GameObject obj)
    {
        obj.SetActive(false);

        if (poolDictionary.ContainsKey(tag))
        {
            poolDictionary[tag].Enqueue(obj);
        }
    }
}
