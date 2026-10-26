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
        plannedSpawns.Clear(); plannedCoins.Clear(); coinBlocks.Clear();
        if (playerController != null)
        {
            nextSpawnDistance = playerController.SegmentDistance + clearRunwayAfterTurn;
            coinCursor = nextSpawnDistance;
            nextCollectionDistance = playerController.SegmentDistance + 12f;
        }
        for (int i = activeObjects.Count - 1; i >= 0; i--)
        {
            var obj = activeObjects[i];
            if (obj == null || obj.GetComponent<VehicleMover>() == null) continue;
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

    [Header("Corner Turns")]
    [Tooltip("Clear road the player gets immediately after a corner turn, before anything spawns " +
             "again. Coming out of a turn the camera is still swinging and the player has to re-read " +
             "a road they have never seen, so they need at least the normal Spawn Ahead Distance of " +
             "warning - otherwise an obstacle can be on top of them within a fraction of a second.")]
    [SerializeField] private float clearRunwayAfterTurn = 60f;

    [Header("Landmark Showcases")]
    [Tooltip("Hazard-free road ahead of the player when a showcase hands the camera back. The player has been " +
             "looking at a building, not the road, so nothing may be waiting right in front of them. Coins and " +
             "power-ups are kept.")]
    [SerializeField] private float clearRunwayAfterShowcase = 45f;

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
    private readonly List<GameObject> activeObjects = new();
    private List<SpawnableItem> allBlockingItems;
    // ---- planning: rows are decided planLeadDistance before they are built (cleared at every corner)
    private struct PlannedSpawn { public SpawnableItem item; public LaneType lane; public float dist; public int zone, lap; }
    private struct PlannedCoin { public SpawnableItem item; public float dist, x, y; }
    // what the coin trail must steer round, in segment distance: [from, to] in one lane
    private struct CoinBlock { public int lane; public float from, to, at; public bool jumpable, skipOnly; }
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
        nextSpawnDistance = playerController.SegmentDistance + spawnAheadDistance;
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
        lastObstacleRowDist = -9999f;      // a new straight: nothing behind constrains the next row
        activeSequence = null;             // a set piece never wraps round a corner
        // plans were made in the old leg's frame - start the new leg fresh
        plannedSpawns.Clear();
        plannedCoins.Clear();
        coinBlocks.Clear();
        coinCursor = nextSpawnDistance;
        trailCoinsLeft = 0;
        trailSwitching = false;
        trailGapEnd = coinCursor;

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
        float playerS = playerController.SegmentDistance;

        // 1. decide rows well ahead of where they are built
        while (nextSpawnDistance < playerS + spawnAheadDistance + planLeadDistance)
        {
            SpawnRow(nextSpawnDistance);
            nextSpawnDistance += activeSequence != null ? SequenceRowGap(activeSequence) : Random.Range(MinRowSpacing, MaxRowSpacing);
        }

        // 2. lay coin trails up to where no future row can still change them
        PlanCoinsUpTo(nextSpawnDistance - Mathf.Max(coinClearBeforeOncoming, coinClearBeforeBlocker));

        // 3. build what is now in reach
        while (plannedSpawns.Count > 0 && plannedSpawns.Peek().dist < playerS + spawnAheadDistance)
        {
            var p = plannedSpawns.Dequeue();
            if (LandmarkZoneManager.Instance == null || (p.zone == LandmarkZoneManager.Instance.CurrentZoneIndex
                && p.lap == LandmarkZoneManager.Instance.CurrentLap)) SpawnItem(p.item, p.lane, p.dist);
        }
        while (plannedCoins.Count > 0 && plannedCoins.Peek().dist < playerS + coinSpawnAhead)
        {
            var c = plannedCoins.Dequeue();
            SpawnCoin(c);
        }

        DespawnBehindPlayer();
        UpdateLandmarkCollections();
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
            if (obj.GetComponent<CoinCollectible>() != null || obj.GetComponentInChildren<RelicSetPiecePickup>() != null) continue;
            activeObjects.RemoveAt(i);
            ReturnToPool(obj);
        }
    }

    /// <summary>Called by LandmarkShowcaseManager as the camera comes back to the run: removes every obstacle and
    /// vehicle within clearRunwayAfterShowcase ahead, built or still planned, so the player isn't handed an unfair
    /// hit after watching the landmark. Coins and power-ups stay.</summary>
    public void ClearRunwayAfterShowcase()
    {
        if (playerController == null) return;

        float limit = playerController.SegmentDistance + clearRunwayAfterShowcase;
        int dropped = 0;
        for (int n = plannedSpawns.Count; n > 0; n--)
        {
            var p = plannedSpawns.Dequeue();
            if (p.dist < limit) { dropped++; continue; }
            plannedSpawns.Enqueue(p);   // queue stays in distance order: only the near end is removed
        }

        Vector3 forward = playerController.ForwardDirection;
        Vector3 playerPos = player.position;
        int cleared = 0;
        for (int i = activeObjects.Count - 1; i >= 0; i--)
        {
            var obj = activeObjects[i];
            if (obj.GetComponentInChildren<CoinCollectible>() != null || obj.GetComponentInChildren<PowerUpPickup>() != null || obj.GetComponentInChildren<RelicSetPiecePickup>() != null) continue;
            Vector3 offset = obj.transform.position - playerPos;
            float ahead = Vector3.Dot(offset, forward);
            if (ahead < -2f || ahead > clearRunwayAfterShowcase) continue;
            if (Mathf.Abs(Vector3.Dot(offset, playerController.RightDirection)) > 8f) continue;
            activeObjects.RemoveAt(i);
            ReturnToPool(obj);
            cleared++;
        }

        if (showDebugInfo)
            Debug.Log($"[RoadSpawner] Showcase runway: cleared {cleared} hazards, dropped {dropped} planned.");
    }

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
        if (zoneProfile.redirectProfile != null && rowLap >= zoneProfile.redirectFromLapDistance) want = zoneProfile.redirectProfile;
        else if (zoneProfile.fallbackProfile != null && rowLap >= zoneProfile.fallbackAfterLapDistance) want = zoneProfile.fallbackProfile;
        if (want == activeProfile) return;
        activeProfile = want;
        RebuildBlockingItems();
    }

    private void SpawnRow(float segmentDist)
    {
        ApplyProfileFallback(segmentDist);
        debugRowsGenerated++;
        // Ramps use total path distance (never resets at a corner), NOT segmentDist (which does) -
        // difficulty should keep climbing through a turn, not reset every time the road bends.
        float distance = playerController.CurrentDistance;

        // 1. Forced clear row - breathing-room cooldown after a hard pattern, or a random roll.
        bool forceClear = breathingRoomRowsRemaining > 0 && activeSequence == null;
        if (forceClear) breathingRoomRowsRemaining--;

        if (forceClear || (activeSequence == null && Random.value < ClearRowChance))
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
            if (step.HasAuthoredItems || IsRowReachable(step, segmentDist)) pattern = step;   // authored rows are trusted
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
                foreach (LaneType lane in pattern.blockedLanes)
                {
                    if (IsBlockedByNoSpawnZone(lane, segmentDist)) continue;

                    var authored = pattern.AuthoredItemFor(lane);
                    var item = authored != null ? AuthoredItem(authored)
                                                : PickWeightedItem(allBlockingItems, lastUsedPerLane.GetValueOrDefault(lane), distance, lane);
                    if (item == null) continue;

                    Plan(item, lane, segmentDist);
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

        // 4. Power-up - spacing gated, only in a lane nothing else has claimed this row.
        float currentPowerUpChance = Mathf.Min(
            PowerUpChance + (distance / 100f) * PowerUpChanceRamp,
            MaxPowerUpChance
        );

        // TEMP (DON 25 Oct): one Kalesa pickup right at the start of every run, for testing the sitting ride.
        if (testKalesaAtStart && !testKalesaPlaced)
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
                    Plan(item, lane, segmentDist);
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
            if (IsStumbleHazard(item) && distance - lastStumbleDistance < minStumbleSpacing) continue;   // potholes spaced out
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
                if (IsStumbleHazard(item) && distance - lastStumbleDistance < minStumbleSpacing) continue;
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
        var power = item.prefab.GetComponent<PowerUpPickup>();
        if (power != null && power.Type == PowerUpType.Motorcycle)
            kalesaSpawnedLap = LandmarkZoneManager.Instance != null ? LandmarkZoneManager.Instance.CurrentLap : 1;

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

    // ================= PLANNING =================

    /// <summary>Queues an obstacle / vehicle / power-up to be built when the player gets within Spawn Ahead
    /// Distance, and tells the coin trails what to steer round.</summary>
    private static bool IsStumbleHazard(SpawnableItem item) =>
        item != null && item.prefab != null && item.prefab.GetComponentInChildren<StumbleHazard>(true) != null;

    private void Plan(SpawnableItem item, LaneType lane, float dist)
    {
        if (IsStumbleHazard(item))
            lastStumbleDistance = playerController.CurrentDistance;   // same measure PickWeightedItem compares against
        plannedSpawns.Enqueue(new PlannedSpawn { item = item, lane = lane, dist = dist, zone = LandmarkZoneManager.Instance != null ? LandmarkZoneManager.Instance.CurrentZoneIndex : 0, lap = LandmarkZoneManager.Instance != null ? LandmarkZoneManager.Instance.CurrentLap : 1 });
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
        else if (jumpArcs && item.category == SpawnCategory.Obstacle && TopHeight(item.prefab) <= jumpableMaxHeight)
        {
            float half = ArcHalf;
            block.jumpable = true; block.from = dist - half; block.to = dist + half;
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
            if (k.lane == i && !k.jumpable && !k.skipOnly && k.from <= b && k.to >= a) return true;
        return false;
    }

    /// <summary>Clear running room in lane i from s (0 if s itself is blocked), capped at max.</summary>
    private float FreeLength(int i, float s, float max)
    {
        float free = max;
        foreach (var k in coinBlocks)
        {
            if (k.lane != i || k.jumpable || k.skipOnly || k.to < s) continue;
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

            bool skip = false; float lift = 0f;
            foreach (var kb in coinBlocks)
            {
                if (kb.lane != nearLane || s < kb.from || s > kb.to) continue;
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
            plannedCoins.Enqueue(new PlannedCoin { item = item, dist = s, x = x, y = item.heightOffset + lift });
            debugCoinRows++;
        }

        // forget blocks the trails are long past
        float behind = playerController.SegmentDistance - 30f;
        coinBlocks.RemoveAll(k => k.to < behind);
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
        return Physics.CheckSphere(pos, 1f, noSpawnLayer, QueryTriggerInteraction.Collide);
    }

    private void SpawnCoin(PlannedCoin c)
    {
        Vector3 forward = playerController.ForwardDirection;
        Vector3 pos = playerController.SegmentOrigin + forward * c.dist + playerController.RightDirection * c.x;
        pos.y = c.y;
        GameObject obj = GetFromPool(c.item.prefab);
        obj.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(forward, Vector3.up) * c.item.prefab.transform.rotation);
        obj.SetActive(true);
        activeObjects.Add(obj);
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

    [Header("Educational collections")]
    [SerializeField] private bool randomLandmarkCollections = true;
    private readonly List<RelicRunProgress> learningRuns = new();
    private readonly List<GameObject> learningTemplates = new();
    private float nextCollectionDistance;
    public string CollectionDebugStatus { get; private set; } = "Not initialized";
    private bool IsCollectionSlotProtected(LaneType lane, float at, RelicSetDefinition set)
    {
        if (noSpawnLayer.value == 0) return false;
        string landmarkStrip = set.roadZoneIndex == 0 ? "NoSpawn_SKICollege"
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
    private int kalesaSpawnedLap = -1;
    private bool IsUnavailableKalesa(SpawnableItem item)
    {
        if (item == null || item.prefab == null) return true;
        var pickup = item.prefab.GetComponent<PowerUpPickup>();
        int lap = LandmarkZoneManager.Instance != null ? LandmarkZoneManager.Instance.CurrentLap : 1;
        if (pickup == null || pickup.Type != PowerUpType.Motorcycle) return false;
        if (kalesaSpawnedLap == lap) return true;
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
    private void UpdateLandmarkCollections()
    {
        if (!randomLandmarkCollections || learningTemplates.Count == 0 || playerController == null || LandmarkZoneManager.Instance == null) { CollectionDebugStatus = "Missing active collection references"; return; }
        if (GameManager.Instance != null && (GameManager.Instance.IsPaused || GameManager.Instance.IsGameOver)) { CollectionDebugStatus = "Run paused or over"; return; }
        float current = playerController.SegmentDistance;
        if (current < nextCollectionDistance) return;
        // The Casa Real leg is short. Twelve-metre collection rows leave three opportunities
        // while keeping forty metres of visual warning and all existing hazard reachability rules.
        nextCollectionDistance = current + 12f;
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
        float at = current + 40;
        int start = Random.Range(0, 3);
        for (int attempt = 0; attempt < 3; attempt++)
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
}
