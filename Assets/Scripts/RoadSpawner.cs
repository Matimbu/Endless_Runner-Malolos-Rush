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
///
/// Every pool and pacing number below is the DEFAULT, used by any zone that doesn't
/// override it. A zone can supply its own ZoneProfile (see LandmarkZoneManager) to swap
/// prefabs or retune pacing for that zone alone - so tuning a later landmark can never
/// disturb the original straight route.
/// </summary>
public class RoadSpawner : MonoBehaviour
{
    public static RoadSpawner Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
        // Cached here rather than in Start() because LandmarkZoneManager's debug zone-jump runs in
        // its own Start() and calls back into NotifyDirectionChanged(), which needs this already set.
        if (player != null) playerController = player.GetComponent<PlayerController>();
        RebuildBlockingItems();
    }

    private void OnDestroy()
    {
        if (LandmarkZoneManager.Instance != null)
            LandmarkZoneManager.Instance.OnZoneChanged -= HandleZoneChanged;
    }

    private void HandleZoneChanged(int zoneIndex, string zoneName)
    {
        activeProfile = LandmarkZoneManager.Instance != null
            ? LandmarkZoneManager.Instance.GetProfile(zoneIndex)
            : null;

        RebuildBlockingItems();

        // Any coin shape mid-flight belongs to the zone we just left, and its pattern weights may
        // not even exist in the new zone - drop it so the new zone starts on its own terms.
        activeCoinPattern = null;

        if (showDebugInfo)
            Debug.Log($"[RoadSpawner] Zone -> {zoneName}, profile: " +
                      (activeProfile != null ? activeProfile.name : "(none, using defaults)"));
    }

    // Merge the category-specific pools into one list for lane-fill resolution.
    // Each SpawnableItem's own allowedLane still restricts where it can land -
    // this just lets patterns describe "which lane is blocked" generically
    // instead of hard-wiring lane -> pool.
    private void RebuildBlockingItems()
    {
        allBlockingItems = new List<SpawnableItem>();
        allBlockingItems.AddRange(CenterLaneObstacles);
        allBlockingItems.AddRange(IncomingLaneVehicles);
        allBlockingItems.AddRange(SameDirectionVehicles);
    }

    // ---------------- ACTIVE-ZONE RESOLUTION ----------------
    // Each accessor returns the active zone's override when it has one, otherwise this
    // component's own serialized value. An empty list or an off toggle means "inherit",
    // which is what keeps un-profiled zones behaving exactly as they did before.

    private static List<T> Pick<T>(List<T> profileList, List<T> fallback)
        => (profileList != null && profileList.Count > 0) ? profileList : fallback;

    private bool UseProfileDifficulty => activeProfile != null && activeProfile.overrideDifficulty;

    private List<SpawnableItem> CenterLaneObstacles => Pick(activeProfile?.centerLaneObstacles, centerLaneObstacles);
    private List<SpawnableItem> IncomingLaneVehicles => Pick(activeProfile?.incomingLaneVehicles, incomingLaneVehicles);
    private List<SpawnableItem> SameDirectionVehicles => Pick(activeProfile?.sameDirectionVehicles, sameDirectionVehicles);
    private List<SpawnableItem> CoinItems => Pick(activeProfile?.coinItems, coinItems);
    private List<SpawnableItem> PowerUpItems => Pick(activeProfile?.powerUpItems, powerUpItems);
    private List<ObstaclePattern> ObstaclePatterns => Pick(activeProfile?.obstaclePatterns, obstaclePatterns);
    private List<PatternWeight> CoinPatternWeights => Pick(activeProfile?.coinPatternWeights, coinPatternWeights);

    private float BaseObstacleRowChance => UseProfileDifficulty ? activeProfile.baseObstacleRowChance : baseObstacleRowChance;
    private float ObstacleRowChanceRamp => UseProfileDifficulty ? activeProfile.obstacleRowChanceRampPer100Units : obstacleRowChanceRampPer100Units;
    private float MaxObstacleRowChance => UseProfileDifficulty ? activeProfile.maxObstacleRowChance : maxObstacleRowChance;
    private float ClearRowChance => UseProfileDifficulty ? activeProfile.clearRowChance : clearRowChance;
    private float CoinPatternStartChance => UseProfileDifficulty ? activeProfile.coinPatternStartChance : coinPatternStartChance;
    private float CoinPatternChanceRamp => UseProfileDifficulty ? activeProfile.coinPatternChanceRampPer100Units : coinPatternChanceRampPer100Units;
    private float MaxCoinPatternStartChance => UseProfileDifficulty ? activeProfile.maxCoinPatternStartChance : maxCoinPatternStartChance;
    private float PowerUpChance => UseProfileDifficulty ? activeProfile.powerUpChance : powerUpChance;
    private float PowerUpChanceRamp => UseProfileDifficulty ? activeProfile.powerUpChanceRampPer100Units : powerUpChanceRampPer100Units;
    private float MaxPowerUpChance => UseProfileDifficulty ? activeProfile.maxPowerUpChance : maxPowerUpChance;
    private float MinPowerUpSpacing => UseProfileDifficulty ? activeProfile.minPowerUpSpacing : minPowerUpSpacing;
    private float MinRowSpacing => UseProfileDifficulty ? activeProfile.minRowSpacing : minRowSpacing;
    private float MaxRowSpacing => UseProfileDifficulty ? activeProfile.maxRowSpacing : maxRowSpacing;
    private float VehicleSpeedRamp => UseProfileDifficulty ? activeProfile.vehicleSpeedRampPer100Units : vehicleSpeedRampPer100Units;
    private float MaxVehicleSpeedMultiplier => UseProfileDifficulty ? activeProfile.maxVehicleSpeedMultiplier : maxVehicleSpeedMultiplier;

    /// <summary>The zone profile currently driving spawning, or null when running on defaults.</summary>
    public ZoneProfile ActiveProfile => activeProfile;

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

    [Header("Corner Turns")]
    [Tooltip("Clear road the player gets immediately after a corner turn, before anything spawns " +
             "again. Coming out of a turn the camera is still swinging and the player has to re-read " +
             "a road they have never seen, so they need at least the normal Spawn Ahead Distance of " +
             "warning - otherwise an obstacle can be on top of them within a fraction of a second.")]
    [SerializeField] private float clearRunwayAfterTurn = 60f;

    [Header("No-Spawn Zones")]
    [Tooltip("Layer used by NoSpawnZone volumes. Any lane+row slot inside one is left empty, so " +
             "stretches where the painted lanes don't run straight (the flyover ramp split, a " +
             "junction) can be dressed with hand-placed static props instead of spawned traffic " +
             "that would sit crooked across the road markings.")]
    [SerializeField] private LayerMask noSpawnLayer;
    [Tooltip("How much clearance to demand around a spawn point when testing against a no-spawn " +
             "volume. Roughly the half-width of the biggest thing that spawns.")]
    [SerializeField] private float noSpawnCheckRadius = 2f;

    [Header("Debug")]
    [SerializeField] private bool showDebugInfo = false;

    // Settings for the zone the player is currently in. Null = run on this component's own
    // serialized defaults (which is the case for any zone with no profile assigned).
    private ZoneProfile activeProfile;

    private PlayerController playerController;
    // Distance along the player's CURRENT segment (not world Z) where the next row goes.
    // PlayerController.TurnAtCorner resets its own segmentDistance to 0 at a corner; this
    // cursor gets collapsed to match via NotifyDirectionChanged() so spawning resumes right
    // ahead of the player in the new direction instead of 60 units past the corner in the old one.
    private float nextSpawnDistance;
    private readonly Dictionary<LaneType, SpawnableItem> lastUsedPerLane = new();
    private readonly Dictionary<GameObject, Queue<GameObject>> pools = new();
    private readonly List<GameObject> activeObjects = new();
    private List<SpawnableItem> allBlockingItems;

    private float lastPowerUpSegmentDistance;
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
        nextSpawnDistance = playerController.SegmentDistance + spawnAheadDistance;
        lastPowerUpSegmentDistance = -9999f;

        // Subscribed in Start, not OnEnable: Awake order between components isn't guaranteed, so in
        // OnEnable LandmarkZoneManager.Instance may not exist yet and the subscription would be
        // silently skipped - leaving zone profiles permanently inactive.
        if (LandmarkZoneManager.Instance != null)
        {
            LandmarkZoneManager.Instance.OnZoneChanged += HandleZoneChanged;

            // Its Start() may already have fired the opening zone event before this one ran, so read
            // the current zone directly rather than relying on having caught that first event.
            activeProfile = LandmarkZoneManager.Instance.GetProfile(LandmarkZoneManager.Instance.CurrentZoneIndex);
            RebuildBlockingItems();
        }
    }

    /// <summary>Called by PlayerController.TurnAtCorner right when a corner fires - collapses any
    /// pre-spawned lead buffer so new rows resume immediately ahead of the player along the new
    /// direction, instead of picking up 60 units past the corner in the old one.</summary>
    public void NotifyDirectionChanged()
    {
        if (playerController == null) return;

        // Hold off spawning until the player has had a full runway to read the new road. Using
        // MinRowSpacing here meant the first row landed 15 units out - a quarter of the warning a
        // row normally gives - so a turn could put an obstacle in the player's face before the
        // camera had even finished swinging round.
        nextSpawnDistance = playerController.SegmentDistance + clearRunwayAfterTurn;

        // Anything already sitting in that runway came from the leg we just left. Near the corner
        // the two legs are close enough that an old row can end up straddling the new path, so
        // clear the window rather than trusting it to be empty.
        ClearSpawnedWithinRunway();

        // lastPowerUpSegmentDistance was measured against the OLD segment's distance - left alone, it would
        // permanently block power-ups after the segment cursor resets near 0. Clear the spacing
        // gate instead so it's re-earned fresh from the new segment.
        lastPowerUpSegmentDistance = -9999f;
    }

    private void Update()
    {
        // Keep generating rows while we're within the look-ahead window
        while (nextSpawnDistance < playerController.SegmentDistance + spawnAheadDistance)
        {
            SpawnRow(nextSpawnDistance);
            nextSpawnDistance += Random.Range(MinRowSpacing, MaxRowSpacing);
        }

        DespawnBehindPlayer();
    }

    /// <summary>
    /// Returns anything sitting in the post-turn runway to the pool, so the player comes out of a
    /// corner onto genuinely clear road. Only touches what is ahead of them on the new path - things
    /// behind or off to the side are left to the normal despawn.
    /// </summary>
    private void ClearSpawnedWithinRunway()
    {
        Vector3 forward = playerController.ForwardDirection;
        Vector3 playerPos = player.position;
        int examined = activeObjects.Count, cleared = 0;

        for (int i = activeObjects.Count - 1; i >= 0; i--)
        {
            var obj = activeObjects[i];
            Vector3 offset = obj.transform.position - playerPos;

            // Reach slightly behind the player too. At the instant of a turn an object can be sitting
            // right on top of them - which is the most unfair hit of all, since it was never on the
            // road they were looking at - and a strict "ahead only" test skips it by a hair.
            float ahead = Vector3.Dot(offset, forward);
            if (ahead < -6f || ahead > clearRunwayAfterTurn) continue;

            // Far enough off to the side that it isn't on the road anyway - leave it be.
            float lateral = Mathf.Abs(Vector3.Dot(offset, playerController.RightDirection));
            if (lateral > 8f) continue;

            activeObjects.RemoveAt(i);
            ReturnToPool(obj);
            cleared++;
        }

        if (showDebugInfo)
            Debug.Log($"[RoadSpawner] Corner runway: examined {examined} tracked objects, cleared {cleared}.");
    }

    private void SpawnRow(float segmentDist)
    {
        debugRowsGenerated++;
        // Ramps use total path distance (never resets at a corner), NOT segmentDist (which does) -
        // difficulty should keep climbing through a turn, not reset every time the road bends.
        float distance = playerController.CurrentDistance;

        // 1. Forced clear row - breathing-room cooldown after a hard pattern, or a random roll.
        bool forceClear = breathingRoomRowsRemaining > 0;
        if (forceClear) breathingRoomRowsRemaining--;

        if (forceClear || Random.value < ClearRowChance)
        {
            debugClearRows++;
            return;
        }

        var occupiedLanes = new HashSet<LaneType>();

        // 2. Obstacle/vehicle pattern
        float obstacleChance = Mathf.Min(
            BaseObstacleRowChance + (distance / 100f) * ObstacleRowChanceRamp,
            MaxObstacleRowChance
        );

        if (Random.value < obstacleChance)
        {
            ObstaclePattern pattern = PickObstaclePattern(distance);
            if (pattern != null)
            {
                bool spawnedAny = false;
                foreach (LaneType lane in pattern.blockedLanes)
                {
                    if (IsBlockedByNoSpawnZone(lane, segmentDist)) continue;

                    var item = PickWeightedItem(allBlockingItems, lastUsedPerLane.GetValueOrDefault(lane), distance, lane);
                    if (item == null) continue;

                    SpawnItem(item, lane, segmentDist);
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
            CoinPatternStartChance + (distance / 100f) * CoinPatternChanceRamp,
            MaxCoinPatternStartChance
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
                if (IsBlockedByNoSpawnZone(lane, segmentDist)) continue;

                var item = PickWeightedItem(CoinItems, null, distance, lane);
                if (item == null) continue;

                SpawnItem(item, lane, segmentDist);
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
            PowerUpChance + (distance / 100f) * PowerUpChanceRamp,
            MaxPowerUpChance
        );

        if (segmentDist - lastPowerUpSegmentDistance >= MinPowerUpSpacing && Random.value < currentPowerUpChance)
        {
            var openLanes = new List<LaneType>();
            foreach (LaneType lane in AllLanes)
            {
                if (occupiedLanes.Contains(lane)) continue;
                if (IsBlockedByNoSpawnZone(lane, segmentDist)) continue;
                openLanes.Add(lane);
            }

            if (openLanes.Count > 0)
            {
                LaneType lane = openLanes[Random.Range(0, openLanes.Count)];
                var item = PickWeightedItem(PowerUpItems, null, distance, lane);
                if (item != null)
                {
                    SpawnItem(item, lane, segmentDist);
                    lastPowerUpSegmentDistance = segmentDist;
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
        var weights = CoinPatternWeights;
        float totalWeight = 0f;
        foreach (var pw in weights) totalWeight += pw.weight;

        float roll = Random.Range(0f, totalWeight);
        float cumulative = 0f;
        foreach (var pw in weights)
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
        foreach (var p in ObstaclePatterns)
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

    /// <summary>World position of a given lane+row slot, in the player's current path frame.</summary>
    private Vector3 GetSlotPosition(LaneType lane, float segmentDist, float height)
    {
        Vector3 pos = playerController.SegmentOrigin
                      + playerController.ForwardDirection * segmentDist
                      + playerController.RightDirection * GetLaneX(lane);
        pos.y = height;
        return pos;
    }

    /// <summary>
    /// True when a lane+row slot falls inside a NoSpawnZone volume. Used to keep spawned content out
    /// of stretches that are dressed by hand instead - the flyover ramp split, a junction, a
    /// construction site - where the painted lanes don't line up with the straight 3-lane grid.
    /// </summary>
    private bool IsBlockedByNoSpawnZone(LaneType lane, float segmentDist)
    {
        if (noSpawnLayer.value == 0) return false; // no layer configured - feature simply off

        Vector3 pos = GetSlotPosition(lane, segmentDist, 0.5f);
        return Physics.CheckSphere(pos, noSpawnCheckRadius, noSpawnLayer, QueryTriggerInteraction.Collide);
    }

    private void SpawnItem(SpawnableItem item, LaneType lane, float segmentDist)
    {
        Vector3 forward = playerController.ForwardDirection;
        Vector3 worldPos = GetSlotPosition(lane, segmentDist, item.heightOffset);

        GameObject obj = GetFromPool(item.prefab);

        // Compose the path rotation ON TOP of the prefab's own authored rotation - never replace it.
        // Several prefabs bake in a corrective rotation (Z-up models need X+90 to stand upright, the
        // jeepneys use Y 90/270 to face the right way down the road), and overwriting that lays them
        // flat or points them sideways. Composing means the straight leg reproduces the prefab exactly
        // as authored (path rotation is identity there), while the turned leg carries that same
        // authored orientation around the corner with the road.
        Quaternion pathRotation = Quaternion.LookRotation(forward, Vector3.up);
        obj.transform.SetPositionAndRotation(worldPos, pathRotation * item.prefab.transform.rotation);
        obj.SetActive(true);
        activeObjects.Add(obj);

        if (showDebugInfo && item.category == SpawnCategory.Vehicle)
        {
            Debug.Log($"[RoadSpawner] Spawned {item.prefab.name} | Lane: {lane} | X: {GetLaneX(lane)} | SegDist: {segmentDist}");
        }

        if (item.category == SpawnCategory.Vehicle && obj.TryGetComponent(out VehicleMover mover))
        {
            mover.SetPathDirection(forward);

            float distance = playerController.CurrentDistance;
            float multiplier = Mathf.Min(
                1f + (distance / 100f) * VehicleSpeedRamp,
                MaxVehicleSpeedMultiplier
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
        // "Behind" means behind along the player's CURRENT forward direction, not a fixed world-Z
        // cutoff - right after a corner, this also naturally clears out anything left over from the
        // old direction (which is exactly what should happen, masked by the transition flash/smoke).
        Vector3 forward = playerController.ForwardDirection;
        Vector3 playerPos = player.position;

        for (int i = activeObjects.Count - 1; i >= 0; i--)
        {
            var obj = activeObjects[i];
            float distanceAhead = Vector3.Dot(obj.transform.position - playerPos, forward);
            if (distanceAhead < -despawnBehindDistance)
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
