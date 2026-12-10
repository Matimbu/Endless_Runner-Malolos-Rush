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
        InitializeLandmarkCollections();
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
        // Rows still waiting to build belong to the previous zone. Never leak a Karatig onto a highway.
        RestorePendingPowerUps();
        plannedSpawns.Clear(); plannedCoins.Clear(); coinBlocks.Clear(); laneHazards.Clear(); jamLane = -1; lastSideFill = -9999f; columnFront[0] = columnFront[1] = columnFront[2] = float.NaN;
        if (playerController != null)
        {
            bool shortStreet = TurnedIntoShortStreet();   // 8 Nov: Casa Real and Jacinto start at their corners: same short runway
            nextSpawnDistance = playerController.SegmentDistance + TurnRunway(shortStreet);   // 10 Nov: time-based minimum too
            director?.AbortEncounter(); patternCoins.Clear();
            if (shortStreet) director?.QuickStart();
            coinCursor = nextSpawnDistance;
            nextCollectionDistance = playerController.SegmentDistance + 12f;
        }
        for (int i = activeObjects.Count - 1; i >= 0; i--)
        {
            var obj = activeObjects[i];
            if (obj == null || !obj.TryGetComponent(out VehicleMover zoneMover) || zoneMover.IsParked) continue;   // a parked jeep already in view stays
            var pooled = obj.GetComponent<PooledObject>();
            bool allowed = false;
            foreach (var item in IncomingLaneVehicles) if (pooled != null && item.prefab == pooled.sourcePrefab) allowed = true;
            foreach (var item in SameDirectionVehicles) if (pooled != null && item.prefab == pooled.sourcePrefab) allowed = true;
            if (!allowed) { activeObjects.RemoveAt(i); ReturnToPool(obj); }
        }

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

    // A zone brings its own authored sequences only when it opts in (overrideSequences) - every other zone is untouched.
    private bool UseProfileSequences => activeProfile != null && activeProfile.overrideSequences
                                        && activeProfile.obstacleSequences != null && activeProfile.obstacleSequences.Count > 0;
    private List<ObstacleSequence> ObstacleSequences => UseProfileSequences ? activeProfile.obstacleSequences : obstacleSequences;
    private float SequenceChance => UseProfileSequences ? activeProfile.sequenceChance : sequenceChance;
    private float SequenceChanceRamp => UseProfileSequences ? activeProfile.sequenceChanceRampPer100Units : sequenceChanceRampPer100Units;
    private float MaxSequenceChance => UseProfileSequences ? activeProfile.maxSequenceChance : maxSequenceChance;
    private int BreathingRowsAfterSequence => UseProfileSequences ? activeProfile.breathingRowsAfterSequence : breathingRoomRowsAfterSequence;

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
    /// (e.g. a power-up picked up by the player) â€” before it would naturally fall
    /// behind the despawn distance. Safely removes it from tracking and returns it
    /// to the correct pool.
    /// </summary>
    public void CollectObject(GameObject obj)
    {
        // Hand-placed level dressing (fixed obstacle runs, coin trails) hides and comes back for the next lap
        // instead of being destroyed - see HandPlacedItem.
        var handPlaced = obj.GetComponentInParent<HandPlacedItem>();
        if (handPlaced != null) { handPlaced.Consume(); return; }

        // 1 Nov: scenery placed in the scene by hand (parked buses) has no pool tag. Destroying it made it vanish for the rest of
        // the session, so it is only hidden and switched back on at the next run.
        var pooledTag = obj.GetComponent<PooledObject>();
        if (pooledTag == null || pooledTag.sourcePrefab == null)
        {
            obj.SetActive(false);
            if (!hiddenSceneObjects.Contains(obj)) hiddenSceneObjects.Add(obj);
            return;
        }

        activeObjects.Remove(obj); // no-op safely if it wasn't tracked (e.g. hand-placed)
        ReturnToPool(obj);
    }

    private readonly List<GameObject> hiddenSceneObjects = new List<GameObject>();

    public enum LaneType { Incoming, Center, SameDirection, Any }
    public enum SpawnCategory { Obstacle, Vehicle, Coin, PowerUp, Feature /* 15 Nov: jump pad; appended so saved values never shift */ }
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
        [Tooltip("Only used for vehicles â€” base speed before difficulty scaling.")]
        public float baseSpeed = 4f;
        [Tooltip("Vertical offset above ground â€” e.g. 1 for a floating coin, 0 for a grounded obstacle/vehicle.")]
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

        [Header("Authored rows (optional)")]
        [Tooltip("Name the exact obstacle for a lane instead of a random pick. Left = the left lane, Right = the right lane. " +
                 "Leave empty to pick randomly. A row with any of these set is trusted as authored: no reachability cut, " +
                 "so make sure every blocked lane can be passed by a lane change, a jump or a slide.")]
        public GameObject leftItem;
        public GameObject centerItem;
        public GameObject rightItem;

        public bool HasAuthoredItems => leftItem != null || centerItem != null || rightItem != null;
        public GameObject AuthoredItemFor(LaneType lane) =>
            lane == LaneType.Incoming ? leftItem : lane == LaneType.SameDirection ? rightItem : centerItem;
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
    [Tooltip("28 Oct: obstacles, traffic and coins are now built this much further ahead (1 = the old distance), so they no longer pop up close to the runner. Raise for earlier warning, lower to save spawn work.")]
    [SerializeField, Range(1f, 1.6f)] private float spawnAheadScale = 1.2f;
    // A fixed 72m window shrinks to under two seconds at late-run speeds.
    // Build hazards earlier on every quality level, with slack for the per-frame build budget.
    private float SpawnAhead => Mathf.Max(spawnAheadDistance * spawnAheadScale, Mathf.Clamp(RunnerSpeed * 4f + 20f, 100f, 220f));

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

    [System.Serializable]
    public class ObstacleSequence
    {
        public string name;
        [Tooltip("One entry per row, in order. Each row still has to pass the reachability check, else the run stops early.")]
        public ObstaclePattern[] rows;
        [Tooltip("Gap between this sequence's rows, in seconds of running at the current speed.")]
        public float rowGapSeconds = 0.9f;
        [Range(0f, 5f)] public float weight = 1f;
        public float minDistanceToUnlock = 0f;
    }

    private static ObstaclePattern Row(params LaneType[] lanes) => new ObstaclePattern { name = "Seq", blockedLanes = lanes, weight = 1f };

    [Header("Obstacle Sequences (authored multi-row set pieces, like other endless runners)")]
    [Tooltip("Chance an obstacle row opens a whole sequence instead of a single row, at distance 0")]
    [Range(0f, 1f)][SerializeField] private float sequenceChance = 0.2f;
    [SerializeField] private float sequenceChanceRampPer100Units = 0.02f;
    [Range(0f, 1f)][SerializeField] private float maxSequenceChance = 0.45f;
    [Tooltip("Rows forced clear after a sequence ends")]
    [SerializeField] private int breathingRoomRowsAfterSequence = 2;
    [SerializeField]
    private List<ObstacleSequence> obstacleSequences = new List<ObstacleSequence>
    {
        // one blocker per row stepping across the road: read it, then drift
        new ObstacleSequence { name = "Slalom", weight = 3f, minDistanceToUnlock = 100f, rowGapSeconds = 1.0f,
            rows = new[] { Row(LaneType.Incoming), Row(LaneType.Center), Row(LaneType.SameDirection) } },
        new ObstacleSequence { name = "Slalom Back", weight = 3f, minDistanceToUnlock = 100f, rowGapSeconds = 1.0f,
            rows = new[] { Row(LaneType.SameDirection), Row(LaneType.Center), Row(LaneType.Incoming) } },
        // centre lane keeps getting blocked: jump/slide it or hold an outer lane
        new ObstacleSequence { name = "Centre Gauntlet", weight = 2f, minDistanceToUnlock = 200f, rowGapSeconds = 0.85f,
            rows = new[] { Row(LaneType.Center), Row(LaneType.Center), Row(LaneType.Center) } },
        // two-lane walls that flip sides: forces a full side-to-side swing
        new ObstacleSequence { name = "Zigzag Walls", weight = 2f, minDistanceToUnlock = 350f, rowGapSeconds = 1.2f,
            rows = new[] { Row(LaneType.Center, LaneType.SameDirection), Row(LaneType.Incoming, LaneType.Center) } },
        new ObstacleSequence { name = "Funnel", weight = 1.5f, minDistanceToUnlock = 450f, rowGapSeconds = 1.1f,
            rows = new[] { Row(LaneType.Incoming), Row(LaneType.Incoming, LaneType.SameDirection), Row(LaneType.Center) } },
        new ObstacleSequence { name = "Long Weave", weight = 1f, minDistanceToUnlock = 700f, rowGapSeconds = 1.1f,
            rows = new[] { Row(LaneType.Center, LaneType.Incoming), Row(LaneType.Center, LaneType.SameDirection),
                           Row(LaneType.Center, LaneType.Incoming), Row(LaneType.Center) } },
    };

    [Header("Vehicle Frequency")]
    [Tooltip("Scales the weight of every obstacle pattern that puts a vehicle in a road lane (also for zone " +
             "profiles). 1 = as authored, 0.5 = half as many vehicle rows, the rest go to center-lane obstacles.")]
    [Range(0f, 2f)][SerializeField] private float vehiclePatternWeightScale = 0.5f;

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

    [Header("Oncoming traffic cue (8 Nov)")]
    [Tooltip("Oncoming vehicles flash their headlights and honk once when the runner is in their lane (OncomingVehicleCue)")]
    [SerializeField] private bool oncomingCue = true;
    [Tooltip("Additive glow used for the headlights (FX_Glow_Warm)")]
    [SerializeField] private Material oncomingGlowMaterial;

    [Header("Corner Turns")]
    [Tooltip("Clear road the player gets immediately after a corner turn, before anything spawns " +
             "again. Coming out of a turn the camera is still swinging and the player has to re-read " +
             "a road they have never seen, so they need at least the normal Spawn Ahead Distance of " +
             "warning - otherwise an obstacle can be on top of them within a fraction of a second.")]
    [SerializeField] private float clearRunwayAfterTurn = 60f;
    [Tooltip("8 Nov (DON: the Casa Real and Cathedral streets stayed empty): corners that lead into a short street use the short runway below instead")]
    [SerializeField] private string[] shortRunwayCorners = { "Turn_C2_CasaRealCorner", "Turn_C3_Fountain",
        // 8 Nov: the Bahay Paaralan loop is six short streets in a row
        "Turn_C4_BahayPaaralan", "Turn_C5_SouthStreet", "Turn_C6_CathedralWest", "Turn_C7_CathedralSouth", "Turn_C8_CathedralEast", "Turn_C9_LuceroMarket" };
    [Tooltip("Clear road after one of the short-street corners (m). The camera swing still has it, and the first row still passes the validator.")]
    [SerializeField, Min(15f)] private float shortRunwayAfterTurn = 20f;
    [Tooltip("10 Nov 2026 (tester: turns felt punishing, an obstacle right after the turn): the runway is also at least this many " +
             "seconds of running at the current speed, so it grows with speed instead of shrinking to a blink")]
    [SerializeField, Min(.5f)] private float turnClearSeconds = 2.0f;
    [Tooltip("Same, for the short-street corners (they stay busier, so a shorter clear time)")]
    [SerializeField, Min(.5f)] private float shortTurnClearSeconds = 1.4f;
    private PathTurnTrigger[] cornerCache;

    /// <summary>Clear road after a corner (m): the fixed runway, or the time-based one at today's speed, whichever is longer.</summary>
    private float TurnRunway(bool shortStreet)
    {
        float speed = playerController != null ? Mathf.Max(8f, playerController.CurrentForwardSpeed * playerController.ActiveSpeedMultiplier) : 8f;
        return shortStreet ? Mathf.Max(shortRunwayAfterTurn, speed * shortTurnClearSeconds)
                           : Mathf.Max(clearRunwayAfterTurn, speed * turnClearSeconds);
    }

    /// <summary>True when the corner just taken (the nearest one to the runner, within 20 m) is in shortRunwayCorners. Runs once per turn.</summary>
    private bool TurnedIntoShortStreet()
    {
        if (shortRunwayCorners == null || shortRunwayCorners.Length == 0) return false;
        var best = NearestCorner();
        return best != null && System.Array.IndexOf(shortRunwayCorners, best.name) >= 0;
    }

    /// <summary>The corner nearest the runner (within 20 m), or null.</summary>
    private PathTurnTrigger NearestCorner()
    {
        if (player == null) return null;
        if (cornerCache == null || cornerCache.Length == 0) cornerCache = FindObjectsByType<PathTurnTrigger>(FindObjectsSortMode.None);
        PathTurnTrigger best = null; float bestD = 20f * 20f;
        foreach (var c in cornerCache)
        {
            if (c == null) continue;
            Vector3 d = c.transform.position - player.position; d.y = 0f;
            if (d.sqrMagnitude < bestD) { bestD = d.sqrMagnitude; best = c; }
        }
        return best;
    }
    private float lastCornerLimit = float.MaxValue;   // 8 Nov diagnostics: the corner limit seen in the last Update

    [Tooltip("Coins and obstacles are not built within this many metres before a corner (the inner lane turns early), or beyond it.")]
    [SerializeField] private float cornerBuildMargin = 5f;

    [Header("Landmark Showcases")]
    [Tooltip("Hazard-free road ahead of the player when a showcase hands the camera back. The player has been " +
             "looking at a building, not the road, so nothing may be waiting right in front of them. Coins and " +
             "power-ups are kept.")]
    [SerializeField] private float clearRunwayAfterShowcase = 45f;
    [Tooltip("3 Nov: after a showcase the cleared road is at least this many seconds of running at the current speed")]
    [SerializeField, Min(1f)] private float showcaseClearSeconds = 2.2f;

    [Header("No-Spawn Zones")]
    [Tooltip("Layer used by NoSpawnZone volumes. Any lane+row slot inside one is left empty, so " +
             "stretches where the painted lanes don't run straight (the flyover ramp split, a " +
             "junction) can be dressed with hand-placed static props instead of spawned traffic " +
             "that would sit crooked across the road markings.")]
    [SerializeField] private LayerMask noSpawnLayer;
    [Tooltip("How much clearance to demand around a spawn point when testing against a no-spawn " +
             "volume. Roughly the half-width of the biggest thing that spawns.")]
    [SerializeField] private float noSpawnCheckRadius = 2f;

    [Header("Coins Near Obstacles")]
    [Tooltip("No coin in a lane within this many units AFTER an obstacle/vehicle in that lane - it would be hidden behind it.")]
    [SerializeField] private float coinClearBehindBlocker = 25f;
    [Tooltip("Coins already placed this many units BEFORE a new obstacle in their lane are removed, so a coin trail " +
             "never leads straight into a crash.")]
    [SerializeField] private float coinClearBeforeBlocker = 15f;
    [Tooltip("Same, for oncoming vehicles - they drive toward the player through the coins in front of them.")]
    [SerializeField] private float coinClearBeforeOncoming = 45f;

    [Header("Coin Trails")]
    [Tooltip("Rows are decided this far beyond Spawn Ahead Distance before they are built, so coin trails can see the " +
             "obstacles coming and steer round them. Must cover Coin Clear Before Oncoming.")]
    [SerializeField] private float planLeadDistance = 55f;
    [Tooltip("Coins appear this far ahead of the player")]
    [SerializeField] private float coinSpawnAhead = 60f;
    [SerializeField] private float coinSpacing = 2.4f;
    [SerializeField] private int trailMinCoins = 10;
    [SerializeField] private int trailMaxCoins = 24;
    [SerializeField] private float trailGapMin = 12f;
    [SerializeField] private float trailGapMax = 35f;
    [Tooltip("Fallback length of a trail's lane-change curve. In play it is sized from the runner's own lane change " +
             "(Lane Change Duration x current speed) so the coins sit exactly where a swipe takes you.")]
    [SerializeField] private float laneChangeLength = 9f;
    [Tooltip("Curve length = runner's lane-change distance x this (1 = coins follow the exact path of a swipe)")]
    [SerializeField] private float laneCurveMatch = 1f;
    [Tooltip("Chance a trail weaves from lane to lane on its own (snake), instead of only steering round blockers")]
    [Range(0f, 1f)][SerializeField] private float snakeTrailChance = 0.3f;
    [Tooltip("Jump arcs of coins over low obstacles. OFF: coins in front of an obstacle hide it from the camera " +
             "(potholes especially - user, 16 Oct). With it off, trails steer out of the lane instead.")]
    [SerializeField] private bool jumpArcs = false;
    [Tooltip("Obstacles lower than this (cones, low barriers, potholes) get a jump arc of coins over them")]
    [SerializeField] private float jumpableMaxHeight = 1.25f;
    [Header("Classic lane-runner coin lines (3 Nov)")]
    [Tooltip("Coin line jumps over standing barriers (taller than Arc Min Height), even with Jump Arcs off. Flat potholes " +
             "still steer the line out of the lane so coins never hide them.")]
    [SerializeField] private bool arcsOverBarriers = true;
    [SerializeField] private float arcMinBarrierHeight = .4f;
    [Tooltip("Coin line runs low under a barrier you slide under, instead of leaving the lane.")]
    [SerializeField] private bool coinsUnderSlideBarriers = true;
    [SerializeField] private float slideCoinHeight = .45f;
    [Tooltip("A line changes lane on its own at most once (one clean diagonal), like a classic lane runner. Off = old snake.")]
    [SerializeField] private bool straightCoinLines = true;
    [Tooltip("No coin in an obstacle's lane this far in front of it. From the run camera (4.4 m up, 5.8 m back) a " +
             "coin hides a flat obstacle up to ~15 m behind it, so this keeps every obstacle in clear view.")]
    [SerializeField] private float coinClearSightBeforeObstacle = 18f;

    [Header("Fair Obstacle Rows")]
    [Tooltip("Reaction time allowed between seeing that you must move and starting to move (seconds)")]
    [SerializeField] private float reactionTime = 0.3f;
    [Tooltip("Typical speed of an oncoming vehicle, used to judge how much sooner it arrives")]
    [SerializeField] private float oncomingSpeedAllowance = 8f;
    // the last obstacle row on this straight: which lanes it blocked, and which of those can be jumped or slid
    private float lastObstacleRowDist = -9999f;
    private readonly bool[] lastRowBlocked = new bool[3];
    private readonly bool[] lastRowJump = new bool[3];
    private readonly bool[] lastRowSlide = new bool[3];

    [Header("Stumble Hazards (potholes)")]
    [Tooltip("Minimum road distance between two potholes (anything with a StumbleHazard)")]
    [SerializeField] private float minStumbleSpacing = 300f;
    private float lastStumbleDistance = -9999f;
    [Tooltip("Fallback arc peak. In play the arc copies the runner's real jump (Jump Height, and Jump Air Time x speed).")]
    [SerializeField] private float jumpArcHeight = 1.7f;
    [Tooltip("Fallback half-length of a jump arc")]
    [SerializeField] private float jumpArcHalfLength = 5.5f;

    [Header("Debug")]
    [SerializeField] private bool showDebugInfo = false;
    [Tooltip("TEMP for testing: puts one Kalesa pickup in the first rows of every run. Untick before release.")]
    [SerializeField] private bool testKalesaAtStart = true;
    private bool testKalesaPlaced;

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
    // 3 Nov: what is sitting in a pool right now. A smash that hit two colliders returned the same obstacle twice, so two
    // later rows got the same object and the first one vanished as the runner came close (it jumped ahead to the second row).
    private readonly HashSet<GameObject> inPool = new();
    private readonly List<GameObject> activeObjects = new();
    private List<SpawnableItem> allBlockingItems;
    // ---- planning: rows are decided planLeadDistance before they are built (cleared at every corner)
    private struct PlannedSpawn { public SpawnableItem item; public LaneType lane; public float dist; public int zone, lap; }
    private struct PlannedCoin { public SpawnableItem item; public float dist, x, y; public bool golden, lead; }   // 21 Nov: golden = a risky-lane coin worth 3, lead = the first one (carries the lane tag)
    // what the coin trail must steer round, in segment distance: [from, to] in one lane
    private struct CoinBlock { public int lane; public float from, to, at; public bool jumpable, slide, skipOnly; }
    private readonly Queue<PlannedSpawn> plannedSpawns = new();
    private readonly Queue<PlannedCoin> plannedCoins = new();
    private readonly List<CoinBlock> coinBlocks = new();
    private readonly Dictionary<GameObject, float> prefabTopHeight = new();

    // coin trail state
    private float coinCursor;
    private int trailCoinsLeft;
    private float trailGapEnd;
    private int trailLane = 1;
    private bool trailSnake;
    private float nextSnakeAt;
    private bool trailSwitching;
    private float switchStart, switchFromX;

    private float lastPowerUpSegmentDistance;
    private int breathingRoomRowsRemaining;
    private ObstacleSequence activeSequence;
    private int sequenceRow;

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
    private int debugSequences;

    private void Start()
    {
        nextSpawnDistance = StartRunwayEnd();
        coinCursor = nextSpawnDistance;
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
        // TEST RUN when GamePlay starts on its own (the menu flow builds it in ResetForNewRun instead)
        testRunActive = false;   // 9 Nov (DON): Developer Mode is unlock-all + FPS only. The old power-up test sequence cleared cars and obstacles ahead of the runner (ClearTestArea) and is dormant (see TestRun.cs)
        if (testRunActive) BuildTestSegment();
        PlaceIntroCoins();
    }

    // ================= RUN START / REVIVE SAFETY (7 Nov 2026) =================
    [Header("Run start and revive (7 Nov)")]
    [Tooltip("Seconds of clear road at the start of every run (menu, after the opening cutscene, Retry) before the first row")]
    [SerializeField, Range(3f, 5f)] private float startRunwaySeconds = 3.8f;
    [Tooltip("Coins in the short introductory line at the start of a run (centre lane)")]
    [SerializeField, Range(0, 15)] private int introCoins = 10;
    [Tooltip("Seconds of safe running cleared ahead after a revive")]
    [SerializeField, Range(2f, 3f)] private float reviveClearSeconds = 2.5f;

    private float RunnerSpeed => playerController == null ? 19f
        : Mathf.Max(19f, playerController.CurrentForwardSpeed * playerController.ActiveSpeedMultiplier);

    /// <summary>Where the first row of a run may go: never closer than Spawn Ahead, and at least startRunwaySeconds of running.</summary>
    private float StartRunwayEnd() => playerController.SegmentDistance + Mathf.Max(SpawnAhead, RunnerSpeed * startRunwaySeconds);

    /// <summary>A short straight coin line down the centre at the start of a run: shows the running direction, nothing to dodge.</summary>
    private void PlaceIntroCoins()
    {
        if (introCoins <= 0 || testRunActive || playerController == null) return;
        var coin = CoinItems != null && CoinItems.Count > 0 ? CoinItems[0] : null;
        if (coin == null || coin.prefab == null) return;
        float from = playerController.SegmentDistance + 16f, x = GetLaneX(LaneType.Center);
        for (int n = 0; n < introCoins; n++)
        {
            float d = from + n * coinSpacing;
            if (IsNoSpawnAt(d, x)) continue;
            patternCoins.Enqueue(new PlannedCoin { item = coin, dist = d, x = x, y = .9f });
        }
    }

    /// <summary>7 Nov: called by GameManager after a revive. About reviveClearSeconds of hazard-free road (oncoming traffic further out,
    /// it closes the gap itself), built or only planned; coins, keys, relic pieces and power-ups stay, so nothing is given twice.
    /// The director then opens with an easy pattern and returns to the tier for the total run distance (never reset).</summary>
    public void RecoverAfterRevive()
    {
        if (playerController == null) return;
        float v = RunnerSpeed;
        float runway = Mathf.Max(35f, v * reviveClearSeconds);
        float oncomingRunway = runway + reviveClearSeconds * 12f;
        ClearAroundPlayer(runway);
        Vector3 forward = playerController.ForwardDirection, playerPos = player.position;
        for (int i = activeObjects.Count - 1; i >= 0; i--)
        {
            var obj = activeObjects[i];
            if (obj == null) { activeObjects.RemoveAt(i); continue; }
            var mover = obj.GetComponent<VehicleMover>();
            if (mover == null || !mover.FacesPlayer || mover.IsParked) continue;
            Vector3 off = obj.transform.position - playerPos;
            float ahead = Vector3.Dot(off, forward);
            if (ahead < -2f || ahead > oncomingRunway || Mathf.Abs(Vector3.Dot(off, playerController.RightDirection)) > 8f) continue;
            activeObjects.RemoveAt(i); ReturnToPool(obj);
        }
        float s0 = playerController.SegmentDistance;
        for (int n = plannedSpawns.Count; n > 0; n--)
        {
            var q = plannedSpawns.Dequeue();
            bool hazard = q.item.category == SpawnCategory.Obstacle || q.item.category == SpawnCategory.Vehicle;
            bool oncoming = q.item.category == SpawnCategory.Vehicle && q.lane == LaneType.Incoming;
            if (hazard && q.dist < s0 + (oncoming ? oncomingRunway : runway)) continue;
            plannedSpawns.Enqueue(q);
        }
        director?.RecoverAfterRevive(); coinLaneMemory = 1;
        lastObstacleRowDist = -9999f;
        if (nextSpawnDistance < s0 + runway) nextSpawnDistance = s0 + runway;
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
        bool shortStreet = TurnedIntoShortStreet();
        float turnRunway = TurnRunway(shortStreet);
        nextSpawnDistance = playerController.SegmentDistance + turnRunway;
        lastObstacleRowDist = -9999f;      // a new straight: nothing behind constrains the next row
        activeSequence = null;             // a set piece never wraps round a corner
        director?.AbortEncounter(); patternCoins.Clear();   // nor does a pattern
        coinLaneMemory = 1;
        if (shortStreet) director?.QuickStart();            // 8 Nov: the first pattern comes right after the short runway
        // plans were made in the old leg's frame - start the new leg fresh
        RestorePendingPowerUps();
        if (plannedSpawns.Count > 0)
        {
            // 8 Nov diagnostics: why rows were still waiting when the turn fired
            string at = NearestCorner() is PathTurnTrigger t ? t.name : "?";
            foreach (var q in plannedSpawns)
                Count(lastCornerLimit > 1e6f ? $"dropped at corner (corner not seen) {at}"
                    : q.dist >= lastCornerLimit ? $"dropped at corner (past limit) {at}"
                    : $"dropped at corner (not built yet) {at}");
        }
        lastCornerLimit = float.MaxValue;
        plannedSpawns.Clear(); jamLane = -1; lastSideFill = -9999f; columnFront[0] = columnFront[1] = columnFront[2] = float.NaN;
        plannedCoins.Clear();
        coinBlocks.Clear();
        laneHazards.Clear();
        coinCursor = nextSpawnDistance;
        trailCoinsLeft = 0;
        trailSwitching = false;
        trailGapEnd = coinCursor;

        // Anything already sitting in that runway came from the leg we just left. Near the corner
        // the two legs are close enough that an old row can end up straddling the new path, so
        // clear the window rather than trusting it to be empty.
        ClearSpawnedWithinRunway(turnRunway);

        // lastPowerUpSegmentDistance was measured against the OLD segment's distance - left alone, it would
        // permanently block power-ups after the segment cursor resets near 0. Clear the spacing
        // gate instead so it's re-earned fresh from the new segment.
        lastPowerUpSegmentDistance = -9999f;
    }

    int freshInstancesThisFrame;
    long buildStarted;
    bool BuildBudgetAvailable => (System.Diagnostics.Stopwatch.GetTimestamp() - buildStarted)
        * 1000.0 / System.Diagnostics.Stopwatch.Frequency < 2.0;
    bool CanBuild(GameObject prefab) => BuildBudgetAvailable && (freshInstancesThisFrame < 1
        || (pools.TryGetValue(prefab, out var queue) && queue.Count > 0));

    float showcaseClearUntilDistance;

    private void Update()
    {
        if (SceneLoader.IsGameplaySuspended) return;
        HeritageRelicFallback();
        freshInstancesThisFrame = 0;
        buildStarted = System.Diagnostics.Stopwatch.GetTimestamp();
        // Keep generating rows while we're within the look-ahead window
        float playerS = playerController.SegmentDistance;
        float remainingShowcaseClear = Mathf.Max(0f, showcaseClearUntilDistance - playerController.CurrentDistance);
        if (remainingShowcaseClear > 0f)
        {
            float clearTo = playerS + remainingShowcaseClear;
            nextSpawnDistance = Mathf.Max(nextSpawnDistance, clearTo);
            coinCursor = Mathf.Max(coinCursor, clearTo);
            nextCollectionDistance = Mathf.Max(nextCollectionDistance, clearTo);
        }
        // Nothing is built past the next corner: on the old straight line it would sit off the bent road.
        // What was planned there is dropped when the turn fires.
        float cornerLimit = PathTurnTrigger.NextCornerSegmentDistance(playerController) - cornerBuildMargin;
        lastCornerLimit = cornerLimit;

        // 1. decide rows well ahead of where they are built
        // 8 Nov: rows are not planned past the next corner. They used to be thrown away at the turn, which emptied the short streets
        // (Bahay Paaralan loop: 14 dropped in one pass); now the pattern simply carries on after the turn.
        while (nextSpawnDistance < playerS + SpawnAhead + planLeadDistance && nextSpawnDistance < cornerLimit)
        {
            SpawnRow(nextSpawnDistance);
            nextSpawnDistance += DirectorActive ? directorGapMeters : activeSequence != null ? SequenceRowGap(activeSequence) : Random.Range(MinRowSpacing, MaxRowSpacing);
        }

        // 2. lay coin trails up to where no future row can still change them
        PlanCoinsUpTo(nextSpawnDistance - Mathf.Max(coinClearBeforeOncoming, coinClearBeforeBlocker));

        // 3. build what is now in reach
        while (plannedSpawns.Count > 0 && plannedSpawns.Peek().dist < playerS + SpawnAhead && plannedSpawns.Peek().dist < cornerLimit)
        {
            var next = plannedSpawns.Peek();
            // A slow frame/pool miss must never materialize a hazard in the runner's face.
            // Keep pickups owed and the frame budget intact; only stale hazards are omitted.
            if (IsLateHazard(next.item, next.lane, next.dist))
            {
                plannedSpawns.Dequeue();
                Count("dropped: hazard too close to appear safely");
                continue;
            }
            if (!CanBuild(plannedSpawns.Peek().item.prefab)) break;
            var p = plannedSpawns.Dequeue();
            if (LandmarkZoneManager.Instance == null || (p.zone == LandmarkZoneManager.Instance.CurrentZoneIndex
                && p.lap == LandmarkZoneManager.Instance.CurrentLap)) SpawnItem(p.item, p.lane, p.dist);
            else { RestorePendingPowerUp(p); Count("dropped: zone or lap changed"); }
        }
        while (plannedCoins.Count > 0 && plannedCoins.Peek().dist < playerS + coinSpawnAhead * spawnAheadScale && plannedCoins.Peek().dist < cornerLimit)
        {
            if (!CanBuild(plannedCoins.Peek().item.prefab)) break;
            var c = plannedCoins.Dequeue();
            SpawnCoin(c);
        }

        while (patternCoins.Count > 0 && patternCoins.Peek().dist < playerS + coinSpawnAhead * spawnAheadScale && patternCoins.Peek().dist < cornerLimit)
        {
            if (!CanBuild(patternCoins.Peek().item.prefab)) break;
            var patternCoin = patternCoins.Dequeue();
            if (InPadCoinFreeZone(patternCoin)) continue;   // 15 Nov: a pattern planned after the jump pad must not run a coin line under its arc
            SpawnCoin(patternCoin);
        }

        DespawnBehindPlayer();
        if (remainingShowcaseClear <= 0f) { UpdateLandmarkCollections(); UpdateTestSequence(); }
    }

    /// <summary>
    /// Returns anything sitting in the post-turn runway to the pool, so the player comes out of a
    /// corner onto genuinely clear road. Only touches what is ahead of them on the new path - things
    /// behind or off to the side are left to the normal despawn.
    /// </summary>
    /// <summary>After a revive: remove everything on the road from just behind the runner to `ahead` metres in front.</summary>
    public void ClearAroundPlayer(float ahead)
    {
        Vector3 forward = playerController.ForwardDirection;
        Vector3 playerPos = player.position;
        for (int i = activeObjects.Count - 1; i >= 0; i--)
        {
            var obj = activeObjects[i];
            if (obj == null) { activeObjects.RemoveAt(i); continue; }
            Vector3 offset = obj.transform.position - playerPos;
            float a = Vector3.Dot(offset, forward);
            if (a < -8f || a > ahead) continue;
            if (Mathf.Abs(Vector3.Dot(offset, playerController.RightDirection)) > 8f) continue;
            if (obj.GetComponent<CoinCollectible>() != null || obj.GetComponentInChildren<RelicSetPiecePickup>() != null || obj.GetComponent<HeritageKeyPickup>() != null
                || obj.GetComponentInChildren<PowerUpPickup>() != null) continue;
            activeObjects.RemoveAt(i);
            ReturnToPool(obj);
        }
    }

    /// <summary>Called by LandmarkShowcaseManager as the camera comes back to the run: removes every obstacle and
    /// vehicle within clearRunwayAfterShowcase ahead, built or still planned, so the player isn't handed an unfair
    /// hit after watching the landmark. Pickups and planned rewards are cleared too.</summary>
    public void ClearRunwayAfterShowcase()
    {
        if (playerController == null) return;

        // 3 Nov (DON crashed right after a showcase): the runway is at least showcaseClearSeconds of running at today's speed,
        // oncoming vehicles are cleared further out because they close the gap themselves, and hand-placed obstacles in it step aside too.
        float speed = Mathf.Max(8f, playerController.CurrentForwardSpeed * playerController.ActiveSpeedMultiplier);
        float runway = Mathf.Max(clearRunwayAfterShowcase, speed * showcaseClearSeconds);
        float oncomingRunway = runway + showcaseClearSeconds * 12f;
        float limit = playerController.SegmentDistance + runway;
        showcaseClearUntilDistance = Mathf.Max(showcaseClearUntilDistance, playerController.CurrentDistance + runway);
        int dropped = 0;
        for (int n = plannedSpawns.Count; n > 0; n--)
        {
            var p = plannedSpawns.Dequeue();
            bool oncoming = p.item.category == SpawnCategory.Vehicle && p.lane == LaneType.Incoming;
            if (p.dist < (oncoming ? playerController.SegmentDistance + oncomingRunway : limit)) { RestorePendingPowerUp(p); dropped++; continue; }
            plannedSpawns.Enqueue(p);   // queue stays in distance order: only the near end is removed
        }
        for (int n = plannedCoins.Count; n > 0; n--)
        {
            var coin = plannedCoins.Dequeue();
            if (coin.dist >= limit) plannedCoins.Enqueue(coin);
        }
        for (int n = patternCoins.Count; n > 0; n--)
        {
            var coin = patternCoins.Dequeue();
            if (coin.dist >= limit) patternCoins.Enqueue(coin);
        }
        nextSpawnDistance = Mathf.Max(nextSpawnDistance, limit);
        coinCursor = Mathf.Max(coinCursor, limit);
        nextCollectionDistance = Mathf.Max(nextCollectionDistance, limit);

        Vector3 forward = playerController.ForwardDirection;
        Vector3 playerPos = player.position;
        int cleared = 0;
        for (int i = activeObjects.Count - 1; i >= 0; i--)
        {
            var obj = activeObjects[i];
            if (obj == null) { activeObjects.RemoveAt(i); continue; }
            Vector3 offset = obj.transform.position - playerPos;
            float ahead = Vector3.Dot(offset, forward);
            var mover = obj.GetComponent<VehicleMover>();
            float reach = mover != null && mover.FacesPlayer && !mover.IsParked ? oncomingRunway : runway;
            if (ahead < -2f || ahead > reach) continue;
            if (Mathf.Abs(Vector3.Dot(offset, playerController.RightDirection)) > 8f) continue;
            if (obj.GetComponentInChildren<PowerUpPickup>() != null && !testRunActive) Rewards.PowerUpLost(playerController.CurrentDistance);
            if (obj == testPickup) testPickup = null;
            activeObjects.RemoveAt(i);
            ReturnToPool(obj);
            cleared++;
        }

        // hand-placed obstacles (old-town sets, fixed runs) in the runway: hidden now, back for the next lap
        foreach (var item in FindObjectsByType<HandPlacedItem>(FindObjectsSortMode.None))
        {
            // only what stands in the three lanes: parked buses and other roadside scenery stay where DON put them
            if (item.GetComponentInChildren<VehicleMover>() != null) continue;
            Vector3 offset = item.transform.position - playerPos;
            float ahead = Vector3.Dot(offset, forward);
            if (ahead < -2f || ahead > runway || Mathf.Abs(Vector3.Dot(offset, playerController.RightDirection)) > 4.2f) continue;
            item.Consume();
            cleared++;
        }

        if (showDebugInfo)
            Debug.Log($"[RoadSpawner] Showcase runway: cleared {cleared} hazards, dropped {dropped} planned.");
    }

    private void ClearSpawnedWithinRunway(float runway)
    {
        Vector3 forward = playerController.ForwardDirection;
        Vector3 playerPos = player.position;
        int examined = activeObjects.Count, cleared = 0;
        // 10 Nov 2026: oncoming vehicles close the gap themselves, so they are cleared further out (as after a showcase)
        float oncomingRunway = runway + turnClearSeconds * 12f;

        for (int i = activeObjects.Count - 1; i >= 0; i--)
        {
            var obj = activeObjects[i];
            if (obj == null) { activeObjects.RemoveAt(i); continue; }
            Vector3 offset = obj.transform.position - playerPos;

            // Reach slightly behind the player too. At the instant of a turn an object can be sitting
            // right on top of them - which is the most unfair hit of all, since it was never on the
            // road they were looking at - and a strict "ahead only" test skips it by a hair.
            float ahead = Vector3.Dot(offset, forward);
            var mover = obj.GetComponent<VehicleMover>();
            float reach = mover != null && mover.FacesPlayer && !mover.IsParked ? oncomingRunway : runway;
            if (ahead < -6f || ahead > reach) continue;

            // Far enough off to the side that it isn't on the road anyway - leave it be.
            float lateral = Mathf.Abs(Vector3.Dot(offset, playerController.RightDirection));
            if (lateral > 8f) continue;

            activeObjects.RemoveAt(i);
            ReturnToPool(obj);
            cleared++;
        }

        // 10 Nov 2026: hand-placed in-lane obstacles (old-town sets) right after the corner step aside too; they come back next lap.
        // Parked buses and other roadside scenery DON placed stay where they are.
        foreach (var item in FindObjectsByType<HandPlacedItem>(FindObjectsSortMode.None))
        {
            if (item.GetComponentInChildren<CoinCollectible>() != null || item.GetComponentInChildren<VehicleMover>() != null) continue;
            Vector3 offset = item.transform.position - playerPos;
            float ahead = Vector3.Dot(offset, forward);
            if (ahead < -2f || ahead > runway || Mathf.Abs(Vector3.Dot(offset, playerController.RightDirection)) > 4.2f) continue;
            item.Consume();
            cleared++;
        }

        if (showDebugInfo)
            Debug.Log($"[RoadSpawner] Corner runway {runway:0} m: examined {examined} tracked objects, cleared {cleared}.");
    }

    // a profile may hand the rest of its zone to a fallback profile after a lap distance (Old Malolos street -> normal outer road)
    private void ApplyProfileFallback(float segmentDist)
    {
        var zm = LandmarkZoneManager.Instance;
        if (zm == null) return;
        var zoneProfile = zm.GetProfile(zm.CurrentZoneIndex);
        if (zoneProfile == null) return;
        // rows are planned ahead of the player: judge by the row's own distance, not the player's
        float rowLap = zm.LapDistance + Mathf.Max(0f, segmentDist - playerController.SegmentDistance);
        ZoneProfile want = zoneProfile;
        if (zoneProfile.redirectProfile != null && rowLap >= zoneProfile.redirectFromLapDistance)
        {
            want = zoneProfile.redirectProfile;
            // 3 Nov: a redirect may hand on again (old-town street -> Public Market -> Old Malolos); at most three hops
            for (int hop = 0; hop < 3 && want.redirectProfile != null && rowLap >= want.redirectFromLapDistance; hop++) want = want.redirectProfile;
        }
        else if (zoneProfile.fallbackProfile != null && rowLap >= zoneProfile.fallbackAfterLapDistance) want = zoneProfile.fallbackProfile;
        if (want == activeProfile) return;
        activeProfile = want;
        RebuildBlockingItems();
    }

    // 4 Nov (DON: "we already got permanent obstacles here, no need to spawn randomly"): these zones are dressed by hand, so no random obstacle, vehicle or parked-jam rows
    // are planned in them. Coins, relic pieces and power-ups still come.
    [Tooltip("Landmark zone indices with hand-placed obstacles only (4 = Casa Real, 5 = Cathedral): no random obstacle or vehicle rows there")]
    // 8 Nov (DON: "add spawns there, and remove the hand placed ones"): Casa Real and Cathedral spawn like the other streets now; their
    // hand-placed sets are disabled in GamePlay (list: Logs/zone45_disabled_2026-11-08.txt). Add 4, 5 here to bring the old rule back.
    [SerializeField] private int[] handPlacedOnlyZones = new int[0];

    private void SpawnRow(float segmentDist)
    {
        ApplyProfileFallback(segmentDist);
        debugRowsGenerated++;
        if (LandmarkZoneManager.Instance != null && System.Array.IndexOf(handPlacedOnlyZones, LandmarkZoneManager.Instance.CurrentZoneIndex) >= 0)
        {
            Count("row in hand-placed-only zone");
            PowerUpStep(segmentDist, playerController.CurrentDistance, new HashSet<LaneType>());
            return;
        }
        if (DirectorActive)
        {
            var directedLanes = new HashSet<LaneType>();
            SpawnDirectedRow(segmentDist, directedLanes);
            SideJamFill(segmentDist, directedLanes);
            PowerUpStep(segmentDist, playerController.CurrentDistance, directedLanes);
            return;
        }
        // Ramps use total path distance (never resets at a corner), NOT segmentDist (which does) -
        // difficulty should keep climbing through a turn, not reset every time the road bends.
        float distance = playerController.CurrentDistance;

        // 1. Forced clear row - breathing-room cooldown after a hard pattern, or a random roll.
        bool forceClear = breathingRoomRowsRemaining > 0 && activeSequence == null;
        if (forceClear) breathingRoomRowsRemaining--;

        if (forceClear || (activeSequence == null && Random.value < ClearRowChance))
        {
            debugClearRows++;
            SideJamFill(segmentDist, new HashSet<LaneType>());
            return;
        }

        var occupiedLanes = new HashSet<LaneType>();

        // 2. Obstacle/vehicle pattern
        float obstacleChance = Mathf.Min(
            BaseObstacleRowChance + (distance / 100f) * ObstacleRowChanceRamp,
            MaxObstacleRowChance
        ) * obstacleFrequencyScale;   // 28 Oct: about 10% more obstacle rows

        // 2a. Sequence: an obstacle row may open an authored multi-row set piece instead of a lone row.
        // Only from a fresh straight stretch (nothing recent behind it), so its first row is always fair.
        if (activeSequence == null && Random.value < obstacleChance
            && segmentDist - lastObstacleRowDist > MinRowSpacing
            && Random.value < Mathf.Min(SequenceChance + (distance / 100f) * SequenceChanceRamp, MaxSequenceChance))
        {
            activeSequence = PickSequence(distance);
            sequenceRow = 0;
            if (activeSequence != null) debugSequences++;
        }

        ObstaclePattern pattern = null;
        if (activeSequence != null)
        {
            var step = activeSequence.rows[sequenceRow++];
            bool last = sequenceRow >= activeSequence.rows.Length;
            if (IsRowReachable(step, segmentDist)) pattern = step;   // 3 Nov: authored rows are checked too (DON: unfair rows in a set piece)
            else last = true;                                  // unfair from here: cut the set piece short
            if (last)
            {
                activeSequence = null;
                breathingRoomRowsRemaining = BreathingRowsAfterSequence;
            }
        }
        else if (Random.value < obstacleChance)
        {
            // only patterns the player can actually get through from wherever the last row left them
            for (int attempt = 0; attempt < 8 && pattern == null; attempt++)
            {
                var candidate = PickObstaclePattern(distance);
                if (candidate != null && IsRowReachable(candidate, segmentDist)) pattern = candidate;
            }
        }

        {
            if (pattern != null)
            {
                bool spawnedAny = false;
                var placedBlocked = new bool[3]; var placedJump = new bool[3]; var placedSlide = new bool[3];
                var rowPicks = new List<KeyValuePair<LaneType, SpawnableItem>>();
                foreach (LaneType lane in pattern.blockedLanes)
                {
                    if (IsBlockedByNoSpawnZone(lane, segmentDist)) continue;

                    var authored = pattern.AuthoredItemFor(lane);
                    var pick = authored != null ? AuthoredItem(authored)
                                                : PickWeightedItem(allBlockingItems, lastUsedPerLane.GetValueOrDefault(lane), distance, lane);
                    if (pick != null) rowPicks.Add(new KeyValuePair<LaneType, SpawnableItem>(lane, pick));
                }
                DropJumpSlideBesideWall(rowPicks);
                foreach (var rp in rowPicks)
                {
                    LaneType lane = rp.Key; var item = rp.Value;
                    if (!Plan(item, lane, segmentDist)) continue;
                    lastUsedPerLane[lane] = item;
                    occupiedLanes.Add(lane);
                    spawnedAny = true;
                    int li = LaneIndex(lane);
                    placedBlocked[li] = true;
                    if (item.category == SpawnCategory.Obstacle)
                    {
                        placedJump[li] = TopHeight(item.prefab) <= jumpableMaxHeight;
                        placedSlide[li] = SlideUnderClearance(item.prefab) >= slideClearanceNeeded;
                    }
                }

                if (spawnedAny)
                {
                    lastObstacleRowDist = segmentDist;
                    for (int k = 0; k < 3; k++) { lastRowBlocked[k] = placedBlocked[k]; lastRowJump[k] = placedJump[k]; lastRowSlide[k] = placedSlide[k]; }
                    debugObstacleRows++;
                    if (pattern.isHard) breathingRoomRowsRemaining = breathingRoomRowsAfterHardPattern;
                }
            }
        }

        // 3. Coins are no longer per row - see PlanCoinsUpTo (continuous trails that steer round what is planned here)

        PowerUpStep(segmentDist, distance, occupiedLanes);
    }

    // ---- 15 Nov 2026 (gameplay pack 1): Jump Pad. One pad every jumpPadGapMin-Max metres of run, in an open lane, with the flight path kept clear.
    [Header("Jump Pad (15 Nov)")]
    [Tooltip("Pooled pad prefab (Obs_JumpPad). Empty = no pads")]
    [SerializeField] private GameObject jumpPadPrefab;
    [SerializeField, Min(100f)] private float jumpPadFirstAt = 350f, jumpPadGapMin = 450f, jumpPadGapMax = 700f;
    [Tooltip("Rooftop run (15 Nov prototype): a stopped jeepney with a rideable roof. A pad may place one at its landing spot so the launch ends on the roof. Empty = off")]
    [SerializeField] private GameObject roofJeepneyPrefab;
    [SerializeField, Range(0f, 1f)] private float padRoofChance = .6f;
    [SerializeField, Range(0f, 1f)] private float padRoofBusChance = .6f;
    [Tooltip("MacArthur keeps stopped vehicles out of the centre lane. A roof combo needs a bus beside the jeepney, so this ONE exception lets that bus stand in the centre lane. OFF = the rule is kept and no bus appears beside the jeepney on MacArthur")]
    [SerializeField] private bool roofComboCentreVehicle = false;   // DON, 15 Nov: keep the MacArthur rule, no centre-lane vehicle
    private bool allowInPadZone;
    private struct PadCombo { public float jeepRel, jeepY, busRel, busY; public int side; }
    private readonly Dictionary<SpawnableItem, PadCombo> padCombos = new Dictionary<SpawnableItem, PadCombo>();
    private float nextJumpPadAt = -1f;

    /// <summary>A stopped vehicle from this zone's own obstacle list whose roof is climbable (2.5-4.2 m): bus, e-jeep, minibus. Null if the zone has none.</summary>
    /// <summary>21 Nov: a short, low vehicle (Karatig, tricycle: roof up to 2.5 m, up to 5.4 m long) from this zone's list, parked, to sit under a jump pad's arc.</summary>
    private SpawnableItem PickLowParked()
    {
        var found = new List<SpawnableItem>();
        foreach (var list in new[] { CenterLaneObstacles, IncomingLaneVehicles, SameDirectionVehicles })   // the low ones (Karatig, tricycle) live in the traffic lists
        foreach (var it in list ?? new List<SpawnableItem>())
        {
            if (it == null || it.prefab == null || it.prefab.GetComponent<VehicleMover>() == null) continue;
            if (SpawnPolicy.IsBlockedFromSpawning(it.prefab.name)) continue;
            float top = TopHeight(it.prefab);
            if (top >= .9f && top <= 2.5f && VehicleLength(it.prefab) <= 5.4f) found.Add(it);   // Karatig 2.19 m, tricycle 2.48 m: the arc peaks at ~3.1 m
        }
        if (found.Count == 0) return null;
        var pick = found[Random.Range(0, found.Count)];
        return new SpawnableItem { prefab = pick.prefab, category = SpawnCategory.Obstacle, allowedLane = LaneType.Any, weight = 1f, baseSpeed = 0f, heightOffset = pick.heightOffset };
    }

    private SpawnableItem PickTallParked()
    {
        var list = CenterLaneObstacles; if (list == null) return null;
        var found = new List<SpawnableItem>();
        foreach (var it in list)
        {
            if (it == null || it.prefab == null || it.prefab.GetComponent<VehicleMover>() == null) continue;
            if (SpawnPolicy.IsBlockedFromSpawning(it.prefab.name)) continue;
            float top = TopHeight(it.prefab);
            if (top >= 2.5f && top <= 4.2f) found.Add(it);
        }
        if (found.Count == 0) return null;
        var pick = found[Random.Range(0, found.Count)];
        return new SpawnableItem { prefab = pick.prefab, category = SpawnCategory.Obstacle, allowedLane = LaneType.Any, weight = 1f, baseSpeed = pick.baseSpeed, heightOffset = pick.heightOffset };
    }
    private struct PadZone { public int lane; public float from, to; }
    private readonly List<PadZone> padZones = new List<PadZone>();

    /// <summary>True when a hazard planned at 'dist' in 'lane' would land inside a jump pad's flight path.</summary>
    private bool InPadZone(LaneType lane, float dist)
    {
        int li = LaneIndex(lane);
        for (int i = padZones.Count - 1; i >= 0; i--)
        {
            if (padZones[i].to < playerController.SegmentDistance - 30f) { padZones.RemoveAt(i); continue; }
            if (padZones[i].lane == li && dist >= padZones[i].from && dist <= padZones[i].to) return true;
        }
        return false;
    }

    private void JumpPadStep(float segmentDist, HashSet<LaneType> occupiedLanes)
    {
        if (jumpPadPrefab == null || playerController == null || testRunActive) return;
        float run = RowRunDistance(segmentDist);
        // a new run starts the distance over, so a stale schedule is replaced
        if (nextJumpPadAt < 0f || nextJumpPadAt > run + jumpPadGapMax + 50f) { nextJumpPadAt = run + jumpPadFirstAt * Random.Range(.8f, 1.2f); padZones.Clear(); padCombos.Clear(); }
        if (Baha.Floods(run) && nextJumpPadAt > run + 120f) nextJumpPadAt = run + 30f;   // 21 Nov: the flood brings the next pad in soon
        if (run < nextJumpPadAt) return;
        Count("pad: due row");
        var pm = PowerUpManager.Instance;
        if (playerController.IsMotorcycleRiding || (pm != null && pm.IsMotorcycleActive)) { Count("pad: kalesa ride"); return; }
        float flight = JumpPad.FlightDistance(playerController, jumpPadPrefab.GetComponent<JumpPad>() != null ? jumpPadPrefab.GetComponent<JumpPad>().launchHeight : 3.2f) + 8f;
        // 21 Nov (DON: "make the jump pad only near the vehicles so the player can jump over things, parkour"): every pad now comes with vehicles -
        // a low parked car under the arc to fly over, and the roof jeepney to land on (padRoofChance is no longer rolled).
        bool wantRoof = roofJeepneyPrefab != null;
        // DON's MacArthur rule (no stopped vehicle in the centre lane) is kept: a roof pad there goes in the right lane only
        bool macArthur = PatternLibrary.IsMacArthur(CurrentZone);
        var open = new List<LaneType>();
        foreach (LaneType lane in AllLanes)
        {
            if (lane == LaneType.Incoming) continue;   // the oncoming lane is for traffic, not launches
            if (wantRoof && macArthur && lane == LaneType.Center) continue;
            if (occupiedLanes.Contains(lane)) { Count("pad: lane has a row"); continue; }
            if (IsBlockedByNoSpawnZone(lane, segmentDist)) { Count("pad: no-spawn zone"); continue; }
            if (padZones.Count > 0 && InPadZone(lane, segmentDist)) { Count("pad: bridge or pad zone"); continue; }   // 21 Nov: never a pad on the bamboo bridge lane   // only the pad's own spot: nothing spawns in the flight path of a no-spawn box anyway
            int li = LaneIndex(lane);
            bool clear = !BlockedByJam(lane, segmentDist) && !BlockedByJam(lane, segmentDist + flight);
            if (!clear) Count("pad: jam");
            foreach (var h in laneHazards) if (clear && h.lane == li && h.dist > segmentDist - 14f && h.dist < segmentDist + flight) { clear = false; Count("pad: hazard in flight path"); }
            if (clear) open.Add(lane);
        }
        if (open.Count == 0) { Count("pad: no open lane"); return; }   // still due: the next row tries again
        if (!Baha.Floods(run) && !FeatureRoom(segmentDist - 14f, segmentDist + flight, "pad")) return;   // the flood's own pad run is exempt
        LaneType pick = open[Random.Range(0, open.Count)];
        var item = new SpawnableItem { prefab = jumpPadPrefab, category = SpawnCategory.Feature, allowedLane = LaneType.Any, weight = 1f };
        if (!Plan(item, pick, segmentDist)) { Count("pad: plan refused"); return; }
        Count("pad: placed"); if (!Baha.Floods(run)) MarkFeature(segmentDist - 14f, segmentDist + flight);
        float zoneTo = segmentDist + flight;
        // rooftop run: the jeepney's roof is 2.09 m, which the launch comes down to about 84-100% of the way through the flight. Centre the
        // roof there so the runner lands on it.
        if (wantRoof)
        {
            float launchZ = jumpPadPrefab.GetComponent<JumpPad>() != null ? jumpPadPrefab.GetComponent<JumpPad>().launchPointZ : .8f;
            float roofAt = segmentDist + launchZ + (flight - 8f) * .96f;
            var roofItem = new SpawnableItem { prefab = roofJeepneyPrefab, category = SpawnCategory.Obstacle, allowedLane = LaneType.Any, weight = 1f };
            allowInPadZone = true; bool wasJam = planningJam; planningJam = true;   // no jam column behind it: the next vehicle may be too tall to climb
            bool ok = Plan(roofItem, pick, roofAt);
            Count(ok ? "pad: roof jeepney placed" : "pad: roof jeepney refused");
            if (ok)
            {
                zoneTo = roofAt + 14f;   // keep the drop-off behind the roof clear too
                var combo = new PadCombo { jeepRel = roofAt - segmentDist, jeepY = TopHeight(roofJeepneyPrefab), side = 0 };
                // DON's idea: a taller stopped vehicle (bus, e-jeep...) in the next lane, so the runner can swipe from roof to roof
                LaneType busLane = pick == LaneType.Center ? LaneType.SameDirection : LaneType.Center;
                var tall = Random.value < padRoofBusChance ? PickTallParked() : null;
                if (tall != null)
                {
                    float busAt = roofAt + 2f; int bl = LaneIndex(busLane); bool free = !IsBlockedByNoSpawnZone(busLane, busAt);
                    foreach (var h in laneHazards) if (h.lane == bl && h.dist > roofAt - 8f && h.dist < roofAt + 12f) free = false;
                    if (free && Plan(tall, busLane, busAt))
                    {
                        combo.busRel = busAt - segmentDist; combo.busY = TopHeight(tall.prefab); combo.side = bl > LaneIndex(pick) ? 1 : -1;
                        padZones.Add(new PadZone { lane = bl, from = roofAt - 8f, to = roofAt + 14f });
                        coinBlocks.Add(new CoinBlock { lane = bl, at = roofAt, from = roofAt - 8f, to = roofAt + 14f });
                        Count("pad: roof bus placed");
                    }
                    else Count("pad: roof bus refused");
                }
                padCombos[item] = combo;
            }
            allowInPadZone = false; planningJam = wasJam;
        }
        // the parkour bit: a low parked vehicle under the middle of the arc (the launch flies ~3 m high, a car is ~1.5 m)
        {
            float launchZ = jumpPadPrefab.GetComponent<JumpPad>() != null ? jumpPadPrefab.GetComponent<JumpPad>().launchPointZ : .8f;
            var low = PickLowParked();
            if (low != null)
            {
                float midAt = segmentDist + launchZ + (flight - 8f) * .5f;
                allowInPadZone = true; bool wasJam2 = planningJam; planningJam = true;
                Count(Plan(low, pick, midAt) ? "pad: fly-over vehicle placed" : "pad: fly-over vehicle refused");
                allowInPadZone = false; planningJam = wasJam2;
            }
            else Count("pad: no low vehicle in this zone");
        }
        ShapeCoinsForPad(pick, segmentDist, zoneTo);
        padZones.Add(new PadZone { lane = LaneIndex(pick), from = segmentDist, to = zoneTo });
        coinBlocks.Add(new CoinBlock { lane = LaneIndex(pick), at = segmentDist, from = segmentDist - 4f, to = zoneTo });   // no ground coins under the air coins
        nextJumpPadAt = run + (Baha.Floods(run + 160f) ? Random.Range(160f, 230f) : Random.Range(jumpPadGapMin, jumpPadGapMax));   // 21 Nov: parkour over the stalled cars in the flood
    }

    /// <summary>DON (15 Nov): "the coins at the jump pad: I have the rainbow arc but it still has the straight flat line; I want to encourage the player to use the jump".
    /// 1) Remove every ground coin already planned OR already spawned in the pad lane under the flight (the coin trail runs ahead of the row planner, so the block
    /// alone came too late). 2) Lay a short straight lead-in of coins in front of the pad, so the line leads the runner INTO the pad and the air arc takes over.</summary>
    private bool InPadCoinFreeZone(PlannedCoin c)
    {
        if (padZones.Count == 0) return false;
        int lane = 0; float best = float.MaxValue;
        for (int i = 0; i < 3; i++) { float d = Mathf.Abs(LaneXByIndex(i) - c.x); if (d < best) { best = d; lane = i; } }
        foreach (var z in padZones)
            if (z.lane == lane && c.dist >= z.from - 16f && c.dist <= z.to) return true;
        return false;
    }

    private void ShapeCoinsForPad(LaneType lane, float segmentDist, float zoneTo)
    {
        if (playerController == null) return;
        int li = LaneIndex(lane); float laneX = LaneXByIndex(li);
        var keep = new List<PlannedCoin>();
        foreach (var c in plannedCoins)
            if (!(Mathf.Abs(c.x - laneX) < 1.3f && c.dist > segmentDist - 16f && c.dist < zoneTo)) keep.Add(c);   // also clears the old lead-in space: the new one replaces it
        float distance = playerController.CurrentDistance + (segmentDist - playerController.SegmentDistance);
        for (int k = 0; k < 4; k++)
        {
            var item = PickWeightedItem(CoinItems, null, distance, LaneType.Center);
            if (item == null) break;
            keep.Add(new PlannedCoin { item = item, dist = segmentDist - 5f - k * coinSpacing, x = laneX, y = item.heightOffset });
        }
        keep.Sort((a, b) => a.dist.CompareTo(b.dist));
        plannedCoins.Clear();
        foreach (var c in keep) plannedCoins.Enqueue(c);
        // pattern zones (MacArthur etc.) lay their own coin lines in a second queue: same clean-up there
        for (int n = patternCoins.Count; n > 0; n--)
        {
            var pc = patternCoins.Dequeue();
            if (!(Mathf.Abs(pc.x - laneX) < 1.3f && pc.dist > segmentDist - 16f && pc.dist < zoneTo)) patternCoins.Enqueue(pc);
        }
        // coins that already spawned in that stretch go back to the pool
        Vector3 padPos = GetSlotPosition(lane, segmentDist, 0f), f = playerController.ForwardDirection, r = playerController.RightDirection;
        float span = zoneTo - segmentDist;
        for (int n = activeObjects.Count - 1; n >= 0; n--)
        {
            var o = activeObjects[n];
            if (o == null || o.GetComponent<CoinCollectible>() == null) continue;
            Vector3 d = o.transform.position - padPos;
            float z = Vector3.Dot(d, f), x = Vector3.Dot(d, r);
            if (Mathf.Abs(x) < 1.3f && z > -16f && z < span) { activeObjects.RemoveAt(n); ReturnToPool(o); }
        }
        Count("pad: coins reshaped");
    }

    // ---- 21 Nov 2026 (DON: "add more decision making"; he picked Sorpresa box vs sure coins + Bilis or Ingat gates). Prefabs from Resources/Choice.
    [Header("Run choices (21 Nov)")]
    [SerializeField, Min(100f)] private float sorpresaFirstAt = 520f, sorpresaGapMin = 450f, sorpresaGapMax = 700f;
    [SerializeField, Min(100f)] private float choiceGateFirstAt = 800f, choiceGateGapMin = 700f, choiceGateGapMax = 1000f;
    private float nextSorpresaAt = -1f, nextChoiceGateAt = -1f;
    private GameObject sorpresaPrefab, bilisPrefab, ingatPrefab; private bool choicesLoaded;

    private void LoadChoices()
    {
        if (choicesLoaded) return;
        choicesLoaded = true;
        sorpresaPrefab = Resources.Load<GameObject>("Choice/Obs_Sorpresa");
        bilisPrefab = Resources.Load<GameObject>("Choice/Obs_GateBilis");
        ingatPrefab = Resources.Load<GameObject>("Choice/Obs_GateIngat");
    }

    /// <summary>True when [from, to] is clear of gates, risky stretches, pads/bridges, corners and (for the listed lanes) planned hazards.</summary>
    private bool ChoiceStretchClear(float from, float to, LaneType[] lanes, string what)
    {
        for (float d = from; d <= to; d += 6f)
        {
            if (InGateZone(d) || InRiskyZone(d)) { Count(what + ": gate or risky stretch near"); return false; }
            foreach (LaneType l in AllLanes)
            {
                if (IsBlockedByNoSpawnZone(l, d)) { Count(what + ": corner or no-spawn box"); return false; }
                if (padZones.Count > 0 && InPadZone(l, d)) { Count(what + ": pad or bridge near"); return false; }
            }
        }
        foreach (var h in laneHazards)
        {
            if (h.dist <= from || h.dist >= to) continue;
            foreach (var l in lanes) if (h.lane == LaneIndex(l)) { Count(what + ": hazards already planned"); return false; }
        }
        return true;
    }

    /// <summary>Removes planned, pattern and already-spawned coins in one lane between from and to, and blocks the trail there.</summary>
    private void ClearLaneCoins(int li, float from, float to, List<PlannedCoin> keep)
    {
        float x = LaneXByIndex(li);
        coinBlocks.Add(new CoinBlock { lane = li, at = from, from = from, to = to });
        keep.RemoveAll(c => Mathf.Abs(c.x - x) < 1.3f && c.dist > from && c.dist < to);
        for (int n = patternCoins.Count; n > 0; n--) { var pc = patternCoins.Dequeue(); if (!(Mathf.Abs(pc.x - x) < 1.3f && pc.dist > from && pc.dist < to)) patternCoins.Enqueue(pc); }
        // coins that already spawned there go back to the pool (the trail runs ahead of the rows)
        Vector3 o = playerController.SegmentOrigin, f = playerController.ForwardDirection, r = playerController.RightDirection;
        for (int n = activeObjects.Count - 1; n >= 0; n--)
        {
            var obj = activeObjects[n];
            if (obj == null || obj.GetComponent<CoinCollectible>() == null) continue;
            Vector3 d = obj.transform.position - o;
            float z = Vector3.Dot(d, f), xx = Vector3.Dot(d, r);
            if (Mathf.Abs(xx - x) < 1.3f && z > from && z < to) { activeObjects.RemoveAt(n); ReturnToPool(obj); }
        }
    }

    private void RequeueCoins(List<PlannedCoin> keep)
    {
        keep.Sort((a, b) => a.dist.CompareTo(b.dist));
        plannedCoins.Clear();
        foreach (var c in keep) plannedCoins.Enqueue(c);
    }

    private void SorpresaStep(float segmentDist, HashSet<LaneType> occupiedLanes)
    {
        if (playerController == null || testRunActive) return;
        LoadChoices();
        if (sorpresaPrefab == null) return;
        float run = RowRunDistance(segmentDist);
        if (nextSorpresaAt < 0f || nextSorpresaAt > run + sorpresaGapMax + 50f) nextSorpresaAt = run + sorpresaFirstAt * Random.Range(.85f, 1.15f);
        if (run < nextSorpresaAt) return;
        Count("sorpresa: due row");
        var pm = PowerUpManager.Instance;
        if (playerController.IsMotorcycleRiding || (pm != null && pm.IsMotorcycleActive)) { Count("sorpresa: kalesa ride"); return; }
        if (occupiedLanes.Count > 0) { Count("sorpresa: row has hazards"); return; }
        float at = segmentDist + 10f;
        var lanes = new[] { LaneType.Center, LaneType.SameDirection };
        if (!ChoiceStretchClear(at - 16f, at + 16f, lanes, "sorpresa")) return;
        if (!FeatureRoom(at - 16f, at + 14f, "sorpresa", run - nextSorpresaAt)) return;
        bool boxCentre = Random.value < .5f;
        LaneType boxLane = boxCentre ? LaneType.Center : LaneType.SameDirection, coinLane = boxCentre ? LaneType.SameDirection : LaneType.Center;
        var item = new SpawnableItem { prefab = sorpresaPrefab, category = SpawnCategory.Feature, allowedLane = LaneType.Any, weight = 1f, heightOffset = .9f };
        if (!Plan(item, boxLane, at)) { Count("sorpresa: plan refused"); return; }
        foreach (var l in lanes) padZones.Add(new PadZone { lane = LaneIndex(l), from = at - 14f, to = at + 12f });   // nothing else in either lane here
        var keep = new List<PlannedCoin>(plannedCoins);
        ClearLaneCoins(LaneIndex(boxLane), at - 16f, at + 14f, keep);
        ClearLaneCoins(LaneIndex(coinLane), at - 16f, at + 14f, keep);
        var coinItem = PickWeightedItem(CoinItems, null, run, LaneType.Center);
        if (coinItem != null)
            for (int k = 0; k < 9; k++) keep.Add(new PlannedCoin { item = coinItem, dist = at - 10f + k * coinSpacing, x = LaneXByIndex(LaneIndex(coinLane)), y = coinItem.heightOffset });   // the sure thing
        RequeueCoins(keep);
        Count("sorpresa: placed"); MarkFeature(at - 16f, at + 14f);
        nextSorpresaAt = run + Random.Range(sorpresaGapMin, sorpresaGapMax);
    }

    private void ChoiceGateStep(float segmentDist, HashSet<LaneType> occupiedLanes)
    {
        if (playerController == null || testRunActive) return;
        LoadChoices();
        if (bilisPrefab == null || ingatPrefab == null) return;
        float run = RowRunDistance(segmentDist);
        if (nextChoiceGateAt < 0f || nextChoiceGateAt > run + choiceGateGapMax + 50f) nextChoiceGateAt = run + choiceGateFirstAt * Random.Range(.85f, 1.15f);
        if (run < nextChoiceGateAt) return;
        Count("choice gate: due row");
        var pm = PowerUpManager.Instance;
        if (playerController.IsMotorcycleRiding || (pm != null && pm.IsMotorcycleActive) || Bilis.Active) { Count("choice gate: ride or bilis on"); return; }
        // 22 Nov polish: a 4.8 km test placed no Bilis/Ingat gates - waiting for a row that HAPPENS to be clean (and no oncoming car within 140 m)
        // almost never works in busy streets. Like the Pista games, the gates now reserve their stretch beyond the planning frontier, and Plan
        // refuses oncoming vehicles that would drive into it (pistaRunZones).
        float at = segmentDist + 58f;
        if (!ChoiceStretchClear(at - 26f, at + 26f, AllLanes, "choice gate")) return;
        if (!FeatureRoom(at - 26f, at + 26f, "choice gate", run - nextChoiceGateAt)) return;
        bool bilisLeft = Random.value < .5f;
        var bilis = new SpawnableItem { prefab = bilisPrefab, category = SpawnCategory.Feature, allowedLane = LaneType.Any, weight = 1f };
        var ingat = new SpawnableItem { prefab = ingatPrefab, category = SpawnCategory.Feature, allowedLane = LaneType.Any, weight = 1f };
        LaneType bl = bilisLeft ? LaneType.Incoming : LaneType.SameDirection, il = bilisLeft ? LaneType.SameDirection : LaneType.Incoming;
        if (!Plan(bilis, bl, at)) { Count("choice gate: plan refused"); return; }
        if (!Plan(ingat, il, at)) { Count("choice gate: plan refused"); return; }
        foreach (LaneType l in AllLanes) padZones.Add(new PadZone { lane = LaneIndex(l), from = at - 24f, to = at + 24f });   // a clean run-up to both arches, and room after them at Bilis speed
        gateZones.Add(new PadZone { lane = -1, from = at - 26f, to = at + 26f });                                              // 22 Nov: no hazard planned later lands in it either
        pistaRunZones.Add(new RunZone { from = RowRunDistance(at - 26f), to = RowRunDistance(at + 26f) });                      // and no oncoming car drives through it
        var keep = new List<PlannedCoin>(plannedCoins);
        foreach (LaneType l in AllLanes) ClearLaneCoins(LaneIndex(l), at - 26f, at + 10f, keep);
        var coinItem = PickWeightedItem(CoinItems, null, run, LaneType.Center);
        if (coinItem != null)
            foreach (var l in new[] { bl, il })
                for (int k = 0; k < 5; k++) keep.Add(new PlannedCoin { item = coinItem, dist = at - 14f + k * coinSpacing, x = LaneXByIndex(LaneIndex(l)), y = coinItem.heightOffset });   // short lead-ins into both arches
        RequeueCoins(keep);
        Count("choice gate: placed"); MarkFeature(at - 26f, at + 26f);
        nextChoiceGateAt = run + Random.Range(choiceGateGapMin, choiceGateGapMax);
    }

    // ---- 22 Nov 2026 (DON: "check for uncomfortable experiences, too much going on on the screen, hard to catch up"): a screen-load test found
    // 7 features in ~20 s (Palosebo + bridge on the same spot, sorpresa, gates, pad, Tanong gate, risky lanes, then the Barasoain showcase).
    // Every feature now needs FeatureGap metres of calm road from any other, and none may end within ShowcaseCalm metres before a landmark showcase.
    [Header("Feature spacing (22 Nov)")]
    [SerializeField, Min(0f)] private float featureGap = 120f, showcaseCalm = 150f;   // 150 m left no room for the bamboo bridge in a 4.2 km test
    private readonly List<RunZone> featureRuns = new List<RunZone>(); private RunZone gateFeatureMark;
    private float lastFeatureCheckRun = -1f;
    private LandmarkShowcaseTrigger[] showcaseTriggers;

    /// <summary>True when a feature covering [segFrom, segTo] (segment distance) keeps its distance from every other feature and from the next showcase.</summary>
    private bool FeatureRoom(float segFrom, float segTo, string what, float overdue = 0f)
    {
        float a = RowRunDistance(segFrom), b = RowRunDistance(segTo);
        // 22 Nov polish: a feature that has waited 300+ m past its due point only needs half the gap (the Bilis/Ingat gates were starved in a 3.7 km test)
        float gap = overdue > 300f ? featureGap * .5f : featureGap;
        if (playerController.CurrentDistance + 5f < lastFeatureCheckRun) featureRuns.Clear();   // a new run
        lastFeatureCheckRun = playerController.CurrentDistance;
        for (int i = featureRuns.Count - 1; i >= 0; i--)
        {
            if (featureRuns[i].to < playerController.CurrentDistance - featureGap) { featureRuns.RemoveAt(i); continue; }
            if (a < featureRuns[i].to + gap && b > featureRuns[i].from - gap) { Count(what + ": too close to another feature"); return false; }
        }
        if (showcaseCalm > 0f)
        {
            if (showcaseTriggers == null) showcaseTriggers = FindObjectsByType<LandmarkShowcaseTrigger>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            Vector3 o = playerController.SegmentOrigin, f = playerController.ForwardDirection, r = playerController.RightDirection;
            foreach (var t in showcaseTriggers)
            {
                if (t == null) continue;
                Vector3 d = t.transform.position - o;
                float z = Vector3.Dot(d, f), x = Vector3.Dot(d, r);
                if (Mathf.Abs(x) < 40f && z > segFrom - 20f && z < segTo + showcaseCalm) { Count(what + ": landmark showcase ahead"); return false; }
            }
        }
        return true;
    }
    private void MarkFeature(float segFrom, float segTo) => featureRuns.Add(new RunZone { from = RowRunDistance(segFrom), to = RowRunDistance(segTo) });

    // ---- 22 Nov 2026 (DON: "more interesting engaging interactive features, mini games"; he picked all four): the Pista mini-games
    // (Palosebo, Basag-Palayok, Pabitin, Patintero; see PistaGames.cs). One at a time: a due game reserves a clean stretch (no hazards, power-ups,
    // pads or oncoming traffic, no coin trail) and PistaGames builds its props and runs it.
    [Header("Pista mini-games (22 Nov)")]
    [SerializeField, Min(100f)] private float pistaFirstAt = 380f, pistaGapMin = 520f, pistaGapMax = 760f;
    private float nextPistaAt = -1f;
    private struct RunZone { public float from, to; }
    private readonly List<RunZone> pistaRunZones = new List<RunZone>();   // run-distance units, so a corner never shifts them

    /// <summary>True when an oncoming vehicle planned at 'dist' would drive into a Pista stretch.</summary>
    private bool PistaOncoming(float dist)
    {
        float run = RowRunDistance(dist);
        for (int i = pistaRunZones.Count - 1; i >= 0; i--)
        {
            if (pistaRunZones[i].to < playerController.CurrentDistance - 20f) { pistaRunZones.RemoveAt(i); continue; }
            if (run >= pistaRunZones[i].from && run <= pistaRunZones[i].to + 170f) return true;
        }
        return false;
    }

    private void PistaStep(float segmentDist, HashSet<LaneType> occupiedLanes)
    {
        if (playerController == null || testRunActive) return;
        PistaGames.Ensure();
        float run = RowRunDistance(segmentDist);
        if (nextPistaAt < 0f || nextPistaAt > run + pistaGapMax + 50f) { nextPistaAt = run + pistaFirstAt * Random.Range(.9f, 1.1f); pistaRunZones.Clear(); }   // a new run starts over
        if (run < nextPistaAt) return;
        if (!ThemedEvents.Earned(run)) { Count("pista: not earned yet"); return; }   // 28 Nov (DON: mini-games are the dessert - run first)
        Count("pista: due row");
        var pm = PowerUpManager.Instance;
        if (playerController.IsMotorcycleRiding || (pm != null && pm.IsMotorcycleActive) || Bilis.Active || PistaGames.Busy || ThemedEvents.Busy || RunMechanics.BonanzaSoon) { Count("pista: ride, bilis or a game on"); return; }
        var kind = PistaGames.PeekNext;
        // 22 Nov test: waiting for 145 m that HAPPEN to be clean placed one game in 3.2 km. Like the Tanong gate, the game now RESERVES its stretch
        // beyond the planning frontier (nothing is planned there yet), so only corners, no-spawn boxes, gates, risky stretches, pads and floods refuse it.
        float len = PistaGames.StretchLength(kind), at = segmentDist + 42f;
        // 1 Dec (DON: "another room of breather than just running"): after a SCREEN game, about 3 s of calm road - no hazards, no traffic,
        // a soft "HINGA MUNA" and a heart or smiley drawn in coins - before the run picks up again
        bool overlay = PistaGames.IsOverlay(kind);
        float breather = overlay ? Mathf.Max(40f, playerController.EffectiveForwardSpeed * 3f) : 0f, end = at + len + 15f + breather;
        if (Baha.Floods(run) || Baha.Floods(run + len + 80f + breather)) { Count("pista: baha"); return; }
        if (!ChoiceStretchClear(at - 30f, end, AllLanes, "pista")) return;
        if (!FeatureRoom(at - 30f, end, "pista", run - nextPistaAt)) return;
        MarkFeature(at - 30f, end);
        var zone = new PadZone { lane = -1, from = at - 30f, to = end };
        gateZones.Add(zone);
        foreach (LaneType l in AllLanes) padZones.Add(new PadZone { lane = LaneIndex(l), from = zone.from, to = zone.to });
        pistaRunZones.Add(new RunZone { from = RowRunDistance(zone.from), to = RowRunDistance(zone.to) });
        var keep = new List<PlannedCoin>(plannedCoins);
        float coinTo = overlay ? at + 62f : at + len + 6f;   // after a screen game: the breather shape, then the trail comes back
        foreach (LaneType l in AllLanes) ClearLaneCoins(LaneIndex(l), at - 26f, coinTo, keep);
        if (overlay) BreatherCoins(at + 16f, keep, run);
        // 30 Nov: no centre coin line over Luksong Baka any more: every lane is a choice now (kid sizes, the gold baka), the coins are on the kids
        RequeueCoins(keep);
        Vector3 o = playerController.SegmentOrigin + playerController.ForwardDirection * at; o.y = 0f;
        PistaGames.Instance.Place(kind, o, playerController.ForwardDirection, playerController.RightDirection, new[] { LaneXByIndex(0), LaneXByIndex(1), LaneXByIndex(2) });
        Count("pista: placed " + kind); ThemedEvents.MarkMiniGame(run);
        nextPistaAt = run + Random.Range(pistaGapMin, pistaGapMax);
    }

    /// <summary>1 Dec: a heart or a smiley drawn in coins on the calm road after a screen game (from 'at', about 40 m long - the runner camera
    /// squashes depth, so a shorter one reads as a blob - all three lanes wide).</summary>
    private void BreatherCoins(float at, List<PlannedCoin> keep, float run)
    {
        var coin = PickWeightedItem(CoinItems, null, run, LaneType.Center);
        if (coin == null) return;
        float half = Mathf.Abs(LaneXByIndex(2) - LaneXByIndex(0)) * .5f, mid = (LaneXByIndex(0) + LaneXByIndex(2)) * .5f, side = Mathf.Sign(LaneXByIndex(2) - LaneXByIndex(0));
        void Add(float u, float v) => keep.Add(new PlannedCoin { item = coin, dist = at + v, x = mid + side * u * half, y = coin.heightOffset });   // u: -1..1 across, v: metres ahead
        if (Random.value < .5f)
        {   // heart: the point comes first, the two lobes farther on (they read as the top from the runner's camera)
            for (int i = 0; i < 28; i++)
            {
                float t = i / 28f * Mathf.PI * 2f, sx = Mathf.Pow(Mathf.Sin(t), 3f), sy = (13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t) + 17f) / 29f;
                Add(sx * 1.05f, sy * 40f);
            }
        }
        else
        {   // smiley: a ring, two eyes far up, a smile near
            for (int i = 0; i < 22; i++) { float t = i / 22f * Mathf.PI * 2f; Add(Mathf.Cos(t) * 1.05f, 20f + Mathf.Sin(t) * 20f); }
            Add(-.4f, 29f); Add(.4f, 29f); Add(-.4f, 31.5f); Add(.4f, 31.5f);
            for (int i = 0; i < 7; i++) { float t = Mathf.Lerp(-1f, 1f, i / 6f); Add(t * .55f, 13f - (1f - t * t) * 5f); }
        }
    }

    // ---- 28 Nov 2026 (DON's Mini-Game Expansion Pack; reward = Heritage Keys; events THEMED BY PLACE and EARNED, both DON's picks):
    // the event for the current zone (ThemedEvents.KindForZone) RESERVES a clean stretch beyond the planning frontier like a Pista game
    // (no hazards, power-ups, pads or oncoming traffic, other coins cleared). Karatig/Kalesa get a gold coin trail along the guide's route;
    // Singkaban/Market/Band build their own pickups. Each kind at most once per themedRepeat metres; never before ThemedEvents.EarnAt.
    [Header("Themed mini-game events (28 Nov)")]
    [SerializeField, Min(200f)] private float themedRepeat = 2400f;
    private readonly Dictionary<ThemedKind, float> themedLastAt = new Dictionary<ThemedKind, float>();
    private float themedLastRunSeen;

    // ---- 28 Nov 2026 (the pack's "more interactive mechanics"; DON: "ok do it"): obstacle patterns that belong to a place. Traffic Light
    // Challenge on MacArthur, Market Cart Escape at the Public Market, Festival Parade on Paseo and the old-town streets. Same clean-stretch
    // reservation as the themed events; no reward and no earn gate (they are road, not dessert), but never before mechanicFirstAt.
    [Header("Road mechanics (28 Nov)")]
    [SerializeField, Min(100f)] private float mechanicFirstAt = 500f, mechanicGapMin = 650f, mechanicGapMax = 950f;
    private float nextMechanicAt = -1f;

    private void MechanicStep(float segmentDist, HashSet<LaneType> occupiedLanes)
    {
        if (playerController == null || testRunActive) return;
        RunMechanics.Ensure();
        float run = RowRunDistance(segmentDist);
        if (nextMechanicAt < 0f || nextMechanicAt > run + mechanicGapMax + 50f) nextMechanicAt = run + mechanicFirstAt * Random.Range(.9f, 1.1f);   // a new run
        if (run < nextMechanicAt) return;
        int zone = CurrentZone;
        bool market = activeProfile != null && activeProfile.name.Contains("PublicMarket");
        MechKind kind;
        if (market) kind = MechKind.MarketCart;
        else if (zone == 0 || zone == 1) kind = MechKind.TrafficLight;
        else if (zone == 2 || (zone >= 4 && zone <= 7)) kind = MechKind.Parade;
        else return;
        Count("mech: due row " + kind);
        var pm = PowerUpManager.Instance;
        if (playerController.IsMotorcycleRiding || (pm != null && pm.IsMotorcycleActive) || Bilis.Active || PistaGames.Busy || ThemedEvents.Busy || RunMechanics.Busy || RunMechanics.BonanzaSoon) { Count("mech: ride or another event on"); return; }
        float len = RunMechanics.StretchLength(kind), at = segmentDist + 42f;
        if (Baha.Floods(run) || Baha.Floods(run + len + 60f)) { Count("mech: baha"); return; }
        if (!ChoiceStretchClear(at - 20f, at + len + 10f, AllLanes, "mech " + kind)) return;
        if (!FeatureRoom(at - 20f, at + len + 10f, "mech " + kind, run - nextMechanicAt)) return;
        PlaceMechanicAt(kind, at, run);
    }

    private void PlaceMechanicAt(MechKind kind, float at, float run)
    {
        float len = RunMechanics.StretchLength(kind);
        MarkFeature(at - 20f, at + len + 10f);
        var zoneR = new PadZone { lane = -1, from = at - 20f, to = at + len + 10f };
        gateZones.Add(zoneR);
        foreach (LaneType l in AllLanes) padZones.Add(new PadZone { lane = LaneIndex(l), from = zoneR.from, to = zoneR.to });
        pistaRunZones.Add(new RunZone { from = RowRunDistance(zoneR.from), to = RowRunDistance(zoneR.to) });
        var keep = new List<PlannedCoin>(plannedCoins);
        foreach (LaneType l in AllLanes) ClearLaneCoins(LaneIndex(l), at - 16f, at + len + 6f, keep);
        float[] laneX = { LaneXByIndex(0), LaneXByIndex(1), LaneXByIndex(2) };
        int green = Random.Range(0, 3);
        var coin = PickWeightedItem(CoinItems, null, run, LaneType.Center);
        if (coin != null)
        {
            if (kind == MechKind.TrafficLight)   // the green lane carries the coins (they show the way)
                for (float a = 6f; a < len - 4f; a += coinSpacing) keep.Add(new PlannedCoin { item = coin, dist = at + a, x = laneX[green], y = coin.heightOffset });
            else if (kind == MechKind.MarketCart)   // the left lane stays open past both carts
                for (float a = 20f; a < len - 4f; a += coinSpacing) keep.Add(new PlannedCoin { item = coin, dist = at + a, x = laneX[0], y = coin.heightOffset });
        }
        RequeueCoins(keep);
        Vector3 o = playerController.SegmentOrigin + playerController.ForwardDirection * at; o.y = 0f;
        RunMechanics.Instance.Place(kind, o, playerController.ForwardDirection, playerController.RightDirection, laneX, green);
        Count("mech: placed " + kind);
        nextMechanicAt = run + Random.Range(mechanicGapMin, mechanicGapMax);
    }

    /// <summary>29 Nov (Pista Bonanza): keep the next 'metres' of road clean (no hazards, power-ups, pads, oncoming traffic) and clear what is
    /// already standing in the lanes there. Returns a coin prefab for the bonus coins (null if the zone has none).</summary>
    public GameObject ReserveBonusRoad(float metres)
    {
        if (playerController == null) return null;
        float from = playerController.SegmentDistance - 5f, to = playerController.SegmentDistance + metres;
        gateZones.Add(new PadZone { lane = -1, from = from, to = to });
        foreach (LaneType l in AllLanes) padZones.Add(new PadZone { lane = LaneIndex(l), from = from, to = to });
        float run = playerController.CurrentDistance;
        pistaRunZones.Add(new RunZone { from = run - 5f, to = run + metres });
        var keep = new List<PlannedCoin>(plannedCoins);
        foreach (LaneType l in AllLanes) ClearLaneCoins(LaneIndex(l), from, to, keep);
        RequeueCoins(keep);
        // already spawned hazards in the lanes ahead go away with a poof (never scenery, coins or pickups)
        Vector3 pos = playerController.transform.position, fw = playerController.ForwardDirection, rt = playerController.RightDirection;
        Vector3 centre = pos - rt * ((playerController.CurrentLaneIndex - 1) * playerController.LaneDistance);
        for (int i = activeObjects.Count - 1; i >= 0; i--)
        {
            var o = activeObjects[i]; if (o == null || !o.activeInHierarchy) continue;
            if (o.GetComponentInChildren<CoinCollectible>(true) != null || o.GetComponentInChildren<PowerUpPickup>(true) != null || o.GetComponentInChildren<HeritageKeyPickup>(true) != null) continue;
            if (!o.CompareTag("Obstacle") && o.GetComponent<VehicleMover>() == null) continue;
            float ahead = Vector3.Dot(o.transform.position - pos, fw);
            if (ahead < 2f || ahead > metres || Mathf.Abs(Vector3.Dot(o.transform.position - centre, rt)) > playerController.LaneDistance * 1.5f + .6f) continue;
            PoofFx.PlayFor(o); CollectObject(o);
        }
        var coin = PickWeightedItem(CoinItems, null, run, LaneType.Center);
        return coin != null ? coin.prefab : null;
    }

    // ---- 29 Nov 2026 (DON, re-demo): DemoShortcuts places any mini-game / road mechanic right now, ~40 m ahead, on the same path the
    // real schedule uses (zones, coin trail). It skips the earn-it-first and zone rules. Returns null when placed, else why not.
    public const float DemoAhead = 40f;
    /// <summary>Metres from the runner to where nothing may be built before the next corner (huge on a long straight).</summary>
    public float MetresToCorner => playerController != null ? lastCornerLimit - playerController.SegmentDistance : 1e6f;
    public string DemoThemed(ThemedKind kind)
    {
        string why = DemoRoom(ThemedEvents.StretchLength(kind), out float at); if (why != null) return why;
        ThemedEvents.Ensure();
        PlaceThemedAt(kind, at, playerController.CurrentDistance);
        Count("demo: themed " + kind);
        return null;
    }
    public string DemoMechanic(MechKind kind)
    {
        string why = DemoRoom(RunMechanics.StretchLength(kind), out float at); if (why != null) return why;
        RunMechanics.Ensure();
        PlaceMechanicAt(kind, at, playerController.CurrentDistance);
        Count("demo: mech " + kind);
        return null;
    }
    /// <summary>10 Dec 2026 (DON: "tumbang preso, sipa... dapat kasama sa demo buttons"): a Pista game ~40 m ahead, same zones, coin
    /// clearing and breather as PistaStep.</summary>
    public string DemoPista(PistaKind kind)
    {
        PistaGames.Ensure();
        if (PistaGames.Instance != null) PistaGames.Instance.DemoDropRoadGame();   // a scheduled road game ahead must not block the DEMO press
        bool overlay = PistaGames.IsOverlay(kind);
        float len = PistaGames.StretchLength(kind);
        float breather = overlay ? Mathf.Max(40f, playerController != null ? playerController.EffectiveForwardSpeed * 3f : 40f) : 0f;
        string why = DemoRoom(len + 15f + breather, out float at); if (why != null) return why;
        float end = at + len + 15f + breather;
        var zone = new PadZone { lane = -1, from = at - 30f, to = end };
        gateZones.Add(zone);
        foreach (LaneType l in AllLanes) padZones.Add(new PadZone { lane = LaneIndex(l), from = zone.from, to = zone.to });
        pistaRunZones.Add(new RunZone { from = RowRunDistance(zone.from), to = RowRunDistance(zone.to) });
        var keep = new List<PlannedCoin>(plannedCoins);
        float coinTo = overlay ? at + 62f : at + len + 6f;
        foreach (LaneType l in AllLanes) ClearLaneCoins(LaneIndex(l), at - 26f, coinTo, keep);
        if (overlay) BreatherCoins(at + 16f, keep, RowRunDistance(at));
        RequeueCoins(keep);
        Vector3 o = playerController.SegmentOrigin + playerController.ForwardDirection * at; o.y = 0f;
        PistaGames.Instance.Place(kind, o, playerController.ForwardDirection, playerController.RightDirection, new[] { LaneXByIndex(0), LaneXByIndex(1), LaneXByIndex(2) });
        Count("demo: pista " + kind); ThemedEvents.MarkMiniGame(playerController.CurrentDistance);
        return null;
    }
    /// <summary>10 Dec 2026 (DEMO): ends whatever event is running (not an open screen game) so the pressed one plays now.</summary>
    public static void DemoClearRoad()
    {
        if (PistaGames.OverlayOpen) return;
        if (ThemedEvents.Instance != null) ThemedEvents.Instance.DemoStop();
        if (RunMechanics.Instance != null) RunMechanics.Instance.DemoStop();
        if (PistaGames.Instance != null) PistaGames.Instance.DemoDropRoadGame();
    }
    /// <summary>10 Dec 2026 (DEMO): Tanong gates booked or standing in the demo stretch are dropped (never one whose question has begun).</summary>
    private void DemoDropGates(float from, float to)
    {
        DropGateReservation();
        for (int i = gateZones.Count - 1; i >= 0; i--) if (gateZones[i].to >= from && gateZones[i].from <= to) gateZones.RemoveAt(i);
        for (int n = plannedSpawns.Count; n > 0; n--)
        {
            var q = plannedSpawns.Dequeue();
            if (q.dist > from && q.dist < to && q.item != null && q.item.prefab != null && q.item.prefab.GetComponentInChildren<TanongGate>(true) != null) continue;
            plannedSpawns.Enqueue(q);
        }
        Vector3 so = playerController.SegmentOrigin, fw = playerController.ForwardDirection;
        for (int i = activeObjects.Count - 1; i >= 0; i--)
        {
            var o = activeObjects[i]; if (o == null || !o.activeInHierarchy) continue;
            var g = o.GetComponentInChildren<TanongGate>(); if (g == null || g.DemoStarted) continue;
            float z = Vector3.Dot(o.transform.position - so, fw);
            if (z < playerController.SegmentDistance - 5f || z > to) continue;
            PoofFx.PlayFor(o); CollectObject(o);
        }
    }
    private string DemoRoom(float len, out float at)
    {
        at = 0f;
        if (playerController == null || playerController.IsGameOver) return "no run";
        var pm = PowerUpManager.Instance;
        if (playerController.IsMotorcycleRiding || (pm != null && pm.IsMotorcycleActive)) return "ride is on";
        DemoClearRoad();   // 10 Dec (DON: "imidietly plays it no matter what"): running events, unplayed road games and gates ahead go
        if (ThemedEvents.Busy || RunMechanics.Busy || PistaGames.Busy || RunMechanics.BonanzaSoon) return "another event is on";
        float s0 = playerController.SegmentDistance;
        at = s0 + DemoAhead;
        float from = at - 20f, to = at + len + 10f;
        DemoDropGates(from - 30f, to + 30f);
        if (to > lastCornerLimit) return "corner";
        if (Baha.Floods(playerController.CurrentDistance + DemoAhead + len + 20f)) return "flood";
        // no-spawn boxes (the flyover sky run, corners, hand-placed set pieces): wait until the road past them is free
        for (float d = from; d <= to; d += 8f) foreach (LaneType l in AllLanes) if (IsBlockedByNoSpawnZone(l, d)) return "set piece";
        for (float d = from; d <= to; d += 8f) if (InGateZone(d)) return "Tanong gate ahead";   // 1 Dec: the DEMO picker never drops an event onto a booked gate
        // planned hazards and features in the stretch are dropped; built ones poof (never coins, power-ups or keys)
        for (int n = plannedSpawns.Count; n > 0; n--)
        {
            var q = plannedSpawns.Dequeue();
            if (q.dist > from - 5f && q.dist < to + 5f && q.item.category != SpawnCategory.PowerUp) continue;
            plannedSpawns.Enqueue(q);
        }
        Vector3 so = playerController.SegmentOrigin, fw = playerController.ForwardDirection, rt = playerController.RightDirection;
        for (int i = activeObjects.Count - 1; i >= 0; i--)
        {
            var o = activeObjects[i]; if (o == null || !o.activeInHierarchy) continue;
            if (o.GetComponentInChildren<CoinCollectible>(true) != null || o.GetComponentInChildren<PowerUpPickup>(true) != null || o.GetComponentInChildren<HeritageKeyPickup>(true) != null) continue;
            var mover = o.GetComponent<VehicleMover>();
            if (!o.CompareTag("Obstacle") && mover == null) continue;
            Vector3 d = o.transform.position - so;
            float z = Vector3.Dot(d, fw); bool oncoming = mover != null && mover.FacesPlayer && !mover.IsParked;
            if (z < s0 + 2f || z > (oncoming ? to + 90f : to) || Mathf.Abs(Vector3.Dot(d, rt)) > playerController.LaneDistance * 1.5f + .6f) continue;
            PoofFx.PlayFor(o); CollectObject(o);
        }
        return null;
    }

    /// <summary>True while this place's themed event is earned, due and not yet run this lap (and none is running).</summary>
    private bool ThemedOwedHere(float segmentDist)
    {
        if (playerController == null || testRunActive || ThemedEvents.Busy) return false;
        float run = RowRunDistance(segmentDist);
        if (!ThemedEvents.Earned(run)) return false;
        bool market = activeProfile != null && activeProfile.name.Contains("PublicMarket");
        if (!ThemedEvents.KindForZone(CurrentZone, market, out var kind)) return false;
        if (themedLastAt.TryGetValue(kind, out float last) && run - last < themedRepeat) return false;
        // owed, but no clean stretch for ThemedGiveUp metres (short old-town streets, floods): give up this lap so the Pista games and
        // the other features get the road again (an 11.7 km test placed no Pista game while Band stayed owed)
        if (!themedOwedSince.TryGetValue(kind, out float since) || since > run || run - since > themedRepeat) { themedOwedSince[kind] = run; since = run; }
        if (run - since > ThemedGiveUp) { themedLastAt[kind] = run; Count("themed: gave up " + kind); return false; }
        return true;
    }
    private readonly Dictionary<ThemedKind, float> themedOwedSince = new Dictionary<ThemedKind, float>();
    private const float ThemedGiveUp = 350f;

    private void ThemedEventStep(float segmentDist, HashSet<LaneType> occupiedLanes)
    {
        if (playerController == null || testRunActive) return;
        ThemedEvents.Ensure();
        float run = RowRunDistance(segmentDist);
        if (run + 50f < themedLastRunSeen) { themedLastAt.Clear(); themedOwedSince.Clear(); }   // a new run
        themedLastRunSeen = run;
        if (!ThemedEvents.Earned(run)) return;
        bool market = activeProfile != null && activeProfile.name.Contains("PublicMarket");
        if (!ThemedEvents.KindForZone(CurrentZone, market, out var kind)) return;
        if (themedLastAt.TryGetValue(kind, out float last) && run - last < themedRepeat) return;
        Count("themed: due row " + kind);
        var pm = PowerUpManager.Instance;
        if (playerController.IsMotorcycleRiding || (pm != null && pm.IsMotorcycleActive) || Bilis.Active || PistaGames.Busy || ThemedEvents.Busy || RunMechanics.BonanzaSoon) { Count("themed: ride, bilis or another event on"); return; }
        float len = ThemedEvents.StretchLength(kind), at = segmentDist + 42f;
        if (Baha.Floods(run) || Baha.Floods(run + len + 80f)) { Count("themed: baha"); return; }
        if (!ChoiceStretchClear(at - 20f, at + len + 10f, AllLanes, "themed " + kind)) return;
        if (!FeatureRoom(at - 20f, at + len + 10f, "themed " + kind, 400f)) return;   // overdue: half the usual feature gap
        PlaceThemedAt(kind, at, run);
    }

    private void PlaceThemedAt(ThemedKind kind, float at, float run)
    {
        float len = ThemedEvents.StretchLength(kind);
        MarkFeature(at - 20f, at + len + 10f);
        var zone = new PadZone { lane = -1, from = at - 20f, to = at + len + 10f };
        gateZones.Add(zone);
        foreach (LaneType l in AllLanes) padZones.Add(new PadZone { lane = LaneIndex(l), from = zone.from, to = zone.to });
        pistaRunZones.Add(new RunZone { from = RowRunDistance(zone.from), to = RowRunDistance(zone.to) });   // keeps oncoming traffic out too
        var keep = new List<PlannedCoin>(plannedCoins);
        foreach (LaneType l in AllLanes) ClearLaneCoins(LaneIndex(l), at - 26f, at + len + 6f, keep);
        float[] laneX = { LaneXByIndex(0), LaneXByIndex(1), LaneXByIndex(2) };
        int n = 0;
        if (ThemedEvents.UsesCoinTrail(kind))
        {
            var coin = PickWeightedItem(CoinItems, null, run, LaneType.Center);
            if (coin != null)
                for (float a = 4f; a < len; a += ThemedEvents.TrailSpacing, n++)
                    keep.Add(new PlannedCoin { item = coin, dist = at + a, x = ThemedEvents.TrailX(a, laneX), y = coin.heightOffset });
        }
        RequeueCoins(keep);
        Vector3 o = playerController.SegmentOrigin + playerController.ForwardDirection * at; o.y = 0f;
        ThemedEvents.Instance.Place(kind, o, playerController.ForwardDirection, playerController.RightDirection, laneX, n);
        ThemedEvents.MarkMiniGame(run);
        themedLastAt[kind] = run;
        Count("themed: placed " + kind);
    }

    // ---- 21 Nov 2026 (DON: "shortcut alleys" -> the bamboo bridge): a ramp in one lane climbs onto a 60 m bamboo walkway full of coins (one small gap
    // to jump). Take it = the high route; swipe away = stay on the road. Loaded from Resources/Bridge/Obs_BambooBridge (no scene field needed).
    [Header("Bamboo bridge (21 Nov)")]
    [SerializeField, Min(100f)] private float bridgeFirstAt = 650f, bridgeGapMin = 600f, bridgeGapMax = 900f;
    private float nextBridgeAt = -1f; private GameObject bridgePrefab; private bool bridgeLoaded;

    private void BridgeStep(float segmentDist, HashSet<LaneType> occupiedLanes)
    {
        if (playerController == null || testRunActive) return;
        if (!bridgeLoaded) { bridgeLoaded = true; bridgePrefab = Resources.Load<GameObject>("Bridge/Obs_BambooBridge"); }
        if (bridgePrefab == null) return;
        float run = RowRunDistance(segmentDist);
        if (nextBridgeAt < 0f || nextBridgeAt > run + bridgeGapMax + 50f) nextBridgeAt = run + bridgeFirstAt * Random.Range(.85f, 1.15f);   // a new run starts the distance over
        if (run < nextBridgeAt) return;
        Count("bridge: due row");
        var pm = PowerUpManager.Instance;
        if (playerController.IsMotorcycleRiding || (pm != null && pm.IsMotorcycleActive)) { Count("bridge: kalesa ride"); return; }
        float len = BambooBridge.Length, from = segmentDist - 12f, to = segmentDist + len + 6f;
        for (float d = from; d <= to; d += 8f)
        {
            if (InGateZone(d) || InRiskyZone(d)) { Count("bridge: gate or risky stretch near"); return; }
            foreach (LaneType l in AllLanes) if (IsBlockedByNoSpawnZone(l, d)) { Count("bridge: corner or no-spawn box"); return; }
        }
        if (!FeatureRoom(from, to, "bridge", run - nextBridgeAt)) return;
        bool macArthur = PatternLibrary.IsMacArthur(CurrentZone);
        var open = new List<LaneType>();
        foreach (var lane in macArthur ? new[] { LaneType.SameDirection } : new[] { LaneType.Center, LaneType.SameDirection })
        {
            if (occupiedLanes.Contains(lane)) continue;
            int li = LaneIndex(lane); bool clear = !BlockedByJam(lane, segmentDist) && !BlockedByJam(lane, segmentDist + len);
            foreach (var h in laneHazards) if (clear && h.lane == li && h.dist > from && h.dist < to) clear = false;
            if (clear && padZones.Count > 0) for (float d = from; d <= to && clear; d += 8f) if (InPadZone(lane, d)) clear = false;
            if (clear) open.Add(lane);
        }
        if (open.Count == 0) { Count("bridge: no open lane"); return; }
        LaneType pick = open[Random.Range(0, open.Count)];
        var item = new SpawnableItem { prefab = bridgePrefab, category = SpawnCategory.Feature, allowedLane = LaneType.Any, weight = 1f };
        if (!Plan(item, pick, segmentDist)) { Count("bridge: plan refused"); return; }
        int pl = LaneIndex(pick);
        padZones.Add(new PadZone { lane = pl, from = from, to = to });   // nothing else in that lane: under the deck stays clear and the ramp is never blocked
        // coins: a lead-in on the road, then a dense line up the ramp and along the deck, arcing over the gap
        float cFrom = segmentDist - 14f, cTo = to;
        coinBlocks.Add(new CoinBlock { lane = pl, at = segmentDist, from = cFrom, to = cTo });
        var keep = new List<PlannedCoin>();
        float laneX = LaneXByIndex(pl);
        foreach (var c in plannedCoins) if (!(Mathf.Abs(c.x - laneX) < 1.3f && c.dist > cFrom && c.dist < cTo)) keep.Add(c);
        for (int n = patternCoins.Count; n > 0; n--) { var pc = patternCoins.Dequeue(); if (!(Mathf.Abs(pc.x - laneX) < 1.3f && pc.dist > cFrom && pc.dist < cTo)) patternCoins.Enqueue(pc); }
        var coinItem = PickWeightedItem(CoinItems, null, run, LaneType.Center);
        if (coinItem != null)
            for (float z = -10f; z < len - 1f; z += coinSpacing)
            {
                float y = coinItem.heightOffset + BambooBridge.HeightAt(z);
                if (z > BambooBridge.GapFrom - 3f && z < BambooBridge.GapTo + 3f)
                {
                    float u = Mathf.InverseLerp(BambooBridge.GapFrom - 3f, BambooBridge.GapTo + 3f, z);
                    y += 1.6f * Mathf.Sin(u * Mathf.PI);   // jump the gap
                }
                keep.Add(new PlannedCoin { item = coinItem, dist = segmentDist + z, x = laneX, y = y });
            }
        keep.Sort((a, b) => a.dist.CompareTo(b.dist));
        plannedCoins.Clear();
        foreach (var c in keep) plannedCoins.Enqueue(c);
        Count("bridge: placed"); MarkFeature(from, to);
        nextBridgeAt = run + Random.Range(bridgeGapMin, bridgeGapMax);
    }

    // ---- 21 Nov 2026 (DON: "more decision making"): RISKY vs SAFE lanes. Every riskyGapMin-Max metres a ~75 m stretch where ONE lane (centre or right,
    // never the oncoming lane) carries golden coins worth 3 each that arc over 2-3 jumpable/slidable obstacles, while the other two lanes are kept free of
    // hazards (and of coins). A floating "x3 GINTO!" tag marks the lane as it comes into view, so the player chooses: safe, or the gold.
    [Header("Risky lane (21 Nov)")]
    [SerializeField, Min(100f)] private float riskyFirstAt = 420f, riskyGapMin = 380f, riskyGapMax = 600f;
    private const float RiskyLead = 14f, RiskyLength = 75f, RiskyOncomingReach = 140f;
    private float nextRiskyAt = -1f;
    private struct RiskyZone { public int lane; public float from, to; }
    private readonly List<RiskyZone> riskyZones = new List<RiskyZone>();
    private bool allowInRisky;

    /// <summary>True when 'dist' falls in a risky stretch (extended by 'after' metres, used for oncoming traffic that would drive back through it).</summary>
    private bool InRiskyZone(float dist, float after = 0f)
    {
        for (int i = riskyZones.Count - 1; i >= 0; i--)
        {
            if (riskyZones[i].to < playerController.SegmentDistance - 30f) { riskyZones.RemoveAt(i); continue; }
            if (dist >= riskyZones[i].from && dist <= riskyZones[i].to + after) return true;
        }
        return false;
    }

    /// <summary>Ground obstacles from this zone's lists that can be jumped over or slid under (no vehicles, nothing that blocks the lane).</summary>
    private List<SpawnableItem> RiskyObstacles()
    {
        var found = new List<SpawnableItem>();
        foreach (var it in CenterLaneObstacles ?? new List<SpawnableItem>())
        {
            if (it == null || it.prefab == null || it.category != SpawnCategory.Obstacle || it.prefab.GetComponent<VehicleMover>() != null) continue;
            if (SpawnPolicy.IsBlockedFromSpawning(it.prefab.name) || SpawnPolicy.IsRare(it.prefab.name)) continue;
            if (TopHeight(it.prefab) <= jumpableMaxHeight || SlideUnderClearance(it.prefab) >= slideClearanceNeeded) found.Add(it);
        }
        return found;
    }

    private void RiskyLaneStep(float segmentDist, HashSet<LaneType> occupiedLanes)
    {
        if (playerController == null || testRunActive) return;
        float run = RowRunDistance(segmentDist);
        if (nextRiskyAt < 0f || nextRiskyAt > run + riskyGapMax + 50f) { nextRiskyAt = run + riskyFirstAt * Random.Range(.85f, 1.15f); riskyZones.Clear(); }   // a new run starts the distance over
        if (run < nextRiskyAt) return;
        Count("risky: due row");
        var pm = PowerUpManager.Instance;
        if (playerController.IsMotorcycleRiding || (pm != null && pm.IsMotorcycleActive)) { Count("risky: kalesa ride"); return; }
        if (occupiedLanes.Count > 0) { Count("risky: row has hazards"); return; }
        float from = segmentDist + RiskyLead, to = from + RiskyLength;
        for (float d = from - 10f; d <= to + 10f; d += 8f)
        {
            if (InGateZone(d)) { Count("risky: gate near"); return; }
            if (padZones.Count > 0 && (InPadZone(LaneType.Incoming, d) || InPadZone(LaneType.Center, d) || InPadZone(LaneType.SameDirection, d))) { Count("risky: pad near"); return; }
            foreach (LaneType l in AllLanes) if (IsBlockedByNoSpawnZone(l, d)) { Count("risky: corner or no-spawn box"); return; }
        }
        // the stretch must start empty: nothing already planned in it, and no oncoming vehicle that would drive back through it
        foreach (var h in laneHazards)
        {
            if (h.dist > from - 14f && h.dist < to + 8f) { Count("risky: hazards already planned"); return; }
            if (h.incoming && h.vehicle && h.dist >= from && h.dist < to + RiskyOncomingReach) { Count("risky: oncoming traffic"); return; }
        }
        if (!FeatureRoom(from - 10f, to + 6f, "risky", run - nextRiskyAt)) return;
        var obstacles = RiskyObstacles();
        if (obstacles.Count == 0) { Count("risky: no jumpable obstacle in zone"); nextRiskyAt = run + 120f; return; }
        bool macArthur = PatternLibrary.IsMacArthur(CurrentZone);
        LaneType lane = macArthur || Random.value < .5f ? LaneType.SameDirection : LaneType.Center;
        int li = LaneIndex(lane);
        var zone = new RiskyZone { lane = li, from = from - 10f, to = to + 6f };
        riskyZones.Add(zone);
        // the obstacles: 2-3 in the gold lane, spaced so each one can be cleared on its own
        var placed = new List<KeyValuePair<float, bool>>();   // dist, jumpable
        float[] spots = Random.value < .5f ? new[] { from + 12f, from + 38f, from + 64f } : new[] { from + 18f, from + 52f };
        allowInRisky = true; bool wasJam = planningJam; planningJam = true;   // no jam columns behind them
        foreach (float d in spots)
        {
            var ob = obstacles[Random.Range(0, obstacles.Count)];
            if (Plan(ob, lane, d)) placed.Add(new KeyValuePair<float, bool>(d, TopHeight(ob.prefab) <= jumpableMaxHeight));
        }
        allowInRisky = false; planningJam = wasJam;
        if (placed.Count == 0) { riskyZones.Remove(zone); Count("risky: obstacles refused"); nextRiskyAt = run + 60f; return; }
        // coins: every lane in the stretch is emptied, then the gold line is laid in the risky lane only
        float cFrom = from - 6f, cTo = to + 4f;
        for (int l = 0; l < 3; l++) coinBlocks.Add(new CoinBlock { lane = l, at = from, from = cFrom, to = cTo });
        var keep = new List<PlannedCoin>();
        foreach (var c in plannedCoins) if (c.dist < cFrom || c.dist > cTo) keep.Add(c);
        for (int n = patternCoins.Count; n > 0; n--) { var pc = patternCoins.Dequeue(); if (pc.dist < cFrom || pc.dist > cTo) patternCoins.Enqueue(pc); }
        Vector3 startPos = GetSlotPosition(LaneType.Center, cFrom, 0f), f = playerController.ForwardDirection;
        for (int n = activeObjects.Count - 1; n >= 0; n--)
        {
            var o = activeObjects[n];
            if (o == null || o.GetComponent<CoinCollectible>() == null) continue;
            float z = Vector3.Dot(o.transform.position - startPos, f);
            if (z > 0f && z < cTo - cFrom) { activeObjects.RemoveAt(n); ReturnToPool(o); }
        }
        var coinItem = PickWeightedItem(CoinItems, null, run, LaneType.Center);
        if (coinItem != null)
        {
            float x = LaneXByIndex(li); bool first = true;
            for (float d = from - 4f; d <= to; d += coinSpacing)
            {
                float y = coinItem.heightOffset; bool skip = false;
                foreach (var p in placed)
                {
                    float dd = Mathf.Abs(d - p.Key);
                    if (dd >= 3.4f) continue;
                    if (p.Value) y = coinItem.heightOffset + 1.7f * (1f - (dd / 3.4f) * (dd / 3.4f));   // an arc over a jumpable one: jump for the gold
                    else skip = true;                                                                   // a slide bar: the gap under it stays clear
                }
                if (skip) continue;
                keep.Add(new PlannedCoin { item = coinItem, dist = d, x = x, y = y, golden = true, lead = first });
                first = false;
            }
        }
        keep.Sort((a, b) => a.dist.CompareTo(b.dist));
        plannedCoins.Clear();
        foreach (var c in keep) plannedCoins.Enqueue(c);
        Count("risky: placed"); MarkFeature(from - 10f, to + 6f);
        nextRiskyAt = run + Random.Range(riskyGapMin, riskyGapMax);
    }

    // ---- 15 Nov 2026 (gameplay pack 2): Tanong Gate. A question gate across all three lanes; the runner answers by the lane they run through.
    [Header("Tanong Gate (15 Nov)")]
    [Tooltip("Pooled gate prefab (Obs_TanongGate). Empty = no gates")]
    [SerializeField] private GameObject tanongGatePrefab;
    [SerializeField, Min(100f)] private float tanongFirstAt = 300f, tanongGapMin = 650f, tanongGapMax = 950f;   // 15 Nov balance: a gate every ~30-45 s of running (each one is an 8 s slow-mo), first one after ~300 m
    private float nextTanongAt = -1f;

    private void TanongGateStep(float segmentDist, HashSet<LaneType> occupiedLanes)
    {
        if (tanongGatePrefab == null || playerController == null || testRunActive) return;
        float run = RowRunDistance(segmentDist);
        if (nextTanongAt < 0f || nextTanongAt > run + tanongGapMax + 50f) { nextTanongAt = run + tanongFirstAt * Random.Range(.85f, 1.15f); gateZones.Clear(); lastGateRun = lastPowerUpEffectEndRun = lastPowerUpRun = -1f; gateReservedRun = -1f; }   // a new run starts the distance over
        if (run < nextTanongAt) return;
        Count("gate: due row");
        // 1 Dec (DON's screenshot: a Tanong Gate rose in the middle of the Singkaban event): never reserve or raise a gate while any event runs
        if (ThemedEvents.Busy || PistaGames.Busy || RunMechanics.Busy) { Count("gate: another event on"); DropGateReservation(); return; }
        var pm = PowerUpManager.Instance;
        if (playerController.IsMotorcycleRiding || (pm != null && pm.IsMotorcycleActive)) { Count("gate: kalesa ride"); DropGateReservation(); return; }
        // 21 Nov: a 170 s test run placed only 5 gates in 9.2 km (gaps up to 2.7 km): waiting for a row that HAPPENS to be clean almost never works in busy
        // streets. Now a due gate first RESERVES a stretch GateReserveLead metres ahead: from then on Plan refuses hazards, vehicles, pads and power-ups
        // there ("tanong gate clean zone"), and the gate is placed when the planner reaches that row.
        if (gateReservedRun < 0f)
        {
            if (lastPowerUpEffectEndRun > 0f && lastPowerUpRun < run && lastPowerUpEffectEndRun + PowerUpGateGap > run + GateReserveLead - GateCleanBefore) { Count("gate: power-up effect not over"); return; }
            float at = segmentDist + GateReserveLead;
            foreach (var z in padZones) if (z.from < at + 30f && z.to > at - GateCleanBefore) at = Mathf.Max(at, z.to + GateCleanBefore + 5f);   // never over a jump pad flight
            for (int tries = 0; tries < 20 && (IsBlockedByNoSpawnZone(LaneType.Incoming, at) || IsBlockedByNoSpawnZone(LaneType.Center, at) || IsBlockedByNoSpawnZone(LaneType.SameDirection, at)); tries++) at += 10f;   // and not on a no-spawn box (a corner, a landmark)
            if (!FeatureRoom(at - GateCleanBefore, at + GateCleanAfter, "gate")) return;
            MarkFeature(at - GateCleanBefore, at + GateCleanAfter); gateFeatureMark = featureRuns[featureRuns.Count - 1];
            gateReservedRun = run + (at - segmentDist);
            reservedZone = new PadZone { lane = -1, from = at - GateCleanBefore, to = at + GateCleanAfter + 8f };
            gateZones.Add(reservedZone);
            ClearCoinsForGate(at);
            Count("gate: reserved ahead");
            return;
        }
        if (run < gateReservedRun) return;
        if (run > gateReservedRun + 60f) { Count("gate: reservation missed"); DropGateReservation(); return; }   // e.g. a corner changed the segment: reserve again
        // all three lanes must be open around the gate: no row of its own, no no-spawn box, no jam, no hazard just before or after, no jump pad flight
        foreach (LaneType lane in AllLanes)
        {
            if (occupiedLanes.Contains(lane)) { Count("gate: lane has a row"); return; }   // (the next row tries again, still inside the reserved zone)
            if (IsBlockedByNoSpawnZone(lane, segmentDist)) { Count("gate: no-spawn zone"); return; }
            if (BlockedByJam(lane, segmentDist) || BlockedByJam(lane, segmentDist + 20f)) { Count("gate: jam"); return; }
        }
        // DON: "a pattern, no spawn near the gate so it is clean". Nothing may stand in the 45 m before it (where the question is read) or the 22 m after it,
        // and no oncoming vehicle may be on its way through it.
        foreach (var h in laneHazards)
        {
            if (h.dist > segmentDist - GateCleanBefore && h.dist < segmentDist + GateCleanAfter) { Count("gate: hazard nearby"); return; }
            if (h.incoming && h.dist > segmentDist - GateCleanBefore && h.dist < segmentDist + 90f) { Count("gate: oncoming vehicle"); return; }
        }
        foreach (var z in padZones) if (z.from < segmentDist + 30f && z.to > segmentDist - GateCleanBefore) { Count("gate: jump pad near"); return; }
        // the last planned power-up's effect (and any running one) must be over, with PowerUpGateGap metres of calm, before the gate
        if (lastPowerUpEffectEndRun > 0f && lastPowerUpRun < run && lastPowerUpEffectEndRun + PowerUpGateGap > run - GateCleanBefore) { Count("gate: power-up effect not over"); return; }
        var activePm = PowerUpManager.Instance;
        if (activePm != null && activePm.LongestTimedRemaining() * Mathf.Max(14f, RunnerSpeed) * 1.25f + PowerUpGateGap > run - playerController.CurrentDistance - GateCleanBefore) { Count("gate: a power-up is running"); return; }
        var item = new SpawnableItem { prefab = tanongGatePrefab, category = SpawnCategory.Feature, allowedLane = LaneType.Any, weight = 1f };
        if (!Plan(item, LaneType.Center, segmentDist)) { Count("gate: plan refused"); return; }
        Count("gate: placed");
        gateReservedRun = -1f;   // the reserved zone stays in gateZones as part of this gate's clean zone
        // keep vehicles and obstacles out of the gate's space, and ground coins out of the signs
        gateZones.Add(new PadZone { lane = -1, from = segmentDist - GateCleanBefore, to = segmentDist + GateCleanAfter });
        lastGateRun = run;
        ClearCoinsForGate(segmentDist);   // 21 Nov: again at placement (a corner clears coin blocks, and trails may have spawned meanwhile)
        nextTanongAt = run + Random.Range(tanongGapMin, tanongGapMax) - GateReserveLead;   // the next one reserves GateReserveLead ahead, so the gap stays 650-950 m
    }

    private const float GateCleanBefore = 45f, GateCleanAfter = 22f, GateReserveLead = 75f;
    private float gateReservedRun = -1f; private PadZone reservedZone;
    /// <summary>21 Nov: no ground coins in the 45 m before a gate (a coin line into one sign gave the answer away). Blocks new ones and drops planned ones.</summary>
    private void ClearCoinsForGate(float at)
    {
        float from = at - GateCleanBefore, to = at + 8f;
        for (int li = 0; li < 3; li++) coinBlocks.Add(new CoinBlock { lane = li, at = at, from = from, to = to });
        for (int n = plannedCoins.Count; n > 0; n--) { var c = plannedCoins.Dequeue(); if (c.dist < from || c.dist > to) plannedCoins.Enqueue(c); }
        for (int n = patternCoins.Count; n > 0; n--) { var c = patternCoins.Dequeue(); if (c.dist < from || c.dist > to) patternCoins.Enqueue(c); }
        // coins that already spawned there go back to the pool (the trail planner runs ahead of the rows)
        Vector3 gatePos = GetSlotPosition(LaneType.Center, at, 0f), f = playerController.ForwardDirection;
        for (int n = activeObjects.Count - 1; n >= 0; n--)
        {
            var o = activeObjects[n];
            if (o == null || o.GetComponent<CoinCollectible>() == null) continue;
            float z = Vector3.Dot(o.transform.position - gatePos, f);
            if (z > -GateCleanBefore && z < 8f) { activeObjects.RemoveAt(n); ReturnToPool(o); }
        }
    }

    private void DropGateReservation()
    {
        if (gateReservedRun < 0f) return;
        gateZones.Remove(reservedZone); gateReservedRun = -1f;
        featureRuns.Remove(gateFeatureMark);   // 22 Nov: a dropped reservation no longer holds feature space
    }
    // power-ups and gates keep apart: a gate waits until the last power-up's effect has ended, and a power-up is not planned where it would still run at a gate
    private const float PowerUpGateGap = 60f;
    private float lastGateRun = -1f, lastPowerUpEffectEndRun = -1f, lastPowerUpRun = -1f;

    /// <summary>Metres the runner covers while this power-up lasts (a boost makes it a little further).</summary>
    private float PowerUpEffectLength(SpawnableItem item)
    {
        var pk = item != null && item.prefab != null ? item.prefab.GetComponent<PowerUpPickup>() : null;
        var pm = PowerUpManager.Instance;
        if (pk == null || pm == null) return 0f;
        if (pk.Type == PowerUpType.HintCandle) return 0f;   // it exists FOR the gate
        return Mathf.Max(pm.GetDurationFor(pk.Type), 3f) * Mathf.Max(14f, RunnerSpeed) * 1.25f;
    }
    private readonly List<PadZone> gateZones = new List<PadZone>();
    /// <summary>True when anything but a coin planned at 'dist' would land inside a Tanong Gate's clean zone (all lanes).</summary>
    private bool InGateZone(float dist)
    {
        for (int i = gateZones.Count - 1; i >= 0; i--)
        {
            if (gateZones[i].to < playerController.SegmentDistance - 30f) { gateZones.RemoveAt(i); continue; }
            if (dist >= gateZones[i].from && dist <= gateZones[i].to) return true;
        }
        return false;
    }

    private void PowerUpStep(float segmentDist, float distance, HashSet<LaneType> occupiedLanes)
    {
        // 28 Nov: the expansion-pack event of this place comes first (ThemedEvents.cs). While it is still owed here this lap, the Pista games
        // and the other road features wait, so they do not take the clean stretch it needs (an 8.9 km test placed none of them before this).
        ThemedEventStep(segmentDist, occupiedLanes);
        if (!ThemedOwedHere(segmentDist))
        {
            PistaStep(segmentDist, occupiedLanes);       // 22 Nov: the Pista mini-games (reserves first, so the others keep out of its stretch)
            MechanicStep(segmentDist, occupiedLanes);    // 28 Nov: traffic lights, market carts, festival parade (RunMechanics.cs)
            RiskyLaneStep(segmentDist, occupiedLanes);   // 21 Nov: risky vs safe lanes
            BridgeStep(segmentDist, occupiedLanes);      // 21 Nov: the bamboo bridge shortcut
            SorpresaStep(segmentDist, occupiedLanes);    // 21 Nov: sorpresa box vs sure coins
            ChoiceGateStep(segmentDist, occupiedLanes);  // 21 Nov: Bilis or Ingat gates
            JumpPadStep(segmentDist, occupiedLanes);
        }
        TanongGateStep(segmentDist, occupiedLanes);
        // 4. Power-up - spacing gated, only in a lane nothing else has claimed this row.
        float currentPowerUpChance = Mathf.Min(
            PowerUpChance + (distance / 100f) * PowerUpChanceRamp,
            MaxPowerUpChance
        );

        // TEMP (DON 25 Oct): one Kalesa pickup right at the start of every run, for testing the sitting ride.
        if (false && testKalesaAtStart && !testKalesaPlaced)   // 28 Oct: DON asked to remove the Kalesa that was placed at the start of every run
        {
            foreach (LaneType lane in new[] { LaneType.Center, LaneType.Incoming, LaneType.SameDirection })
            {
                if (occupiedLanes.Contains(lane) || IsBlockedByNoSpawnZone(lane, segmentDist)) continue;
                var kalesa = PowerUpItems?.Find(i => i.prefab != null && i.prefab.GetComponent<PowerUpPickup>() != null
                    && i.prefab.GetComponent<PowerUpPickup>().Type == PowerUpType.Motorcycle);
                if (kalesa == null) break;
                Plan(kalesa, lane, segmentDist);
                lastPowerUpSegmentDistance = segmentDist;
                testKalesaPlaced = true;
                return;
            }
        }

        if (useLegacyPowerUpChance)
        {
            if (segmentDist - lastPowerUpSegmentDistance < MinPowerUpSpacing || Random.value >= currentPowerUpChance) return;
        }
        else if (!PowerUpDue(segmentDist)) return;

        var openLanes = new List<LaneType>();
        foreach (LaneType lane in AllLanes)
        {
            if (occupiedLanes.Contains(lane)) continue;
            if (IsBlockedByNoSpawnZone(lane, segmentDist)) continue;
            if (!useLegacyPowerUpChance && !PowerUpLaneClear(lane, segmentDist)) continue;   // never inside or right beside a hazard
            openLanes.Add(lane);
        }
        if (openLanes.Count == 0) return;   // still pending: the next safe row tries again
        LaneType pick = openLanes[Random.Range(0, openLanes.Count)];
        var item = useLegacyPowerUpChance ? PickWeightedItem(PowerUpItems, null, distance, pick) : PickScheduledPowerUp(distance, pick);
        if (item == null) return;
        // 15 Nov (DON: "the power-up distance ends before the gates and the patterns spawn"): a power-up is not planned where its effect would still be running when a gate
        // arrives. L = how far the runner travels while it lasts; PowerUpGateGap more metres of calm after it.
        float puRun = RowRunDistance(segmentDist), puLen = PowerUpEffectLength(item);
        if (nextTanongAt > 0f && puRun + puLen + PowerUpGateGap > nextTanongAt) { Count("power-up: waits for the gate"); return; }   // also while a due gate is still waiting for a safe row, or the gate would never find a window
        if (lastGateRun > 0f && puRun < lastGateRun && puRun + puLen + PowerUpGateGap > lastGateRun - GateCleanBefore) { Count("power-up: would run into a gate"); return; }
        if (!Plan(item, pick, segmentDist)) return;
        lastPowerUpEffectEndRun = puRun + puLen; lastPowerUpRun = puRun;
        lastPowerUpSegmentDistance = segmentDist;
        debugPowerUpRows++;
        Rewards.PowerUpPlaced(RowRunDistance(segmentDist));   // a missed one is not replaced
        var pickup = item.prefab.GetComponent<PowerUpPickup>();
        if (pickup != null) lastPowerUpType = pickup.Type;
    }

    // ---- 7 Nov: power-up opportunities every 250-400 m of run distance (DON's brief), pending until a safe row is found
    [Header("Power-up schedule (7 Nov)")]
    [Tooltip("OFF (default) = one power-up opportunity every Gap Min-Max metres, kept pending through corners, showcases and unsafe rows. ON = the old per-row chance.")]
    [SerializeField] private bool useLegacyPowerUpChance = false;
    [SerializeField, Min(50f)] private float powerUpGapMin = 250f, powerUpGapMax = 400f;
    [Tooltip("A Heritage Key that is due takes priority: a power-up waits up to this many metres for it")]
    [SerializeField, Min(0f)] private float keyPriorityWindow = 150f;
    [Tooltip("A power-up and a key are never placed closer than this (m)")]
    [SerializeField, Min(0f)] private float rewardSeparation = 20f;
    private PowerUpType? lastPowerUpType;
    private RewardSchedule rewards;
    /// <summary>When keys and power-ups are due (pure C#, shared with the offline simulation). Created per run from the Inspector values.</summary>
    private RewardSchedule Rewards
    {
        get
        {
            if (rewards == null) NewRewardSchedule();
            return rewards;
        }
    }
    private void NewRewardSchedule()
    {
        rewards = new RewardSchedule(Random.Range(1, int.MaxValue))
        {
            FirstKeyMin = keyFirstMin, FirstKeyMax = keyFirstMax, KeyGapMin = keySpacingMin, KeyGapMax = keySpacingMax,
            PowerUpGapMin = powerUpGapMin, PowerUpGapMax = powerUpGapMax, KeyPriorityWindow = keyPriorityWindow, Separation = rewardSeparation,
            KeysEnabled = heritageRelics,
        };
        rewards.Reset();
    }
    public float NextPowerUpAt => Rewards.NextPowerUpAt;
    public float NextHeritageKeyAt => Rewards.NextKeyAt;

    private float RowRunDistance(float segmentDist) => playerController.CurrentDistance + (segmentDist - playerController.SegmentDistance);

    private bool PowerUpDue(float segmentDist)
    {
        // the key goes first when both are due, nothing within the separation of a key, and a Kalesa ride holds the power-up back
        var pm = PowerUpManager.Instance;
        bool ride = playerController.IsMotorcycleRiding || (pm != null && pm.IsMotorcycleActive);
        Rewards.KeysEnabled = heritageRelics;
        return Rewards.PowerUpDue(RowRunDistance(segmentDist), ride);
    }

    private bool PowerUpLaneClear(LaneType lane, float segmentDist)
    {
        int li = LaneIndex(lane);
        foreach (var h in laneHazards) if (h.lane == li && Mathf.Abs(h.dist - segmentDist) < 14f) return false;
        if (BlockedByJam(lane, segmentDist)) return false;
        return true;
    }

    private readonly List<SpawnableItem> powerUpBuffer = new List<SpawnableItem>();
    /// <summary>Balanced pick from the existing weights: never a power-up whose effect is running, the same type twice running only when nothing
    /// else is eligible, and no Kalesa while Inipit Rush is on (two speed effects).</summary>
    private SpawnableItem PickScheduledPowerUp(float distance, LaneType lane)
    {
        var pool = PowerUpItems;
        if (pool == null || pool.Count == 0) return null;
        var pm = PowerUpManager.Instance;
        powerUpBuffer.Clear();
        for (int pass = 0; pass < 2 && powerUpBuffer.Count == 0; pass++)
        {
            foreach (var it in pool)
            {
                if (it == null || it.prefab == null) continue;
                if (it.allowedLane != LaneType.Any && it.allowedLane != lane) continue;
                if (it.minDistanceToUnlock > distance || IsUnavailableKalesa(it)) continue;
                var pu = it.prefab.GetComponent<PowerUpPickup>();
                if (pu != null && pu.Type == PowerUpType.SiestaTime) continue;   // 15 Nov (DON: "the time power-up looks like nonsense"): Siesta Time no longer spawns (code kept)
                if (pu != null && pm != null && pm.IsActive(pu.Type)) continue;
                if (pu != null && pu.Type == PowerUpType.Motorcycle && pm != null && pm.IsCobraActive) continue;
                bool repeat = pu != null && lastPowerUpType.HasValue && pu.Type == lastPowerUpType.Value;
                if (pass == 0 && repeat) continue;
                powerUpBuffer.Add(it);
            }
        }
        if (powerUpBuffer.Count == 0) return null;
        return PickFrom(powerUpBuffer);
    }

    /// <summary>A planned power-up that will never be built (dropped at a corner or a zone change) is still owed: it becomes pending again.</summary>
    private void RestorePendingPowerUp(PlannedSpawn p)
    {
        if (p.item == null || p.item.category != SpawnCategory.PowerUp || playerController == null || testRunActive) return;
        Rewards.PowerUpLost(playerController.CurrentDistance);
    }
    private void RestorePendingPowerUps() { foreach (var q in plannedSpawns) RestorePendingPowerUp(q); }

    // ================= PATTERN DIRECTOR (28 Oct 2026) =================
    // In a zone whose profile ticks Use Pattern Director, obstacle rows come from authored patterns (PatternLibrary) instead of the random
    // row picker. Every gap is validated for reachability (PatternValidator); coins, power-ups, no-spawn zones and stumble rules stay as they are.

    [Header("Pattern Director (zones whose profile enables it)")]
    [Tooltip("Keeps a record of every directed row (for the Editor validation tools). Cheap; capped.")]
    [SerializeField] private bool recordDirectorLog = true;

    private PatternDirector director;
    private float directorGapMeters = 20f;
    private readonly Queue<PlannedCoin> patternCoins = new Queue<PlannedCoin>();
    private readonly List<SpawnableItem> palLow = new List<SpawnableItem>(), palHigh = new List<SpawnableItem>(), palWall = new List<SpawnableItem>(),
        palPit = new List<SpawnableItem>(), palBand = new List<SpawnableItem>();
    // 7 Nov: road-works hazards, used only by construction patterns
    private readonly List<SpawnableItem> conLow = new List<SpawnableItem>(), conHigh = new List<SpawnableItem>(), conWall = new List<SpawnableItem>(),
        conPit = new List<SpawnableItem>();
    private ZoneProfile paletteFor; private bool paletteBuilt;

    public struct DirectedRowLog { public float dist, speed, gapAfterMeters; public PRow cells; public string pattern; public int zone; public bool moving; }
    public readonly List<DirectedRowLog> DirectorLog = new List<DirectedRowLog>();
    public string DirectorCurrentPattern => director != null ? director.CurrentPattern : null;
    public PatternDirector DirectorInstance => director;

    private bool DirectorActive => activeProfile != null && activeProfile.usePatternDirector && playerController != null
        && !(activeProfile.patternDirectorSkipZones != null && LandmarkZoneManager.Instance != null
             && System.Array.IndexOf(activeProfile.patternDirectorSkipZones, LandmarkZoneManager.Instance.CurrentZoneIndex) >= 0);

    private PatternValidator.Timings PatternTimings() => new PatternValidator.Timings
    {
        laneChange = playerController.LaneChangeDuration, reaction = reactionTime,
        jumpAir = playerController.JumpAirTime, slide = playerController.SlideDuration,
    };

    private void BuildPalette()
    {
        if (paletteBuilt && paletteFor == activeProfile) return;
        paletteBuilt = true; paletteFor = activeProfile;
        palLow.Clear(); palHigh.Clear(); palWall.Clear(); palPit.Clear(); palBand.Clear();
        conLow.Clear(); conHigh.Clear(); conWall.Clear(); conPit.Clear();
        var list = CenterLaneObstacles;
        if (list == null) return;
        foreach (var it in list)
        {
            if (it == null || it.prefab == null) continue;
            // 7 Nov: excluded (produce, marching band) and scenery-only prefabs are never gameplay hazards
            if (SpawnPolicy.IsBlockedFromSpawning(it.prefab.name)) continue;
            bool con = SpawnPolicy.IsConstruction(it.prefab.name);
            // a trip hazard that stands up (cone barrier, jersey barrier) is a jump obstacle whose miss is a stumble;
            // a flat one (pothole, excavation) is a Pit
            bool flatTrip = IsStumbleHazard(it) && !SpawnPolicy.IsStandingTripBarrier(it.prefab.name);
            var low = con ? conLow : palLow; var high = con ? conHigh : palHigh; var wall = con ? conWall : palWall; var pit = con ? conPit : palPit;
            if (flatTrip) pit.Add(it);
            else if (TopHeight(it.prefab) <= jumpableMaxHeight || SpawnPolicy.IsStandingTripBarrier(it.prefab.name)) low.Add(it);   // 8 Nov: stalls trip at 1 m though their canopy is tall
            else if (IsStumbleHazard(it)) pit.Add(it);
            else if (SlideUnderClearance(it.prefab) >= slideClearanceNeeded) high.Add(it);
            else wall.Add(it);
        }
    }

    private SpawnableItem PickFrom(List<SpawnableItem> pool, SpawnableItem avoid = null)
    {
        if (pool == null || pool.Count == 0) return null;
        float total = 0f;
        foreach (var it in pool) if (it != avoid || pool.Count == 1) total += Mathf.Max(.01f, it.weight);
        float roll = Random.Range(0f, total);
        foreach (var it in pool)
        {
            if (it == avoid && pool.Count > 1) continue;
            roll -= Mathf.Max(.01f, it.weight);
            if (roll <= 0f) return it;
        }
        return pool[pool.Count - 1];
    }

    private static LaneType LaneOf(int i) => i == 0 ? LaneType.Incoming : i == 2 ? LaneType.SameDirection : LaneType.Center;

    // 1 Nov: a wall (bus, roller, any vehicle) never shares a row with a jump-over or slide-under item. Next to a wall the other lanes are
    // either plain walls too (one lane stays open) or empty, so the runner just changes lane - never a forced jump or slide beside a wall.
    private bool IsWallItem(SpawnableItem it)
    {
        if (it.category == SpawnCategory.Vehicle) return true;
        if (it.category != SpawnCategory.Obstacle || it.prefab == null) return false;
        return TopHeight(it.prefab) > jumpableMaxHeight && SlideUnderClearance(it.prefab) < slideClearanceNeeded && !IsStumbleHazard(it);
    }

    private void DropJumpSlideBesideWall(List<KeyValuePair<LaneType, SpawnableItem>> picks)
    {
        bool anyWall = false;
        foreach (var p in picks) if (IsWallItem(p.Value)) { anyWall = true; break; }
        if (!anyWall) return;
        picks.RemoveAll(p => !IsWallItem(p.Value));
        if (picks.Count >= 3) picks.RemoveAt(Random.Range(0, picks.Count));   // 3 Nov: a row of three walls has no way through - one lane stays open
    }

    private SpawnableItem PickDirectedItem(PCell cell, int laneIdx, bool moving, SpawnableItem lastWall, bool construction = false)
    {
        bool mac = PatternLibrary.IsMacArthur(CurrentZone);
        switch (cell)
        {
            case PCell.Band: return null;   // 7 Nov: the marching band is excluded from gameplay
            case PCell.Wall:
            {
                // 7 Nov: no moving vehicle where the profile forbids traffic (the Public Market)
                bool traffic = moving && !ForbidTraffic;
                if (traffic && laneIdx == 0 && IncomingLaneVehicles.Count > 0 && Random.value < .6f) return PickTraffic(IncomingLaneVehicles, mac);
                if (traffic && laneIdx == 2 && SameDirectionVehicles.Count > 0 && Random.value < .6f) return PickTraffic(SameDirectionVehicles, mac);
                // 8 Nov: MacArthur's only walls are stopped vehicles, which may not stand in the centre lane, so every centre wall used to
                // vanish (empty road). A barrier stands there instead (it can also be jumped, so the row only gets easier than validated).
                // 8 Nov (DON: "too many barriers"): DON's Singkaban arch stands there now when the zone has it (it can also be slid under or
                // dodged, so the row only gets easier than validated); a barrier only when there is no arch
                if (mac && laneIdx == 1) return palHigh.Count > 0 ? PickFrom(palHigh) : PickFrom(palLow);
                return construction && conWall.Count > 0 ? PickFrom(conWall) : PickFrom(palWall, lastWall);
            }
            case PCell.High: return construction && conHigh.Count > 0 ? PickFrom(conHigh) : PickFrom(palHigh);
            // 3 Nov: moving traffic by lane - the left lane is always oncoming, the right lane always same-way; never the centre
            case PCell.Traffic:
                if (ForbidTraffic) return null;
                return laneIdx == 0 && IncomingLaneVehicles.Count > 0 ? PickTraffic(IncomingLaneVehicles, mac)
                     : laneIdx == 2 && SameDirectionVehicles.Count > 0 ? PickTraffic(SameDirectionVehicles, mac) : null;
            case PCell.Pit:
            {
                var it = construction && conPit.Count > 0 ? PickFrom(conPit) : PickFrom(palPit);
                return it ?? PickFrom(palLow);
            }
            case PCell.Low:
                // 7 Nov: a Low cell is a real jump obstacle. Potholes come only from Pit cells (rare, marked patterns)
                return construction && conLow.Count > 0 && Random.value < .5f ? PickFrom(conLow) : PickFrom(palLow);
        }
        return null;
    }

    private int CurrentZone
    {
        get
        {
            int zone = LandmarkZoneManager.Instance != null ? LandmarkZoneManager.Instance.CurrentZoneIndex : 0;
            return activeProfile != null && activeProfile.directorZoneOverride >= 0 ? activeProfile.directorZoneOverride : zone;
        }
    }
    private bool ForbidTraffic => activeProfile != null && activeProfile.forbidMovingTraffic;

    // 7 Nov (DON): MacArthur traffic is 65% regular jeepneys, 30% e-jeeps, 5% buses, from the zone's own models. Other roads pick as before.
    private readonly List<SpawnableItem> kindBuffer = new List<SpawnableItem>();
    private readonly float[] kindShares = new float[4];
    private SpawnableItem PickTraffic(List<SpawnableItem> pool, bool macArthur)
    {
        if (!macArthur) return PickFrom(pool);
        float total = 0f;
        for (int k = 0; k < kindShares.Length; k++) kindShares[k] = 0f;
        foreach (var it in pool)
        {
            if (it == null || it.prefab == null) continue;
            var k = SpawnPolicy.KindOf(it.prefab.name, VehicleLength(it.prefab));
            kindShares[(int)k] = SpawnPolicy.KindShare(k);
        }
        foreach (var f in kindShares) total += f;
        if (total <= 0f) return PickFrom(pool);
        float roll = Random.value * total;
        int kind = 0;
        for (; kind < 2; kind++) { roll -= kindShares[kind]; if (roll <= 0f) break; }
        while (kindShares[kind] <= 0f && kind > 0) kind--;
        kindBuffer.Clear();
        foreach (var it in pool)
            if (it != null && it.prefab != null && (int)SpawnPolicy.KindOf(it.prefab.name, VehicleLength(it.prefab)) == kind) kindBuffer.Add(it);
        return kindBuffer.Count > 0 ? PickFrom(kindBuffer) : null;
    }

    private void SpawnDirectedRow(float segmentDist, HashSet<LaneType> occupied)
    {
        BuildPalette();
        if (director == null) director = new PatternDirector(Random.Range(1, int.MaxValue), PatternTimings());
        float speed = Mathf.Max(8f, playerController.CurrentForwardSpeed * playerController.ActiveSpeedMultiplier);
        int zone = LandmarkZoneManager.Instance != null ? LandmarkZoneManager.Instance.CurrentZoneIndex : 0;
        if (activeProfile.directorZoneOverride >= 0) zone = activeProfile.directorZoneOverride;   // the Public Market has its own pattern set
        var pal = new PatternDirector.Palette
        {
            low = palLow.Count > 0, high = palHigh.Count > 0, wall = palWall.Count > 0, pit = palPit.Count > 0, band = false,
            vehicles = !ForbidTraffic && IncomingLaneVehicles.Count > 0 && SameDirectionVehicles.Count > 0,
            parked = HasParkedVehicles(),
            construction = conLow.Count + conHigh.Count + conWall.Count + conPit.Count > 0,
        };
        director.RestScale = activeProfile != null ? activeProfile.patternRestScale : 1f;
        var row = director.Next(playerController.CurrentDistance, speed, zone, pal);
        directorGapMeters = Mathf.Max(5f, row.gapAfterSec * speed * 1.04f);
        bool hasNext = director.PeekNext(out var nextRow);
        // the validator already proved this row: no random jam extension and no jam lane rule on top of it
        planningJam = true;

        var placedBlocked = new bool[3]; var placedJump = new bool[3]; var placedSlide = new bool[3];
        bool any = false;
        SpawnableItem lastWall = null;
        bool rowHasWall = false;
        for (int w = 0; w < 3; w++) if (row.cells[w] == PCell.Wall || row.cells[w] == PCell.Band) rowHasWall = true;
        for (int i = 0; i < 3; i++)
        {
            PCell cell = row.cells[i];
            if (cell == PCell.Open || cell == PCell.Cover) continue;
            LaneType lane = LaneOf(i);
            if (cell == PCell.Column)
            {
                if (PlaceColumnRow(i, segmentDist, hasNext && nextRow.cells[i] == PCell.Column ? segmentDist + directorGapMeters : segmentDist))
                { occupied.Add(lane); placedBlocked[i] = true; any = true; }
                continue;
            }
            if (cell == PCell.Traffic) Count("traffic cell");   // 8 Nov diagnostics: traffic asked for vs placed
            if (IsBlockedByNoSpawnZone(lane, segmentDist)) { Count("directed cell in NoSpawn " + NoSpawnNameAt(lane, segmentDist)); continue; }
            var item = PickDirectedItem(cell, i, row.moving, lastWall, row.construction);
            if (item == null) { Count("directed cell: no prefab"); continue; }
            if (cell == PCell.Wall && item.category == SpawnCategory.Obstacle) lastWall = item;
            if (rowHasWall && !row.mixedWallRow && !IsWallItem(item) && cell != PCell.Band && cell != PCell.Wall) { Count("jump/slide beside wall"); continue; }   // nothing to jump or slide beside a wall (a Wall cell's stand-in stays)
            // 7 Nov: a same-way vehicle drives away from the runner, so it is planned earlier: built at Spawn Ahead, it is overtaken where
            // the pattern put it, which is where the validator checked it (planned against actual arrival time)
            float at = segmentDist;
            if (item.category == SpawnCategory.Vehicle && lane == LaneType.SameDirection) at = SameWayPlanDistance(item, segmentDist, speed);
            if (!Plan(item, lane, at)) continue;
            if (cell == PCell.Traffic) Count("traffic cell placed");
            lastUsedPerLane[lane] = item;
            occupied.Add(lane);
            if (cell == PCell.Band) { occupied.Add(LaneType.Center); placedBlocked[1] = true; }
            placedBlocked[i] = true; any = true;
            if (item.category == SpawnCategory.Obstacle)
            {
                placedJump[i] = TopHeight(item.prefab) <= jumpableMaxHeight || IsStumbleHazard(item);
                placedSlide[i] = SlideUnderClearance(item.prefab) >= slideClearanceNeeded;
            }
        }
        if (any)
        {
            lastObstacleRowDist = segmentDist;
            for (int k = 0; k < 3; k++) { lastRowBlocked[k] = placedBlocked[k]; lastRowJump[k] = placedJump[k]; lastRowSlide[k] = placedSlide[k]; }
            debugObstacleRows++;
        }
        planningJam = false;
        for (int i = 0; i < 3; i++) if (row.cells[i] != PCell.Column) columnFront[i] = float.NaN;   // a column ends where its lane stops saying Column

        if (row.cells.coinLane >= 0)
        {
            // 8 Nov (DON: "ang gulo dito", coins in all three lanes at once): the coin line stays in the lane it is already in while that lane
            // is open here and in the next row, and only moves to the pattern's lane when something is coming in it. Fewer, longer lines.
            int lane = CoinLaneFor(row.cells, hasNext, nextRow.cells, coinLaneMemory);
            int next = -1;
            if (hasNext) { bool hasAfter = director.PeekNext(1, out var after); next = CoinLaneFor(nextRow.cells, hasAfter, after.cells, lane); }
            bool authored = lane == row.cells.coinLane;
            AddPatternCoins(lane, segmentDist, directorGapMeters, row.cells[lane], authored && row.cells.coinArc, speed, row.last, next);
            coinLaneMemory = lane;
        }
        if (row.relicPrize) PlaceRelicPrize(row.cells.coinLane >= 0 ? row.cells.coinLane : 1, segmentDist + 9f);

        if (recordDirectorLog && DirectorLog.Count < 800)
            DirectorLog.Add(new DirectedRowLog { dist = segmentDist, speed = speed, gapAfterMeters = directorGapMeters, cells = row.cells, pattern = row.pattern, zone = zone, moving = row.moving });
    }

    /// <summary>Same-way vehicle speed as SpawnItem sets it: never above SameWaySpeedRatio of the runner.</summary>
    private float SameWaySpeed(SpawnableItem item, float runnerSpeed)
    {
        float multiplier = Mathf.Min(1f + (playerController.CurrentDistance / 100f) * VehicleSpeedRamp, MaxVehicleSpeedMultiplier);
        return Mathf.Min(item.baseSpeed * multiplier, runnerSpeed * SpawnPolicy.SameWaySpeedRatio);
    }

    /// <summary>Built SpawnAhead in front of the runner and driving away at vc, a vehicle is overtaken SpawnAhead * r / (1 - r) further on
    /// (r = vc / runner speed). Planning it that much earlier makes the overtaking point the pattern row.</summary>
    private float SameWayPlanDistance(SpawnableItem item, float rowDist, float runnerSpeed)
    {
        float r = Mathf.Clamp(SameWaySpeed(item, runnerSpeed) / Mathf.Max(1f, runnerSpeed), 0f, .6f);
        float earlier = SpawnAhead * r / (1f - r);
        return Mathf.Max(playerController.SegmentDistance + SpawnAhead * .8f, rowDist - earlier);
    }

    // ---- 3 Nov: authored jam columns (PCell.Column). columnFront = far bumper of the column still running in that lane (NaN = none).
    private readonly float[] columnFront = { float.NaN, float.NaN, float.NaN };

    private bool HasParkedVehicles()
    {
        foreach (var it in CenterLaneObstacles) if (IsParkedVehicle(it)) return true;
        return false;
    }

    /// <summary>Stopped vehicles in lane i from this row up to `end` (the next row when it is also Column), random gaps between them.
    /// True when the lane is blocked here (newly placed, or an earlier row's column already reaches it).</summary>
    private bool PlaceColumnRow(int i, float at, float end)
    {
        LaneType lane = LaneOf(i);
        var parked = new List<SpawnableItem>();
        foreach (var it in CenterLaneObstacles)
            if (IsParkedVehicle(it) && (it.allowedLane == LaneType.Any || it.allowedLane == lane)) parked.Add(it);
        if (parked.Count == 0) return false;
        float cursor = columnFront[i];
        bool continuing = !float.IsNaN(cursor) && cursor > at - 15f, placed = false;
        if (!continuing) cursor = float.NaN;
        for (int n = 0; n < 10; n++)
        {
            var it = PickFrom(parked);
            if (it == null) break;
            float half = VehicleLength(it.prefab) * .5f;
            float centre = float.IsNaN(cursor) ? at : cursor + Random.Range(jamGapMin, Mathf.Max(jamGapMin, jamGapMax)) + half;
            if (!float.IsNaN(cursor) && centre - half > end) break;   // this stretch is covered
            if (IsBlockedByNoSpawnZone(lane, centre)) break;
            if (!Plan(it, lane, centre)) break;
            placed = true; cursor = centre + half;
        }
        columnFront[i] = cursor;
        return placed || continuing;
    }

    // 8 Nov: the lane the pattern coin line is in (1 = centre after a corner, a revive or a new run)
    private int coinLaneMemory = 1;

    /// <summary>8 Nov: the lane a row's coin line uses. The line stays in `prev` while that lane is open in this row and in the next one
    /// (nothing at all there: no obstacle, vehicle or column); otherwise the pattern's own (validated) coin lane. -1 = no coins in this row.</summary>
    private static int CoinLaneFor(PRow r, bool hasNext, PRow next, int prev)
    {
        if (r.coinLane < 0) return -1;
        // 8 Nov (DON: "boring"): coins reward the action. When the pattern's coin line arcs over a jump or runs under a slide, it goes there.
        PCell own = r[r.coinLane];
        if (r.coinArc && (own == PCell.Low || own == PCell.High || own == PCell.Pit)) return r.coinLane;
        if (prev >= 0 && prev <= 2 && prev != r.coinLane && r[prev] == PCell.Open && (!hasNext || next[prev] == PCell.Open)) return prev;
        return r.coinLane;
    }

    private void AddPatternCoins(int laneIdx, float at, float gapMeters, PCell cell, bool arc, float speed, bool lastRow, int nextLane = -1)
    {
        var coin = CoinItems != null && CoinItems.Count > 0 ? CoinItems[0] : null;
        if (coin == null || coin.prefab == null) return;
        float half = Mathf.Max(3f, playerController.JumpAirTime * speed * .5f);       // half the ground the runner covers in a jump
        bool over = arc && (cell == PCell.Low || cell == PCell.Pit);
        bool under = arc && cell == PCell.High;                                        // 3 Nov: coins at sliding height under a slide-under
        float from = over ? at - half * 1.1f : at - 2f;
        float to = lastRow ? at + (over ? half * 1.1f : 6f) : at + gapMeters - (arc ? half * 1.1f : 2f);
        // 7 Nov: coins guide, they do not carpet the road: at most 15 in a straight line, 12 across a jump arc, 8 under a slide
        float cap = over ? Mathf.Max(12f * coinSpacing, half * 2.2f + coinSpacing) : under ? 8f * coinSpacing : 15f * coinSpacing;
        if (to - from > cap) to = from + cap;
        if (to <= from) return;
        float x = GetLaneX(LaneOf(laneIdx));
        // 3 Nov: when the next row's coins are in another lane, the line bends into it over a real swipe's length instead of jumping across
        bool bend = !lastRow && nextLane >= 0 && nextLane != laneIdx;
        float nextX = bend ? GetLaneX(LaneOf(nextLane)) : x;
        float curve = CurveLength, bendFrom = Mathf.Max(over ? at + half * 1.1f : from, to - curve);
        for (float d = from; d <= to; d += coinSpacing)
        {
            float y = .9f;
            if (over) { float dx = Mathf.Abs(d - at); if (dx < half * 1.1f) y = .9f + Mathf.Cos(Mathf.PI * .5f * Mathf.Min(1f, dx / (half * 1.1f))) * Mathf.Min(1.5f, playerController.JumpHeight * .8f); }
            if (under && Mathf.Abs(d - at) < 3f) y = Mathf.Min(y, slideCoinHeight);
            float cx = x;
            if (bend && d > bendFrom) { float k = Mathf.Clamp01((d - bendFrom) / Mathf.Max(1f, to - bendFrom)); cx = Mathf.Lerp(x, nextX, 1f - Mathf.Pow(1f - k, 3f)); }
            if (IsNoSpawnAt(d, cx)) continue;   // 3 Nov (DON): never in a no-spawn box (his parked buses, landmark strips)
            patternCoins.Enqueue(new PlannedCoin { item = coin, dist = d, x = cx, y = y });
        }
        coinBlocks.Add(new CoinBlock { lane = laneIdx, at = at, from = from - 1f, to = to + 1f, skipOnly = true });
    }

    /// <summary>The rare prize of a risk route: a coin burst, plus one of the open landmark relic pieces when this zone has a set to complete.</summary>
    private void PlaceRelicPrize(int laneIdx, float at)
    {
        var coin = CoinItems != null && CoinItems.Count > 0 ? CoinItems[0] : null;
        if (coin != null && coin.prefab != null)
        {
            float x = GetLaneX(LaneOf(laneIdx));
            for (int k = -3; k <= 3; k++) if (!IsNoSpawnAt(at + 4f + k * 1.4f, x)) patternCoins.Enqueue(new PlannedCoin { item = coin, dist = at + 4f + k * 1.4f, x = x + (k % 2 == 0 ? 0f : .45f), y = 1.3f });
        }
        UpdateLandmarkCollections(laneIdx, at - 3f);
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
        foreach (var p in eligible) totalWeight += PatternWeightOf(p);

        float roll = Random.Range(0f, totalWeight);
        float cumulative = 0f;
        foreach (var p in eligible)
        {
            cumulative += PatternWeightOf(p);
            if (roll <= cumulative) return p;
        }
        return eligible[eligible.Count - 1];
    }

    private readonly Dictionary<GameObject, SpawnableItem> authoredItems = new();
    /// <summary>A spawnable obstacle for a prefab named in an authored row (cached; static obstacle, any lane).</summary>
    private SpawnableItem AuthoredItem(GameObject prefab)
    {
        if (!authoredItems.TryGetValue(prefab, out var item))
        {
            item = new SpawnableItem { prefab = prefab, category = SpawnCategory.Obstacle, allowedLane = LaneType.Any, weight = 1f };
            authoredItems[prefab] = item;
        }
        return item;
    }

    private ObstacleSequence PickSequence(float distance)
    {
        float total = 0f;
        foreach (var s in ObstacleSequences)
            if (s.rows != null && s.rows.Length > 0 && s.minDistanceToUnlock <= distance) total += s.weight;
        if (total <= 0f) return null;
        float roll = Random.Range(0f, total);
        foreach (var s in ObstacleSequences)
        {
            if (s.rows == null || s.rows.Length == 0 || s.minDistanceToUnlock > distance) continue;
            roll -= s.weight;
            if (roll <= 0f) return s;
        }
        return null;
    }

    // seconds to distance at today's speed; never tighter than the jump/slide needs, never looser than normal rows
    private float SequenceRowGap(ObstacleSequence s)
    {
        float v = Mathf.Max(8f, playerController.CurrentForwardSpeed * playerController.ActiveSpeedMultiplier);
        float floor = v * Mathf.Max(playerController.JumpAirTime, playerController.SlideDuration) + 4f;
        float cap = UseProfileSequences && activeProfile.sequenceMaxRowGap > 0f ? activeProfile.sequenceMaxRowGap : MaxRowSpacing;
        return Mathf.Clamp(v * s.rowGapSeconds, Mathf.Max(floor, MinRowSpacing * .6f), Mathf.Max(cap, floor));
    }

    private float PatternWeightOf(ObstaclePattern p)
    {
        foreach (var lane in p.blockedLanes)
            if (lane == LaneType.Incoming || lane == LaneType.SameDirection) return p.weight * vehiclePatternWeightScale;
        return p.weight;
    }

    private SpawnableItem PickWeightedItem(List<SpawnableItem> pool, SpawnableItem exclude, float distance, LaneType lane)
    {
        if (pool == null || pool.Count == 0) return null;

        var eligible = new List<SpawnableItem>();
        foreach (var item in pool)
        {
            if (item.allowedLane != LaneType.Any && item.allowedLane != lane) continue; // lane restriction
            if (IsUnavailableKalesa(item)) continue;
            if (item == exclude) continue; // anti-redundancy: don't repeat last item in this lane
            if (item.minDistanceToUnlock > distance) continue; // difficulty gating
            if (IsStumbleHazard(item) && distance - lastStumbleDistance < StumbleSpacing) continue;   // potholes spaced out
            eligible.Add(item);
        }
        if (eligible.Count == 0)
        {
            // Fallback: retry ignoring only the "exclude" rule, but keep the lane
            // restriction â€” an item that isn't allowed in this lane should never
            // spawn here even as a last resort.
            foreach (var item in pool)
            {
                if (item.allowedLane != LaneType.Any && item.allowedLane != lane) continue;
                if (IsUnavailableKalesa(item)) continue;
                if (item.minDistanceToUnlock > distance) continue;
                if (IsStumbleHazard(item) && distance - lastStumbleDistance < StumbleSpacing) continue;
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
        return NoSpawnHit(pos, noSpawnCheckRadius);
    }

    /// <summary>8 Nov diagnostics: which NoSpawn volume blocked a cell (only called after a hit).</summary>
    private string NoSpawnNameAt(LaneType lane, float segmentDist)
    {
        int n = Physics.OverlapSphereNonAlloc(GetSlotPosition(lane, segmentDist, 0.5f), noSpawnCheckRadius, noSpawnHits, noSpawnLayer, QueryTriggerInteraction.Collide);
        return n > 0 ? noSpawnHits[0].name : "?";
    }

    private readonly Collider[] noSpawnHits = new Collider[8];
    // 3 Nov: a profile may ignore named NoSpawn volumes (the Public Market's own obstacles still spawn inside the volume that keeps Karatigs out)
    private bool NoSpawnHit(Vector3 pos, float radius)
    {
        var ignored = activeProfile != null ? activeProfile.ignoredNoSpawnVolumes : null;
        if (ignored == null || ignored.Length == 0) return Physics.CheckSphere(pos, radius, noSpawnLayer, QueryTriggerInteraction.Collide);
        int n = Physics.OverlapSphereNonAlloc(pos, radius, noSpawnHits, noSpawnLayer, QueryTriggerInteraction.Collide);
        for (int i = 0; i < n; i++) if (System.Array.IndexOf(ignored, noSpawnHits[i].name) < 0) return true;
        return false;
    }

    private void SpawnItem(SpawnableItem item, LaneType lane, float segmentDist, bool fromTest = false)
    {
        if (IsLateHazard(item, lane, segmentDist)) return;
        // TEST RUN: power-ups come only from the test sequence
        if (testRunActive && !fromTest && item.prefab != null && item.prefab.GetComponent<PowerUpPickup>() != null) return;
        Vector3 forward = playerController.ForwardDirection;
        Vector3 worldPos = GetSlotPosition(lane, segmentDist, item.heightOffset);

        GameObject obj = GetFromPool(item.prefab);
        var power = item.prefab.GetComponent<PowerUpPickup>();
        if (power != null && power.Type == PowerUpType.Motorcycle)
            kalesaSpawnedAt = playerController.CurrentDistance;

        // Compose the path rotation ON TOP of the prefab's own authored rotation - never replace it.
        // Several prefabs bake in a corrective rotation (Z-up models need X+90 to stand upright, the
        // jeepneys use Y 90/270 to face the right way down the road), and overwriting that lays them
        // flat or points them sideways. Composing means the straight leg reproduces the prefab exactly
        // as authored (path rotation is identity there), while the turned leg carries that same
        // authored orientation around the corner with the road.
        Quaternion pathRotation = Quaternion.LookRotation(forward, Vector3.up);
        obj.transform.SetPositionAndRotation(worldPos, pathRotation * item.prefab.transform.rotation);
        // 8 Nov (DON: "make the obstacles bigger"): spawned obstacles fill their lane; pooled objects get the size again on every spawn
        obj.transform.localScale = item.category == SpawnCategory.Obstacle ? Vector3.Scale(item.prefab.transform.localScale, LaneFillScale(item))
                                                                          : item.prefab.transform.localScale;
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
            // 7 Nov (DON): same-direction traffic is always slower than the runner, so every encounter is an overtake
            if (lane == LaneType.SameDirection && !mover.FacesPlayer)
                mover.SetSpeed(SameWaySpeed(item, Mathf.Max(8f, playerController.CurrentForwardSpeed * playerController.ActiveSpeedMultiplier)));
            else
                mover.SetSpeed(item.baseSpeed * multiplier);
            // 8 Nov (DON: "make it fun"): oncoming traffic flashes its headlights and honks once when the runner is in its lane
            if (oncomingCue && mover.FacesPlayer)
            {
                if (!obj.TryGetComponent(out OncomingVehicleCue cue)) cue = obj.AddComponent<OncomingVehicleCue>();
                cue.Arm(playerController, oncomingGlowMaterial);
            }
        }
        // 3 Nov (DON): a vehicle listed as an Obstacle is a stopped jeep in the lane, hazard lights on
        else if (item.category == SpawnCategory.Obstacle && obj.TryGetComponent(out VehicleMover parkedMover))
        {
            // DON: the left (incoming) lane faces the runner, the other lanes face away, whichever way the model was made
            bool wantFacing = lane == LaneType.Incoming;
            if (parkedMover.FacesPlayer != wantFacing)
                obj.transform.rotation = pathRotation * Quaternion.Euler(0f, 180f, 0f) * item.prefab.transform.rotation;
            parkedMover.Park(forward);
        }
        // 15 Nov: a jump pad that has a roof run waiting at its landing gets its roof coins now
        if (padCombos.Count > 0 && item.category == SpawnCategory.Feature && padCombos.TryGetValue(item, out var padCombo))
        {
            padCombos.Remove(item);
            if (obj.TryGetComponent(out JumpPad jumpPad)) jumpPad.ConfigureRoof(padCombo.jeepRel, padCombo.jeepY, padCombo.busRel, padCombo.busY, padCombo.side);
        }
    }

    private bool IsLateHazard(SpawnableItem item, LaneType lane, float segmentDist)
    {
        if (playerController == null || item == null
            || (item.category != SpawnCategory.Obstacle && item.category != SpawnCategory.Vehicle)) return false;
        float closingSpeed = RunnerSpeed;
        if (item.category == SpawnCategory.Vehicle && lane == LaneType.Incoming)
        {
            float multiplier = Mathf.Min(1f + playerController.CurrentDistance / 100f * VehicleSpeedRamp, MaxVehicleSpeedMultiplier);
            closingSpeed += Mathf.Max(0f, item.baseSpeed * multiplier);
        }
        return segmentDist - playerController.SegmentDistance < closingSpeed * 2.5f + 8f;
    }

    // ================= PLANNING =================

    /// <summary>Queues an obstacle / vehicle / power-up to be built when the player gets within Spawn Ahead
    /// Distance, and tells the coin trails what to steer round.</summary>
    private static bool IsStumbleHazard(SpawnableItem item) =>
        item != null && item.prefab != null && item.prefab.GetComponentInChildren<StumbleHazard>(true) != null;

    // 29 Oct: a Karatig (or any moving vehicle) must never drive through a static obstacle in its own lane. Every planned vehicle and
    // obstacle is remembered per lane; a pairing that would overlap is refused (the vehicle - or the obstacle behind a slow car - is left out).
    private struct LaneHazard { public int lane; public float dist; public bool vehicle, incoming, uturn, blocker; }   // blocker (15 Nov): cannot be jumped or slid under
    private readonly List<LaneHazard> laneHazards = new List<LaneHazard>();
    [Tooltip("A same-direction vehicle drives away at a crawl; a static obstacle this close ahead of it in its lane would be driven through (m)")]
    [SerializeField] private float vehicleObstacleClearAhead = 50f;

    private bool VehicleWouldHitObstacle(SpawnableItem item, LaneType lane, float dist)
    {
        int li = LaneIndex(lane);
        bool incoming = lane == LaneType.Incoming;
        // 8 Nov (DON: "fix traffic"; only 2 of 7 planned MacArthur traffic rows became vehicles): an oncoming vehicle is built SpawnAhead in front
        // of the runner and drives toward them, so before it reaches the runner it only crosses [meeting point, its spawn point]. The old check
        // used the runner's position at PLANNING time, ~120 m earlier, so any barrier anywhere in the next ~190 m of that lane refused it.
        float from = incoming ? OncomingPathStart(item, dist) : dist - 200f;
        foreach (var h in laneHazards)
        {
            if (h.lane != li || h.vehicle) continue;
            if (incoming ? (h.dist >= from && h.dist < dist + 2f) : (h.dist > dist - 4f && h.dist <= dist + vehicleObstacleClearAhead)) return true;
        }
        return false;
    }

    /// <summary>8 Nov: where an oncoming vehicle planned at `dist` meets the runner (minus a margin): it is built when the runner is SpawnAhead short
    /// of it and both close in, the runner at its speed, the vehicle at the speed SpawnItem will give it. Obstacles nearer than this are passed
    /// by the runner before the vehicle reaches them.</summary>
    private float OncomingPathStart(SpawnableItem item, float dist)
    {
        if (playerController == null) return dist - 200f;
        float v = Mathf.Max(8f, playerController.CurrentForwardSpeed * playerController.ActiveSpeedMultiplier);
        float mult = Mathf.Min(1f + (playerController.CurrentDistance / 100f) * VehicleSpeedRamp, MaxVehicleSpeedMultiplier);
        float vc = Mathf.Max(1f, item != null ? item.baseSpeed * mult : 10f);
        float meet = dist - SpawnAhead * vc / (v + vc);
        return Mathf.Max(playerController.SegmentDistance - 5f, meet - oncomingPathMargin);
    }
    [Tooltip("8 Nov: extra road before the meeting point an oncoming vehicle's lane must be clear of obstacles (m)")]
    [SerializeField, Min(0f)] private float oncomingPathMargin = 10f;

    // 3 Nov (DON: the U-turn Karatig crashed through other obstacles). A U-turn jeep starts in its lane, swings across the middle lane and drives
    // away, so it claims its lane AND the middle lane from just behind it to uTurnClearAhead in front of it. Nothing else may be planned in that box,
    // and it is not planned where something already is.
    [Tooltip("Metres ahead of a U-turn jeep (in its lane and the middle lane) kept free of other obstacles")]
    [SerializeField] private float uTurnClearAhead = 60f;
    private readonly Dictionary<GameObject, bool> uTurnCache = new Dictionary<GameObject, bool>();
    private bool IsUTurnItem(SpawnableItem item)
    {
        if (item == null || item.prefab == null) return false;
        if (!uTurnCache.TryGetValue(item.prefab, out bool u)) { u = item.prefab.GetComponentInChildren<UTurnJeep>(true) != null; uTurnCache[item.prefab] = u; }
        return u;
    }

    private bool UTurnConflict(SpawnableItem item, LaneType lane, float dist)
    {
        bool uturn = IsUTurnItem(item);
        int a = LaneIndex(lane);
        foreach (var h in laneHazards)
        {
            if (uturn)
            {
                if ((h.lane == a || h.lane == 1) && h.dist > dist - 10f && h.dist < dist + uTurnClearAhead) return true;   // something already in its swing
                if (h.uturn && Mathf.Abs(h.dist - dist) < uTurnClearAhead) return true;                                   // two U-turn jeeps never overlap
            }
            else if (h.uturn && h.lane == a && dist > h.dist - 10f && dist < h.dist + uTurnClearAhead) return true;       // an obstacle inside a jeep's swing
        }
        return false;
    }

    private bool ObstacleWouldBeHitByVehicle(LaneType lane, float dist)
    {
        int li = LaneIndex(lane);
        foreach (var h in laneHazards)
            if (h.lane == li && h.vehicle && !h.incoming && dist > h.dist - 4f && dist <= h.dist + vehicleObstacleClearAhead) return true;
        return false;
    }

    // ---- 3 Nov (DON): jam columns - the lane-runner "train". A stopped bus/jeepney is sometimes followed by more
    // stopped vehicles bumper to bumper in the same lane, a long wall to run beside. Rows beside it keep one lane open.
    [Header("Jam columns (3 Nov)")]
    [Tooltip("Chance a stopped vehicle (a vehicle prefab in Center Lane Obstacles) gets more stopped vehicles queued behind it")]
    [SerializeField, Range(0f, 1f)] private float jamColumnChance = .55f;
    [SerializeField, Min(1)] private int jamMinExtra = 1;
    [SerializeField, Min(1)] private int jamMaxExtra = 3;
    [Tooltip("Gap between vehicles in a jam column (metres), random for each pair so a column never looks stamped out (DON 3 Nov)")]
    [SerializeField, Min(.5f)] private float jamGapMin = 2.5f;
    [SerializeField, Min(.5f)] private float jamGapMax = 7f;
    private int jamLane = -1;
    private float jamFrom, jamTo;
    private bool planningJam;
    private readonly Dictionary<GameObject, float> prefabLength = new();

    private static bool IsParkedVehicle(SpawnableItem item) =>
        item != null && item.category == SpawnCategory.Obstacle && item.prefab != null && item.prefab.GetComponent<VehicleMover>() != null;

    /// <summary>Length of the prefab along the road as spawned (cached).</summary>
    private float VehicleLength(GameObject prefab)
    {
        if (prefab == null) return 6f;
        if (prefabLength.TryGetValue(prefab, out float len)) return len;
        Matrix4x4 toRoot = Matrix4x4.TRS(Vector3.zero, prefab.transform.rotation, prefab.transform.lossyScale) * prefab.transform.worldToLocalMatrix;
        float min = float.MaxValue, max = float.MinValue;
        foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            Matrix4x4 m = toRoot * mf.transform.localToWorldMatrix;
            Bounds b = mf.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                float z = m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))).z;
                min = Mathf.Min(min, z); max = Mathf.Max(max, z);
            }
        }
        len = max > min ? Mathf.Clamp(max - min, 2f, 16f) : 6f;
        prefabLength[prefab] = len;
        return len;
    }

    /// <summary>plannedSpawns must stay in distance order (it is built from the near end); a jam column plans ahead of the cursor.</summary>
    private void InsertPlanned(PlannedSpawn p)
    {
        bool inOrder = true;
        foreach (var q in plannedSpawns) if (q.dist > p.dist) { inOrder = false; break; }
        if (inOrder) { plannedSpawns.Enqueue(p); return; }
        var list = new List<PlannedSpawn>(plannedSpawns) { p };
        list.Sort((a, b) => a.dist.CompareTo(b.dist));
        plannedSpawns.Clear();
        foreach (var q in list) plannedSpawns.Enqueue(q);
    }

    /// <summary>True if this hazard would close the last open lane beside a jam column, or sit inside the column itself.</summary>
    private bool BlockedByJam(LaneType lane, float dist)
    {
        if (planningJam || jamLane < 0 || dist < jamFrom - 8f || dist > jamTo + 8f) return false;
        int li = LaneIndex(lane);
        if (li == jamLane) return true;
        foreach (var h in laneHazards)
            if (h.lane != jamLane && h.lane != li && Mathf.Abs(h.dist - dist) < 6f) return true;
        return false;
    }

    [Tooltip("Chance an empty row gets a stopped vehicle (often a jam column) in a side lane, so open road isn't bare")]
    [SerializeField, Range(0f, 1f)] private float sideJamFillChance = .8f;
    [Tooltip("At least this much road between two fills (metres)")]
    [SerializeField, Min(10f)] private float sideJamFillSpacing = 22f;
    [Tooltip("3 Nov (DON: too much empty road): share of fills that are cones, barriers or slide-under obstacles instead of a stopped vehicle")]
    [SerializeField, Range(0f, 1f)] private float obstacleFillShare = .55f;
    private float lastSideFill = -9999f;

    /// <summary>An empty row may get a stopped vehicle in a side lane (left or right), or a jump/slide obstacle
    /// (cones, low barriers, slide-under barriers) in one or two lanes. Every lane stays passable.</summary>
    private void SideJamFill(float dist, HashSet<LaneType> occupied)
    {
        // MacArthur's authored patterns (pattern director) lay their own queues and obstacles, validated: no random fill on top of them
        if (sideJamFillChance <= 0f || testRunActive || occupied.Count > 0 || DirectorActive) return;
        if (dist - lastSideFill < sideJamFillSpacing || (jamLane >= 0 && dist < jamTo + sideJamFillSpacing * .5f && dist > jamFrom - 8f && Random.value < .5f)) return;
        foreach (var h in laneHazards) if (Mathf.Abs(h.dist - dist) < 8f) return;   // the row isn't empty
        if (Random.value > sideJamFillChance) return;
        if (Random.value < obstacleFillShare && ObstacleFill(dist, occupied)) { lastSideFill = dist; return; }
        bool leftFirst = Random.value < .5f;
        for (int tryLane = 0; tryLane < 2; tryLane++)
        {
            // traffic already planned in one side lane often refuses it: then try the other side
            LaneType lane = (tryLane == 0) == leftFirst ? LaneType.Incoming : LaneType.SameDirection;
            var parked = new List<SpawnableItem>();
            foreach (var it in CenterLaneObstacles)
                if (IsParkedVehicle(it) && (it.allowedLane == LaneType.Any || it.allowedLane == lane)) parked.Add(it);
            if (parked.Count == 0 || IsBlockedByNoSpawnZone(lane, dist)) continue;
            var item = PickFrom(parked);
            if (item == null || !Plan(item, lane, dist)) continue;
            occupied.Add(lane);
            lastSideFill = dist;
            return;
        }
        if (ObstacleFill(dist, occupied)) lastSideFill = dist;   // no room for a vehicle: a small obstacle instead
    }

    /// <summary>One jumpable or slide-under obstacle in a lane, sometimes a second (also jumpable/slidable) in another lane.</summary>
    private bool ObstacleFill(float dist, HashSet<LaneType> occupied)
    {
        BuildPalette();
        if (palLow.Count == 0 && palHigh.Count == 0) return false;
        int first = Random.Range(0, 3), placed = 0, want = Random.value < .35f ? 2 : 1;
        for (int n = 0; n < 3 && placed < want; n++)
        {
            LaneType lane = LaneOf((first + n) % 3);
            if (occupied.Contains(lane) || IsBlockedByNoSpawnZone(lane, dist)) continue;
            bool slide = palHigh.Count > 0 && (palLow.Count == 0 || Random.value < .45f);
            var item = PickFrom(slide ? palHigh : palLow);
            if (item == null || !Plan(item, lane, dist)) continue;
            occupied.Add(lane); placed++;
        }
        return placed > 0;
    }

    private void PlanJamColumn(SpawnableItem first, LaneType lane, float dist)
    {
        var parked = new List<SpawnableItem>();
        foreach (var it in CenterLaneObstacles)
            if (IsParkedVehicle(it) && (it.allowedLane == LaneType.Any || it.allowedLane == lane)) parked.Add(it);
        if (parked.Count == 0) return;
        int extra = Random.Range(jamMinExtra, jamMaxExtra + 1);
        float front = dist + VehicleLength(first.prefab) * .5f;   // far bumper of the vehicle before
        float end = dist;
        planningJam = true;
        for (int n = 0; n < extra; n++)
        {
            var next = PickFrom(parked);
            if (next == null) break;
            float half = VehicleLength(next.prefab) * .5f;
            float at = front + Random.Range(jamGapMin, Mathf.Max(jamGapMin, jamGapMax)) + half;
            if (IsBlockedByNoSpawnZone(lane, at)) break;
            if (!Plan(next, lane, at)) break;
            front = at + half; end = at;
        }
        planningJam = false;
        if (end > dist) { jamLane = LaneIndex(lane); jamFrom = dist; jamTo = end; }
    }

    // 3 Nov (DON: spawned obstacles stacked on his permanent Cathedral sets, and a Karatig drove through a permanent arch). Anything placed by hand in the scene
    // (no PooledObject: cone barriers, arches, stalls, parked Karatigs and buses) counts as a permanent hazard. Spawned obstacles keep clear of it all across the road,
    // and a moving vehicle keeps its whole path clear of it. Coins skip it too.
    [Tooltip("Metres a spawned obstacle keeps clear of a hand-placed obstacle, before and after it")]
    [SerializeField, Min(0f)] private float permanentClear = 14f;
    private readonly Collider[] permanentHits = new Collider[32];
    private bool PermanentHazardIn(Vector3 centre, Vector3 half)
    {
        if (playerController == null) return false;
        int n = Physics.OverlapBoxNonAlloc(centre, half, permanentHits, Quaternion.LookRotation(playerController.ForwardDirection, Vector3.up), ~noSpawnLayer.value, QueryTriggerInteraction.Collide);
        for (int i = 0; i < n; i++)
        {
            var c = permanentHits[i];
            if (c == null || c.GetComponentInParent<PooledObject>() != null) continue;
            if (c.CompareTag("Obstacle") || c.GetComponentInParent<VehicleMover>() != null) return true;
        }
        return false;
    }

    private bool NearPermanentHazard(SpawnableItem item, LaneType lane, float dist)
    {
        if (playerController == null) return false;
        bool veh = item.category == SpawnCategory.Vehicle;
        if (!veh && item.category != SpawnCategory.Obstacle) return false;
        float from, to, halfX;
        if (veh)
        {
            bool incoming = lane == LaneType.Incoming;                   // incoming drives toward the player, the others away
            from = incoming ? Mathf.Max(dist - vehicleObstacleClearAhead, OncomingPathStart(item, dist)) : dist - 6f; to = incoming ? dist + 6f : dist + vehicleObstacleClearAhead;
            halfX = IsUTurnItem(item) ? 9f : 1.8f;
        }
        else { from = dist - permanentClear; to = dist + permanentClear; halfX = 9f; }
        var centre = GetSlotPosition(veh && !IsUTurnItem(item) ? lane : LaneType.Center, (from + to) * .5f, 1.2f);
        return PermanentHazardIn(centre, new Vector3(halfX, 1.2f, (to - from) * .5f));
    }

    /// <summary>True for anything the runner can neither jump over nor slide under: any vehicle, or an obstacle taller than the jump.</summary>
    private bool IsBlockerItem(SpawnableItem item)
    {
        if (item == null || item.prefab == null) return false;
        if (item.category == SpawnCategory.Vehicle) return true;
        return item.category == SpawnCategory.Obstacle && TopHeight(item.prefab) > jumpableMaxHeight && SlideUnderClearance(item.prefab) < slideClearanceNeeded;
    }

    private bool Plan(SpawnableItem item, LaneType lane, float dist)
    {
        if (item == null || item.prefab == null) return false;
        // 21 Nov (Baha): moving traffic planned inside the flood is stalled - it becomes a parked vehicle (hazard lights) and every check below treats it as one
        if (item.category == SpawnCategory.Vehicle && !ForbidTraffic && playerController != null && Baha.Floods(RowRunDistance(dist))) { item = StalledVersion(item); Count("baha: stalled vehicle"); }
        bool hazard = item.category == SpawnCategory.Obstacle || item.category == SpawnCategory.Vehicle;
        // 7 Nov (DON's overhaul): the last word on what may be spawned, whichever list or legacy path asked for it
        if (hazard && SpawnPolicy.IsBlockedFromSpawning(item.prefab.name)) return Refuse("blocked prefab");           // excluded / scenery only
        if (gateZones.Count > 0 && item.category != SpawnCategory.Coin && !(item.prefab == tanongGatePrefab) && InGateZone(dist)) return Refuse("tanong gate clean zone");
        if (riskyZones.Count > 0 && item.category != SpawnCategory.Coin && !allowInRisky
            && InRiskyZone(dist, item.category == SpawnCategory.Vehicle && lane == LaneType.Incoming ? RiskyOncomingReach : 0f)) return Refuse("risky lane stretch");   // 21 Nov: the safe lanes stay safe   // 15 Nov: nothing but coins-by-plan near a gate
        if (hazard && !allowInPadZone && padZones.Count > 0 && InPadZone(lane, dist)) return Refuse("jump pad flight");                  // 15 Nov: keep the pad's landing clear
        if (item.category == SpawnCategory.Vehicle && ForbidTraffic) return Refuse("no traffic here");
        if (item.category == SpawnCategory.Vehicle && lane == LaneType.Incoming && pistaRunZones.Count > 0 && playerController != null && PistaOncoming(dist)) return Refuse("pista oncoming");   // 22 Nov                // no moving traffic (Public Market)
        if (hazard && lane == LaneType.Center && PatternLibrary.IsMacArthur(CurrentZone)
            && (item.category == SpawnCategory.Vehicle || IsParkedVehicle(item))
            && !(allowInPadZone && roofComboCentreVehicle)) return Refuse("MacArthur centre vehicle");   // 15 Nov: the roof combo's bus is the one exception (switch below)
        if (hazard && SpawnPolicy.IsRare(item.prefab.name) && playerController != null
            && playerController.CurrentDistance - lastRareAt < SpawnPolicy.RareSpacingMeters) return Refuse("rare spacing");
        if (NearPermanentHazard(item, lane, dist)) return Refuse(item.category == SpawnCategory.Vehicle ? "vehicle near hand-placed" : "near hand-placed");
        if ((item.category == SpawnCategory.Obstacle || item.category == SpawnCategory.Vehicle) && BlockedByJam(lane, dist))
            return Refuse("jam lane");
        bool isVehicle = item.category == SpawnCategory.Vehicle;
        bool uturnItem = IsUTurnItem(item);
        if ((item.category == SpawnCategory.Obstacle || isVehicle) && UTurnConflict(item, lane, dist)) return Refuse("u-turn");
        if (isVehicle ? VehicleWouldHitObstacle(item, lane, dist) : (item.category == SpawnCategory.Obstacle && ObstacleWouldBeHitByVehicle(lane, dist)))
        {
            if (showDebugInfo) Debug.Log("[RoadSpawner] left out " + (item.prefab != null ? item.prefab.name : "?") + " (a vehicle and an obstacle would overlap in this lane)");
            return Refuse(isVehicle ? "vehicle would hit obstacle" : "obstacle in vehicle path");
        }
        // 15 Nov (DON: "a jeep, an oncoming vehicle on the left and parked ones in the centre and right: how do I get away, I can't jump over them"):
        // never let all three lanes hold something that cannot be jumped or slid under at about the same place. An oncoming vehicle covers a longer stretch.
        if (hazard && IsBlockerItem(item))
        {
            int mine = LaneIndex(lane), blockedOthers = 0;
            for (int l = 0; l < 3 && blockedOthers < 2; l++)
            {
                if (l == mine) continue;
                foreach (var h in laneHazards)
                    if (h.blocker && h.lane == l && Mathf.Abs(h.dist - dist) < (h.incoming || lane == LaneType.Incoming ? 30f : 12f)) { blockedOthers++; break; }
            }
            if (blockedOthers >= 2) return Refuse("all three lanes would be blocked");
        }
        if (hazard) Count(isVehicle ? "planned vehicle" : "planned obstacle");
        if (isVehicle || item.category == SpawnCategory.Obstacle)
        {
            laneHazards.Add(new LaneHazard { lane = LaneIndex(lane), dist = dist, vehicle = isVehicle, incoming = lane == LaneType.Incoming, uturn = uturnItem, blocker = IsBlockerItem(item) });
            if (uturnItem) laneHazards.Add(new LaneHazard { lane = 1, dist = dist, vehicle = false, incoming = false, uturn = true });   // it also sweeps the middle lane
        }
        if (IsStumbleHazard(item))
            lastStumbleDistance = playerController.CurrentDistance;   // same measure PickWeightedItem compares against
        if (hazard && SpawnPolicy.IsRare(item.prefab.name) && playerController != null) lastRareAt = playerController.CurrentDistance;
        InsertPlanned(new PlannedSpawn { item = item, lane = lane, dist = dist, zone = LandmarkZoneManager.Instance != null ? LandmarkZoneManager.Instance.CurrentZoneIndex : 0, lap = LandmarkZoneManager.Instance != null ? LandmarkZoneManager.Instance.CurrentLap : 1 });
        var block = new CoinBlock { lane = LaneIndex(lane), at = dist };
        if (item.category == SpawnCategory.Vehicle && lane == LaneType.Incoming)
        {
            // drives toward the player through everything in front of it
            block.from = dist - coinClearBeforeOncoming; block.to = dist + 6f;
        }
        else if (item.category == SpawnCategory.Vehicle)
        {
            // drives away slowly - and may stop and queue at the next corner - so keep coins out of its lane well ahead
            block.from = dist - coinClearBeforeBlocker; block.to = dist + coinClearBehindBlocker + 60f;
        }
        else if (item.category == SpawnCategory.Obstacle && TopHeight(item.prefab) <= jumpableMaxHeight
                 && (jumpArcs || (arcsOverBarriers && (!IsStumbleHazard(item) || SpawnPolicy.IsStandingTripBarrier(item.prefab.name)) && TopHeight(item.prefab) >= arcMinBarrierHeight)))
        {
            float half = ArcHalf;
            block.jumpable = true; block.from = dist - half; block.to = dist + half;
        }
        else if (coinsUnderSlideBarriers && item.category == SpawnCategory.Obstacle && SlideUnderClearance(item.prefab) >= slideClearanceNeeded)
        {
            block.slide = true; block.from = dist - 3f; block.to = dist + 3f;   // the line dips under it: slide here
        }
        else if (item.category == SpawnCategory.Obstacle)
        {
            block.from = dist - coinClearSightBeforeObstacle; block.to = dist + 12f;
        }
        else
        {
            block.skipOnly = true; block.from = dist - 3f; block.to = dist + 3f;   // power-up: leave its spot to it
        }
        coinBlocks.Add(block);
        if (!planningJam && IsParkedVehicle(item) && Random.value < jamColumnChance) PlanJamColumn(item, lane, dist);
        return true;
    }

    private float lastRareAt = -99999f;
    private readonly Dictionary<SpawnableItem, SpawnableItem> stalledItems = new Dictionary<SpawnableItem, SpawnableItem>();
    private SpawnableItem StalledVersion(SpawnableItem item)
    {
        if (!stalledItems.TryGetValue(item, out var s))
            stalledItems[item] = s = new SpawnableItem { prefab = item.prefab, category = SpawnCategory.Obstacle, allowedLane = item.allowedLane, weight = item.weight, minDistanceToUnlock = item.minDistanceToUnlock, baseSpeed = 0f, heightOffset = item.heightOffset };
        return s;
    }

    // 8 Nov: why planned hazards were thrown away (cheap counters, read by the Editor tools; reset every run)
    public readonly Dictionary<string, int> SpawnDiagnostics = new Dictionary<string, int>();
    private void Count(string why) { SpawnDiagnostics.TryGetValue(why, out int n); SpawnDiagnostics[why] = n + 1; }
    private bool Refuse(string why) { Count(why); return false; }

    // ================= LANE-FILLING OBSTACLE SIZE (8 Nov 2026) =================
    // DON compared with a lane runner where every obstacle fills its lane: ours were 1.1-1.9 m wide in 2.7 m lanes, walls under 2 m tall.
    // Spawned obstacles (never hand-placed scenery) are scaled when they are placed. Jump items stay jumpable (top <= jumpTopMax),
    // slide items keep their gap (width only), flat trip hazards and parked vehicles keep their size.
    [Header("Obstacle size (8 Nov)")]
    [SerializeField] private bool laneFillScaling = true;
    [Tooltip("Width a spawned obstacle is grown to (lanes are 2.7 m apart; up to about 2.4 m never touches a runner in the next lane)")]
    [SerializeField, Range(1.5f, 2.5f)] private float laneFillWidth = 2.3f;
    [Tooltip("Walls (step-round obstacles) are scaled up evenly until at least this tall")]
    [SerializeField, Range(1.5f, 3f)] private float wallMinHeight = 2.2f;
    [Tooltip("Very low jump obstacles are raised to this height so they read from the camera")]
    [SerializeField, Range(.6f, 1.2f)] private float jumpMinHeight = 1.0f;
    [Tooltip("A jump obstacle is never taller than this after scaling (the runner clears about 1.25 m)")]
    [SerializeField, Range(.8f, 1.25f)] private float jumpTopMax = 1.2f;
    [SerializeField, Range(1f, 2.2f)] private float laneFillMaxScale = 1.8f;
    private readonly Dictionary<GameObject, Vector3> laneFillCache = new();
    private readonly Dictionary<GameObject, float> prefabWidth = new();

    /// <summary>Width across the road of the prefab's meshes as spawned (cached).</summary>
    private float MeshWidth(GameObject prefab)
    {
        if (prefab == null) return 2f;
        if (prefabWidth.TryGetValue(prefab, out float w)) return w;
        Matrix4x4 toRoot = Matrix4x4.TRS(Vector3.zero, prefab.transform.rotation, prefab.transform.lossyScale) * prefab.transform.worldToLocalMatrix;
        float min = float.MaxValue, max = float.MinValue;
        foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            Matrix4x4 m = toRoot * mf.transform.localToWorldMatrix;
            Bounds b = mf.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                float x = m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))).x;
                min = Mathf.Min(min, x); max = Mathf.Max(max, x);
            }
        }
        w = max > min ? max - min : 2f;
        prefabWidth[prefab] = w;
        return w;
    }

    /// <summary>Local scale multiplier for a spawned obstacle (1,1,1 = as authored). Assumes the prefab's own axes line up with the road
    /// (x across), which holds for every obstacle prefab measured on 8 Nov.</summary>
    private Vector3 LaneFillScale(SpawnableItem item)
    {
        if (!laneFillScaling || item == null || item.prefab == null || IsParkedVehicle(item)) return Vector3.one;
        if (laneFillCache.TryGetValue(item.prefab, out var k)) return k;
        float width = Mathf.Max(.3f, MeshWidth(item.prefab)), top = Mathf.Max(.1f, TopHeight(item.prefab));
        float grow = Mathf.Clamp(laneFillWidth / width, 1f, laneFillMaxScale);
        bool standingTrip = SpawnPolicy.IsStandingTripBarrier(item.prefab.name);
        if (IsStumbleHazard(item) && !standingTrip) k = Vector3.one;                                   // flat trip hazard: as authored
        else if (SlideUnderClearance(item.prefab) >= slideClearanceNeeded) k = new Vector3(grow, 1f, 1f);   // keep the gap underneath
        else if (top <= jumpableMaxHeight || standingTrip)
        {
            float lift = top < jumpMinHeight ? Mathf.Min(jumpMinHeight / top, jumpTopMax / top) : 1f;
            lift = Mathf.Min(lift, Mathf.Max(1f, jumpTopMax / top));
            k = new Vector3(grow, lift, 1f);   // never deeper: the jump stays the same length
        }
        else
        {
            float even = Mathf.Clamp(Mathf.Max(laneFillWidth / width, wallMinHeight / top), 1f, laneFillMaxScale);
            even = Mathf.Min(even, Mathf.Max(1f, 2.5f / width));                                       // never wider than 2.5 m
            k = Vector3.one * even;
        }
        laneFillCache[item.prefab] = k;
        return k;
    }

    [Tooltip("Gap needed under an obstacle to slide through it (the sliding player is 1 m tall)")]
    [SerializeField] private float slideClearanceNeeded = 1.05f;
    private readonly Dictionary<GameObject, float> prefabSlideClearance = new();

    /// <summary>Height of the gap under the prefab's solid colliders (0 = solid from the ground) - a raised barrier
    /// the player can slide under has a clearance above the sliding player's height.</summary>
    private float SlideUnderClearance(GameObject prefab)
    {
        if (prefab == null) return 0f;
        if (prefabSlideClearance.TryGetValue(prefab, out float c)) return c;
        c = float.MaxValue;
        Matrix4x4 frame = Matrix4x4.TRS(Vector3.zero, prefab.transform.rotation, prefab.transform.lossyScale) * prefab.transform.worldToLocalMatrix;
        foreach (var col in prefab.GetComponentsInChildren<BoxCollider>(true))
        {
            if (col.isTrigger && col.GetComponentInParent<StumbleHazard>() != null) continue;
            Matrix4x4 m = frame * col.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = col.center + Vector3.Scale(col.size * .5f,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                c = Mathf.Min(c, m.MultiplyPoint3x4(corner).y);
            }
        }
        if (c == float.MaxValue) c = 0f;
        prefabSlideClearance[prefab] = c;
        return c;
    }

    /// <summary>
    /// True if, from EVERY lane the player could be in after passing the previous obstacle row, they can reach an
    /// open lane of this pattern in time - at the current speed, with the real lane-change time, a reaction
    /// allowance, and the time still spent in the air or sliding when the previous row was jumped or slid.
    /// Stops "jump the barrier and land on the next one" and "the only gap is two lanes away" combinations.
    /// </summary>
    private bool IsRowReachable(ObstaclePattern p, float segmentDist)
    {
        float v = Mathf.Max(8f, playerController.CurrentForwardSpeed * playerController.ActiveSpeedMultiplier);
        float gap = segmentDist - lastObstacleRowDist;
        if (gap > v * 2.5f) return true;                       // more than 2.5 s apart: always fair

        var blocked = new bool[3];
        bool oncoming = false;
        foreach (var lane in p.blockedLanes)
        {
            if (IsBlockedByNoSpawnZone(lane, segmentDist)) continue;
            blocked[LaneIndex(lane)] = true;
            if (lane == LaneType.Incoming) oncoming = true;
        }
        float time = gap / v;
        if (oncoming) time *= v / (v + oncomingSpeedAllowance);   // an oncoming vehicle closes the gap from its side too

        float lc = playerController.LaneChangeDuration;
        for (int f = 0; f < 3; f++)
        {
            bool usable = !lastRowBlocked[f] || lastRowJump[f] || lastRowSlide[f];
            if (!usable) continue;
            // still in the air / on the ground sliding for a while after passing the previous row in this lane
            float busy = !lastRowBlocked[f] ? 0f
                       : lastRowJump[f] ? playerController.JumpAirTime * .5f
                       : playerController.SlideDuration * .5f;
            bool ok = false;
            for (int l = 0; l < 3 && !ok; l++)
                if (!blocked[l] && Mathf.Abs(l - f) * lc + reactionTime + busy <= time) ok = true;
            if (!ok) return false;                              // a player in lane f would be trapped
        }
        return true;
    }

    private static int LaneIndex(LaneType lane) => lane == LaneType.Incoming ? 0 : lane == LaneType.SameDirection ? 2 : 1;
    private float LaneXByIndex(int i) => i == 0 ? incomingLaneX : i == 2 ? sameDirectionLaneX : centerLaneX;

    /// <summary>Top of the prefab's meshes above its pivot (cached) - decides "jump over" vs "steer round".</summary>
    private float TopHeight(GameObject prefab)
    {
        if (prefab == null) return 99f;
        if (prefabTopHeight.TryGetValue(prefab, out float h)) return h;
        h = 0f;
        // measured as spawned: with the prefab's own rotation and scale (several models are Z-up, turned X+90)
        Matrix4x4 toRoot = Matrix4x4.TRS(Vector3.zero, prefab.transform.rotation, prefab.transform.lossyScale)
                           * prefab.transform.worldToLocalMatrix;
        foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            Matrix4x4 m = toRoot * mf.transform.localToWorldMatrix;
            Bounds b = mf.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = b.center + Vector3.Scale(b.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                h = Mathf.Max(h, m.MultiplyPoint3x4(corner).y);
            }
        }
        prefabTopHeight[prefab] = h;
        return h;
    }

    /// <summary>True if lane i has something the trail can't jump over anywhere in [a, b].</summary>
    private bool HardBlocked(int i, float a, float b)
    {
        foreach (var k in coinBlocks)
            if (k.lane == i && !k.jumpable && !k.slide && !k.skipOnly && k.from <= b && k.to >= a) return true;
        return false;
    }

    /// <summary>Clear running room in lane i from s (0 if s itself is blocked), capped at max.</summary>
    private float FreeLength(int i, float s, float max)
    {
        float free = max;
        foreach (var k in coinBlocks)
        {
            if (k.lane != i || k.jumpable || k.slide || k.skipOnly || k.to < s) continue;
            if (k.from <= s) return 0f;
            free = Mathf.Min(free, k.from - s);
        }
        return free;
    }

    /// <summary>
    /// Lays coin TRAILS (one coin every coinSpacing) instead of a coin per row: long readable lines that curve
    /// smoothly into a free lane before anything they can't pass, arc over low obstacles (showing where to jump),
    /// sometimes snake from lane to lane, and never sit behind a blocker or run into an oncoming vehicle.
    /// </summary>
    // the coin arc over a low obstacle is the runner's own jump: same peak, same distance flown at today's speed
    private float ArcPeak => playerController != null ? playerController.JumpHeight : jumpArcHeight;
    private float ArcHalf => playerController == null ? jumpArcHalfLength
        : Mathf.Max(3f, playerController.CurrentForwardSpeed * playerController.ActiveSpeedMultiplier * playerController.JumpAirTime * .5f);

    private float CurveLength => playerController == null ? laneChangeLength
        : Mathf.Clamp(playerController.CurrentForwardSpeed * playerController.ActiveSpeedMultiplier
                      * playerController.LaneChangeDuration * laneCurveMatch, 3f, 12f);

    private void PlanCoinsUpTo(float horizon)
    {
        // 3 Nov (DON: "the coins look too messy"): on pattern zones every pattern lays its own coin line. This free trail
        // drew a second line on top (crossing diagonals, two lines side by side), so it stays off there.
        if (DirectorActive)
        {
            coinCursor = Mathf.Max(coinCursor, horizon); trailCoinsLeft = 0; trailSwitching = false; trailGapEnd = coinCursor;
            float passed = playerController.SegmentDistance - 30f;   // still forget what the runner is long past
            coinBlocks.RemoveAll(k => k.to < passed);
            laneHazards.RemoveAll(h => h.dist < passed);
            return;
        }
        float curve = CurveLength;
        while (coinCursor < horizon)
        {
            float s = coinCursor;
            coinCursor += coinSpacing;
            float distance = playerController.CurrentDistance + (s - playerController.SegmentDistance);

            // ---- between trails
            if (trailCoinsLeft <= 0)
            {
                if (s < trailGapEnd) continue;
                float chance = Mathf.Min(CoinPatternStartChance + distance / 100f * CoinPatternChanceRamp, MaxCoinPatternStartChance);
                if (Random.value > chance) { trailGapEnd = s + 6f; continue; }
                int best = -1; float bestFree = 0f;
                int first = Random.Range(0, 3);
                for (int n = 0; n < 3; n++)
                {
                    int i = (first + n) % 3;
                    float free = FreeLength(i, s, 40f) + (i == trailLane ? 3f : 0f);   // slight preference to carry on
                    if (free > bestFree) { bestFree = free; best = i; }
                }
                if (best < 0 || bestFree < 14f) { trailGapEnd = s + 4f; continue; }
                trailLane = best;
                trailCoinsLeft = Random.Range(trailMinCoins, trailMaxCoins + 1);
                trailSwitching = false;
                trailSnake = Random.value < snakeTrailChance;
                nextSnakeAt = s + Random.Range(10f, 16f);
            }

            // ---- steering
            if (!trailSwitching)
            {
                bool mustMove = HardBlocked(trailLane, s, s + curve + 4f);
                bool snakeNow = trailSnake && s >= nextSnakeAt;
                if (mustMove || snakeNow)
                {
                    int target = PickTrailTarget(trailLane, s, curve);
                    if (target < 0)
                    {
                        if (mustMove) { EndTrail(s); continue; }      // nowhere to go: end the line before the blocker
                        nextSnakeAt = s + 6f;
                    }
                    else
                    {
                        trailSwitching = true;
                        switchStart = s;
                        switchFromX = LaneXByIndex(trailLane);
                        trailLane = target;
                        nextSnakeAt = s + curve + Random.Range(10f, 16f);
                        if (snakeNow && straightCoinLines) trailSnake = false;   // one diagonal per line, then straight again
                    }
                }
            }

            float x = LaneXByIndex(trailLane);
            if (trailSwitching)
            {
                float k = (s - switchStart) / curve;
                if (k >= 1f) trailSwitching = false;
                else x = Mathf.Lerp(switchFromX, x, 1f - Mathf.Pow(1f - k, 3f));   // same ease-out as the runner
            }

            // the lane the coin is visually in (mid-curve: the nearest one)
            int nearLane = 0; float nearD = float.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                float d = Mathf.Abs(LaneXByIndex(i) - x);
                if (d < nearD) { nearD = d; nearLane = i; }
            }

            if (IsNoSpawnAt(s, x)) { EndTrail(s); continue; }

            bool skip = false, under = false; float lift = 0f;
            foreach (var kb in coinBlocks)
            {
                if (kb.lane != nearLane || s < kb.from || s > kb.to) continue;
                if (kb.slide) { under = true; continue; }
                if (kb.jumpable)
                {
                    float u = (s - kb.at) / Mathf.Max(kb.to - kb.at, .1f);       // -1..1 across the jump
                    lift = Mathf.Max(lift, ArcPeak * (1f - u * u));
                }
                else skip = true;          // a power-up's spot, or mid-curve brushing a blocker: leave that coin out
            }
            trailCoinsLeft--;
            if (trailCoinsLeft <= 0) trailGapEnd = s + Random.Range(trailGapMin, trailGapMax);
            if (skip) continue;

            var item = PickWeightedItem(CoinItems, null, distance, LaneType.Center);
            if (item == null) continue;
            float y = under && lift <= 0f ? Mathf.Min(item.heightOffset, slideCoinHeight) : item.heightOffset + lift;
            plannedCoins.Enqueue(new PlannedCoin { item = item, dist = s, x = x, y = y });
            debugCoinRows++;
        }

        // forget blocks the trails are long past
        float behind = playerController.SegmentDistance - 30f;
        coinBlocks.RemoveAll(k => k.to < behind);
        laneHazards.RemoveAll(h => h.dist < behind);
    }

    private void EndTrail(float s)
    {
        trailCoinsLeft = 0;
        trailSwitching = false;
        trailGapEnd = s + Random.Range(trailGapMin * .5f, trailGapMax * .5f);
    }

    /// <summary>A lane to curve into: free for the curve and with a good run after it. Adjacent lanes first;
    /// a two-lane hop only if the middle lane is passable during the curve.</summary>
    private int PickTrailTarget(int from, float s, float curve)
    {
        int best = -1; float bestFree = 0f;
        foreach (int c in new[] { from - 1, from + 1, from - 2, from + 2 })
        {
            if (c < 0 || c > 2) continue;
            if (Mathf.Abs(c - from) == 2 && (best >= 0 || HardBlocked(1, s, s + curve))) continue;
            if (HardBlocked(c, s, s + curve + 6f)) continue;
            float free = FreeLength(c, s, 60f);
            if (free > bestFree) { bestFree = free; best = c; }
        }
        return best;
    }

    private bool IsNoSpawnAt(float segmentDist, float x)
    {
        if (noSpawnLayer.value == 0) return false;
        Vector3 pos = playerController.SegmentOrigin + playerController.ForwardDirection * segmentDist
                      + playerController.RightDirection * x;
        pos.y = 0.5f;
        if (NoSpawnHit(pos, 1f)) return true;
        return PermanentHazardIn(pos, new Vector3(1.1f, .9f, 1.3f));   // 3 Nov: no coin inside a hand-placed obstacle
    }

    [Header("Heritage Relics (3 Nov 2026)")]
    [Tooltip("Place Heritage Keys (the spendable relic currency). Off = no keys on the road.")]
    [SerializeField] private bool heritageRelics = true;
    [Tooltip("Metres of running between Heritage Keys. Target about 4-6 in a casual run; bigger = rarer.")]
    [SerializeField, Min(60f)] private float heritageRelicSpacingMin = 280f, heritageRelicSpacingMax = 420f;
    [Tooltip("Metres before the first key of a run (random between these).")]
    [SerializeField, Min(20f)] private float heritageRelicFirstMin = 140f, heritageRelicFirstMax = 240f;
    [Tooltip("7 Nov (DON's brief): first Heritage Key between these run distances (m). Replaces Heritage Relic First Min/Max above.")]
    [SerializeField, Min(20f)] private float keyFirstMin = 240f, keyFirstMax = 360f;
    [Tooltip("7 Nov: metres between Heritage Keys after the first. Replaces Heritage Relic Spacing Min/Max above.")]
    [SerializeField, Min(60f)] private float keySpacingMin = 480f, keySpacingMax = 700f;
    [Tooltip("When a key is this many metres overdue (streets with few spawned coins, e.g. the old town's hand-placed coin trails), " +
             "one hand-placed ground coin ahead is swapped for the key instead.")]
    [SerializeField, Min(10f)] private float heritageRelicFallbackOverdue = 60f;
    private readonly List<GameObject> handPlacedCoins = new();
    private bool handPlacedCoinsListed;
    private float nextFallbackCheck;

    /// <summary>3 Nov fallback: the old town's no-spawn streets have DON's hand-placed coin trails but few spawner coins, so keys
    /// came about one per 950 m there. Once overdue, the nearest hand-placed ground coin 30-80 m ahead is hidden (it comes back
    /// like a collected one) and a key takes its spot, which is already a reachable, hazard-free place.</summary>
    private void HeritageRelicFallback()
    {
        if (!heritageRelics || playerController == null || Time.time < nextFallbackCheck) return;
        nextFallbackCheck = Time.time + .25f;
        float runDist = playerController.CurrentDistance;
        if (!Rewards.KeyDue(runDist - heritageRelicFallbackOverdue)) return;
        if (!handPlacedCoinsListed)
        {
            handPlacedCoinsListed = true;
            foreach (var coin in FindObjectsByType<CoinCollectible>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (coin.gameObject.scene == gameObject.scene && coin.GetComponentInParent<HandPlacedItem>() != null) handPlacedCoins.Add(coin.gameObject);
        }
        Vector3 origin = playerController.transform.position, forward = playerController.ForwardDirection, right = playerController.RightDirection;
        GameObject best = null; float bestAhead = float.MaxValue;
        foreach (var coin in handPlacedCoins)
        {
            if (coin == null || !coin.activeInHierarchy) continue;
            Vector3 off = coin.transform.position - origin;
            float ahead = Vector3.Dot(off, forward), side = Vector3.Dot(off, right), up = off.y;
            if (ahead < 30f || ahead > 80f || Mathf.Abs(side) > 4.5f || up < .6f || up > 1.35f) continue;   // ground-height coins on the road ahead only
            if (ahead < bestAhead) { bestAhead = ahead; best = coin; }
        }
        if (best == null) return;
        var template = HeritageRelicArt.Template;
        if (template == null) { heritageRelics = false; return; }
        Vector3 pos = best.transform.position + Vector3.up * .15f;
        CollectObject(best);   // hidden like a collected coin; HandPlacedItem brings it back later
        Rewards.KeyPlaced(runDist + bestAhead);
        GameObject obj = GetFromPool(template);
        obj.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(forward, Vector3.up));
        obj.SetActive(true);
        activeObjects.Add(obj);
    }

    /// <summary>A key takes the place of one ordinary coin in a coin line, so it is always on a reachable, already-checked spot.
    /// Only coins at normal height are used (never slide-under or jump-arc coins).</summary>
    private bool TrySpawnHeritageRelic(PlannedCoin c)
    {
        if (!heritageRelics || playerController == null || c.item == null || c.item.prefab == null) return false;
        // Ground-run coins only: free trails sit at the item height (1 m), pattern lines at .9 m; slide (.45 m) and jump-arc coins are skipped.
        if (c.y < .8f || c.y > Mathf.Max(.9f, c.item.heightOffset) + .05f) return false;
        float laneOff = Mathf.Min(Mathf.Abs(c.x - GetLaneX(LaneType.Incoming)), Mathf.Min(Mathf.Abs(c.x - GetLaneX(LaneType.Center)), Mathf.Abs(c.x - GetLaneX(LaneType.SameDirection))));
        if (laneOff > .3f) return false;   // not mid-swipe on a bending coin line
        float runDist = playerController.CurrentDistance + (c.dist - playerController.SegmentDistance);
        if (!Rewards.KeyDue(runDist)) return false;   // not due yet, or a power-up is right here: stays pending
        var template = HeritageRelicArt.Template;
        if (template == null) { heritageRelics = false; return false; }   // model not imported: run on without keys
        Rewards.KeyPlaced(runDist);   // a missed key is not replaced; the next one follows the normal spacing

        Vector3 forward = playerController.ForwardDirection;
        Vector3 pos = playerController.SegmentOrigin + forward * c.dist + playerController.RightDirection * c.x;
        pos.y = c.y + .15f;
        GameObject obj = GetFromPool(template);
        obj.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(forward, Vector3.up));
        obj.SetActive(true);
        activeObjects.Add(obj);
        return true;
    }

    private void SpawnCoin(PlannedCoin c)
    {
        if (!c.golden && TrySpawnHeritageRelic(c)) return;
        Vector3 forward = playerController.ForwardDirection;
        Vector3 pos = playerController.SegmentOrigin + forward * c.dist + playerController.RightDirection * c.x;
        pos.y = c.y;
        GameObject obj = GetFromPool(c.item.prefab);
        obj.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(forward, Vector3.up) * c.item.prefab.transform.rotation);
        obj.SetActive(true);
        activeObjects.Add(obj);
        var cc = obj.GetComponent<CoinCollectible>();   // 21 Nov: pooled coins are reset to normal unless this one is a risky-lane gold coin
        if (cc != null) { cc.SetGolden(c.golden); if (c.lead) RunFx.MarkRisky(obj.transform); }
    }

    private GameObject GetFromPool(GameObject prefab)
    {
        if (!pools.ContainsKey(prefab)) pools[prefab] = new Queue<GameObject>();

        var queue = pools[prefab];
        GameObject obj = null;

        while (queue.Count > 0 && obj == null)
        {
            obj = queue.Dequeue();
            if (obj != null && !inPool.Remove(obj)) obj = null;   // a stale duplicate entry: already handed out
        }
        if (obj == null)
        {
            freshInstancesThisFrame++;
            obj = Instantiate(prefab);
            // Additive menu/game transitions may leave another scene active during Awake.
            // Every pooled object belongs to its gameplay spawner and must unload with that run.
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(obj, gameObject.scene);
            // Tag this instance once, at creation, so we always know which
            // pool it belongs to â€” no matter how many rows/lanes later it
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
            Debug.LogWarning($"{obj.name} has no PooledObject tag â€” destroying instead of pooling.");
            Destroy(obj);
            return;
        }

        obj.SetActive(false);
        if (!inPool.Add(obj)) return;   // already returned once (double hit / double collect)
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
            if (obj == null) { activeObjects.RemoveAt(i); continue; }   // destroyed outside the pool (scene teardown)
            float distanceAhead = Vector3.Dot(obj.transform.position - playerPos, forward);
            if (distanceAhead < -despawnBehindDistance)
            {
                // 21 Nov: the bamboo bridge's root is its ramp foot; it stays until its far end is behind the runner too
                if (obj.TryGetComponent(out BambooBridge bridge) && distanceAhead + BambooBridge.Length > -despawnBehindDistance) continue;
                // Don't despawn a coin mid-flight to the player under Coin Magnet - let it finish the pull
                CoinCollectible coin = obj.GetComponent<CoinCollectible>();
                if (coin != null && coin.IsBeingPulled) continue;

                activeObjects.RemoveAt(i);
                ReturnToPool(obj);
            }
        }
    }

    [Header("Frequency tuning (28 Oct)")]
    [Tooltip("Eight obstacle types now trip the runner instead of ending the run, so the old 300 m gap between trips would have made them very rare. Trips are at most this many metres apart.")]
    [SerializeField, Min(20f)] private float stumbleSpacingCap = 90f;
    private float StumbleSpacing => Mathf.Min(minStumbleSpacing, stumbleSpacingCap);
    [Tooltip("Multiplies how often a row gets obstacles. 1 = the old frequency, 1.1 = about 10% more.")]
    [SerializeField, Range(0.8f, 1.5f)] private float obstacleFrequencyScale = 1.1f;
    [Tooltip("Metres between landmark relic pieces on the road. Bigger = rarer. (Was a fixed 12 m.)")]
    [SerializeField, Min(12f)] private float relicSpacingMin = 45f, relicSpacingMax = 70f;
    [Header("Educational collections")]
    [SerializeField] private bool randomLandmarkCollections = true;
    private readonly List<RelicRunProgress> learningRuns = new();
    private readonly List<GameObject> learningTemplates = new();
    private float nextCollectionDistance;
    public string CollectionDebugStatus { get; private set; } = "Not initialized";
    private bool IsCollectionSlotProtected(LaneType lane, float at, RelicSetDefinition set)
    {
        if (noSpawnLayer.value == 0) return false;
        string landmarkStrip = set.roadZoneIndex == 0 ? "NoSpawn_STICollege"
            : set.roadZoneIndex == 3 ? "NoSpawn_BarasoainShowcase"
            : set.roadZoneIndex == 4 ? "NoSpawn_CasaReal"
            : set.roadZoneIndex == 5 ? "NoSpawn_Cathedral"
            : set.roadZoneIndex == 6 ? "NoSpawn_BahayPaaralan" : "";
        foreach (var volume in Physics.OverlapSphere(GetSlotPosition(lane, at, .5f), noSpawnCheckRadius, noSpawnLayer, QueryTriggerInteraction.Collide))
        {
            // Existing landmark learning strips exclude hazards. They are precisely where relics belong.
            // Only that landmark's strip and the old relic strip are allowed; construction/corners stay protected.
            if (set.hasCollectionWindow && (volume.name == "NoSpawn_Relic" || volume.name == landmarkStrip
                || (set.roadZoneIndex == 6 && volume.name == "NoSpawn_SouthStreet"))) continue;
            return true;
        }
        return false;
    }
    [Header("Kalesa rarity (28 Oct)")]
    [Tooltip("Chance each pick even considers the Kalesa. Lower = rarer.")]
    [SerializeField, Range(0f, 1f)] private float kalesaChance = .2f;
    [Tooltip("At least this many metres of running between two Kalesa pickups (28 Oct: was counted in laps).")]
    [SerializeField, Min(200f)] private float kalesaMeterGap = 2400f;
    private float kalesaSpawnedAt = -99999f;
    private bool IsUnavailableKalesa(SpawnableItem item)
    {
        if (item == null || item.prefab == null) return true;
        var pickup = item.prefab.GetComponent<PowerUpPickup>();
        int lap = LandmarkZoneManager.Instance != null ? LandmarkZoneManager.Instance.CurrentLap : 1;
        if (pickup == null || pickup.Type != PowerUpType.Motorcycle) return false;
        if (playerController != null && playerController.CurrentDistance - kalesaSpawnedAt < kalesaMeterGap) return true;   // rare: spaced by distance
        if (Random.value > kalesaChance) return true;                                        // and only sometimes even then
        foreach (var p in plannedSpawns) if (p.item.prefab == item.prefab && p.lap == lap) return true;
        return false;
    }
    private void InitializeLandmarkCollections()
    {
        if (!Application.isPlaying || !randomLandmarkCollections) return;
        var catalog = RelicAlbumCatalog.Load(); if (catalog == null) return;
        var existing = FindObjectsByType<RelicRunProgress>(FindObjectsSortMode.None);
        foreach (var set in catalog.sets)
        {
            if (set == null || !set.IsConfigured || set.roadZoneIndex < 0) continue;
            RelicRunProgress run = null;
            foreach (var candidate in existing) if (candidate.gameObject.scene == gameObject.scene && candidate.Definition == set) { run = candidate; break; }
            if (run == null)
            {
                var holder = new GameObject("RunSet_" + set.setId); holder.transform.SetParent(transform, false);
                run = holder.AddComponent<RelicRunProgress>(); run.Configure(set);
            }
            learningRuns.Add(run);
        }
        // Preserve authored pieces in the scene file. Their same visual roots become runtime pool templates.
        foreach (var piece in FindObjectsByType<RelicSetPiecePickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (piece.gameObject.scene == gameObject.scene && piece.Progress != null)
            { learningTemplates.Add(piece.gameObject); piece.gameObject.SetActive(false); }
        nextCollectionDistance = 40;
    }
    private void UpdateLandmarkCollections(int forcedLane = -1, float forcedAt = 0f)
    {
        if (testRunActive && !testRelicPhase) return;   // TEST RUN: relics only after the five power-ups
        if (!randomLandmarkCollections || learningTemplates.Count == 0 || playerController == null || LandmarkZoneManager.Instance == null) { CollectionDebugStatus = "Missing active collection references"; return; }
        if (GameManager.Instance != null && (GameManager.Instance.IsPaused || GameManager.Instance.IsGameOver)) { CollectionDebugStatus = "Run paused or over"; return; }
        if (!BuildBudgetAvailable || freshInstancesThisFrame >= 1) return;
        float current = playerController.SegmentDistance;
        if (forcedLane < 0 && current < nextCollectionDistance) return;
        // The Casa Real leg is short. Twelve-metre collection rows leave three opportunities
        // while keeping forty metres of visual warning and all existing hazard reachability rules.
        // 28 Oct: pieces are now far apart so a set is a real goal. Short stretches near a landmark keep a tighter gap so they stay possible.
        float gap = Random.Range(relicSpacingMin, relicSpacingMax);
        if (LandmarkZoneManager.Instance != null) gap = Mathf.Min(gap, Mathf.Max(12f, (LandmarkZoneManager.Instance.DistanceToNextZone - 50f) / 3.5f));
        if (forcedLane < 0) nextCollectionDistance = current + gap;
        RelicRunProgress target = null;
        foreach (var run in learningRuns) if (run.Definition.roadZoneIndex == LandmarkZoneManager.Instance.CurrentZoneIndex) { target = run; break; }
        if (target == null || target.IsComplete) { CollectionDebugStatus = "No incomplete set in zone"; return; }
        if (LandmarkZoneManager.Instance.DistanceToNextZone < 50) { CollectionDebugStatus = "Next zone too close"; return; }
        var candidates = new List<int>();
        for (int index = 0; index < 3; index++)
        {
            if (target.HasPiece(index)) continue;
            bool present = false;
            foreach (var obj in activeObjects)
            {
                if (obj == null) continue;
                var piece = obj.GetComponent<RelicSetPiecePickup>();
                if (piece != null && piece.Progress == target && piece.PieceIndex == index) { present = true; break; }
            }
            if (!present) candidates.Add(index);
        }
        if (candidates.Count == 0) { CollectionDebugStatus = "All remaining pieces already on road"; return; }
        int selected = candidates[Random.Range(0, candidates.Count)];
        float at = forcedLane >= 0 ? forcedAt : current + 40;
        int start = forcedLane >= 0 ? forcedLane : Random.Range(0, 3);
        for (int attempt = 0; attempt < (forcedLane >= 0 ? 1 : 3); attempt++)
        {
            LaneType lane = (start + attempt) % 3 == 0 ? LaneType.Incoming : (start + attempt) % 3 == 1 ? LaneType.Center : LaneType.SameDirection;
            if (IsCollectionSlotProtected(lane, at, target.Definition)) { CollectionDebugStatus = "Protected NoSpawn strip"; continue; }
            Vector3 position = GetSlotPosition(lane, at, 1.2f);
            if (!LandmarkZoneManager.Instance.IsInsideStraightZoneSpan(position)) { CollectionDebugStatus = "Outside straight zone span"; continue; }
            if (target.Definition.hasCollectionWindow)
            {
                Vector3 delta = position - target.Definition.collectionCenter; delta.y = 0;
                if (delta.sqrMagnitude > target.Definition.collectionRadius * target.Definition.collectionRadius) { CollectionDebugStatus = "Outside landmark radius: " + delta.magnitude.ToString("F0"); continue; }
            }
            bool blocked = false;
            foreach (var planned in plannedSpawns) if (planned.lane == lane && Mathf.Abs(planned.dist - at) < 16) { blocked = true; break; }
            foreach (var obj in activeObjects) if (obj != null && obj.GetComponent<CoinCollectible>() == null
                && Vector3.Distance(obj.transform.position, position) < (obj.GetComponent<RelicSetPiecePickup>() != null ? 8 : 14)) { blocked = true; break; }
            foreach (var collider in Physics.OverlapSphere(position, 1.1f, ~noSpawnLayer.value, QueryTriggerInteraction.Ignore))
                if (collider.CompareTag("Obstacle") || collider.GetComponentInParent<VehicleMover>() != null) { blocked = true; break; }
            if (blocked) { CollectionDebugStatus = "Hazard or existing pickup clearance"; continue; }
            for (int n = activeObjects.Count - 1; n >= 0; n--)
            {
                var coin = activeObjects[n];
                if (coin != null && coin.GetComponent<CoinCollectible>() != null && Vector3.Distance(coin.transform.position, position) < 5)
                { activeObjects.RemoveAt(n); ReturnToPool(coin); }
            }
            for (int n = plannedCoins.Count; n > 0; n--)
            {
                var coin = plannedCoins.Dequeue();
                if (Mathf.Abs(coin.dist - at) >= 5 || Mathf.Abs(coin.x - GetLaneX(lane)) >= 1.3f) plannedCoins.Enqueue(coin);
            }
            var template = learningTemplates[selected % learningTemplates.Count];
            var item = GetFromPool(template);
            item.transform.SetPositionAndRotation(position, Quaternion.LookRotation(playerController.ForwardDirection));
            item.GetComponent<RelicSetPiecePickup>().Configure(target, selected);
            item.SetActive(true); activeObjects.Add(item);
            CollectionDebugStatus = "Spawned " + target.Definition.landmarkName + " piece " + selected + " at " + position;
            coinBlocks.Add(new CoinBlock { lane = LaneIndex(lane), at = at, from = at - 5, to = at + 5, skipOnly = true });
            break;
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
            GUI.Label(new Rect(10, 115, 350, 20), $"Coins laid in trails: {debugCoinRows}");
            GUI.Label(new Rect(10, 135, 350, 20), $"Power-up: {pct(debugPowerUpRows):F0}% (target 3-8%)");
            GUI.Label(new Rect(10, 155, 350, 20), $"Sequences started: {debugSequences}{(activeSequence != null ? $" (now: {activeSequence.name})" : "")}");
        }
    }

    public void ResetForNewRun()
    {
        showcaseClearUntilDistance = 0f;
        foreach (var obj in hiddenSceneObjects) if (obj != null) obj.SetActive(true);
        hiddenSceneObjects.Clear();
        foreach (var obj in activeObjects) if (obj != null) ReturnToPool(obj);
        activeObjects.Clear(); plannedSpawns.Clear(); jamLane = -1;
        NewRewardSchedule(); lastPowerUpType = null; lastRareAt = -99999f; SpawnDiagnostics.Clear();   // pending rewards belong to one run only
        lastSideFill = -9999f; columnFront[0] = columnFront[1] = columnFront[2] = float.NaN; plannedCoins.Clear(); coinBlocks.Clear(); laneHazards.Clear(); lastUsedPerLane.Clear();
        activeSequence = null; sequenceRow = breathingRoomRowsRemaining = 0; activeCoinPattern = null;
        director = null; patternCoins.Clear(); DirectorLog.Clear(); coinLaneMemory = 1;
        coinPatternRowIndex = coinPatternRowsRemaining = 0; trailCoinsLeft = 0; trailLane = 1;
        trailSnake = trailSwitching = false; nextSnakeAt = trailGapEnd = switchStart = switchFromX = 0;
        lastStumbleDistance = -9999; lastPowerUpSegmentDistance = -9999; testKalesaPlaced = false; kalesaSpawnedAt = -99999f;
        activeProfile = LandmarkZoneManager.Instance != null ? LandmarkZoneManager.Instance.GetProfile(LandmarkZoneManager.Instance.CurrentZoneIndex) : null;
        nextSpawnDistance = StartRunwayEnd(); coinCursor = nextSpawnDistance;
        nextCollectionDistance = playerController.SegmentDistance + 12;
        RebuildBlockingItems();
        testRunActive = false;   // see the note at the first assignment: Developer Mode must not change the road
        if (testRunActive) BuildTestSegment(); else TestReset();
        PlaceIntroCoins();
    }

    // ================= TEST RUN (Developer Mode only; see TestRun.cs) =================
    // One power-up at a time, in this order, each only after the previous one's effect is over; then the relic set.
    private bool testRunActive;
    private static readonly PowerUpType[] TestOrder =
    {
        PowerUpType.CrowdEvasion,        // Salakot Shield
        PowerUpType.CobraEnergyDrink,    // Inipit Rush
        PowerUpType.CoinMagnet,          // Ensaymada Magnet
        PowerUpType.Ambulance,           // Singkaban Festival
        PowerUpType.Motorcycle,          // Kalesa
    };
    private const float TestShieldWindow = 8f;   // the shield has no timer: move on 8 s after pickup, or when it blocks a hit
    private readonly Dictionary<PowerUpType, SpawnableItem> testItems = new();
    private int testStage;
    private GameObject testPickup;
    private bool testCollected, testSubscribed, testRelicPhase;
    private float testCollectedAt, testNextRelicAt;
    private int testRelicsSpawned;

    /// <summary>What the test run is waiting for, shown at the bottom of the screen during a test run.</summary>
    public string TestStatus
    {
        get
        {
            if (!testRunActive) return "";
            if (testStage >= TestOrder.Length) return testRelicsSpawned < 3 ? "Relics: " + testRelicsSpawned + "/3 placed" : "Collect the 3 relic pieces";
            string name = PowerUpUpgrades.DisplayName(TestOrder[testStage]);
            return "Power-up " + (testStage + 1) + "/" + TestOrder.Length + ": " + name + (testCollected ? " (active - next when it ends)" : " (grab it)");
        }
    }

    private LaneType TestLane(int n) => n % 3 == 0 ? LaneType.Incoming : n % 3 == 1 ? LaneType.Center : LaneType.SameDirection;

    private void TestReset()
    {
        if (testSubscribed && PowerUpManager.Instance != null) PowerUpManager.Instance.PowerUpCollected -= OnTestPowerUp;
        testSubscribed = false; testStage = 0; testPickup = null; testCollected = false; testRelicPhase = false; testRelicsSpawned = 0;
    }

    private void OnTestPowerUp(PowerUpType type)
    {
        if (!testRunActive || testStage >= TestOrder.Length || type != TestOrder[testStage]) return;
        testCollected = true; testCollectedAt = Time.time;
    }

    /// <summary>Called when a test run begins: finds one pickup item per power-up type and resets the sequence. The first pickup is placed by UpdateTestSequence.</summary>
    private void BuildTestSegment()
    {
        TestReset();
        testItems.Clear();
        void Collect(List<SpawnableItem> list)
        {
            if (list == null) return;
            foreach (var item in list)
            {
                if (item == null || item.prefab == null) continue;
                var pickup = item.prefab.GetComponent<PowerUpPickup>();
                if (pickup != null && !testItems.ContainsKey(pickup.Type)) testItems[pickup.Type] = item;
            }
        }
        Collect(PowerUpItems); Collect(powerUpItems);
        var zones = LandmarkZoneManager.Instance;
        if (zones != null) for (int i = 0; i < zones.ZoneCount; i++) Collect(zones.GetProfile(i)?.powerUpItems);
    }

    /// <summary>Removes spawned obstacles/vehicles and not-yet-built plans around a test pickup, so nothing sits on top of it.</summary>
    private void ClearTestArea(Vector3 position, float segmentDist)
    {
        for (int n = activeObjects.Count - 1; n >= 0; n--)
        {
            var obj = activeObjects[n];
            if (obj == null || obj.GetComponent<CoinCollectible>() != null || obj.GetComponentInChildren<PowerUpPickup>() != null || obj.GetComponentInChildren<RelicSetPiecePickup>() != null || obj.GetComponent<HeritageKeyPickup>() != null) continue;
            if (Vector3.Distance(obj.transform.position, position) < 12f) { activeObjects.RemoveAt(n); ReturnToPool(obj); }
        }
        for (int n = plannedSpawns.Count; n > 0; n--)
        {
            var planned = plannedSpawns.Dequeue();
            if (Mathf.Abs(planned.dist - segmentDist) >= 14f) plannedSpawns.Enqueue(planned);
        }
    }

    private bool SpawnTestPickup(PowerUpType type)
    {
        if (!testItems.TryGetValue(type, out var item)) { Debug.LogWarning("[TestRun] No pickup prefab for " + type + " in any zone profile; skipping it."); testStage++; return false; }
        float cornerLimit = PathTurnTrigger.NextCornerSegmentDistance(playerController) - cornerBuildMargin;
        float at = playerController.SegmentDistance + 45f;
        if (at > cornerLimit) return false;                                             // too close to a corner: try again a little later
        var lane = TestLane(testStage);
        SpawnItem(item, lane, at, true);
        testPickup = activeObjects[activeObjects.Count - 1];
        ClearTestArea(testPickup.transform.position, at);
        return true;
    }

    private void SpawnTestRelic()
    {
        RelicRunProgress target = null;
        var zones = LandmarkZoneManager.Instance;
        foreach (var run in learningRuns)
            if (zones != null && run.Definition != null && run.Definition.roadZoneIndex == zones.CurrentZoneIndex) { target = run; break; }
        if (target == null && learningRuns.Count > 0) target = learningRuns[0];
        if (target == null || learningTemplates.Count == 0) { testRelicsSpawned = 3; return; }
        float cornerLimit = PathTurnTrigger.NextCornerSegmentDistance(playerController) - cornerBuildMargin;
        float at = playerController.SegmentDistance + 45f;
        if (at > cornerLimit) return;
        int piece = testRelicsSpawned;
        var obj = GetFromPool(learningTemplates[piece % learningTemplates.Count]);
        var position = GetSlotPosition(TestLane(piece), at, 1.2f);
        obj.transform.SetPositionAndRotation(position, Quaternion.LookRotation(playerController.ForwardDirection));
        var pickup = obj.GetComponent<RelicSetPiecePickup>();
        if (pickup != null) pickup.Configure(target, piece);
        obj.SetActive(true); activeObjects.Add(obj);
        ClearTestArea(position, at);
        testRelicsSpawned++; testNextRelicAt = Time.time + 2.5f;
    }

    private void UpdateTestSequence()
    {
        if (!testRunActive || playerController == null || playerController.IsGameOver) return;
        var manager = PowerUpManager.Instance;
        if (manager != null && !testSubscribed) { manager.PowerUpCollected += OnTestPowerUp; testSubscribed = true; }
        if (testStage >= TestOrder.Length)
        {
            // all five power-ups tested: now the relic set, one piece every few seconds
            testRelicPhase = true;
            if (testRelicsSpawned < 3 && Time.time >= testNextRelicAt) SpawnTestRelic();
            return;
        }
        var type = TestOrder[testStage];
        if (!testCollected)
        {
            if (testPickup == null) { SpawnTestPickup(type); return; }
            // picked up is handled by the collected event; otherwise the pickup was missed or got removed
            bool gone = !testPickup.activeInHierarchy;
            bool passed = Vector3.Dot(testPickup.transform.position - playerController.transform.position, playerController.ForwardDirection) < -8f;
            if (gone || passed)
            {
                if (!gone) { activeObjects.Remove(testPickup); ReturnToPool(testPickup); }
                testPickup = null;                                                       // spawn the same power-up again ahead
            }
            return;
        }
        bool over = manager == null || !manager.IsActive(type);
        if (type == PowerUpType.CrowdEvasion && Time.time - testCollectedAt >= TestShieldWindow) over = true;
        if (over && Time.time - testCollectedAt >= .75f)
        {
            testStage++; testCollected = false; testPickup = null;
            if (testStage >= TestOrder.Length) testNextRelicAt = Time.time + 1f;
        }
    }
    public System.Collections.IEnumerator WarmPools()
    {
        var counts = new Dictionary<GameObject, int>();
        void Include(List<SpawnableItem> items, int count)
        {
            if (items == null) return;
            foreach (var item in items) if (item != null && item.prefab != null)
                counts[item.prefab] = counts.TryGetValue(item.prefab, out int old) ? Mathf.Max(old, count) : count;
        }
        var visited = new HashSet<ZoneProfile>();
        void Profile(ZoneProfile profile)
        {
            if (profile == null || !visited.Add(profile)) return;
            Include(profile.centerLaneObstacles,1); Include(profile.incomingLaneVehicles,2);
            Include(profile.sameDirectionVehicles,2); Include(profile.coinItems,48); Include(profile.powerUpItems,1);
            Profile(profile.fallbackProfile); Profile(profile.redirectProfile);
        }
        Include(centerLaneObstacles,1); Include(incomingLaneVehicles,2); Include(sameDirectionVehicles,2);
        Include(coinItems,48); Include(powerUpItems,1);
        var zones = LandmarkZoneManager.Instance;
        if (zones != null) for (int i = 0; i < zones.ZoneCount; i++) Profile(zones.GetProfile(i));
        foreach (var template in learningTemplates) if (template != null) counts[template] = 3;
        foreach (var pair in counts)
        {
            if (!pools.TryGetValue(pair.Key, out var queue)) pools[pair.Key] = queue = new Queue<GameObject>();
            while (queue.Count < pair.Value)
            {
                var obj = Instantiate(pair.Key);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(obj, gameObject.scene);
                var tag = obj.GetComponent<PooledObject>(); if (tag == null) tag = obj.AddComponent<PooledObject>(); tag.sourcePrefab = pair.Key;
                // Awake prepares themed visuals on active prefabs. Inactive collection templates need activation once.
                obj.SetActive(true); yield return null;
                obj.SetActive(false); queue.Enqueue(obj); inPool.Add(obj);
            }
        }
    }

}
