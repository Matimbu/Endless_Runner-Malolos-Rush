using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Player-facing Low / Medium / High graphics. Works on a runtime copy of the URP asset, so the project's own asset file is never
/// changed (also in the Editor). Applied at startup from PlayerPrefs; Settings changes it live.</summary>
public static class GraphicsQuality
{
    public const int Low = 0, Medium = 1, High = 2;
    const string Key = "MR_GraphicsQuality";
    static RenderPipelineAsset original;
    static UniversalRenderPipelineAsset runtimeCopy;

    public static int Level
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(Key, Medium), Low, High);
        set { PlayerPrefs.SetInt(Key, Mathf.Clamp(value, Low, High)); PlayerPrefs.Save(); Apply(); }
    }

    /// <summary>How much of the fog/draw distance is kept: Low 0.5, Mid 0.7, High 1. Fewer far triangles = the biggest FPS win on weak phones.</summary>
    public static float ViewScale => Level == Low ? .5f : Level == Medium ? .7f : 1f;

    public static string Name(int level) => level == Low ? "LOW" : level == High ? "HIGH" : "MID";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Startup() { Application.quitting += Restore; Apply(); }

    static void Restore()
    {
        if (original != null) QualitySettings.renderPipeline = original;
        if (runtimeCopy != null) Object.Destroy(runtimeCopy);
        runtimeCopy = null; original = null;
    }

    public static void Apply()
    {
        if (original == null) original = QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline : GraphicsSettings.defaultRenderPipeline;
        var source = original as UniversalRenderPipelineAsset;
        if (source == null) return;
        if (runtimeCopy == null) runtimeCopy = Object.Instantiate(source);
        int level = Level;
        runtimeCopy.renderScale = level == Low ? .6f : level == Medium ? .75f : 1f;
        runtimeCopy.msaaSampleCount = level == High ? 2 : 1;
        runtimeCopy.supportsHDR = level == High;
        runtimeCopy.shadowDistance = level == Low ? 0f : level == Medium ? 22f : 35f;   // Low: distance 0 = no shadows at all
        runtimeCopy.mainLightShadowmapResolution = level == High ? 1024 : 512;
        QualitySettings.lodBias = level == Low ? .6f : level == Medium ? .8f : 1f;
        QualitySettings.anisotropicFiltering = level == Low ? AnisotropicFiltering.Disable : AnisotropicFiltering.Enable;
        QualitySettings.renderPipeline = runtimeCopy;
    }
}
