using UnityEngine;

/// <summary>
/// Save/query layer for power-up upgrades, mirroring SkinShop so the two behave the same way and
/// spend from the same coin bank.
///
/// Levels start at 1 and go to MaxLevel. Each level past the first extends the power-up's duration
/// by SecondsPerLevel (3, 4, 5, 6 s), applied in PowerUpManager.GetDurationFor - one place, so an upgraded
/// duration can never disagree with the duration actually used.
///
/// Ambulance is deliberately not upgradeable. Its effect is instant - it clears the road once and
/// ends - so a longer duration would do nothing but keep it listed on the HUD. Giving it a fake
/// duration upgrade would sell the player something that does not exist.
/// </summary>
public static class PowerUpUpgrades
{
    private const string LEVEL_PREFIX = "PowerUpLevel_";

    public const int MaxLevel = 4;

    /// <summary>13 Nov (DON): every upgradeable power-up (Sticky Ensaymada, Inipit Rush, Kalesa) lasts BaseSeconds at
    /// level 1 and gains SecondsPerLevel per upgrade: 3, 4, 5, 6 s. MaxSeconds caps it so no power-up runs too long.</summary>
    public const float BaseSeconds = 3f;
    public const float SecondsPerLevel = 1f;
    public const float MaxSeconds = 6f;

    /// <summary>Ambulance has no duration to extend - see the class summary.</summary>
    public static bool IsUpgradeable(PowerUpType type) => type != PowerUpType.Ambulance && type != PowerUpType.CrowdEvasion && type != PowerUpType.HintCandle;

    public static int GetLevel(PowerUpType type)
    {
        if (!IsUpgradeable(type)) return 1;
        return Mathf.Clamp(PlayerPrefs.GetInt(LEVEL_PREFIX + type, 1), 1, MaxLevel);
    }

    public static bool IsMaxLevel(PowerUpType type) => GetLevel(type) >= MaxLevel;

    /// <summary>
    /// Duration in seconds of an upgradeable power-up at its current level (3, 4, 5, 6 s). The one place gameplay,
    /// the Shop and the power-up info all read, so they can never disagree. Non-upgradeable types return -1.
    /// </summary>
    public static float GetDurationSeconds(PowerUpType type)
    {
        if (!IsUpgradeable(type)) return -1f;
        return Mathf.Min(MaxSeconds, BaseSeconds + (GetLevel(type) - 1) * SecondsPerLevel);
    }

    /// <summary>
    /// Cost of the next level. Rises with level so later upgrades are a real decision rather than
    /// something you buy the moment you can afford it.
    /// </summary>
    public static int GetUpgradeCost(PowerUpType type)
    {
        if (!IsUpgradeable(type) || IsMaxLevel(type)) return 0;
        return 200 * GetLevel(type);   // 200, 400, 600
    }

    public static bool CanAfford(PowerUpType type)
        => IsUpgradeable(type) && !IsMaxLevel(type) && SkinShop.GetCoins() >= GetUpgradeCost(type);

    /// <summary>
    /// Buys the next level if it's affordable and there is one. Returns false and changes nothing
    /// otherwise, so the caller can just refresh the UI either way.
    /// </summary>
    public static bool TryUpgrade(PowerUpType type)
    {
        if (!CloudSave.CanMutate) return false;
        if (!IsUpgradeable(type) || IsMaxLevel(type)) return false;

        int cost = GetUpgradeCost(type);
        int coins = SkinShop.GetCoins();
        if (coins < cost) return false;

        PlayerPrefs.SetInt(GameManager.TOTAL_COINS_KEY, coins - cost);
        PlayerPrefs.SetInt(LEVEL_PREFIX + type, GetLevel(type) + 1);
        PlayerPrefs.Save(); CloudSave.ProgressChanged();
        return true;
    }

    /// <summary>Readable name for the shop row.</summary>
    public static string DisplayName(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.CoinMagnet:       return "Sticky Ensaymada";
            case PowerUpType.CobraEnergyDrink: return "Inipit Rush";
            case PowerUpType.Motorcycle:       return "Kalesa";
            case PowerUpType.CrowdEvasion:     return "Salakot Shield";
            case PowerUpType.Ambulance:        return "Singkaban Festival";
            case PowerUpType.JumpBoots:        return "Tsinelas Boots";
            case PowerUpType.DoublePera:       return "Double Pera";
            case PowerUpType.SiestaTime:       return "Siesta Time";
            case PowerUpType.Motorbike:        return "Motorcycle";
            case PowerUpType.HintCandle:       return "Hint Candle";
            default:                           return type.ToString();
        }
    }

    public static void ResetAll()
    {
        foreach (PowerUpType t in System.Enum.GetValues(typeof(PowerUpType)))
            PlayerPrefs.DeleteKey(LEVEL_PREFIX + t);
        PlayerPrefs.Save(); CloudSave.ProgressChanged();
    }
}

