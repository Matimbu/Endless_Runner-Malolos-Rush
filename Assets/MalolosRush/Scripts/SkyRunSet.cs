using UnityEngine;

/// <summary>23 Nov 2026: the prefabs FlyoverSkyRun lays out (Resources/SkyRun/SkyRunSet.asset, made by Editor/SkyRunBuilder.cs). Own file so the asset keeps its script link.</summary>
public class SkyRunSet : ScriptableObject
{
    public GameObject pad, leftVehicle, centreVehicle, rightVehicle, coin;
    public GameObject ejeepA, ejeepB, commuter, dyamante;   // v2: the roof chains into the jam
}
