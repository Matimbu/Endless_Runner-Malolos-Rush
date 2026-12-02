using UnityEngine;

/// <summary>The one Heritage Relic wallet (3 Nov 2026). Earned from Heritage Key pickups (banked at Game Over) and first-time quiz
/// passes; spent on Runner Outfits and Museum cards. Coins are a separate bank and are never touched here. The save key is the old
/// Relic Token key, so balances earned before the change carry over. Every screen reads Balance and listens to Changed.</summary>
public static class RelicWallet
{
    public const string SaveKey = "RelicTokens_v1";
    public const string LastAwardedRunKey = "HeritageRelicRunAwarded_v1";
    public const int TokensPerPassedSet = 1;
    public static int Balance => Mathf.Max(0, PlayerPrefs.GetInt(SaveKey, 0));

    /// <summary>Fires after any balance change (award or purchase) so HUD, Outfits, Museum and Ledger redraw from the same number.</summary>
    public static event System.Action Changed;

    static void SetBalance(int value) => PlayerPrefs.SetInt(SaveKey, Mathf.Max(0, value));

    /// <summary>2 Dec 2026 (DON): Developer Mode only - the DEMO panel adds or takes Heritage Keys (never below 0). Returns the new balance.</summary>
    public static int DevAdjust(int delta)
    {
        if (!AdminMode.UnlockAll || delta == 0) return Balance;
        SetBalance((int)System.Math.Max(0L, System.Math.Min(int.MaxValue, (long)Balance + delta)));
        PlayerPrefs.Save(); CloudSave.ProgressChanged();
        Changed?.Invoke();
        return Balance;
    }

    // GameManager calls only after the answer and Continue have been accepted, and only for a set's first pass.
    public static bool TryAwardQuiz(RelicRunProgress run)
    {
        if (!CloudSave.CanMutate) return false;
        if (TestRun.Active) return false;   // test runs never award tokens
        if (run == null || Balance > int.MaxValue - TokensPerPassedSet
            || !run.TryMarkTokenRewarded()) return false;
        SetBalance(Balance + TokensPerPassedSet);
        PlayerPrefs.Save(); CloudSave.ProgressChanged();
        Changed?.Invoke();
        return true;
    }

    /// <summary>Banks one run's Heritage Keys. The run ID is saved in the same write, so a second call for the same run
    /// (Game Over shown twice, a retry) adds nothing.</summary>
    public static bool TryAwardRun(string runId, int relics)
    {
        if (!CloudSave.CanMutate) return false;
        if (TestRun.Active || relics <= 0 || string.IsNullOrEmpty(runId)) return false;
        if (PlayerPrefs.GetString(LastAwardedRunKey, "") == runId) return false;
        SetBalance((int)System.Math.Min(int.MaxValue, (long)Balance + relics));
        PlayerPrefs.SetString(LastAwardedRunKey, runId);
        PlayerPrefs.Save(); CloudSave.ProgressChanged();
        Changed?.Invoke();
        return true;
    }

    /// <summary>The single purchase path for outfits and museum cards. Checks ownership, then balance, then writes the new balance
    /// and the permanent unlock flag together in one save. Already owned, unaffordable or a bad price changes nothing, so a
    /// double tap or a retry can never charge twice or go negative.</summary>
    public static bool TryBuy(string ownedKey, int cost)
    {
        if (!CloudSave.CanMutate) return false;
        if (string.IsNullOrEmpty(ownedKey) || cost <= 0) return false;
        if (PlayerPrefs.GetInt(ownedKey, 0) == 1) return false;
        int balance = Balance;
        if (balance < cost) return false;
        SetBalance(balance - cost);
        PlayerPrefs.SetInt(ownedKey, 1);
        PlayerPrefs.Save(); CloudSave.ProgressChanged();
        Changed?.Invoke();
        return true;
    }
}
