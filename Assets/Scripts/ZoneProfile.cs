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
