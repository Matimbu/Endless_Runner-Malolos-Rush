using System;
using UnityEngine;

/// <summary>New lifetime records only. Legacy scores, nine-piece saves and currencies are never migrated.</summary>
public static class RunLedger
{
    public const string SaveKey = "MalolosLedger_v1";
    [Serializable] public sealed class Records
    {
        public int runs, laps, quizAttempts, quizCorrect, correctStreak, bestStreak, bestRelicRun;
        public float distance, bestDistance;
        public int foodCollected;
        public bool ran500WithRelic, completedSet;
    }
    public static Records Load()
    {
        try { return JsonUtility.FromJson<Records>(PlayerPrefs.GetString(SaveKey, "{}")) ?? new Records(); }
        catch (ArgumentException) { return new Records(); }
    }
    static void Save(Records records) { PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(records)); PlayerPrefs.Save(); }
    // The multiplier is reserved for delicacies. It never changes money, tokens or the +500 quiz award.
    public static int DelicacyMultiplier => Mathf.Clamp(Load().correctStreak, 1, 3);
    public static void RecordQuiz(bool correct)
    {
        var r = Load(); r.quizAttempts++;
        if (correct) { r.quizCorrect++; r.correctStreak++; r.bestStreak = Mathf.Max(r.bestStreak, r.correctStreak); }
        else r.correctStreak = 0;
        Save(r);
    }
    public static void RecordRun(float distance, int laps, int pieces, bool completedSet)
    {
        var r = Load(); r.runs++; r.distance += Mathf.Max(0, distance); r.laps += Mathf.Max(0, laps);
        r.bestDistance = Mathf.Max(r.bestDistance, distance); r.bestRelicRun = Mathf.Max(r.bestRelicRun, pieces);
        r.ran500WithRelic |= distance >= 500 && pieces > 0; r.completedSet |= completedSet; Save(r);
    }
}
