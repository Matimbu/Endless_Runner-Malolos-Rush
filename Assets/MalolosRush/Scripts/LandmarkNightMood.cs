using UnityEngine;

/// <summary>
/// 3 Nov (DON): optional blue-hour look for a landmark showcase. While the showcase of a listed landmark plays, the
/// sun sinks low and dim, the sky and fog turn dusk blue, and the building's warm up-lights switch on, then it all
/// eases back to the day look. Turn "Night Enabled" off to keep every showcase in daylight.
///
/// Mobile-safe: no baked changes, no extra shadow casters. The lights are a handful of spot/point lights that exist
/// only while the mood is up. Everything is restored exactly when the showcase ends, is aborted or the object goes away.
/// </summary>
public class LandmarkNightMood : MonoBehaviour
{
    public static LandmarkNightMood Instance { get; private set; }

    [Tooltip("Master switch. Off = every showcase stays in daylight.")]
    [SerializeField] private bool nightEnabled = true;
    [Tooltip("Showcases whose landmark name contains one of these get the night look.")]
    [SerializeField] private string[] landmarkNames = { "Cathedral" };
    [Tooltip("Parent of the building's up-lights. Switched on only while the mood is up.")]
    [SerializeField] private GameObject nightLights;
    [SerializeField] private float fadeSeconds = 0.8f;

    [Header("Night look")]
    [SerializeField] private Vector3 sunEuler = new Vector3(5f, 330f, 0f);
    [SerializeField] private Color sunColor = new Color(0.55f, 0.6f, 0.95f);
    [SerializeField] private float sunIntensity = 0.18f;
    [SerializeField] private Color skyTint = new Color(0.35f, 0.3f, 0.6f);
    [SerializeField] private float skyExposure = 0.45f;
    [SerializeField] private Color fogColor = new Color(0.16f, 0.18f, 0.32f);
    [SerializeField] private Color ambientSky = new Color(0.14f, 0.16f, 0.30f);
    [SerializeField] private Color ambientEquator = new Color(0.10f, 0.11f, 0.20f);
    [SerializeField] private Color ambientGround = new Color(0.04f, 0.04f, 0.07f);

    private float k, target;
    private bool captured;
    private Light sun;
    private Color dayFog, daySunColor, dayAmbSky, dayAmbEq, dayAmbGnd, daySkyTint;
    private float daySunIntensity, dayExposure;
    private Quaternion daySunRot;
    private UnityEngine.Rendering.AmbientMode dayAmbMode;
    private Material daySkybox, nightSkybox;

    private void Awake() { Instance = this; if (nightLights != null) nightLights.SetActive(false); }
    private void OnDestroy() { if (Instance == this) Instance = null; }
    private void OnDisable() { ForceDay(); }

    /// <summary>Called when a showcase starts. Does nothing unless this landmark is listed and night is enabled.</summary>
    public static void Begin(string landmarkName) { if (Instance != null) Instance.SetTarget(landmarkName); }
    /// <summary>Called when a showcase ends: eases back to the day look.</summary>
    public static void End() { if (Instance != null) Instance.target = 0f; }
    /// <summary>Run reset / teardown: back to day at once.</summary>
    public static void EndNow() { if (Instance != null) Instance.ForceDay(); }

    private void SetTarget(string landmarkName)
    {
        if (!nightEnabled || string.IsNullOrEmpty(landmarkName)) return;
        foreach (var n in landmarkNames)
            if (!string.IsNullOrEmpty(n) && landmarkName.Contains(n)) { Capture(); target = 1f; return; }
    }

    private void ForceDay()
    {
        target = 0f;
        if (captured && k > 0f) { k = 0f; Apply(0f); }
    }

    private void Update()
    {
        if (!captured) return;
        float goal = target;
        if (Mathf.Approximately(k, goal)) return;
        k = Mathf.MoveTowards(k, goal, Time.unscaledDeltaTime / Mathf.Max(0.05f, fadeSeconds));
        Apply(k);
    }

    private void Capture()
    {
        if (captured) return;
        sun = RenderSettings.sun;
        if (sun == null) { foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sun = l; break; } }
        if (sun == null) return;
        daySunColor = sun.color; daySunIntensity = sun.intensity; daySunRot = sun.transform.rotation;
        dayFog = RenderSettings.fogColor;
        dayAmbMode = RenderSettings.ambientMode;
        dayAmbSky = RenderSettings.ambientSkyColor; dayAmbEq = RenderSettings.ambientEquatorColor; dayAmbGnd = RenderSettings.ambientGroundColor;
        daySkybox = RenderSettings.skybox;
        if (daySkybox != null)
        {
            nightSkybox = new Material(daySkybox);
            if (nightSkybox.HasProperty("_SkyTint")) daySkyTint = nightSkybox.GetColor("_SkyTint");
            if (nightSkybox.HasProperty("_Exposure")) dayExposure = nightSkybox.GetFloat("_Exposure");
        }
        captured = true;
    }

    private void Apply(float t)
    {
        if (!captured || sun == null) return;
        float s = Mathf.SmoothStep(0f, 1f, t);
        sun.color = Color.Lerp(daySunColor, sunColor, s);
        sun.intensity = Mathf.Lerp(daySunIntensity, sunIntensity, s);
        sun.transform.rotation = Quaternion.Slerp(daySunRot, Quaternion.Euler(sunEuler), s);
        RenderSettings.fogColor = Color.Lerp(dayFog, fogColor, s);

        if (t <= 0f)
        {
            RenderSettings.ambientMode = dayAmbMode;
            RenderSettings.ambientSkyColor = dayAmbSky; RenderSettings.ambientEquatorColor = dayAmbEq; RenderSettings.ambientGroundColor = dayAmbGnd;
            RenderSettings.skybox = daySkybox;
            if (nightLights != null) nightLights.SetActive(false);
            return;
        }

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Color.Lerp(dayAmbSky, ambientSky, s);
        RenderSettings.ambientEquatorColor = Color.Lerp(dayAmbEq, ambientEquator, s);
        RenderSettings.ambientGroundColor = Color.Lerp(dayAmbGnd, ambientGround, s);
        if (nightSkybox != null)
        {
            if (nightSkybox.HasProperty("_SkyTint")) nightSkybox.SetColor("_SkyTint", Color.Lerp(daySkyTint, skyTint, s));
            if (nightSkybox.HasProperty("_Exposure")) nightSkybox.SetFloat("_Exposure", Mathf.Lerp(dayExposure, skyExposure, s));
            RenderSettings.skybox = nightSkybox;
        }
        if (nightLights != null && !nightLights.activeSelf) nightLights.SetActive(true);
    }

    [ContextMenu("Preview night (editor)")]
    private void PreviewNight() { Capture(); target = 1f; k = 1f; Apply(1f); }

    [ContextMenu("Preview day (editor)")]
    private void PreviewDay() { target = 0f; k = 0f; if (captured) Apply(0f); }
}
