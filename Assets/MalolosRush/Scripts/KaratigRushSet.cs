using UnityEngine;

/// <summary>28 Nov 2026: art for the themed events (ThemedEvents.cs): the Karatig jeepney and the marching band (Resources/Karatig/KaratigRushSet.asset). Own file so the asset keeps its script link.</summary>
public class KaratigRushSet : ScriptableObject
{
    [Tooltip("The existing Malolos Karatig jeepney (a FleetMobile game prefab). Only its look is used: colliders and scripts are stripped.")]
    public GameObject jeep;
    [Tooltip("28 Nov (Marching Band event): marching band prefabs shown on the sidewalks, look only (colliders, scripts and FX stripped).")]
    public GameObject[] band;
    [Tooltip("28 Nov (Traffic Light Challenge): stopped cars for the red lanes (Obs_ParkedSedan_Game / Obs_ParkedSUV_Game, real obstacles).")]
    public GameObject[] stoppedCars;
}
