using UnityEngine;

/// <summary>Developer-only TEST RUN (Settings, shown only while Developer Mode is on). A test run starts with a segment holding every
/// power-up and a relic set, then very few coins, and it NEVER writes progress: no score, coins, best score, ledger, relics, album,
/// tokens or leaderboard entry. Every writer checks <see cref="Active"/> first. Turning Developer Mode off turns this off too.</summary>
public static class TestRun
{
    const string Key = "MR_TestRun_v1";

    /// <summary>The Settings switch (needs Developer Mode on).</summary>
    public static bool Enabled
    {
        get => AdminMode.UnlockAll && PlayerPrefs.GetInt(Key, 0) == 1;
        set { PlayerPrefs.SetInt(Key, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    /// <summary>True while a run should behave as a test run. Always false when Developer Mode is off.</summary>
    public static bool Active => Enabled;
}
