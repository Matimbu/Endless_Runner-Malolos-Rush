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

    public enum Gender { Unspecified, Male, Female }
    // Zero retains every existing coin-priced definition's behavior.
    public enum UnlockMethod { LegacyCoins, RelicTokens, CollectionCompletion }
    [Header("Complete character sets")]
    public Gender gender;
    public string setId;
    public string unlockLandmarkId;
    public string unlockLandmarkName;
    public bool needsRiderRefit;
    public UnlockMethod unlockMethod;
    [Min(0), Tooltip("0 means not priced yet, never a free token purchase.")]
    public int relicTokenCost;
    public SkinUnlockRequirements unlockRequirements;
    public bool UsesSetRewards => unlockMethod != UnlockMethod.LegacyCoins;

    [Header("Character visual and motorcycle fit")]
    [Tooltip("Visual-only prefab with a baked RiderSkinBinding; no player collider or controller.")]
    public GameObject visualPrefab;
    [Tooltip("Gameplay-only size correction to match the original Mixamo student. Menu and cutscene prefabs retain their authored scale.")]
    [Min(0.01f)] public float runningScaleMultiplier = 1f;
    [Tooltip("Gameplay-only shoe clearance above the model origin, in player-local metres.")]
    public float runningGroundOffset;
    [Tooltip("Optional Resources path for a detailed menu-only preview. Gameplay always uses visualPrefab.")]
    public string previewResourcePath;
    [Tooltip("Optional Humanoid pose/clip used only by the outfit preview pages, never in gameplay.")]
    public AnimationClip previewPoseClip;
    [Tooltip("Preview only: degrees to lift both arms away from the body so posed hands don't sink into the outfit.")]
    public float previewPoseArmOut;
    public MalolosRush.Riding.SkinSwap.RideFitProfile motorcycleFit;
    [Tooltip("Optional override; otherwise the player's existing running controller is reused.")]
    public RuntimeAnimatorController animatorController;
}
