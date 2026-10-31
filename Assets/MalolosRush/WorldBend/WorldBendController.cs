using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Runtime driver for the curved-world look. Materials using the MalolosRush/BentLit shader bend
/// themselves in the vertex stage; this sets the global values they read and the matching fog, for the
/// gameplay camera only. Visual only: colliders, placement and movement are untouched.
///
/// WorldBendBuildProcessor adds this to the build copy of GamePlay with mobile bent materials.
/// The authored scene and its colliders stay unchanged.
/// </summary>
[DefaultExecutionOrder(10000)]
public sealed class WorldBendController : MonoBehaviour
{
    // Same values DON approved in the Editor preview.
    [Range(0f, 1f)] public float strength = 1f;
    [Min(15f)] public float flatDistance = 30f;
    [Range(.0001f, .004f)] public float curvature = .00085f;
    [Min(30f)] public float fogStartDistance = 110f;
    [Min(60f)] public float fogEndDistance = 240f;
    public Color fogSkyTint = new Color(.64f, .76f, .88f);
    [Range(0f, 1f)] public float fogSkyBlend = .6f;

    /// <summary>Player preference for the future Settings switch. Default on.</summary>
    public const string PrefKey = "MR_WorldBend";
    public static bool UserEnabled
    {
        get => PlayerPrefs.GetInt(PrefKey, 1) == 1;
        set { PlayerPrefs.SetInt(PrefKey, value ? 1 : 0); }
    }

    static readonly int SettingsId = Shader.PropertyToID("_MRBendSettings");
    static readonly int OriginId = Shader.PropertyToID("_MRBendOrigin");

    PlayerController player;
    Camera gameplayCamera;
    bool fogApplied, originalFog;
    FogMode originalFogMode;
    float originalFogStart, originalFogEnd;
    Color originalFogColor;

    void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += BeginCamera;
        RenderPipelineManager.endCameraRendering += EndCamera;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= BeginCamera;
        RenderPipelineManager.endCameraRendering -= EndCamera;
        Shader.SetGlobalVector(SettingsId, Vector4.zero);
        RestoreFog();
    }

    void LateUpdate()
    {
        if (player == null) player = FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
        if (gameplayCamera == null)
            foreach (var cam in FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (cam.GetComponent<CameraFollow>() != null) { gameplayCamera = cam; break; }
        if (player != null) Shader.SetGlobalVector(OriginId, player.transform.position);
        WorldBendRigid.LimitFarClip(gameplayCamera, fogEndDistance);
    }

    bool Active => UserEnabled && strength > 0f && player != null && gameplayCamera != null && !OpeningCutscene.Active;

    void BeginCamera(ScriptableRenderContext context, Camera cam)
    {
        bool apply = Active && cam == gameplayCamera;
        Shader.SetGlobalVector(SettingsId, apply ? new Vector4(strength, flatDistance, curvature, 0f) : Vector4.zero);
        if (!apply) return;

        // Far structures behind the crest merge into the horizon instead of leaving roof tips floating.
        originalFog = RenderSettings.fog; originalFogMode = RenderSettings.fogMode;
        originalFogStart = RenderSettings.fogStartDistance; originalFogEnd = RenderSettings.fogEndDistance;
        originalFogColor = RenderSettings.fogColor;
        fogApplied = true;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        float view = GraphicsQuality.ViewScale;
        RenderSettings.fogStartDistance = fogStartDistance * view;
        RenderSettings.fogEndDistance = Mathf.Max(fogStartDistance * view + 20f, fogEndDistance * view);
        RenderSettings.fogColor = Color.Lerp(originalFogColor, fogSkyTint, fogSkyBlend);
    }

    void EndCamera(ScriptableRenderContext context, Camera cam)
    {
        Shader.SetGlobalVector(SettingsId, Vector4.zero);
        RestoreFog();
    }

    void RestoreFog()
    {
        if (!fogApplied) return;
        RenderSettings.fog = originalFog; RenderSettings.fogMode = originalFogMode;
        RenderSettings.fogStartDistance = originalFogStart; RenderSettings.fogEndDistance = originalFogEnd;
        RenderSettings.fogColor = originalFogColor;
        fogApplied = false;
    }
}
