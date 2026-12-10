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
    static int cachedLevel = -1;

    public static int Level
    {
        get
        {
            if (cachedLevel < 0)
                cachedLevel = Mathf.Clamp(PlayerPrefs.HasKey(Key) ? PlayerPrefs.GetInt(Key) : DefaultLevel(), Low, High);
            return cachedLevel;
        }
        set { cachedLevel = Mathf.Clamp(value, Low, High); PlayerPrefs.SetInt(Key, cachedLevel); PlayerPrefs.Save(); Apply(); }
    }

    /// <summary>First-launch level (before the player picks one). 9 Dec 2026 (DON: "high settings as the default, it's a game, it must be fun
    /// visually too"): every phone starts on High; a level the player picked in Settings still wins. Measured on the Redmi Note 14
    /// (Mali-G57): 58-60 fps while running on High. The old weak-GPU rule (below) is kept for reference only.</summary>
    static int DefaultLevel() => High;

    static int OldDefaultLevel()
    {
        string gpu = SystemInfo.graphicsDeviceName ?? "";
        bool weak = gpu.Contains("Mali-G3") || gpu.Contains("Mali-G5") || gpu.Contains("Mali-T") || gpu.Contains("PowerVR")
                    || gpu.Contains("Adreno (TM) 5") || gpu.Contains("Adreno (TM) 610") || gpu.Contains("Adreno (TM) 612") || gpu.Contains("Adreno (TM) 613");
        return weak || SystemInfo.systemMemorySize < 4500 ? Low : Medium;
    }

    /// <summary>Keep the road readable on Low too; save GPU time with resolution, lighting and scenery LODs.</summary>
    public static float ViewScale => Level == Low ? .7f : Level == Medium ? .8f : 1f;

    public static string Name(int level) => level == Low ? "LOW" : level == High ? "HIGH" : "MID";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Startup() { cachedLevel = -1; Application.quitting -= Restore; Application.quitting += Restore; Apply(); }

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
        runtimeCopy.shadowDistance = level == Low ? 0f : level == Medium ? 14f : 35f;
        runtimeCopy.shadowCascadeCount = 1;
        runtimeCopy.mainLightShadowmapResolution = level == High ? 1024 : 512;
        // 9 Nov: .35 on Low was tried and measured on the phone (52.4 vs 52.7 fps, 1.29 M triangles either way): no gain, so it stays at .6.
        QualitySettings.lodBias = level == Low ? .6f : level == Medium ? .8f : 1f;
        QualitySettings.anisotropicFiltering = level == Low ? AnisotropicFiltering.Disable : AnisotropicFiltering.Enable;
        QualitySettings.renderPipeline = runtimeCopy;
    }
}
