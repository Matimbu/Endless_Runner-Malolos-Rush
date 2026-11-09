#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>9 Nov 2026: the "Mobile" quality level silently lost its render pipeline asset (QualitySettings customRenderPipeline became null, which
/// made Android builds fall back to the heavy PC pipeline: about 28 fps instead of about 59 on a Redmi). GraphicsQuality swaps a runtime copy of the
/// pipeline in while playing; if that copy is saved the link is lost. This guard puts Mobile_RPAsset back whenever the Editor loads or leaves Play,
/// and before every build.</summary>
[InitializeOnLoad]
public static class QualityPipelineGuard
{
    const string MobileAsset = "Assets/Settings/Mobile_RPAsset.asset";

    static QualityPipelineGuard()
    {
        EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredEditMode) Repair("leaving Play"); };
        EditorApplication.delayCall += () => Repair("Editor load");
    }

    [MenuItem("Tools/Malolos Rush/Check Mobile Graphics Link")]
    public static void Check() => Repair("menu");

    /// <summary>Returns true if something had to be repaired.</summary>
    public static bool Repair(string reason)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return false;
        var mobile = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(MobileAsset);
        var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset").FirstOrDefault();
        if (mobile == null || settings == null) return false;
        var so = new SerializedObject(settings);
        var levels = so.FindProperty("m_QualitySettings");
        bool fixedAny = false;
        for (int i = 0; i < levels.arraySize; i++)
        {
            var level = levels.GetArrayElementAtIndex(i);
            if (level.FindPropertyRelative("name").stringValue != "Mobile") continue;
            var pipeline = level.FindPropertyRelative("customRenderPipeline");
            if (pipeline.objectReferenceValue != null) continue;
            pipeline.objectReferenceValue = mobile; fixedAny = true;
        }
        if (!fixedAny) return false;
        so.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets();
        Debug.LogWarning("[QualityPipelineGuard] The Mobile quality level had no render pipeline (" + reason + "); restored Mobile_RPAsset.");
        return true;
    }
}

/// <summary>Repairs the link right before any player build.</summary>
public sealed class QualityPipelineBuildGuard : UnityEditor.Build.IPreprocessBuildWithReport
{
    public int callbackOrder => -1000;
    public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report) => QualityPipelineGuard.Repair("build");
}
#endif
