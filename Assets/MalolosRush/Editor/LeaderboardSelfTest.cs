#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Text;
using SQLite;
using UnityEditor;
using UnityEngine;

/// <summary>Checks the SQLite leaderboard end to end (save, Top 5, Personal Best, name-entry rule), then removes
/// its test rows. Tools > Malolos Rush > Test Leaderboard, or batch -executeMethod LeaderboardSelfTest.Run.</summary>
public static class LeaderboardSelfTest
{
    [MenuItem("Tools/Malolos Rush/Test Leaderboard")]
    public static void Menu() => Execute(false);
    public static void Run() => Execute(true);

    static void Execute(bool batch)
    {
        var log = new StringBuilder();
        bool ok = true;
        void Check(bool cond, string what) { log.AppendLine((cond ? "PASS  " : "FAIL  ") + what); ok &= cond; }

        var ids = new System.Collections.Generic.List<int>();
        try
        {
            int before = ScoreDatabase.Top(int.MaxValue).Count;
            int[] scores = { 900000001, 900000005, 900000003, 900000004, 900000002, 900000006 };
            foreach (var s in scores) ids.Add(ScoreDatabase.Save("TEST" + s % 10, s, 1, 1).Id);
            var top = ScoreDatabase.Top();
            Check(top.Count == 5, "Top returns 5 rows");
            Check(top[0].Score == 900000006 && top[4].Score == 900000002, "Top 5 is sorted highest first");
            Check(ScoreDatabase.PersonalBest().Score == 900000006, "Personal Best is the highest score");
            Check(!ScoreDatabase.Qualifies(900000001), "A score below the 5th place does not ask for a name");
            Check(ScoreDatabase.Qualifies(900000007), "A new best asks for a name");
            Check(ScoreDatabase.CleanName("   ") == "Runner", "Empty name becomes 'Runner'");
            Check(ScoreDatabase.CleanName("ABCDEFGHIJKLMNOP").Length == ScoreDatabase.MaxNameLength, "Names are capped at 12 characters");
            log.AppendLine($"Database file: {Path.Combine(Application.persistentDataPath, "malolosrush_scores.db")} (had {before} rows before the test)");
        }
        catch (System.Exception ex)
        {
            ok = false; log.AppendLine("ERROR " + ex);
        }
        finally
        {
            using (var db = new SQLiteConnection(Path.Combine(Application.persistentDataPath, "malolosrush_scores.db")))
                foreach (var id in ids) db.Delete<ScoreEntry>(id);
        }

        log.AppendLine(ok ? "ALL PASSED" : "SOME CHECKS FAILED");
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/leaderboard_selftest.txt", log.ToString());
        Debug.Log(log.ToString());
        if (batch) EditorApplication.Exit(ok ? 0 : 1);
    }
}
#endif
