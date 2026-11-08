using System;

/// <summary>
/// 7 Nov 2026 (DON's obstacle, traffic and collectible overhaul). One place that says which prefabs may be SPAWNED as gameplay hazards.
/// Nothing is deleted: the prefabs, models and scene placements stay. RoadSpawner refuses these names at planning time, and the Editor
/// builders skip them, so regenerating a ZoneProfile cannot bring them back. Pure C# (prefab names only), so the offline simulation can use it.
/// </summary>
public static class SpawnPolicy
{
    /// <summary>Never a gameplay hazard (DON 7 Nov): produce trip hazards and every marching-band variant.</summary>
    static readonly string[] Excluded =
    {
        "PM_T01a_BananaPeel", "PM_T01b_Cabbage", "PM_T01c_Watermelon", "PM_T01d_RolledFruit",
        "MarchingBand",
        "UTurnJeep",   // swings across lanes; DON's rule: no vehicle ever changes lanes (in no profile today; kept out for good)
    };

    /// <summary>Scenery only: may stay where DON placed them in the scene, but the spawner never places them as hazards.
    /// 8 Nov (DON: "each zone has its designated obstacles so it feels alive"): the heritage stalls, tapayan and all market items are
    /// obstacles again in their own zones; only these three highway props stay scenery.</summary>
    static readonly string[] SceneryOnly = { "AsphaltRoller", "DPWH_Signage", "ConeLine" };

    /// <summary>Road-works hazards: only inside patterns flagged as a construction area (PatternDef.construction).</summary>
    static readonly string[] Construction =
    {
        "UtilityScaffolding", "RoadExcavation", "RoadWorkBarrier", "WorkerBarricade", "WorkerManhole", "WorkerSign",
    };

    /// <summary>Rare curated encounters: picked at a small weight and never twice within RareSpacingMeters.</summary>
    // 8 Nov: the carabao cart is Old Malolos's main wall (DON's Duck and Weave set), so it is no longer rare
    // 8 Nov (DON: "Malolos has a festival month to month, so a Singkaban arch is understandable"): the arch is the regular slide
    // obstacle on MacArthur and Paseo now, so it is no longer rare.
    static readonly string[] Rare = { "BrokenPlanks", "Kalesa" };
    public const float RareSpacingMeters = 600f;

    static bool Has(string name, string[] tokens)
    {
        if (string.IsNullOrEmpty(name)) return false;
        foreach (var t in tokens) if (name.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    public static bool IsExcluded(string prefabName) => Has(prefabName, Excluded);
    public static bool IsSceneryOnly(string prefabName) => Has(prefabName, SceneryOnly);
    /// <summary>True when the spawner must never place this prefab (excluded or scenery only).</summary>
    public static bool IsBlockedFromSpawning(string prefabName) => IsExcluded(prefabName) || IsSceneryOnly(prefabName);
    public static bool IsConstruction(string prefabName) => Has(prefabName, Construction);
    public static bool IsRare(string prefabName) => Has(prefabName, Rare);

    /// <summary>7 Nov: trip hazards that stand up and are jumped like a barrier (a miss is a stumble + guard pressure, not a crash).
    /// Every other trip hazard (pothole, excavation, broken planks) is flat: a Pit, kept out of coin arcs so coins never hide it.</summary>
    static readonly string[] StandingTrip = { "ConeBarrier", "JerseyBarrier", "RoadWorkBarrier", "PabalatStand", "BakeshopStall", "Tapayan", "BayongPile" };
    public static bool IsStandingTripBarrier(string prefabName) => Has(prefabName, StandingTrip);

    // ---- MacArthur traffic mix (DON 7 Nov): 65% regular jeepneys, 30% e-jeeps, 5% buses. Trucks are not in the mix.
    public enum VehicleKind { Jeepney, EJeep, Bus, Other }
    /// <summary>Names alone are not reliable (several rebranded models have brand names), so a body longer than
    /// BusMinLength metres counts as a bus; "EJeep" in the name is an e-jeep; trucks are left out of the mix.</summary>
    public const float BusMinLength = 9.5f;
    static readonly string[] TruckTokens = { "Hauler", "Container", "Truck" }, BusTokens = { "Bus", "Coach" }, EJeepTokens = { "EJeep", "E_Jeep" };
    public static VehicleKind KindOf(string prefabName, float bodyLength)
    {
        if (Has(prefabName, TruckTokens)) return VehicleKind.Other;
        if (Has(prefabName, BusTokens) || bodyLength >= BusMinLength) return VehicleKind.Bus;
        if (Has(prefabName, EJeepTokens)) return VehicleKind.EJeep;
        return VehicleKind.Jeepney;
    }
    public static float KindShare(VehicleKind k) => k == VehicleKind.Jeepney ? .65f : k == VehicleKind.EJeep ? .30f : k == VehicleKind.Bus ? .05f : 0f;

    /// <summary>Same-direction traffic drives at this share of the runner's speed, so the runner always overtakes it.</summary>
    public const float SameWaySpeedRatio = .4f;
}
