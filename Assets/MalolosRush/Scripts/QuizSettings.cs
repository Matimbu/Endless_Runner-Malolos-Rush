using UnityEngine;

/// <summary>The educational quiz preference; existing audio/display/save keys are untouched.</summary>
public static class QuizSettings
{
    public const string RelaxedKey = "MalolosQuizRelaxed_v1";
    public static bool Relaxed => PlayerPrefs.GetInt(RelaxedKey, 0) == 1;

    public static void SetRelaxed(bool enabled)
    {
        PlayerPrefs.SetInt(RelaxedKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }
}
