using System;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>Local identity is usable without a connection. Tokens are kept separately in Android Keystore.</summary>
public static class PlayerAccount
{
    const string GuestKey = "OnlineGuestId_v1", UserKey = "OnlineUserId_v1", NameKey = "OnlineUsername_v1";
    public static bool EntryChosen { get; set; }
    public static string BestScoreKey => IsGuest ? "HighScore" : "OnlineBest_" + UserId;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession() { EntryChosen = false; }
    public static bool IsGuest => string.IsNullOrEmpty(UserId);
    public static string UserId => PlayerPrefs.GetString(UserKey, "");
    public static string Username => IsGuest ? ScoreDatabase.LastName : PlayerPrefs.GetString(NameKey, "");
    public static string OwnerId => IsGuest ? GuestId : UserId;
    public static string GuestId
    {
        get
        {
            var id = PlayerPrefs.GetString(GuestKey, "");
            if (id.Length == 0) { id = "guest_" + Guid.NewGuid().ToString("N"); PlayerPrefs.SetString(GuestKey, id); PlayerPrefs.Save(); }
            return id;
        }
    }
    public static bool ValidUsername(string value) => Regex.IsMatch(value ?? "", "^[A-Za-z0-9_]{3,12}$");
    public static string UsernameKey(string value) => (value ?? "").ToLowerInvariant();
    public static void SetAccount(string uid, string username)
    {
        CloudSave.BeforeIdentityChange(uid);
        PlayerPrefs.SetString(UserKey, uid);
        PlayerPrefs.SetString(NameKey, username ?? "");
        // Existing UI reads this key. Online submissions use the server-reserved account name.
        ScoreDatabase.LastName = username;
        PlayerPrefs.Save();
        CloudSave.AfterIdentityChange();
    }
    public static void PlayGuest(string username)
    {
        CloudSave.BeforeIdentityChange("");
        PlayerPrefs.DeleteKey(UserKey); PlayerPrefs.DeleteKey(NameKey);
        ScoreDatabase.LastName = ScoreDatabase.CleanName(username);
        EntryChosen = true; PlayerPrefs.Save();
        CloudSave.AfterIdentityChange();
    }
}
