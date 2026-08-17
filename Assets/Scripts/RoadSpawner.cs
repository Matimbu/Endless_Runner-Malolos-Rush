using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Single authority for everything that appears on the road: obstacles, vehicles,
/// coins, and power-ups. Spawns in discrete "rows" ahead of the player.
///
/// Content is decided through authored patterns rather than independent per-lane
/// RNG: coins spawn in readable multi-row shapes (zigzag, lines, etc.), obstacles/
/// vehicles spawn as curated lane-blocking combos, and a portion of rows are left
/// deliberately clear for breathing room. This still preserves the rule that only
/// one item can ever occupy a given lane+row slot (no overlap bugs).
/// </summary>
public class RoadSpawner : MonoBehaviour
{
    public static RoadSpawner Instance { get; private set; }

    private void Awake()
    {
        Instance = this;

        // Merge the category-specific pools into one list for lane-fill resolution.
        // Each SpawnableItem's own allowedLane still restricts where it can land -
        // this just lets patterns describe "which lane is blocked" generically
        // instead of hard-wiring lane -> pool.
        allBlockingItems = new List<SpawnableItem>();
        allBlockingItems.AddRange(centerLaneObstacles);
        allBlockingItems.AddRange(incomingLaneVehicles);
        allBlockingItems.AddRange(sameDirectionVehicles);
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
    public enum CoinPatternType { Straight, Zigzag, CenterLine, LeftLine, RightLine, TwoLane }

    private static readonly LaneType[] AllLanes = { LaneType.Incoming, LaneType.Center, LaneType.SameDirection };
    private static readonly LaneType[] ZigzagSequence = { LaneType.Incoming, LaneType.Center, LaneType.SameDirection, LaneType.Center };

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

    [System.Serializable]
    public class PatternWeight
    {
        public CoinPatternType type;
        [Range(0f, 5f)] public float weight = 1f;
    }

    [System.Serializable]
    public class ObstaclePattern
    {
        public string name;
        [Tooltip("Which lane(s) this pattern blocks - 1 or 2 lanes, never all 3 (always leave a way through).")]
        public LaneType[] blockedLanes;
        [Range(0f, 5f)] public float weight = 1f;
        public float minDistanceToUnlock = 0f;
        [Tooltip("2-lane combos - triggers forced breathing-room rows afterward.")]
        public bool isHard;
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

    [Header("Row Type Chances")]
    [Tooltip("Chance a row gets an obstacle/vehicle pattern, at distance 0")]
    [SerializeField] private float baseObstacleRowChance = 0.18f;
    [Tooltip("How much that chance ramps up per 100 units traveled")]
    [SerializeField] private float obstacleRowChanceRampPer100Units = 0.03f;
    [SerializeField] private float maxObstacleRowChance = 0.28f;
    [Tooltip("Chance a row is deliberately left empty for breathing room")]
    [Range(0f, 1f)][SerializeField] private float clearRowChance = 0.12f;
    [Tooltip("Rows forced clear immediately after a 2-lane (hard) obstacle pattern")]
    [SerializeField] private int breathingRoomRowsAfterHardPattern = 1;

    [Header("Coin Patterns")]
    [Tooltip("Chance an idle row (no pattern currently active) starts a new coin pattern, at distance 0")]
    [Range(0f, 1f)][SerializeField] private float coinPatternStartChance = 0.55f;
    [Tooltip("How much that chance ramps up per 100 units traveled")]
    [SerializeField] private float coinPatternChanceRampPer100Units = 0.008f;
    [Range(0f, 1f)][SerializeField] private float maxCoinPatternStartChance = 0.75f;
    [SerializeField] private int coinPatternMinRows = 4;
    [SerializeField] private int coinPatternMaxRows = 8;
    [SerializeField]
    private List<PatternWeight> coinPatternWeights = new List<PatternWeight>
    {
        new PatternWeight { type = CoinPatternType.Zigzag, weight = 3f },
        new PatternWeight { type = CoinPatternType.Straight, weight = 2f },
        new PatternWeight { type = CoinPatternType.CenterLine, weight = 2f },
        new PatternWeight { type = CoinPatternType.LeftLine, weight = 1f },
        new PatternWeight { type = CoinPatternType.RightLine, weight = 1f },
        new PatternWeight { type = CoinPatternType.TwoLane, weight = 1f },
    };

    [Header("Obstacle Patterns")]
    [SerializeField]
    private List<ObstaclePattern> obstaclePatterns = new List<ObstaclePattern>
    {
        new ObstaclePattern { name = "Center Only", blockedLanes = new[] { LaneType.Center }, weight = 3f, minDistanceToUnlock = 0f, isHard = false },
        new ObstaclePattern { name = "Incoming Only", blockedLanes = new[] { LaneType.Incoming }, weight = 3f, minDistanceToUnlock = 0f, isHard = false },
        new ObstaclePattern { name = "SameDirection Only", blockedLanes = new[] { LaneType.SameDirection }, weight = 3f, minDistanceToUnlock = 0f, isHard = false },
        new ObstaclePattern { name = "Center + Incoming", blockedLanes = new[] { LaneType.Center, LaneType.Incoming }, weight = 2f, minDistanceToUnlock = 150f, isHard = true },
        new ObstaclePattern { name = "Center + SameDirection", blockedLanes = new[] { LaneType.Center, LaneType.SameDirection }, weight = 2f, minDistanceToUnlock = 150f, isHard = true },
        new ObstaclePattern { name = "Incoming + SameDirection", blockedLanes = new[] { LaneType.Incoming, LaneType.SameDirection }, weight = 1f, minDistanceToUnlock = 250f, isHard = true },
    };

    [Header("Power-Ups")]
    [Tooltip("Minimum world-Z distance between power-up spawns")]
    [SerializeField] private float minPowerUpSpacing = 80f;
    [Tooltip("Chance to spawn a power-up once spacing allows, at distance 0")]
    [Range(0f, 1f)][SerializeField] private float powerUpChance = 0.05f;
    [Tooltip("How much that chance ramps up per 100 units traveled")]
    [SerializeField] private float powerUpChanceRampPer100Units = 0.004f;
    [Range(0f, 1f)][SerializeField] private float maxPowerUpChance = 0.15f;

    [Header("Item Pools")]
    [SerializeField] private List<SpawnableItem> centerLaneObstacles;   // potholes, cones, barriers, U-turn hazards
    [SerializeField] private List<SpawnableItem> incomingLaneVehicles;  // oncoming jeepneys/buses
    [SerializeField] private List<SpawnableItem> sameDirectionVehicles; // jeepneys/tricycles ahead
    [SerializeField] private List<SpawnableItem> coinItems;
    [SerializeField] private List<SpawnableItem> powerUpItems;

    [Header("Vehicle Difficulty Scaling")]
    [SerializeField] private float vehicleSpeedRampPer100Units = 0.3f;
    [SerializeField] private float maxVehicleSpeedMultiplier = 1.8f;

    [Header("Debug")]
    [SerializeField] private bool showDebugInfo = false;

    private float nextSpawnZ;
    private readonly Dictionary<LaneType, SpawnableItem> lastUsedPerLane = new();
    private readonly Dictionary<GameObject, Queue<GameObject>> pools = new();
    private readonly List<GameObject> activeObjects = new();
    private List<SpawnableItem> allBlockingItems;

    private float lastPowerUpZ;
    private int breathingRoomRowsRemaining;

    private CoinPatternType? activeCoinPattern;
    private int coinPatternRowIndex;
    private int coinPatternRowsRemaining;
    private LaneType straightPatternLane;

    // Debug row-type tally, shown live via OnGUI when showDebugInfo is on
    private int debugRowsGenerated;
    private int debugClearRows;
    private int debugObstacleRows;
    private int debugCoinRows;
    private int debugPowerUpRows;

    private void Start()
    {
        nextSpawnZ = player.position.z + spawnAheadDistance;
        lastPowerUpZ = -9999f;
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
        debugRowsGenerated++;
        float distance = player.position.z;

        // 1. Forced clear row - breathing-room cooldown after a hard pattern, or a random roll.
        bool forceClear = breathingRoomRowsRemaining > 0;
        if (forceClear) breathingRoomRowsRemaining--;

        if (forceClear || Random.value < clearRowChance)
        {
            debugClearRows++;
            return;
        }

        var occupiedLanes = new HashSet<LaneType>();

        // 2. Obstacle/vehicle pattern
        float obstacleChance = Mathf.Min(
            baseObstacleRowChance + (distance / 100f) * obstacleRowChanceRampPer100Units,
            maxObstacleRowChance
        );

        if (Random.value < obstacleChance)
        {
            ObstaclePattern pattern = PickObstaclePattern(distance);
            if (pattern != null)
            {
                bool spawnedAny = false;
                foreach (LaneType lane in pattern.blockedLanes)
                {
                    var item = PickWeightedItem(allBlockingItems, lastUsedPerLane.GetValueOrDefault(lane), distance, lane);
                    if (item == null) continue;

                    SpawnItem(item, lane, z);
                    lastUsedPerLane[lane] = item;
                    occupiedLanes.Add(lane);
                    spawnedAny = true;
                }

                if (spawnedAny)
                {
                    debugObstacleRows++;
                    if (pattern.isHard) breathingRoomRowsRemaining = breathingRoomRowsAfterHardPattern;
                }
            }
        }

        // 3. Coin pattern
        float coinChance = Mathf.Min(
            coinPatternStartChance + (distance / 100f) * coinPatternChanceRampPer100Units,
            maxCoinPatternStartChance
        );

        if (activeCoinPattern == null && Random.value < coinChance)
        {
            StartNewCoinPattern();
        }

        if (activeCoinPattern != null)
        {
            bool spawnedCoin = false;
            foreach (LaneType lane in GetCoinPatternLanes(activeCoinPattern.Value, coinPatternRowIndex))
            {
                if (occupiedLanes.Contains(lane)) continue;

                var item = PickWeightedItem(coinItems, null, distance, lane);
                if (item == null) continue;

                SpawnItem(item, lane, z);
                occupiedLanes.Add(lane);
                spawnedCoin = true;
            }

            if (spawnedCoin) debugCoinRows++;

            coinPatternRowIndex++;
            coinPatternRowsRemaining--;
            if (coinPatternRowsRemaining <= 0) activeCoinPattern = null;
        }

        // 4. Power-up - spacing gated, only in a lane nothing else has claimed this row.
        float currentPowerUpChance = Mathf.Min(
            powerUpChance + (distance / 100f) * powerUpChanceRampPer100Units,
            maxPowerUpChance
        );

        if (z - lastPowerUpZ >= minPowerUpSpacing && Random.value < currentPowerUpChance)
        {
            var openLanes = new List<LaneType>();
            foreach (LaneType lane in AllLanes)
            {
                if (!occupiedLanes.Contains(lane)) openLanes.Add(lane);
            }

            if (openLanes.Count > 0)
            {
                LaneType lane = openLanes[Random.Range(0, openLanes.Count)];
                var item = PickWeightedItem(powerUpItems, null, distance, lane);
                if (item != null)
                {
                    SpawnItem(item, lane, z);
                    lastPowerUpZ = z;
                    debugPowerUpRows++;
                }
            }
        }
    }

    private void StartNewCoinPattern()
    {
        activeCoinPattern = PickWeightedCoinPatternType();
        coinPatternRowIndex = 0;
        coinPatternRowsRemaining = Random.Range(coinPatternMinRows, coinPatternMaxRows + 1);

        if (activeCoinPattern == CoinPatternType.Straight)
        {
            straightPatternLane = AllLanes[Random.Range(0, AllLanes.Length)];
        }
    }

    private CoinPatternType PickWeightedCoinPatternType()
    {
        float totalWeight = 0f;
        foreach (var pw in coinPatternWeights) totalWeight += pw.weight;

        float roll = Random.Range(0f, totalWeight);
        float cumulative = 0f;
        foreach (var pw in coinPatternWeights)
        {
            cumulative += pw.weight;
            if (roll <= cumulative) return pw.type;
        }
        return CoinPatternType.Zigzag;
    }

    private IEnumerable<LaneType> GetCoinPatternLanes(CoinPatternType type, int rowIndex)
    {
        switch (type)
        {
            case CoinPatternType.Straight:
                yield return straightPatternLane;
                break;
            case CoinPatternType.Zigzag:
                yield return ZigzagSequence[rowIndex % ZigzagSequence.Length];
                break;
            case CoinPatternType.CenterLine:
                yield return LaneType.Center;
                break;
            case CoinPatternType.LeftLine:
                yield return LaneType.Incoming;
                break;
            case CoinPatternType.RightLine:
                yield return LaneType.SameDirection;
                break;
            case CoinPatternType.TwoLane:
                yield return LaneType.Incoming;
                yield return LaneType.SameDirection;
                break;
        }
    }

    private ObstaclePattern PickObstaclePattern(float distance)
    {
        var eligible = new List<ObstaclePattern>();
        foreach (var p in obstaclePatterns)
        {
            if (p.blockedLanes == null || p.blockedLanes.Length == 0) continue;
            if (p.minDistanceToUnlock > distance) continue;
            eligible.Add(p);
        }
        if (eligible.Count == 0) return null;

        float totalWeight = 0f;
        foreach (var p in eligible) totalWeight += p.weight;

        float roll = Random.Range(0f, totalWeight);
        float cumulative = 0f;
        foreach (var p in eligible)
        {
            cumulative += p.weight;
            if (roll <= cumulative) return p;
        }
        return eligible[eligible.Count - 1];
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
                // Don't despawn a coin mid-flight to the player under Coin Magnet - let it finish the pull
                CoinCollectible coin = obj.GetComponent<CoinCollectible>();
                if (coin != null && coin.IsBeingPulled) continue;

                activeObjects.RemoveAt(i);
                ReturnToPool(obj);
            }
        }
    }

    private void OnGUI()
    {
        if (!showDebugInfo) return;

        int pooledCount = 0;
        foreach (var queue in pools.Values) pooledCount += queue.Count;

        GUI.Label(new Rect(10, 10, 300, 20), $"Active on road: {activeObjects.Count}");
        GUI.Label(new Rect(10, 30, 300, 20), $"Sitting in pool (disabled): {pooledCount}");

        if (debugRowsGenerated > 0)
        {
            float pct(int count) => 100f * count / debugRowsGenerated;
            GUI.Label(new Rect(10, 55, 350, 20), $"Rows generated: {debugRowsGenerated}");
            GUI.Label(new Rect(10, 75, 350, 20), $"Clear: {pct(debugClearRows):F0}% (target 10-15%)");
            GUI.Label(new Rect(10, 95, 350, 20), $"Obstacle/Vehicle: {pct(debugObstacleRows):F0}% (target 15-25%)");
            GUI.Label(new Rect(10, 115, 350, 20), $"Coin: {pct(debugCoinRows):F0}% (target 60-75%)");
            GUI.Label(new Rect(10, 135, 350, 20), $"Power-up: {pct(debugPowerUpRows):F0}% (target 3-8%)");
        }
    }
}
