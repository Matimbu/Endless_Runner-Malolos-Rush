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
        if (AdminMode.UnlockAll) return true;   // tester switch: shown as owned, nothing is saved
        if (skin.ownedByDefault) return true;
        return PlayerPrefs.GetInt(OWNED_PREFIX + skin.skinId, 0) == 1;
    }

    public static bool IsVisualReady(SkinDefinition skin)
    {
        if (skin == null) return false;
        if (!skin.UsesSetRewards) return true; // Existing female/default/legacy behavior stays intact.
        if (skin.visualPrefab == null || skin.needsRiderRefit || skin.motorcycleFit == null) return false;
        var binding = skin.visualPrefab.GetComponent<MalolosRush.Riding.SkinSwap.RiderSkinBinding>();
        var animator = skin.visualPrefab.GetComponentInChildren<Animator>(true);
        return binding != null && binding.IsBaked && binding.Validate(out _)
            && animator != null && animator.avatar != null && animator.avatar.isValid && animator.avatar.isHuman;
    }

    public static bool CanEquip(SkinDefinition skin) => IsOwned(skin) && IsVisualReady(skin);
    /// <summary>Heritage Relic price from the one price table (HeritageRelicPrices), else the skin's own relicTokenCost.
    /// 0 = not sold for relics. A "complete the collections" outfit keeps that rule and is never sold.</summary>
    public static int RelicCost(SkinDefinition skin)
    {
        if (skin == null || skin.ownedByDefault || skin.unlockMethod == SkinDefinition.UnlockMethod.CollectionCompletion) return 0;
        int table = HeritageRelicPrices.Outfit(skin.skinId);
        if (table > 0) return table;
        return skin.unlockMethod == SkinDefinition.UnlockMethod.RelicTokens ? Mathf.Max(0, skin.relicTokenCost) : 0;
    }

    /// <summary>True when this outfit is bought with Heritage Relics (never coins).</summary>
    public static bool UsesRelics(SkinDefinition skin) => RelicCost(skin) > 0;
    /// <summary>29 Nov: the coins a keys outfit ALSO costs (0 = keys only). See HeritageRelicPrices.OutfitCoins.</summary>
    public static int CoinCost(SkinDefinition skin) => UsesRelics(skin) ? HeritageRelicPrices.OutfitCoins(skin.skinId) : 0;
    /// <summary>"65 KEYS" or "65 KEYS + 3,000 COINS".</summary>
    public static string KeysAndCoins(SkinDefinition skin) { int c = CoinCost(skin); return RelicCost(skin) + " KEYS" + (c > 0 ? $" + {c:N0} COINS" : ""); }

    public static bool CanAfford(SkinDefinition skin)
    {
        if (skin == null) return false;
        if (skin.unlockMethod == SkinDefinition.UnlockMethod.CollectionCompletion) return false;
        if (UsesRelics(skin)) return IsVisualReady(skin) && RelicWallet.Balance >= RelicCost(skin) && GetCoins() >= CoinCost(skin);
        if (skin.unlockMethod == SkinDefinition.UnlockMethod.RelicTokens) return false;   // no price yet
        return skin.price > 0 && GetCoins() >= skin.price;   // a locked outfit with no price yet is not free
    }

    public static bool TryClaimCollection(SkinDefinition skin)
    {
        if (!CloudSave.CanMutate) return false;
        if (skin == null || string.IsNullOrWhiteSpace(skin.skinId) || IsOwned(skin)
            || skin.unlockMethod != SkinDefinition.UnlockMethod.CollectionCompletion
            || skin.unlockRequirements == null || !skin.unlockRequirements.IsComplete) return false;
        PlayerPrefs.SetInt(OWNED_PREFIX + skin.skinId, 1);
        PlayerPrefs.Save(); CloudSave.ProgressChanged();
        return true;
    }

    public static void ClaimEligibleCollections(System.Collections.Generic.IEnumerable<SkinDefinition> skins)
    {
        if (skins != null) foreach (var skin in skins) TryClaimCollection(skin);
    }

    public static string RequirementLabel(SkinDefinition skin)
    {
        if (skin == null) return "UNAVAILABLE";
        if (skin.unlockMethod == SkinDefinition.UnlockMethod.CollectionCompletion)
            return "Complete all 7 landmark entries";
        if (UsesRelics(skin)) return KeysAndCoins(skin);
        if (skin.unlockMethod == SkinDefinition.UnlockMethod.RelicTokens) return "RELICS - COMING SOON";
        return skin.price > 0 ? $"{skin.price:N0} COINS" : "COMING SOON";
    }

    public static string ActionLabel(SkinDefinition skin)
    {
        if (IsEquipped(skin)) return "EQUIPPED";
        if (skin != null && skin.UsesSetRewards && !IsVisualReady(skin)) return "MODEL PENDING";
        if (IsOwned(skin)) return "EQUIP";
        if (skin != null && skin.unlockMethod == SkinDefinition.UnlockMethod.CollectionCompletion) return "COMPLETE COLLECTIONS";
        if (skin != null && skin.unlockMethod == SkinDefinition.UnlockMethod.RelicTokens && !UsesRelics(skin)) return "COMING SOON";
        if (UsesRelics(skin)) return CoinCost(skin) > 0 ? "UNLOCK" : $"UNLOCK - {RelicCost(skin)} RELICS";
        return RequirementLabel(skin);
    }

    /// <summary>
    /// Buys the skin if it isn't already owned and the player can afford it, deducting the price.
    /// Returns false and changes nothing otherwise, so the caller can just refresh the UI either way.
    /// </summary>
    public static bool TryPurchase(SkinDefinition skin)
    {
        if (!CloudSave.CanMutate) return false;
        if (skin == null || string.IsNullOrWhiteSpace(skin.skinId) || IsOwned(skin) || !CanAfford(skin)) return false;
        // Relic outfits: balance and ownership are written together by the shared wallet.
        if (UsesRelics(skin))
        {   // 29 Nov: keys AND coins for the top outfits; nothing is spent unless both are there
            int coinCost = CoinCost(skin), have = GetCoins();
            if (have < coinCost) return false;
            if (!RelicWallet.TryBuy(OWNED_PREFIX + skin.skinId, RelicCost(skin))) return false;
            if (coinCost > 0) { PlayerPrefs.SetInt(GameManager.TOTAL_COINS_KEY, have - coinCost); PlayerPrefs.Save(); CloudSave.ProgressChanged(); }
            return true;
        }

        int coins = GetCoins();
        if (coins < skin.price) return false;

        PlayerPrefs.SetInt(GameManager.TOTAL_COINS_KEY, coins - skin.price);
        PlayerPrefs.SetInt(OWNED_PREFIX + skin.skinId, 1);
        PlayerPrefs.Save(); CloudSave.ProgressChanged();
        return true;
    }

    // ---------------- EQUIPPING ----------------

    public static string GetEquippedId() => PlayerPrefs.GetString(EQUIPPED_KEY, "");

    public static bool IsEquipped(SkinDefinition skin)
        => skin != null && !string.IsNullOrEmpty(skin.skinId) && GetEquippedId() == skin.skinId;

    /// <summary>Takes off an outfit the player no longer owns (e.g. after Developer Mode is switched off); the default runner returns.</summary>
    public static void RepairEquipped(System.Collections.Generic.IEnumerable<SkinDefinition> skins)
    {
        if (skins == null) return;
        foreach (var skin in skins)
        {
            if (!IsEquipped(skin) || IsOwned(skin)) continue;
            PlayerPrefs.DeleteKey(EQUIPPED_KEY);
            PlayerPrefs.Save(); CloudSave.ProgressChanged();
            EquippedChanged?.Invoke(null);
            return;
        }
    }

    /// <summary>Equips an owned skin. Ignores skins the player hasn't bought.</summary>
    public static bool TryEquip(SkinDefinition skin)
    {
        if (!CloudSave.CanMutate) return false;
        if (skin == null || string.IsNullOrWhiteSpace(skin.skinId) || !CanEquip(skin)) return false;

        PlayerPrefs.SetString(EQUIPPED_KEY, skin.skinId);
        PlayerPrefs.Save(); CloudSave.ProgressChanged();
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
        PlayerPrefs.Save(); CloudSave.ProgressChanged();
        EquippedChanged?.Invoke(null);
    }
}
