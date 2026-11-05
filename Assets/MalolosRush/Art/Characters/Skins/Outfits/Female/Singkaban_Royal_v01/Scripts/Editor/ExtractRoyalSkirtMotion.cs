using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ExtractRoyalSkirtMotion
{
    [MenuItem("Assets/Malolos Rush/Extract Selected Skirt Motion")]
    static void Extract()
    {
        var source = Selection.activeObject as AnimationClip;
        if (!source) { Debug.LogError("Select the Jog or Jump AnimationClip subasset inside the Generic FBX import."); return; }
        var bindings = AnimationUtility.GetCurveBindings(source).Where(b => b.type == typeof(Transform) && b.path.Split('/').Last().StartsWith("Skirt_")).ToArray();
        if (bindings.Length == 0) { Debug.LogError("No skirt Transform curves found. Import a duplicate of the supplied FBX as Generic, then select its animation subasset."); return; }
        var clip = new AnimationClip { name = source.name + "_SkirtOnly", frameRate = source.frameRate, legacy = true };
        foreach (var b in bindings) AnimationUtility.SetEditorCurve(clip, b, AnimationUtility.GetEditorCurve(source, b));
        clip.EnsureQuaternionContinuity();
        var motion = ScriptableObject.CreateInstance<RoyalSkirtMotion>();
        motion.auxiliaryClip = clip;
        motion.loop = source.name.Contains("Jog");
        motion.animatorState = motion.loop ? "Base Layer.Jog" : "Base Layer.Jump";
        motion.requiredTransformPaths = bindings.Select(b => b.path).Distinct().ToArray();
        var dir = Path.GetDirectoryName(AssetDatabase.GetAssetPath(source)).Replace('\\', '/');
        var path = AssetDatabase.GenerateUniqueAssetPath(dir + "/" + (motion.loop ? "RoyalJog" : "RoyalJump") + "_SkirtMotion.asset");
        AssetDatabase.CreateAsset(motion, path); AssetDatabase.AddObjectToAsset(clip, motion); AssetDatabase.SaveAssets(); Selection.activeObject = motion;
        Debug.Log("Extracted " + bindings.Length + " helper Transform curves to " + path + ". Set the exact Animator state name before playback.");
    }
}
