using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SQLite;
using UnityEngine;

/// <summary>One finished run, as stored in the on-device SQLite database.</summary>
public class ScoreEntry
{
    [PrimaryKey, AutoIncrement] public int Id { get; set; }
    [MaxLength(16)] public string Name { get; set; }
    [Indexed] public int Score { get; set; }
    public int Coins { get; set; }
    public int Distance { get; set; }
    public long PlayedAtUnix { get; set; }
    /// <summary>For the future online leaderboard: false until an uploader has sent this score.</summary>
    public bool Uploaded { get; set; }
    [Indexed] public string OwnerId { get; set; }
}

/// <summary>
/// Local leaderboard storage (SQLite, as required by the capstone paper). Every run is saved on the phone;
/// the leaderboard shows the Top 5 and the Personal Best. Works offline. An optional <see cref="IScoreUploader"/>
/// can later send scores to an online leaderboard (e.g. Unity Gaming Services) without changing this class.
/// </summary>
public static class ScoreDatabase
{
    public const int TopCount = 5;
    public const int MaxNameLength = 12;
    private const string LastNameKey = "LeaderboardLastName";
    private const string FileName = "malolosrush_scores.db";

    private static SQLiteConnection connection;

    /// <summary>Optional online uploader. Null = offline only.</summary>
    public static IScoreUploader Uploader { get; set; }

    private static SQLiteConnection Db
    {
        get
        {
            if (connection != null) return connection;
            string path = Path.Combine(Application.persistentDataPath, FileName);
            connection = new SQLiteConnection(path);
            connection.CreateTable<ScoreEntry>();
            // SQLite-net adds OwnerId to existing installations. Old runs remain device guest runs.
            connection.Execute("UPDATE ScoreEntry SET OwnerId = ? WHERE OwnerId IS NULL OR OwnerId = ''", PlayerAccount.GuestId);
            return connection;
        }
    }

    public static string LastName
    {
        get => PlayerPrefs.GetString(LastNameKey, "");
        set { PlayerPrefs.SetString(LastNameKey, value ?? ""); PlayerPrefs.Save(); }
    }

    public static string CleanName(string raw)
    {
        string n = (raw ?? "").Trim();
        if (n.Length > MaxNameLength) n = n.Substring(0, MaxNameLength);
        return string.IsNullOrEmpty(n) ? "Runner" : n;
    }

    public static List<ScoreEntry> Top(int count = TopCount) =>
        Db.Table<ScoreEntry>().OrderByDescending(e => e.Score).ThenBy(e => e.PlayedAtUnix).Take(count).ToList();

    public static ScoreEntry PersonalBest()
    {
        string owner = PlayerAccount.OwnerId;
        return Db.Table<ScoreEntry>().Where(e => e.OwnerId == owner).OrderByDescending(e => e.Score)
            .ThenBy(e => e.PlayedAtUnix).FirstOrDefault();
    }

    public static int PendingCount(string owner) => Db.Table<ScoreEntry>().Count(e => e.OwnerId == owner && !e.Uploaded);
    public static ScoreEntry PendingBest(string owner) => Db.Table<ScoreEntry>()
        .Where(e => e.OwnerId == owner && !e.Uploaded).OrderByDescending(e => e.Score).FirstOrDefault();
    public static void MarkUploaded(string owner, int acceptedScore) =>
        Db.Execute("UPDATE ScoreEntry SET Uploaded = 1 WHERE OwnerId = ? AND Score <= ?", owner, acceptedScore);
    // Explicit opt-in only: never silently publish somebody else's runs on a shared phone.
    public static void ClaimGuestRuns(string uid) =>
        Db.Execute("UPDATE ScoreEntry SET OwnerId = ?, Uploaded = 0 WHERE OwnerId = ?", uid, PlayerAccount.GuestId);

    /// <summary>True if this score would enter the Top 5 or beat the Personal Best - the only time we ask for a name.</summary>
    public static bool Qualifies(int score)
    {
        if (score <= 0) return false;
        var top = Top();
        if (top.Count < TopCount) return true;
        return score > top[top.Count - 1].Score;
    }

    public static ScoreEntry Save(string name, int score, int coins, int distance)
    {
        var e = new ScoreEntry
        {
            Name = CleanName(name),
            Score = score,
            Coins = coins,
            Distance = distance,
            PlayedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            OwnerId = PlayerAccount.OwnerId,
        };
        if (TestRun.Active) return e;   // test runs never reach the leaderboard
        try
        {
            Db.Insert(e);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[ScoreDatabase] Could not save score: " + ex.Message);
            return e;
        }
        TryUploadPending();
        return e;
    }

    /// <summary>Sends any scores not yet uploaded. Safe to call when offline or with no uploader set.</summary>
    public static void TryUploadPending()
    {
        if (Uploader == null) return;
        try
        {
            string owner = PlayerAccount.OwnerId;
            foreach (var e in Db.Table<ScoreEntry>().Where(x => !x.Uploaded && x.OwnerId == owner).ToList())
            {
                var captured = e;
                Uploader.Upload(captured, ok =>
                {
                    if (!ok) return;
                    captured.Uploaded = true;
                    Db.Update(captured);
                });
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[ScoreDatabase] Upload skipped: " + ex.Message);
        }
    }
}

/// <summary>Plug-in point for a future online leaderboard (for example Unity Gaming Services Leaderboards).
/// Implement Upload, call the callback with true when the server accepted the score, and assign the instance
/// to <see cref="ScoreDatabase.Uploader"/> at start-up.</summary>
public interface IScoreUploader
{
    void Upload(ScoreEntry entry, Action<bool> onDone);
}
