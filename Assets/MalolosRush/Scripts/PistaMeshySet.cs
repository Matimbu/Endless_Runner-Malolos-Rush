using UnityEngine;

/// <summary>
/// 23 Nov 2026: DON's Meshy models for the Pista mini-games (Resources/Pista/PistaMeshySet.asset, made by Editor/MeshyPropsBuilder.cs).
/// Each prefab is normalised: bottom at y 0, centred, the LONGEST side 1 m, so PistaGames scales it to the size it needs.
/// Null entries fall back to the old primitive shapes. Own file so the asset keeps its script link.
/// </summary>
public class PistaMeshySet : ScriptableObject
{
    public GameObject candy, gift, clayPot, sipa, prizePole, shards, stall, cart, taho;   // stall/cart: fiesta stalls beside every arch
}
