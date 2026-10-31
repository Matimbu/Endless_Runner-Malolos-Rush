using UnityEngine;

/// <summary>Event-only vibration: no Update loop, rate limited, optional and saved.</summary>
public static class GameHaptics
{
    static float lastPulse = -10;
    public static bool Enabled
    {
        get => PlayerPrefs.GetInt("HapticsEnabled_v1", 1) == 1;
        set { PlayerPrefs.SetInt("HapticsEnabled_v1", value ? 1 : 0); PlayerPrefs.Save(); }
    }
    public static void Pulse()
    {
        if (!Enabled || !Application.isMobilePlatform || Time.realtimeSinceStartup - lastPulse < .2f) return;
        lastPulse = Time.realtimeSinceStartup;
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
            {
                if (vibrator == null || !vibrator.Call<bool>("hasVibrator")) return;
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                {
                    if (version.GetStatic<int>("SDK_INT") >= 26)
                    {
                        using (var effect = new AndroidJavaClass("android.os.VibrationEffect"))
                        using (var pulse = effect.CallStatic<AndroidJavaObject>("createOneShot", 25L, -1))
                            vibrator.Call("vibrate", pulse);
                    }
                    else vibrator.Call("vibrate", 25L);
                }
            }
        }
        catch (System.Exception) { /* Unsupported device: feedback is optional. */ }
#elif UNITY_IOS && !UNITY_EDITOR
        Handheld.Vibrate();
#endif
    }
}
