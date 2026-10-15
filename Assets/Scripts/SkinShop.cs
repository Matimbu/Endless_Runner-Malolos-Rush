using UnityEngine;

/// <summary>
/// Save/query layer for the skin shop. Static because both scenes need it and neither should have
/// to own an instance: the Main Menu spends coins, and the GamePlay scene will read the equipped
/// skin once real character art exists.
///
/// Coins are the SAME bank the player earns in a run - GameManager adds to it at the end of every
/// run, and buying a skin subtracts from it. There's one key, shared deliberately, so there's no
/// way for a "shop balance" to drift out of sync with what the player actually earned.
/// </summary>
public static class SkinShop
{
    public static event System.Action<SkinDefinition> EquippedChanged;

    private const string OWNED_PREFIX = "SkinOwned_";
    private const string EQUIPPED_KEY = "EquippedSkin";

    // ---------------- COINS ----------------

    /// <summary>Coins banked across all runs - the player's spendable balance.</summary>
    public static int GetCoins() => PlayerPrefs.GetInt(GameManager.TOTAL_COINS_KEY, 0);

    // ---------------- OWNERSHIP ----------------

    public static bool IsOwned(SkinDefinition skin)
    {
        if (skin == null) return false;
        if (skin.ownedByDefault) return true;
        return PlayerPrefs.GetInt(OWNED_PREFIX + skin.skinId, 0) == 1;
    }

    public static bool CanAfford(SkinDefinition skin) => skin != null && GetCoins() >= skin.price;

    /// <summary>
    /// Buys the skin if it isn't already owned and the player can afford it, deducting the price.
    /// Returns false and changes nothing otherwise, so the caller can just refresh the UI either way.
    /// </summary>
    public static bool TryPurchase(SkinDefinition skin)
    {
        if (skin == null || IsOwned(skin)) return false;

        int coins = GetCoins();
        if (coins < skin.price) return false;

        PlayerPrefs.SetInt(GameManager.TOTAL_COINS_KEY, coins - skin.price);
        PlayerPrefs.SetInt(OWNED_PREFIX + skin.skinId, 1);
        PlayerPrefs.Save();
        return true;
    }

    // ---------------- EQUIPPING ----------------

    public static string GetEquippedId() => PlayerPrefs.GetString(EQUIPPED_KEY, "");

    public static bool IsEquipped(SkinDefinition skin)
        => skin != null && !string.IsNullOrEmpty(skin.skinId) && GetEquippedId() == skin.skinId;

    /// <summary>Equips an owned skin. Ignores skins the player hasn't bought.</summary>
    public static bool TryEquip(SkinDefinition skin)
    {
        if (skin == null || !IsOwned(skin)) return false;

        PlayerPrefs.SetString(EQUIPPED_KEY, skin.skinId);
        PlayerPrefs.Save();
        EquippedChanged?.Invoke(skin);
        return true;
    }

    // ---------------- DEBUG ----------------

    /// <summary>Wipes every purchase and the equipped skin. Coins are left alone.</summary>
    public static void ResetAllPurchases(System.Collections.Generic.IEnumerable<SkinDefinition> allSkins)
    {
        if (allSkins != null)
        {
            foreach (var s in allSkins)
                if (s != null && !string.IsNullOrEmpty(s.skinId))
                    PlayerPrefs.DeleteKey(OWNED_PREFIX + s.skinId);
        }
        PlayerPrefs.DeleteKey(EQUIPPED_KEY);
        PlayerPrefs.Save();
        EquippedChanged?.Invoke(null);
    }
}
