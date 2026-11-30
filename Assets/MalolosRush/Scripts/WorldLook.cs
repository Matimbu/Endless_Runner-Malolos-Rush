using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>30 Nov 2026 (Claude Code, DON: "improve the environment art" - sky and lighting): the run's day look, applied at runtime when
/// GamePlay loads, so the scene file is not touched. A painted cartoon sky (Art/WorldLook_v01, Resources/WorldLook/WL_Sky), a warm tropical
/// sun, softer shadows and a warm three-colour ambient. Switch: PlayerPrefs "WorldLook_v01" (1 = on, the default; 0 = the old look),
/// or Tools > Malolos Rush > World Look: Toggle in the Editor. LandmarkNightMood captures whatever day look is active, so it keeps working.</summary>
public static class WorldLook
{
    public const string PrefKey = "WorldLook_v01";
    /// <summary>false = keep the scene's own light (DON's pick, 30 Nov); true = the tried warmer light below.</summary>
    public const bool ChangeLight = false;
    public static bool Enabled => PlayerPrefs.GetInt(PrefKey, 1) == 1;

    // 30 Nov: DON tried a warmer / brighter light ("warmer, golden sun, softer shadows, brighter overall") and then said "too bright, revert it":
    // back to the first World Look light
    // 30 Nov (DON again: "too bright tho"): a calmer sun and a dimmer ambient than the first World Look
    public static readonly Color SunColor = new Color(1f, .94f, .84f);
    public const float SunIntensity = .98f, ShadowStrength = .66f;
    public static readonly Color AmbSky = new Color(.60f, .67f, .80f), AmbEquator = new Color(.64f, .62f, .58f), AmbGround = new Color(.40f, .36f, .32f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnLoaded; SceneManager.sceneLoaded += OnLoaded;
        OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnLoaded(Scene s, LoadSceneMode mode)
    {
        if (s.name != "GamePlay" || !Enabled) return;
        saved = false;   // a fresh scene: remember its own look again
        Apply();
    }

    static bool saved; static Material oldSky; static Color oldSun, oldAmbSky, oldAmbEq, oldAmbGnd; static float oldSunInt, oldShadow; static UnityEngine.Rendering.AmbientMode oldMode; static Light oldLight;
    /// <summary>Back to the scene's own look (tests and before/after shots).</summary>
    public static void Restore()
    {
        if (!saved) return;
        RenderSettings.skybox = oldSky; RenderSettings.ambientMode = oldMode;
        RenderSettings.ambientSkyColor = oldAmbSky; RenderSettings.ambientEquatorColor = oldAmbEq; RenderSettings.ambientGroundColor = oldAmbGnd;
        if (oldLight != null) { oldLight.color = oldSun; oldLight.intensity = oldSunInt; oldLight.shadowStrength = oldShadow; }
    }

    public static void Apply()
    {
        var sky = Resources.Load<Material>("WorldLook/WL_Sky");
        var l0 = RenderSettings.sun;
        if (l0 == null) foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { l0 = l; break; }
        if (!saved)
        {
            saved = true; oldSky = RenderSettings.skybox; oldMode = RenderSettings.ambientMode;
            oldAmbSky = RenderSettings.ambientSkyColor; oldAmbEq = RenderSettings.ambientEquatorColor; oldAmbGnd = RenderSettings.ambientGroundColor;
            oldLight = l0; if (l0 != null) { oldSun = l0.color; oldSunInt = l0.intensity; oldShadow = l0.shadowStrength; }
        }
        if (sky != null) RenderSettings.skybox = sky;
        // 30 Nov: DON compared three lights and picked "A (original)": the scene's own sun and ambient stay exactly as they were;
        // World Look now only swaps in the painted sky. (The light constants above are kept only for reference.)
        if (ChangeLight)
        {
            var sun = RenderSettings.sun;
            if (sun == null) foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sun = l; break; }
            if (sun != null) { sun.color = SunColor; sun.intensity = SunIntensity; sun.shadowStrength = ShadowStrength; }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = AmbSky; RenderSettings.ambientEquatorColor = AmbEquator; RenderSettings.ambientGroundColor = AmbGround;
        }
    }
}
