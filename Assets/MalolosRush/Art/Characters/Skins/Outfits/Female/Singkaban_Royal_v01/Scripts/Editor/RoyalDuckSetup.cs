using System.Linq;
using System.Text;
using MalolosRush.Riding.SkinSwap;
using UnityEditor;
using UnityEngine;

/// <summary>Royal duck run as her Slide: wraps the looping duck cycle in a stand-duck-stand clip that fits the shared Slide state's timing.</summary>
public static class RoyalDuckSetup
{
    const string Dir = "Assets/MalolosRush/Art/Characters/Skins/Outfits/Female/Singkaban_Royal_v01/";
    const string HumanFbx = Dir + "DuckRun/SK_Royal_Female_DuckRun.fbx";
    const string GenericFbx = Dir + "DuckRun/SK_Royal_Female_DuckRun_GenericMotion.fbx";
    const string SourceFbx = Dir + "SK_Royal_Female_NaturalSkirt.fbx";
    const string PrefabPath = Dir + "Player_Singkaban_F_Royal_v01.prefab";
    const string ClipPath = Dir + "Royal_DuckSlide.anim";
    const string MotionPath = Dir + "RoyalDuckSlide_SkirtMotion.asset";
    const string OverridePath = Dir + "GameplayRunner_Royal.overrideController";
    const float SlideLength = 1.53f;   // same as School_Boy_Slide, which GameplayRunnerAnimation's timings expect
    const float DownBy = .22f, UpFrom = .62f, UpBy = .92f;   // normalized; the state holds from .30 and leaves at .85
    const int Keys = 46;

    [MenuItem("Malolos Rush/Skins/Rebuild Royal Duck Slide")]
    public static string Build()
    {
        var log = new StringBuilder();
        Import(log);
        var duck = Sub(HumanFbx, "Royal_DuckRun");
        var generic = Sub(GenericFbx, "Royal_DuckRun");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var jogMotion = prefab.GetComponent<RoyalSkirtPlayer>().motions.First(m => m && m.animatorState == "Base Layer.Run");
        var clip = BakeBody(prefab, duck, log);
        var motion = BakeSkirt(prefab, generic, jogMotion.auxiliaryClip, log);
        Assign(clip, motion);
        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    static AnimationClip Sub(string fbx, string part)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(fbx))
            if (o is AnimationClip c && !c.name.StartsWith("__") && c.name.Contains(part)) return c;
        throw new System.InvalidOperationException("No " + part + " in " + fbx);
    }

    static void Import(StringBuilder log)
    {
        var source = (ModelImporter)AssetImporter.GetAtPath(SourceFbx);
        var human = (ModelImporter)AssetImporter.GetAtPath(HumanFbx);
        human.animationType = ModelImporterAnimationType.Human;
        human.humanDescription = source.humanDescription;
        human.optimizeGameObjects = false;
        human.materialImportMode = ModelImporterMaterialImportMode.None;
        human.importAnimation = true;
        human.SaveAndReimport();
        var clips = human.clipAnimations.Length > 0 ? human.clipAnimations : human.defaultClipAnimations;
        foreach (var c in clips)
        {
            c.loopTime = true;
            c.lockRootPositionXZ = false;
            c.lockRootRotation = c.lockRootHeightY = true;
            c.keepOriginalOrientation = c.keepOriginalPositionY = true;
        }
        human.clipAnimations = clips;
        human.SaveAndReimport();

        var generic = (ModelImporter)AssetImporter.GetAtPath(GenericFbx);
        generic.animationType = ModelImporterAnimationType.Generic;
        generic.optimizeGameObjects = false;
        generic.materialImportMode = ModelImporterMaterialImportMode.None;
        generic.importAnimation = true;
        generic.SaveAndReimport();
        log.AppendLine("Duck FBX imported, clips " + string.Join(",", clips.Select(c => c.name)));
    }

    static float Weight(float t)
    {
        if (t < DownBy) return Mathf.SmoothStep(0f, 1f, t / DownBy);
        if (t > UpBy) return 0f;
        return t > UpFrom ? Mathf.SmoothStep(1f, 0f, (t - UpFrom) / (UpBy - UpFrom)) : 1f;
    }

    // The state runs at about 1.6x until .30, so the cycle advances at that rate; legs stay moving through the hold keys too.
    static float Phase(float t, float cycle) => Mathf.Repeat(t * SlideLength * 1.6f / cycle, 1f);

    static AnimationClip BakeBody(GameObject prefab, AnimationClip duck, StringBuilder log)
    {
        var actor = Object.Instantiate(prefab);
        actor.transform.localScale = Vector3.one;
        var animator = actor.GetComponent<Animator>();
        var handler = new HumanPoseHandler(animator.avatar, actor.transform);
        RoyalGownSetup.SubClip("Jog").SampleAnimation(actor, 0f);
        var stand = new HumanPose();
        handler.GetHumanPose(ref stand);

        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
        if (!clip) { clip = new AnimationClip { name = "Royal_DuckSlide" }; AssetDatabase.CreateAsset(clip, ClipPath); }
        clip.ClearCurves();
        int n = HumanTrait.MuscleCount;
        var muscles = new AnimationCurve[n];
        for (int i = 0; i < n; i++) muscles[i] = new AnimationCurve();
        var root = new AnimationCurve[7];
        for (int i = 0; i < 7; i++) root[i] = new AnimationCurve();
        var pose = new HumanPose();
        for (int k = 0; k < Keys; k++)
        {
            float t = k / (Keys - 1f), w = Weight(t);
            duck.SampleAnimation(actor, Phase(t, duck.length) * duck.length);
            handler.GetHumanPose(ref pose);
            float time = t * SlideLength;
            for (int i = 0; i < n; i++) muscles[i].AddKey(time, Mathf.Lerp(stand.muscles[i], pose.muscles[i], w));
            var p = Vector3.Lerp(stand.bodyPosition, pose.bodyPosition, w);
            var q = Quaternion.Slerp(stand.bodyRotation, pose.bodyRotation, w);
            root[0].AddKey(time, p.x); root[1].AddKey(time, p.y); root[2].AddKey(time, p.z);
            root[3].AddKey(time, q.x); root[4].AddKey(time, q.y); root[5].AddKey(time, q.z); root[6].AddKey(time, q.w);
        }
        for (int i = 0; i < n; i++)
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), RoyalGownSetup.ClipProperty(HumanTrait.MuscleName[i])), muscles[i]);
        string[] names = { "RootT.x", "RootT.y", "RootT.z", "RootQ.x", "RootQ.y", "RootQ.z", "RootQ.w" };
        for (int i = 0; i < 7; i++) AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), names[i]), root[i]);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        settings.loopBlendOrientation = settings.loopBlendPositionY = settings.loopBlendPositionXZ = true;
        settings.keepOriginalOrientation = settings.keepOriginalPositionY = settings.keepOriginalPositionXZ = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        handler.Dispose();
        Object.DestroyImmediate(actor);
        log.AppendLine("Duck slide baked, humanMotion=" + clip.humanMotion + " length=" + clip.length.ToString("F2") + " duck cycle=" + duck.length.ToString("F2"));
        return clip;
    }

    static RoyalSkirtMotion BakeSkirt(GameObject prefab, AnimationClip generic, AnimationClip jog, StringBuilder log)
    {
        var motion = AssetDatabase.LoadAssetAtPath<RoyalSkirtMotion>(MotionPath);
        if (!motion) { motion = ScriptableObject.CreateInstance<RoyalSkirtMotion>(); AssetDatabase.CreateAsset(motion, MotionPath); }
        var aux = motion.auxiliaryClip;
        if (!aux) { aux = new AnimationClip { name = "Royal_DuckSlide_SkirtOnly", legacy = true }; AssetDatabase.AddObjectToAsset(aux, motion); }
        aux.ClearCurves();
        var bindings = AnimationUtility.GetCurveBindings(generic).Where(b => b.type == typeof(Transform) && b.path.Split('/').Last().StartsWith("Skirt_")).ToArray();
        var actor = Object.Instantiate(prefab);
        foreach (var b in bindings)
        {
            if (!actor.transform.Find(b.path)) { Object.DestroyImmediate(actor); throw new System.InvalidOperationException("Skirt path not on the gown: " + b.path); }
            var duckCurve = AnimationUtility.GetEditorCurve(generic, b);
            var jogCurve = AnimationUtility.GetEditorCurve(jog, b);
            var curve = new AnimationCurve();
            for (int k = 0; k < Keys; k++)
            {
                float t = k / (Keys - 1f);
                float duckValue = duckCurve.Evaluate(Phase(t, generic.length) * generic.length);
                curve.AddKey(t * SlideLength, jogCurve != null ? Mathf.Lerp(jogCurve.Evaluate(0f), duckValue, Weight(t)) : duckValue);
            }
            aux.SetCurve(b.path, typeof(Transform), b.propertyName, curve);
        }
        Object.DestroyImmediate(actor);
        aux.EnsureQuaternionContinuity();
        motion.auxiliaryClip = aux;
        motion.loop = false;
        motion.animatorState = "Base Layer.Slide";
        motion.requiredTransformPaths = bindings.Select(b => b.path).Distinct().ToArray();
        EditorUtility.SetDirty(motion);
        log.AppendLine("Skirt curves " + bindings.Length + " on " + motion.requiredTransformPaths.Length + " helpers");
        return motion;
    }

    static void Assign(AnimationClip clip, RoyalSkirtMotion motion)
    {
        var over = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(OverridePath);
        over["School_Boy_Slide"] = clip;
        EditorUtility.SetDirty(over);
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        var player = root.GetComponent<RoyalSkirtPlayer>();
        player.motions = player.motions.Where(m => m && m.animatorState != "Base Layer.Slide").Append(motion).ToArray();
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        PrefabUtility.UnloadPrefabContents(root);
    }
}
