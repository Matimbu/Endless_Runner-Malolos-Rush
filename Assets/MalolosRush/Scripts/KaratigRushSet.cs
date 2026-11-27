using UnityEngine;

/// <summary>28 Nov 2026: the art for Karatig Jeepney Rush (Resources/Karatig/KaratigRushSet.asset). Own file so the asset keeps its script link.</summary>
public class KaratigRushSet : ScriptableObject
{
    [Tooltip("The existing Malolos Karatig jeepney (a FleetMobile game prefab). Only its look is used: colliders and scripts are stripped.")]
    public GameObject jeep;
}
