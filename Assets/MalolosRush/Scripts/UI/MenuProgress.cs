using System.Collections.Generic;
using UnityEngine;

/// <summary>Read-only view of existing local saves; no new mission or profile save keys.</summary>
public static class MenuProgress
{
    public static int BestScore()
    {
        int best = PlayerAccount.IsGuest ? PlayerPrefs.GetInt("HighScore", 0) : PlayerPrefs.GetInt("OnlineBest_" + PlayerAccount.UserId, 0);
        try { var score = ScoreDatabase.PersonalBest(); if (score != null) best = Mathf.Max(best, score.Score); }
        catch (System.Exception ex) { Debug.LogWarning("[Menu] Local score unavailable: " + ex.Message); }
        return best;
    }

    public static SkinDefinition Equipped(IReadOnlyList<SkinDefinition> skins)
    {
        if (skins == null) return null;
        foreach (var skin in skins) if (skin != null && SkinShop.IsEquipped(skin) && SkinShop.IsOwned(skin)) return skin;
        foreach (var skin in skins) if (skin != null && skin.ownedByDefault) return skin;
        return null;
    }
}
