using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>Small saved learning/presentation choices; no changes to existing quiz or save keys.</summary>
public static class LearningSettings
{
    public const string ShadowsKey="MalolosShadows_v1", PauseShowcaseKey="MalolosPauseShowcase_v1";
    public static bool Shadows => PlayerPrefs.GetInt(ShadowsKey,1)==1;
    public static bool PauseShowcase => PlayerPrefs.GetInt(PauseShowcaseKey,0)==1;
    public static event Action Changed;
    public static void SetShadows(bool enabled) { PlayerPrefs.SetInt(ShadowsKey,enabled?1:0);PlayerPrefs.Save();Changed?.Invoke(); }
    public static void SetPauseShowcase(bool enabled) { PlayerPrefs.SetInt(PauseShowcaseKey,enabled?1:0);PlayerPrefs.Save();Changed?.Invoke(); }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetEvents() => Changed=null;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Initialize()
    {
        var root=new GameObject("Malolos_Shadow_Settings");root.AddComponent<LearningShadowRuntime>();
        UnityEngine.Object.DontDestroyOnLoad(root);
    }
}

