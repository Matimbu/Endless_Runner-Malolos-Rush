using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Per-zone settings for one landmark zone (STI College, Paseo del Congreso, Barasoain, ...).
/// Assign one of these to a zone on LandmarkZoneManager and RoadSpawner will use it while the
/// player is inside that zone.
///
/// The whole point is ISOLATION: retuning Paseo del Congreso must not change the main straight
/// STI College route. So every field here is an OPT-IN override:
///   - Leave a prefab list EMPTY  -> that zone keeps using RoadSpawner's own list for it.
///   - Leave an override toggle OFF -> that zone keeps using RoadSpawner's own numbers.
/// A zone with no profile at all, or an all-empty profile, behaves exactly as before this existed -
/// which is why adding profiles to the later zones can't disturb the original route.
///
/// Create via: Assets > Create > Malolos Rush > Zone Profile
/// </summary>
[CreateAssetMenu(fileName = "ZoneProfile_", menuName = "Malolos Rush/Zone Profile", order = 0)]
public class ZoneProfile : ScriptableObject
{
    [Tooltip("Which landmark this profile is for - label only, purely so the asset is readable in the " +
             "Project window. The actual zone binding is the slot you drop it into on LandmarkZoneManager.")]
    public string zoneLabel;

    [Header("Spawn Pools — leave a list EMPTY to inherit RoadSpawner's default for it")]
    [Tooltip("Potholes, cones, barriers - the static hazards for this zone.")]
    public List<RoadSpawner.SpawnableItem> centerLaneObstacles = new();
    [Tooltip("Oncoming traffic for this zone.")]
    public List<RoadSpawner.SpawnableItem> incomingLaneVehicles = new();
    [Tooltip("Traffic moving the same way as the player in this zone.")]
    public List<RoadSpawner.SpawnableItem> sameDirectionVehicles = new();
    [Tooltip("Coin prefabs for this zone.")]
    public List<RoadSpawner.SpawnableItem> coinItems = new();
    [Tooltip("Power-up prefabs available in this zone.")]
    public List<RoadSpawner.SpawnableItem> powerUpItems = new();

    [Header("Patterns — leave EMPTY to inherit RoadSpawner's defaults")]
    public List<RoadSpawner.ObstaclePattern> obstaclePatterns = new();
    public List<RoadSpawner.PatternWeight> coinPatternWeights = new();

    [Header("Authored obstacle sequences (wave sets) - opt-in")]
    [Tooltip("Turn ON to give this zone its own multi-row set pieces (waves) from the list below. " +
             "OFF = this zone uses RoadSpawner's own sequences, unchanged.")]
    public bool overrideSequences = false;
    public List<RoadSpawner.ObstacleSequence> obstacleSequences = new();
    [Range(0f, 1f)] public float sequenceChance = 0.3f;
    public float sequenceChanceRampPer100Units = 0.01f;
    [Range(0f, 1f)] public float maxSequenceChance = 0.45f;
    [Tooltip("Rows forced clear after a wave set ends.")]
    public int breathingRowsAfterSequence = 2;
    [Tooltip("Longest gap between the rows of one wave set, in metres (0 = use this profile's / RoadSpawner's max row spacing).")]
    public float sequenceMaxRowGap = 0f;

    [Header("Hand the road back (optional)")]
    [Tooltip("When set, this profile only applies until the lap distance below; after that the spawner uses this fallback profile " +
             "(a themed street inside a longer zone). Empty = this profile applies for the whole zone.")]
    public ZoneProfile fallbackProfile;
    public float fallbackAfterLapDistance = 0f;
    [Tooltip("When set, the spawner switches to this profile from the lap distance below, while this profile's zone is active " +
             "(a themed street that starts before the next zone does). Empty = off.")]
    public ZoneProfile redirectProfile;
    public float redirectFromLapDistance = 0f;

    [Header("Pattern Director (28 Oct)")]
    [Tooltip("ON = obstacle rows in this zone come from the authored pattern library (PatternLibrary), validated for fairness, with tier progression and breathers. OFF = the older random row picker and wave sets.")]
    public bool usePatternDirector = false;
    [Tooltip("3 Nov: zone indexes that share this profile but keep the older row picker (DON: Barasoain, zone 3, stays as it is).")]
    public int[] patternDirectorSkipZones = new int[0];
    [Tooltip("3 Nov (Public Market): when 0 or more, the director picks patterns for this virtual zone id instead of the real zone index, so a themed street inside a zone can have its own pattern set (the market is 8).")]
    public int directorZoneOverride = -1;
    [Tooltip("3 Nov: scales the rest between pattern encounters (1 = as before, 0.5 = twice as busy). Every gap is still widened until the validator proves it is passable.")]
    [Range(.3f, 1.5f)] public float patternRestScale = 1f;
    [Tooltip("3 Nov (Public Market): NoSpawn volumes (by object name) this profile does not respect. The market's NoSpawn keeps Karatigs and buses out; the market's own obstacles come from this profile's list, which holds no vehicles.")]
    public string[] ignoredNoSpawnVolumes = new string[0];
    [Tooltip("7 Nov: ON = no moving vehicle is ever spawned in this profile's road (the Public Market), even from RoadSpawner's default lists.")]
    public bool forbidMovingTraffic = false;

    [Header("Difficulty")]
    [Tooltip("Turn ON to let this zone override RoadSpawner's pacing numbers below. " +
             "OFF = this zone runs on RoadSpawner's own values, unchanged.")]
    public bool overrideDifficulty = false;

    [Space(4)]
    [Tooltip("Chance a row gets an obstacle/vehicle pattern, before the distance ramp.")]
    [Range(0f, 1f)] public float baseObstacleRowChance = 0.18f;
    [Tooltip("How much that chance ramps up per 100 units traveled.")]
    public float obstacleRowChanceRampPer100Units = 0.03f;
    [Range(0f, 1f)] public float maxObstacleRowChance = 0.28f;

    [Space(4)]
    [Tooltip("Chance a row is deliberately left empty for breathing room.")]
    [Range(0f, 1f)] public float clearRowChance = 0.12f;

    [Space(4)]
    [Range(0f, 1f)] public float coinPatternStartChance = 0.55f;
    public float coinPatternChanceRampPer100Units = 0.008f;
    [Range(0f, 1f)] public float maxCoinPatternStartChance = 0.75f;

    [Space(4)]
    [Range(0f, 1f)] public float powerUpChance = 0.05f;
    public float powerUpChanceRampPer100Units = 0.004f;
    [Range(0f, 1f)] public float maxPowerUpChance = 0.15f;
    [Tooltip("Minimum distance along the road between power-up spawns.")]
    public float minPowerUpSpacing = 80f;

    [Space(4)]
    [Tooltip("Distance between spawned rows - lower values pack this zone tighter.")]
    public float minRowSpacing = 15f;
    public float maxRowSpacing = 25f;

    [Space(4)]
    public float vehicleSpeedRampPer100Units = 0.3f;
    public float maxVehicleSpeedMultiplier = 1.8f;
}
