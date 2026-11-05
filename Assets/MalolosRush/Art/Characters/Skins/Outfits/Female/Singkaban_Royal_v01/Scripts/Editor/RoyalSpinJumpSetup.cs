using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>Festival spin as a 30% jump variation: her own copy of the shared runner controller with a JumpSpin state beside Jump.</summary>
public static class RoyalSpinJumpSetup
{
    const string Dir = "Assets/MalolosRush/Art/Characters/Skins/Outfits/Female/Singkaban_Royal_v01/";
    const string HumanFbx = Dir + "SpinJump/Jump_FestivalSpin.fbx";
    const string GenericFbx = Dir + "SpinJump/Jump_FestivalSpin_GenericMotion.fbx";
    const string SourceFbx = Dir + "SK_Royal_Female_NaturalSkirt.fbx";
    const string PrefabPath = Dir + "Player_Singkaban_F_Royal_v01.prefab";
    const string MotionPath = Dir + "RoyalSpinJump_SkirtMotion.asset";
    const string OverridePath = Dir + "GameplayRunner_Royal.overrideController";
    const string SharedController = "Assets/MalolosRush/Resources/GameplayRunner.controller";
    const string BaseCopy = Dir + "GameplayRunner_RoyalBase.controller";
    const string Variant = "JumpVariant";

    [MenuItem("Malolos Rush/Skins/Rebuild Royal Spin Jump")]
    public static string Build()
    {
        var log = new StringBuilder();
        Import(log);
        var spin = Sub(HumanFbx, "Jump_FestivalSpin");
        var motion = BuildSkirt(Sub(GenericFbx, "Jump_FestivalSpin"), log);
        var controller = BuildController(spin, log);
        Assign(controller, motion, log);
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
        var human = (ModelImporter)AssetImporter.GetAtPath(HumanFbx);
        human.animationType = ModelImporterAnimationType.Human;
        human.humanDescription = ((ModelImporter)AssetImporter.GetAtPath(SourceFbx)).humanDescription;
        human.optimizeGameObjects = false;
        human.materialImportMode = ModelImporterMaterialImportMode.None;
        human.importAnimation = true;
        human.SaveAndReimport();
        var clips = human.clipAnimations.Length > 0 ? human.clipAnimations : human.defaultClipAnimations;
        foreach (var c in clips)
        {
            c.loopTime = c.name.Contains("Run");
            // same as her Jog/Jump: the spin is in the bones, the player object never turns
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
        log.AppendLine("Spin FBX imported: " + string.Join(", ", clips.Select(c => c.name)) + "; spin length " + Sub(HumanFbx, "Jump_FestivalSpin").length.ToString("F3"));
    }

    static RoyalSkirtMotion BuildSkirt(AnimationClip generic, StringBuilder log)
    {
        var motion = AssetDatabase.LoadAssetAtPath<RoyalSkirtMotion>(MotionPath);
        if (!motion) { motion = ScriptableObject.CreateInstance<RoyalSkirtMotion>(); AssetDatabase.CreateAsset(motion, MotionPath); }
        var aux = motion.auxiliaryClip;
        if (!aux) { aux = new AnimationClip { name = "Royal_SpinJump_SkirtOnly", legacy = true }; AssetDatabase.AddObjectToAsset(aux, motion); }
        aux.ClearCurves();
        var bindings = AnimationUtility.GetCurveBindings(generic).Where(b => b.type == typeof(Transform) && b.path.Split('/').Last().StartsWith("Skirt_")).ToArray();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        foreach (var b in bindings)
        {
            if (!prefab.transform.Find(b.path)) throw new System.InvalidOperationException("Skirt path not on the gown: " + b.path);
            aux.SetCurve(b.path, typeof(Transform), b.propertyName, AnimationUtility.GetEditorCurve(generic, b));
        }
        aux.EnsureQuaternionContinuity();
        motion.auxiliaryClip = aux;
        motion.loop = false;
        motion.animatorState = "Base Layer.JumpSpin";
        motion.requiredTransformPaths = bindings.Select(b => b.path).Distinct().ToArray();
        EditorUtility.SetDirty(motion);
        log.AppendLine("Spin skirt curves " + bindings.Length);
        return motion;
    }

    // Rebuilt from the shared controller each time, so later changes to GameplayRunner carry over on rebuild.
    static AnimatorController BuildController(AnimationClip spin, StringBuilder log)
    {
        AssetDatabase.DeleteAsset(BaseCopy);
        AssetDatabase.CopyAsset(SharedController, BaseCopy);
        var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(BaseCopy);
        c.AddParameter(Variant, AnimatorControllerParameterType.Int);
        var sm = c.layers[0].stateMachine;
        var jump = sm.states.First(s => s.state.name == "Jump").state;
        var spinState = sm.AddState("JumpSpin", sm.states.First(s => s.state == jump).position + new Vector3(0, 80));
        spinState.motion = spin;
        spinState.speed = jump.speed;
        spinState.speedParameter = jump.speedParameter;
        spinState.speedParameterActive = jump.speedParameterActive;
        spinState.writeDefaultValues = jump.writeDefaultValues;
        foreach (var t in jump.transitions) Copy(t, spinState.AddTransition(t.destinationState));
        int into = 0;
        foreach (var child in sm.states)
        {
            var s = child.state;
            if (s == spinState) continue;
            foreach (var t in s.transitions.Where(t => t.destinationState == jump).ToArray())
            {
                t.AddCondition(AnimatorConditionMode.Equals, 0, Variant);
                var copy = s.AddTransition(spinState);
                Copy(t, copy);
                copy.conditions = t.conditions.Select(k => k.parameter == Variant ? new AnimatorCondition { mode = AnimatorConditionMode.Equals, parameter = Variant, threshold = 1 } : k).ToArray();
                into++;
            }
        }
        EditorUtility.SetDirty(c);
        log.AppendLine("Controller copy with JumpSpin, entries " + into + ", exits " + spinState.transitions.Length);
        return c;
    }

    static void Copy(AnimatorStateTransition from, AnimatorStateTransition to)
    {
        to.duration = from.duration; to.hasFixedDuration = from.hasFixedDuration;
        to.hasExitTime = from.hasExitTime; to.exitTime = from.exitTime; to.offset = from.offset;
        to.interruptionSource = from.interruptionSource; to.canTransitionToSelf = from.canTransitionToSelf;
        to.conditions = from.conditions;
    }

    static void Assign(AnimatorController controller, RoyalSkirtMotion motion, StringBuilder log)
    {
        var over = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(OverridePath);
        var keep = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>>();
        over.GetOverrides(keep);
        over.runtimeAnimatorController = controller;
        foreach (var pair in keep) if (pair.Value) over[pair.Key.name] = pair.Value;
        EditorUtility.SetDirty(over);

        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        var player = root.GetComponent<RoyalSkirtPlayer>();
        player.motions = player.motions.Where(m => m && m.animatorState != motion.animatorState).Append(motion).ToArray();
        if (!root.GetComponent<RoyalJumpVariant>()) root.AddComponent<RoyalJumpVariant>();
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        PrefabUtility.UnloadPrefabContents(root);
        log.AppendLine("Override now on her copy; kept " + keep.Count(p => p.Value) + " clips");
    }
}
