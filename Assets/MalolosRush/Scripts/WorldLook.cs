using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>30 Nov 2026 (Claude Code, DON: "improve the environment art" - sky and lighting): the run's day look, applied at runtime when
/// GamePlay loads, so the scene file is not touched. A painted cartoon sky (Art/WorldLook_v01, Resources/WorldLook/WL_Sky), a warm tropical
/// sun, softer shadows and a warm three-colour ambient. Switch: PlayerPrefs "WorldLook_v01" (1 = on, the default; 0 = the old look),
/// or Tools > Malolos Rush > World Look: Toggle in the Editor. LandmarkNightMood captures whatever day look is active, so it keeps working.</summary>
public static class WorldLook
{
    public const string PrefKey = "WorldLook_v01";
    public static bool Enabled => PlayerPrefs.GetInt(PrefKey, 1) == 1;

    // 30 Nov: DON tried a warmer / brighter light ("warmer, golden sun, softer shadows, brighter overall") and then said "too bright, revert it":
    // back to the first World Look light
    public static readonly Color SunColor = new Color(1f, .93f, .80f);
    public const float SunIntensity = 1.12f, ShadowStrength = .62f;
    public static readonly Color AmbSky = new Color(.74f, .82f, .95f), AmbEquator = new Color(.80f, .78f, .72f), AmbGround = new Color(.50f, .45f, .40f);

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
        var sun = RenderSettings.sun;
        if (sun == null) foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sun = l; break; }
        if (sun != null) { sun.color = SunColor; sun.intensity = SunIntensity; sun.shadowStrength = ShadowStrength; }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = AmbSky; RenderSettings.ambientEquatorColor = AmbEquator; RenderSettings.ambientGroundColor = AmbGround;
    }
}
