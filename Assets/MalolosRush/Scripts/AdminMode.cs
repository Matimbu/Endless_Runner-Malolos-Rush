using UnityEngine;

/// <summary>
/// Tester switch (Settings > ADMIN: UNLOCK ALL, PIN protected). While on, skins read as owned and Album stories / reels read as
/// unlocked, so everything can be tried without long runs. It only changes what is SHOWN as unlocked: no ownership, coins,
/// tokens or progress are written. Models that do not exist yet still cannot be equipped. Remove before a public release.
/// </summary>
public static class AdminMode
{
    public const string Key = "HeritageReel_AdminUnlockAll";
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
    static void ApplyConsole()
    {
        bool enabled = UnlockAll;
        Debug.developerConsoleEnabled = enabled;
        if (!enabled) Debug.developerConsoleVisible = false;
    }
    public static bool UnlockAll
    {
        get => PlayerPrefs.GetInt(Key, 0) == 1;
        set { PlayerPrefs.SetInt(Key, value ? 1 : 0); PlayerPrefs.Save(); ApplyConsole(); }
    }
}
