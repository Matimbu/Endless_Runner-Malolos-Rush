using System.Collections.Generic;
using UnityEngine;

/// <summary>Ordered skin list shared by the menu, player and editor preview.</summary>
[CreateAssetMenu(fileName = "SkinCatalog", menuName = "Malolos Rush/Skin Catalog")]
public class SkinCatalog : ScriptableObject
{
    public List<SkinDefinition> skins = new();
    [Header("Independent head cosmetic")]
    public GameObject singkabanFloralHeadwear;
    [Tooltip("Used when a skin has no animator override; keep in step with the player.")]
    public RuntimeAnimatorController defaultAnimatorController;
}

