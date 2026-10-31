#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using SQLite;
using UnityEditor;
using UnityEngine;

/// <summary>Isolated SQLite regression checks. Does not modify the player's real score database.</summary>
public static class AccountSelfTest
{
    [MenuItem("Tools/Malolos Rush/Test Offline Accounts")]
    public static void Menu() => Execute(false);
    public static void Run() => Execute(true);
    static void Execute(bool batch)
    {
        var connectionField = typeof(ScoreDatabase).GetField("connection", BindingFlags.Static | BindingFlags.NonPublic);
        var originalConnection = connectionField.GetValue(null);
        var uploader = ScoreDatabase.Uploader;
        string[] keys = { "OnlineUserId_v1", "OnlineUsername_v1", "LeaderboardLastName" };
        var existed = keys.Select(PlayerPrefs.HasKey).ToArray();
        var values = keys.Select(k => PlayerPrefs.GetString(k, "")).ToArray();
        bool entryChosen = PlayerAccount.EntryChosen;
        string path = Path.Combine(Application.temporaryCachePath, "accounts_test_" + Guid.NewGuid().ToString("N") + ".db");
        SQLiteConnection test = null;
        int checks = 0;
        try
        {
            void Check(bool passed, string message)
            { if (!passed) throw new Exception(message); checks++; Debug.Log("PASS " + message); }
            test = new SQLiteConnection(path); test.CreateTable<ScoreEntry>(); connectionField.SetValue(null, test);
            ScoreDatabase.Uploader = new FailingUploader();
            PlayerAccount.PlayGuest("GuestOne");
            var guest = ScoreDatabase.Save("GuestOne", 1200, 20, 400);
            Check(guest.OwnerId == PlayerAccount.GuestId && !guest.Uploaded, "Offline/failed upload keeps guest score pending");
            PlayerAccount.SetAccount("account_a", "Runner_A");
            Check(ScoreDatabase.PersonalBest() == null, "Sign-in does not silently claim guest scores");
            var a = ScoreDatabase.Save("Runner_A", 900, 10, 300);
            ScoreDatabase.Save("Runner_A", 2000, 40, 600);
            Check(ScoreDatabase.PendingBest("account_a").Score == 2000, "Queue selects highest account score");
            PlayerAccount.SetAccount("account_b", "Runner_B");
            Check(ScoreDatabase.PersonalBest() == null && ScoreDatabase.PendingBest("account_b") == null, "Account B cannot inherit A's best or pending scores");
            ScoreDatabase.Save("Runner_B", 700, 5, 200);
            ScoreDatabase.MarkUploaded("account_a", 900);
            Check(ScoreDatabase.PendingCount("account_a") == 1 && ScoreDatabase.PendingBest("account_a").Score == 2000,
                "Acknowledgement only clears accepted scores and retains a higher pending run");
            Check(ScoreDatabase.PendingCount("account_b") == 1 && ScoreDatabase.PendingCount(PlayerAccount.GuestId) == 1,
                "Acknowledgement cannot clear another account or guest queue");
            ScoreDatabase.ClaimGuestRuns("account_b");
            Check(ScoreDatabase.PersonalBest().Score == 1200 && ScoreDatabase.PendingCount(PlayerAccount.GuestId) == 0,
                "Explicit import moves only guest runs to the selected account");
            test.Close(); test = new SQLiteConnection(path); connectionField.SetValue(null, test);
            Check(ScoreDatabase.PendingBest("account_a").Score == 2000, "Pending scores survive a database close/reopen");
            Check(PlayerAccount.ValidUsername("Runner_12") && !PlayerAccount.ValidUsername("ab") && !PlayerAccount.ValidUsername("<b>name</b>"),
                "Username accepts a safe display name and rejects short/markup names");
            Check(PlayerAccount.UsernameKey("Runner_A") == PlayerAccount.UsernameKey("runner_a"), "Username uniqueness ignores case");
            var rows = OnlineAccounts.ParseBoard("{\"uid_b\":{\"username\":\"Runner_B\",\"usernameKey\":\"runner_b\",\"score\":100},\"uid_a\":{\"score\":200,\"usernameKey\":\"runner_a\",\"username\":\"Runner_A\"}}");
            Check(rows.Count == 2 && rows[0].uid == "uid_a" && rows[0].score == 200, "Unordered Firebase response becomes descending online leaderboard");
            Check(OnlineAccounts.ParseBoard("null").Count == 0, "Empty online database produces an empty leaderboard");
            Debug.Log("ACCOUNTS SELF TEST: " + checks + " PASSED");
            if (batch) EditorApplication.Exit(0);
        }
        catch (Exception error)
        { Debug.LogError("ACCOUNTS SELF TEST FAILED: " + error); if (batch) EditorApplication.Exit(1); }
        finally
        {
            test?.Close(); connectionField.SetValue(null, originalConnection); ScoreDatabase.Uploader = uploader;
            for (int i = 0; i < keys.Length; i++) { if (existed[i]) PlayerPrefs.SetString(keys[i], values[i]); else PlayerPrefs.DeleteKey(keys[i]); }
            PlayerAccount.EntryChosen = entryChosen; PlayerPrefs.Save();
            if (File.Exists(path)) File.Delete(path);
        }
    }
    sealed class FailingUploader : IScoreUploader { public void Upload(ScoreEntry entry, Action<bool> done) => done(false); }
}
#endif
