using UnityEngine;

/// <summary>
/// Tester switch (Settings > ADMIN: UNLOCK ALL, PIN protected). While on, skins read as owned and Album stories / reels read as
/// unlocked, so everything can be tried without long runs. It only changes what is SHOWN as unlocked: no ownership, coins,
/// tokens or progress are written. Models that do not exist yet still cannot be equipped. Remove before a public release.
///
/// RULES (DON, 9 Nov 2026) - Developer Mode is an "unlock all" switch and always wins:
/// 1. The flag is this device only. Only the Settings toggle writes it. Sync, sign-in/out, guest import, recovery, restore
///    and reset code must never change it, and it is never uploaded or restored.
/// 2. While it is on, nothing resets or overwrites what the tester chose: cloud restores skip the equipped skin, outfit and
///    headwear (CloudSaveData.Apply), and every "is it unlocked/owned" check returns true.
/// 3. It never writes real unlocks, coins or progress, and uploads are built from the raw saved keys only.
/// 4. Turning it off returns to the real data; selections the player does not really own are then repaired as usual.
/// 5. A player-data reset (clear data, reinstall, the Fresh Sync test build's own app ID) wipes PlayerPrefs, so the saved flag cannot
///    survive it. Developer builds therefore start with the switch ON: the build script writes Resources/BuildFlavor.txt =
///    "developer" for that build only. Once the tester toggles it, their choice is saved and wins over the build default.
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
    static bool? flavorDefault;
    static bool FlavorDefault
    {
        get
        {
            if (flavorDefault == null)
            {
                var flavor = Resources.Load<TextAsset>("BuildFlavor");
                flavorDefault = flavor != null && flavor.text.Trim() == "developer";
            }
            return flavorDefault.Value;
        }
    }
    public static bool UnlockAll
    {
        get => PlayerPrefs.HasKey(Key) ? PlayerPrefs.GetInt(Key, 0) == 1 : FlavorDefault;
        set { PlayerPrefs.SetInt(Key, value ? 1 : 0); PlayerPrefs.Save(); ApplyConsole(); }
    }
}
