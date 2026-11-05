using UnityEngine;

/// <summary>Album access accepts a passed quiz or a read-only matching legacy 9/9 completion.</summary>
public static class RelicAlbumProgress
{
    public const string KeyPrefix = "RelicStoryUnlocked_v1_";
    public const string LegacyPieceMaskPrefix = "AlbumPieceMask_v1_";
    const int LegacyCompleteMask = (1 << 9) - 1;

    public static bool HasPassedQuiz(RelicSetDefinition set)
        => set != null && !string.IsNullOrWhiteSpace(set.setId)
            && PlayerPrefs.GetInt(KeyPrefix + set.setId, 0) == 1;

    public static int LegacyPieceCount(string relicId)
    {
        if (string.IsNullOrWhiteSpace(relicId)) return 0;
        int mask = PlayerPrefs.GetInt(LegacyPieceMaskPrefix + relicId, 0) & LegacyCompleteMask;
        int count = 0;
        for (int bit = 0; bit < 9; bit++) if ((mask & (1 << bit)) != 0) count++;
        return count;
    }

    public static bool IsLegacyComplete(string relicId) => LegacyPieceCount(relicId) == 9;
    public static bool IsUnlocked(RelicSetDefinition set)
        => AdminMode.UnlockAll && set != null || set != null && !string.IsNullOrWhiteSpace(set.setId)
            && (HasPassedQuiz(set) || IsLegacyComplete(set.albumRelicId));

    /// <summary>Only an actual completed, passed quiz writes the new story key. Old masks are never changed.</summary>
    public static bool TryUnlock(RelicRunProgress run)
    {
        if (!CloudSave.CanMutate) return false;
        if (TestRun.Active) return false;   // test runs never unlock album stories
        if (run == null || !run.IsComplete || !run.QuizResolved || !run.QuizPassed
            || run.Definition == null || !run.Definition.IsConfigured || HasPassedQuiz(run.Definition)) return false;
        PlayerPrefs.SetInt(KeyPrefix + run.Definition.setId, 1);
        PlayerPrefs.Save(); CloudSave.ProgressChanged();
        return true;
    }
}
