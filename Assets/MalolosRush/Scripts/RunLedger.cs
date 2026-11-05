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
        // Exploration: the route's stops in order (copied from the GamePlay zones) and which ones were ever reached.
        public string[] routeStops = new string[0];
        public int exploredMask;
        public LastRun lastRun = new LastRun();
    }
    /// <summary>What the most recent run added, for the report at the top of the Ledger.</summary>
    [Serializable] public sealed class LastRun
    {
        public bool valid, newBestDistance, newHighScore;
        public float distance;
        public int laps, pieces, quizzesTaken, quizzesPassed, score, newStops, stopsReached;
        public string sets = "";
    }
    // per-run tally, reset by BeginRun
    static int runQuizzes, runPassed, runNewStops, runStopsMask;
    public static int ExploredCount(Records r) { int n = 0; for (int i = 0; i < r.routeStops.Length; i++) if ((r.exploredMask & (1 << i)) != 0) n++; return n; }

    public static void BeginRun(string[] stops)
    {
        runQuizzes = runPassed = runNewStops = runStopsMask = 0;
        if (stops == null || stops.Length == 0) return;
        var r = Load();
        if (r.routeStops == null || r.routeStops.Length != stops.Length) r.exploredMask &= (1 << stops.Length) - 1;
        r.routeStops = stops; Save(r);
    }
    public static void MarkExplored(int stop)
    {
        if (stop < 0 || stop > 30) return;
        runStopsMask |= 1 << stop;
        var r = Load();
        if ((r.exploredMask & (1 << stop)) != 0) return;
        r.exploredMask |= 1 << stop; runNewStops++; Save(r);
    }
    public static void FinishRunReport(int score, bool newHighScore)
    {
        var r = Load(); r.lastRun.score = score; r.lastRun.newHighScore = newHighScore;
        r.lastRun.quizzesTaken = runQuizzes; r.lastRun.quizzesPassed = runPassed; Save(r);
    }
    public static Records Load()
    {
        try { return JsonUtility.FromJson<Records>(PlayerPrefs.GetString(SaveKey, "{}")) ?? new Records(); }
        catch (ArgumentException) { return new Records(); }
    }
    static void Save(Records records) { if (TestRun.Active || !CloudSave.CanMutate) return; PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(records)); PlayerPrefs.Save(); CloudSave.ProgressChanged(); }
    // The multiplier is reserved for delicacies. It never changes money, tokens or the +500 quiz award.
    public static int DelicacyMultiplier => Mathf.Clamp(Load().correctStreak, 1, 3);
    public static void RecordQuiz(bool correct)
    {
        runQuizzes++; if (correct) runPassed++;
        var r = Load(); r.quizAttempts++;
        if (correct) { r.quizCorrect++; r.correctStreak++; r.bestStreak = Mathf.Max(r.bestStreak, r.correctStreak); }
        else r.correctStreak = 0;
        Save(r);
    }
    public static void RecordRun(float distance, int laps, int pieces, bool completedSet, string sets = "")
    {
        var r = Load();
        int stops = 0; for (int i = 0; i < 31; i++) if ((runStopsMask & (1 << i)) != 0) stops++;
        r.lastRun = new LastRun { valid = true, distance = distance, laps = laps, pieces = pieces, sets = sets ?? "",
            newBestDistance = distance > r.bestDistance && r.runs > 0, newStops = runNewStops, stopsReached = stops,
            quizzesTaken = runQuizzes, quizzesPassed = runPassed };
        r.runs++; r.distance += Mathf.Max(0, distance); r.laps += Mathf.Max(0, laps);
        r.bestDistance = Mathf.Max(r.bestDistance, distance); r.bestRelicRun = Mathf.Max(r.bestRelicRun, pieces);
        r.ran500WithRelic |= distance >= 500 && pieces > 0; r.completedSet |= completedSet; Save(r);
    }
}
