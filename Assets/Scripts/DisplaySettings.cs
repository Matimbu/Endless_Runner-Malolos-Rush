using UnityEngine;

/// <summary>
/// Frame rate target, saved between sessions.
///
/// This matters more than it looks: Unity defaults Application.targetFrameRate to 30 on Android, so
/// a runner feels sluggish on a phone that is perfectly capable of 60 unless something explicitly
/// asks for more. Nothing in the project did.
///
/// Applied automatically at startup via RuntimeInitializeOnLoadMethod, so it takes effect before the
/// first scene loads and needs no GameObject in either scene. Application.targetFrameRate is an
/// application-level setting, so it survives scene loads on its own.
/// </summary>
public static class DisplaySettings
{
    private const string TARGET_FPS_KEY = "TargetFrameRate";

    public const int Fps30 = 30;
    public const int Fps60 = 60;

    /// <summary>60 by default - the reason for adding this was that 30 feels bad on a runner.</summary>
    public static int TargetFrameRate => PlayerPrefs.GetInt(TARGET_FPS_KEY, Fps60);

    public static bool Is60 => TargetFrameRate >= Fps60;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplyOnStartup()
    {
        Apply();
    }

    /// <summary>Pushes the saved target to the engine.</summary>
    public static void Apply()
    {
        // targetFrameRate is ignored while vSync is on, so a target of 60 would silently do nothing.
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = TargetFrameRate;
    }

    /// <summary>Sets, saves and applies in one go.</summary>
    public static void SetTargetFrameRate(int fps)
    {
        int clamped = fps >= Fps60 ? Fps60 : Fps30;
        PlayerPrefs.SetInt(TARGET_FPS_KEY, clamped);
        PlayerPrefs.Save();
        Apply();
    }

    /// <summary>Flips between 30 and 60. Returns the new value.</summary>
    public static int Toggle()
    {
        SetTargetFrameRate(Is60 ? Fps30 : Fps60);
        return TargetFrameRate;
    }
}
