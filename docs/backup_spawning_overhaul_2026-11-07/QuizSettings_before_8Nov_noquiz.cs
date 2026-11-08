using UnityEngine;

/// <summary>The educational quiz preference; existing audio/display/save keys are untouched.</summary>
public static class QuizSettings
{
    public const string RelaxedKey = "MalolosQuizRelaxed_v1";
    public const string EnabledKey = "MalolosQuizEnabled_v1";
    /// <summary>28 Oct: DON switched the landmark quiz OFF. A completed 3/3 set now unlocks its Album story directly
    /// (same +500 points and 1 Relic Token the quiz used to give). All quiz code is kept, so this can be turned back on.</summary>
    public static bool Enabled => false; // Retired; landmark sets unlock their stories directly.
    public static void SetEnabled(bool on) { PlayerPrefs.SetInt(EnabledKey, on ? 1 : 0); PlayerPrefs.Save(); }

    public static bool Relaxed => PlayerPrefs.GetInt(RelaxedKey, 0) == 1;

    public static void SetRelaxed(bool enabled)
    {
        PlayerPrefs.SetInt(RelaxedKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }
}
