using UnityEngine;

/// <summary>
/// One purchasable player skin. Create via: Assets > Create > Malolos Rush > Skin.
///
/// Deliberately holds no model reference yet - the character art doesn't exist, and the shop
/// (buying, owning, equipping, saving) is worth having working before it does. When the real skins
/// arrive, add the prefab/material field here and read it where the player is spawned; nothing else
/// in the shop needs to change.
/// </summary>
[CreateAssetMenu(fileName = "Skin_", menuName = "Malolos Rush/Skin", order = 1)]
public class SkinDefinition : ScriptableObject
{
    [Tooltip("Save key - must be unique and must NOT change once players have bought it, or they " +
             "lose the purchase.")]
    public string skinId;

    [Tooltip("Shown in the shop.")]
    public string displayName;

    [TextArea(2, 4)]
    public string description;

    [Tooltip("Cost in total coins collected across all runs. 0 = free.")]
    public int price;

    [Tooltip("Optional shop artwork. While it's empty the entry falls back to Preview Colour, so " +
             "placeholder skins still read as distinct.")]
    public Sprite icon;

    [Tooltip("Stand-in swatch used until real artwork exists.")]
    public Color previewColor = Color.white;

    [Tooltip("Tick for the starting skin so the player always owns at least one.")]
    public bool ownedByDefault;
}
