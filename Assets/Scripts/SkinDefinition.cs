using UnityEngine;

/// <summary>
/// One purchasable player skin. Create via: Assets > Create > Malolos Rush > Skin.
///
/// Optional prepared visual and riding profile connect the existing shop to character art.
/// Skins without a model keep their existing save keys and shop data.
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

    [Header("Character visual and motorcycle fit")]
    [Tooltip("Visual-only prefab with a baked RiderSkinBinding; no player collider or controller.")]
    public GameObject visualPrefab;
    public MalolosRush.Riding.SkinSwap.RideFitProfile motorcycleFit;
    [Tooltip("Optional override; otherwise the player's existing running controller is reused.")]
    public RuntimeAnimatorController animatorController;
}
