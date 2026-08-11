using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Single authority for everything that appears on the road: obstacles, vehicles,
/// coins, and power-ups. Spawns in discrete "rows" ahead of the player, deciding
/// once per lane what occupies that lane in that row. This structurally prevents
/// overlap bugs (e.g. a coin spawning inside a car) because only one item can ever
/// be assigned to a given lane+row slot.
/// </summary>
public class RoadSpawner : MonoBehaviour
{
    public static RoadSpawner Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
    }

    /// <summary>
    /// Call this when something spawned by RoadSpawner is collected/consumed early
    /// (e.g. a power-up picked up by the player) — before it would naturally fall
    /// behind the despawn distance. Safely removes it from tracking and returns it
    /// to the correct pool.
    /// </summary>
    public void CollectObject(GameObject obj)
    {
        activeObjects.Remove(obj); // no-op safely if it wasn't tracked (e.g. hand-placed)
        ReturnToPool(obj);
    }

    public enum LaneType { Incoming, Center, SameDirection, Any }
    public enum SpawnCategory { Obstacle, Vehicle, Coin, PowerUp }

    [System.Serializable]
    public class SpawnableItem
    {
        public GameObject prefab;
        public SpawnCategory category;
        [Tooltip("Any = eligible in all 3 lanes (typical for coins/power-ups). " +
                 "Pick a specific lane to restrict this item to it.")]
        public LaneType allowedLane = LaneType.Any;
        [Range(0f, 1f)] public float weight = 1f;
        public float minDistanceToUnlock = 0f; // difficulty gating
        [Tooltip("Only used for vehicles — base speed before difficulty scaling.")]
        public float baseSpeed = 4f;
        [Tooltip("Vertical offset above ground — e.g. 1 for a floating coin, 0 for a grounded obstacle/vehicle.")]
        public float heightOffset = 0f;
    }

    [Header("References")]
    [SerializeField] private Transform player;

    [Header("Lane X Positions")]
    [SerializeField] private float incomingLaneX = -2.5f;
    [SerializeField] private float centerLaneX = 0f;
    [SerializeField] private float sameDirectionLaneX = 2.5f;

    [Header("Row Spacing")]
    [SerializeField] private float minRowSpacing = 15f;
    [SerializeField] private float maxRowSpacing = 25f;
    [SerializeField] private float spawnAheadDistance = 60f;
    [SerializeField] private float despawnBehindDistance = 15f;

    [Header("Difficulty")]
    [Tooltip("Base chance (0-1) a lane gets a blocking item at distance 0")]
    [SerializeField] private float baseBlockChance = 0.35f;
    [Tooltip("How much block chance increases per 100 units traveled")]
    [SerializeField] private float blockChanceRampPer100Units = 0.05f;
    [SerializeField] private float maxBlockChance = 0.7f;

    [Header("Collectible Chances (only in non-blocked lanes)")]
    [Range(0f, 1f)][SerializeField] private float coinChance = 0.6f;
    [Range(0f, 1f)][SerializeField] private float powerUpChance = 0.08f;

    [Header("Item Pools")]
    [SerializeField] private List<SpawnableItem> centerLaneObstacles;   // potholes, cones, barriers, U-turn hazards
    [SerializeField] private List<SpawnableItem> incomingLaneVehicles;  // oncoming jeepneys/buses
    [SerializeField] private List<SpawnableItem> sameDirectionVehicles; // jeepneys/tricycles ahead
    [SerializeField] private List<SpawnableItem> coinItems;
    [SerializeField] private List<SpawnableItem> powerUpItems;

    private float nextSpawnZ;
    private readonly Dictionary<LaneType, SpawnableItem> lastUsedPerLane = new();
    private readonly Dictionary<GameObject, Queue<GameObject>> pools = new();
    private readonly List<GameObject> activeObjects = new();

    private LaneType[] laneOrder = { LaneType.Incoming, LaneType.Center, LaneType.SameDirection };

    private void Start()
    {
        nextSpawnZ = player.position.z + spawnAheadDistance;
    }

    private void Update()
    {
        // Keep generating rows while we're within the look-ahead window
        while (nextSpawnZ < player.position.z + spawnAheadDistance)
        {
            SpawnRow(nextSpawnZ);
            nextSpawnZ += Random.Range(minRowSpacing, maxRowSpacing);
        }

        DespawnBehindPlayer();
    }

    private void SpawnRow(float z)
    {
        // Shuffle lane evaluation order each row so bias doesn't creep in
        ShuffleLanes();

        var blockedLanes = new Dictionary<LaneType, bool>();
        int blockingCount = 0;
        float distance = player.position.z;
        float blockChance = Mathf.Min(
            baseBlockChance + (distance / 100f) * blockChanceRampPer100Units,
            maxBlockChance
        );

        foreach (var lane in laneOrder)
        {
            // Hard rule: never block all 3 lanes in the same row — always leave a way through
            bool canBlock = blockingCount < laneOrder.Length - 1;
            bool willBlock = canBlock && Random.value < blockChance;

            if (willBlock)
            {
                var pool = GetBlockingPoolForLane(lane);
                var item = PickWeightedItem(pool, lastUsedPerLane.GetValueOrDefault(lane), distance, lane);
                if (item != null)
                {
                    SpawnItem(item, lane, z);
                    lastUsedPerLane[lane] = item;
                    blockedLanes[lane] = true;
                    blockingCount++;
                    continue;
                }
            }

            blockedLanes[lane] = false;
        }

        // Second pass: only lanes that did NOT get a blocker are eligible for collectibles
        foreach (var lane in laneOrder)
        {
            if (blockedLanes[lane]) continue;

            if (Random.value < coinChance)
            {
                var item = PickWeightedItem(coinItems, null, distance, lane);
                if (item != null) SpawnItem(item, lane, z);
            }
            else if (Random.value < powerUpChance)
            {
                var item = PickWeightedItem(powerUpItems, null, distance, lane);
                if (item != null) SpawnItem(item, lane, z);
            }
        }
    }

    private List<SpawnableItem> GetBlockingPoolForLane(LaneType lane)
    {
        return lane switch
        {
            LaneType.Incoming => incomingLaneVehicles,
            LaneType.Center => centerLaneObstacles,
            LaneType.SameDirection => sameDirectionVehicles,
            _ => null
        };
    }

    private SpawnableItem PickWeightedItem(List<SpawnableItem> pool, SpawnableItem exclude, float distance, LaneType lane)
    {
        if (pool == null || pool.Count == 0) return null;

        var eligible = new List<SpawnableItem>();
        foreach (var item in pool)
        {
            if (item.allowedLane != LaneType.Any && item.allowedLane != lane) continue; // lane restriction
            if (item == exclude) continue; // anti-redundancy: don't repeat last item in this lane
            if (item.minDistanceToUnlock > distance) continue; // difficulty gating
            eligible.Add(item);
        }
        if (eligible.Count == 0)
        {
            // Fallback: retry ignoring only the "exclude" rule, but keep the lane
            // restriction — an item that isn't allowed in this lane should never
            // spawn here even as a last resort.
            foreach (var item in pool)
            {
                if (item.allowedLane != LaneType.Any && item.allowedLane != lane) continue;
                if (item.minDistanceToUnlock > distance) continue;
                eligible.Add(item);
            }
        }
        if (eligible.Count == 0) return null; // nothing valid for this lane at all

        float totalWeight = 0f;
        foreach (var item in eligible) totalWeight += item.weight;

        float roll = Random.Range(0f, totalWeight);
        float cumulative = 0f;
        foreach (var item in eligible)
        {
            cumulative += item.weight;
            if (roll <= cumulative) return item;
        }
        return eligible[eligible.Count - 1];
    }

    private float GetLaneX(LaneType lane)
    {
        return lane switch
        {
            LaneType.Incoming => incomingLaneX,
            LaneType.Center => centerLaneX,
            LaneType.SameDirection => sameDirectionLaneX,
            _ => 0f
        };
    }

    [Header("Vehicle Difficulty Scaling")]
    [SerializeField] private float vehicleSpeedRampPer100Units = 0.3f;
    [SerializeField] private float maxVehicleSpeedMultiplier = 1.8f;

    private void SpawnItem(SpawnableItem item, LaneType lane, float z)
    {
        GameObject obj = GetFromPool(item.prefab);
        obj.transform.position = new Vector3(GetLaneX(lane), item.heightOffset, z);
        obj.SetActive(true);
        activeObjects.Add(obj);

        if (showDebugInfo && item.category == SpawnCategory.Vehicle)
        {
            Debug.Log($"[RoadSpawner] Spawned {item.prefab.name} | Lane: {lane} | X: {GetLaneX(lane)} | Z: {z}");
        }

        if (item.category == SpawnCategory.Vehicle && obj.TryGetComponent(out VehicleMover mover))
        {
            float distance = player.position.z;
            float multiplier = Mathf.Min(
                1f + (distance / 100f) * vehicleSpeedRampPer100Units,
                maxVehicleSpeedMultiplier
            );
            mover.SetSpeed(item.baseSpeed * multiplier);
        }
    }

    private GameObject GetFromPool(GameObject prefab)
    {
        if (!pools.ContainsKey(prefab)) pools[prefab] = new Queue<GameObject>();

        var queue = pools[prefab];
        GameObject obj;

        if (queue.Count > 0)
        {
            obj = queue.Dequeue();
        }
        else
        {
            obj = Instantiate(prefab);
            // Tag this instance once, at creation, so we always know which
            // pool it belongs to — no matter how many rows/lanes later it
            // gets despawned from.
            var tag = obj.GetComponent<PooledObject>();
            if (tag == null) tag = obj.AddComponent<PooledObject>();
            tag.sourcePrefab = prefab;
        }

        return obj;
    }

    private void ReturnToPool(GameObject obj)
    {
        var tag = obj.GetComponent<PooledObject>();
        if (tag == null || tag.sourcePrefab == null)
        {
            // Safety net: an object without a tag can't be pooled correctly.
            // Destroy it rather than silently corrupting another pool's queue.
            Debug.LogWarning($"{obj.name} has no PooledObject tag — destroying instead of pooling.");
            Destroy(obj);
            return;
        }

        obj.SetActive(false);
        if (!pools.ContainsKey(tag.sourcePrefab)) pools[tag.sourcePrefab] = new Queue<GameObject>();
        pools[tag.sourcePrefab].Enqueue(obj);
    }

    private void DespawnBehindPlayer()
    {
        float cutoffZ = player.position.z - despawnBehindDistance;
        for (int i = activeObjects.Count - 1; i >= 0; i--)
        {
            var obj = activeObjects[i];
            if (obj.transform.position.z < cutoffZ)
            {
                activeObjects.RemoveAt(i);
                ReturnToPool(obj);
            }
        }
    }

    [Header("Debug")]
    [SerializeField] private bool showDebugInfo = false;

    private void OnGUI()
    {
        if (!showDebugInfo) return;

        int pooledCount = 0;
        foreach (var queue in pools.Values) pooledCount += queue.Count;

        GUI.Label(new Rect(10, 10, 300, 20), $"Active on road: {activeObjects.Count}");
        GUI.Label(new Rect(10, 30, 300, 20), $"Sitting in pool (disabled): {pooledCount}");
    }

    private void ShuffleLanes()
    {
        for (int i = laneOrder.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (laneOrder[i], laneOrder[j]) = (laneOrder[j], laneOrder[i]);
        }
    }
}