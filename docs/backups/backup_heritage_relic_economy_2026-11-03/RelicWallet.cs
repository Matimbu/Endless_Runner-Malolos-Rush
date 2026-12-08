using UnityEngine;

/// <summary>Quiz-earned currency. Coins, legacy relic saves and loose pieces are independent.</summary>
public static class RelicWallet
{
    public const string SaveKey = "RelicTokens_v1";
    public const int TokensPerPassedSet = 1;
    public static int Balance => Mathf.Max(0, PlayerPrefs.GetInt(SaveKey, 0));

    // GameManager calls only after the answer and Continue have been accepted.
    public static bool TryAwardQuiz(RelicRunProgress run)
    {
        if (TestRun.Active) return false;   // test runs never award tokens
        if (run == null || Balance > int.MaxValue - TokensPerPassedSet
            || !run.TryMarkTokenRewarded()) return false;
        PlayerPrefs.SetInt(SaveKey, Balance + TokensPerPassedSet);
        PlayerPrefs.Save();
        return true;
    }

    internal static bool TrySpend(int cost)
    {
        if (cost <= 0 || Balance < cost) return false;
        PlayerPrefs.SetInt(SaveKey, Balance - cost);
        // SkinShop saves currency and ownership together.
        return true;
    }
}
