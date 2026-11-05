using System.IO;
using System.Text;
using MalolosRush.Riding.SkinSwap;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Royal gown: real shoe contacts, its own Run/Jump clips and a slide authored for the bell skirt.</summary>
public static class RoyalGownSetup
{
    const string Dir = "Assets/MalolosRush/Art/Characters/Skins/Outfits/Female/Singkaban_Royal_v01/";
    const string Fbx = Dir + "SK_Royal_Female_NaturalSkirt.fbx";
    const string PrefabPath = Dir + "Player_Singkaban_F_Royal_v01.prefab";
    const string SlidePath = Dir + "Royal_GownSlide.anim";
    const string SlideMotionPath = Dir + "RoyalSlide_SkirtMotion.asset";
    const string OverridePath = Dir + "GameplayRunner_Royal.overrideController";
    const string SkinPath = "Assets/MalolosRush/Data/Skins/Skin_Singkaban_F_Test.asset";
    const string Controller = "Assets/MalolosRush/Resources/GameplayRunner.controller";
    const float SlideLength = 1.53f;            // same as School_Boy_Slide, which GameplayRunnerAnimation's timings expect
    public const float HipDrop = .30f;          // fraction of the standing body height
    public const float SkirtSquash = .66f;
    static readonly string[] Helpers = { "Front", "Back", "Left", "Right" };

    [MenuItem("Malolos Rush/Skins/Rebuild Royal Gown Clips")]
    public static string Build()
    {
        var log = new StringBuilder();
        BakeFeet(log);
        ImportClips(log);
        var slide = BuildSlide(log);
        BuildSlideMotion(slide, log);
        Assign(slide, log);
        log.Append(RoyalDuckSetup.Build()); // the duck run replaces this slide in the skin; Royal_GownSlide stays as the fallback
        log.Append(RoyalSpinJumpSetup.Build());
        AssetDatabase.SaveAssets();
        Debug.Log(log.ToString());
        return log.ToString();
    }

    static void BakeFeet(StringBuilder log)
    {
        var path = Dir + "Source/CHR_Female_Base_RIGGED.fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        if (importer.animationType != ModelImporterAnimationType.Generic || importer.materialImportMode != ModelImporterMaterialImportMode.None)
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();
        }
        var body = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        try
        {
            var source = body.AddComponent<RiderSkinBinding>();
            source.Bake();
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            var target = root.GetComponent<RiderSkinBinding>();
            target.leftSole = source.leftSole;
            target.rightSole = source.rightSole;
            target.contactsBaked = true;
            log.AppendLine("Soles from full body: L" + source.leftSole.ToString("F3") + " R" + source.rightSole.ToString("F3"));
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }
        finally { Object.DestroyImmediate(body); }
    }

    static void ImportClips(StringBuilder log)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(Fbx);
        var clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
        foreach (var c in clips)
        {
            c.loopTime = c.name.Contains("Jog");
            // Forward travel stays on the root, which the runner ignores; baking it would walk her out of the player and snap back.
            c.lockRootPositionXZ = false;
            c.lockRootRotation = c.lockRootHeightY = true;
            c.keepOriginalOrientation = c.keepOriginalPositionY = true;
        }
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
        log.AppendLine("Clips set in place: " + clips.Length);
    }

    public static AnimationClip SubClip(string part)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(Fbx))
            if (o is AnimationClip c && !c.name.StartsWith("__") && c.name.Contains(part)) return c;
        return null;
    }

    public static string ClipProperty(string muscle)
    {
        var p = muscle.Split(' ');
        if (p.Length >= 3 && (p[0] == "Left" || p[0] == "Right") && "Thumb Index Middle Ring Little".Contains(p[1]))
            return p.Length == 4 ? p[0] + "Hand." + p[1] + "." + p[2] + " " + p[3] : p[0] + "Hand." + p[1] + "." + p[2];
        return muscle;
    }

    static AnimationClip BuildSlide(StringBuilder log)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var actor = Object.Instantiate(prefab);
        actor.transform.localScale = Vector3.one;
        var animator = actor.GetComponent<Animator>();
        SubClip("Jog").SampleAnimation(actor, 0f);
        var handler = new HumanPoseHandler(animator.avatar, actor.transform);
        var stand = new HumanPose();
        handler.GetHumanPose(ref stand);
        // Keep the arms and head from the jog, but the hips exactly upright and centred as in the bind
        // pose: the skirt hangs from the hips, so any pelvis tilt here would tip the whole bell.
        actor.GetComponent<RiderSkinBinding>().RestoreBind();
        var upright = new HumanPose();
        handler.GetHumanPose(ref upright);
        stand.bodyPosition = upright.bodyPosition;
        stand.bodyRotation = upright.bodyRotation;
        var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        var hipsBind = hips.rotation;

        var low = stand;
        low.muscles = (float[])stand.muscles.Clone();
        low.bodyPosition = stand.bodyPosition + Vector3.down * stand.bodyPosition.y * HipDrop;
        void Set(string name, float value) { int i = System.Array.IndexOf(HumanTrait.MuscleName, name); if (i >= 0) low.muscles[i] = value; }
        Set("Spine Front-Back", .55f); Set("Chest Front-Back", .45f); Set("UpperChest Front-Back", .35f);
        Set("Neck Nod Down-Up", -.25f); Set("Head Nod Down-Up", -.25f);

        // Body rotation is measured across hips and spine, so a bent spine also tips the hips. Solve it back out.
        void Level(ref HumanPose pose)
        {
            for (int pass = 0; pass < 4; pass++)
            {
                handler.SetHumanPose(ref pose);
                pose.bodyRotation = hipsBind * Quaternion.Inverse(hips.rotation) * pose.bodyRotation;
            }
        }
        Level(ref stand);
        Level(ref low);
        handler.Dispose();
        Object.DestroyImmediate(actor);

        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(SlidePath);
        if (!clip) { clip = new AnimationClip { name = "Royal_GownSlide" }; AssetDatabase.CreateAsset(clip, SlidePath); }
        clip.ClearCurves();
        float[] at = { 0f, .28f, .62f, .90f, 1f };
        void Curve(string property, float a, float b)
        {
            var keys = new Keyframe[at.Length];
            for (int i = 0; i < at.Length; i++) keys[i] = new Keyframe(at[i] * SlideLength, i == 1 || i == 2 ? b : a);
            var curve = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++) { AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto); AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto); }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), property), curve);
        }
        for (int i = 0; i < HumanTrait.MuscleCount; i++) Curve(ClipProperty(HumanTrait.MuscleName[i]), stand.muscles[i], low.muscles[i]);
        Curve("RootT.x", stand.bodyPosition.x, low.bodyPosition.x);
        Curve("RootT.y", stand.bodyPosition.y, low.bodyPosition.y);
        Curve("RootT.z", stand.bodyPosition.z, low.bodyPosition.z);
        Curve("RootQ.x", stand.bodyRotation.x, low.bodyRotation.x);
        Curve("RootQ.y", stand.bodyRotation.y, low.bodyRotation.y);
        Curve("RootQ.z", stand.bodyRotation.z, low.bodyRotation.z);
        Curve("RootQ.w", stand.bodyRotation.w, low.bodyRotation.w);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        settings.loopBlendOrientation = settings.loopBlendPositionY = settings.loopBlendPositionXZ = true;
        settings.keepOriginalOrientation = settings.keepOriginalPositionY = settings.keepOriginalPositionXZ = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        log.AppendLine("Slide built, length " + clip.length.ToString("F2") + " humanMotion=" + clip.humanMotion + " bodyY " + stand.bodyPosition.y.ToString("F3") + " -> " + low.bodyPosition.y.ToString("F3"));
        return clip;
    }

    static void BuildSlideMotion(AnimationClip slide, StringBuilder log)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var motion = AssetDatabase.LoadAssetAtPath<RoyalSkirtMotion>(SlideMotionPath);
        if (!motion) { motion = ScriptableObject.CreateInstance<RoyalSkirtMotion>(); AssetDatabase.CreateAsset(motion, SlideMotionPath); }
        var aux = motion.auxiliaryClip;
        if (!aux) { aux = new AnimationClip { name = "Royal_GownSlide_SkirtOnly", legacy = true }; AssetDatabase.AddObjectToAsset(aux, motion); }
        aux.ClearCurves();
        var paths = new System.Collections.Generic.List<string>();
        float[] at = { 0f, .28f, .62f, .90f, 1f };
        // The slide's hips are upright as in the bind pose, so the helpers keep their bind values too.
        var actor = Object.Instantiate(prefab);
        void Constant(string path, string property, float value)
        {
            aux.SetCurve(path, typeof(Transform), property, AnimationCurve.Constant(0f, SlideLength, value));
        }
        foreach (var side in Helpers)
        foreach (var part in new[] { "Upper", "Lower" })
        {
            var bone = FindDeep(actor.transform, "Skirt_" + side + "_" + part);
            var path = AnimationUtility.CalculateTransformPath(bone, actor.transform);
            paths.Add(path);
            var q = bone.localRotation;
            Constant(path, "m_LocalRotation.x", q.x); Constant(path, "m_LocalRotation.y", q.y); Constant(path, "m_LocalRotation.z", q.z); Constant(path, "m_LocalRotation.w", q.w);
            for (int a = 0; a < 3; a++)
            {
                Constant(path, "m_LocalPosition." + "xyz"[a], bone.localPosition[a]);
                float rest = bone.localScale[a];
                if (part == "Lower") { Constant(path, "m_LocalScale." + "xyz"[a], rest); continue; }
                float low = rest * (a == LongAxis(bone) ? SkirtSquash : 1.08f);
                var keys = new Keyframe[at.Length];
                for (int i = 0; i < at.Length; i++) keys[i] = new Keyframe(at[i] * SlideLength, i == 1 || i == 2 ? low : rest);
                aux.SetCurve(path, typeof(Transform), "m_LocalScale." + "xyz"[a], new AnimationCurve(keys));
            }
        }
        Object.DestroyImmediate(actor);
        aux.EnsureQuaternionContinuity();
        motion.auxiliaryClip = aux;
        motion.loop = false;
        motion.animatorState = "Base Layer.Slide";
        motion.requiredTransformPaths = paths.ToArray();
        EditorUtility.SetDirty(motion);
        log.AppendLine("Skirt squash axis: " + LongAxis(FindDeep(prefab.transform, "Skirt_Front_Upper")));
    }

    // Which local axis of the upper helper runs down the skirt, towards its lower bone.
    static int LongAxis(Transform upper)
    {
        var d = upper.GetChild(0).localPosition;
        d = new Vector3(Mathf.Abs(d.x), Mathf.Abs(d.y), Mathf.Abs(d.z));
        return d.x > d.y && d.x > d.z ? 0 : d.y > d.z ? 1 : 2;
    }

    public static Transform FindDeep(Transform t, string name)
    {
        foreach (var c in t.GetComponentsInChildren<Transform>(true)) if (c.name == name) return c;
        return null;
    }

    static void Assign(AnimationClip slide, StringBuilder log)
    {
        var over = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(OverridePath);
        if (!over) { over = new AnimatorOverrideController(AssetDatabase.LoadAssetAtPath<AnimatorController>(Controller)); AssetDatabase.CreateAsset(over, OverridePath); }
        over["Run"] = SubClip("Jog");
        over["Mixamo_Running_Jump"] = SubClip("Jump");
        over["School_Boy_Slide"] = slide;
        EditorUtility.SetDirty(over);

        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        var player = root.GetComponent<RoyalSkirtPlayer>();
        player.motions = new[]
        {
            AssetDatabase.LoadAssetAtPath<RoyalSkirtMotion>(Dir + "RoyalJog_SkirtMotion.asset"),
            AssetDatabase.LoadAssetAtPath<RoyalSkirtMotion>(Dir + "RoyalJump_SkirtMotion.asset"),
            AssetDatabase.LoadAssetAtPath<RoyalSkirtMotion>(SlideMotionPath)
        };
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        PrefabUtility.UnloadPrefabContents(root);

        var skin = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(SkinPath));
        skin.FindProperty("animatorController").objectReferenceValue = over;
        skin.ApplyModifiedPropertiesWithoutUndo();
        log.AppendLine("Override controller assigned to the skin");
    }

    /// <summary>Samples each state the way Play does (body clip, then skirt clip), reports height range, renders a sheet.</summary>
    public static string Check(string png)
    {
        var log = new StringBuilder();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var over = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(OverridePath);
        var player = prefab.GetComponent<RoyalSkirtPlayer>();
        var scene = EditorSceneManager.NewPreviewScene();
        var actor = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        var rest = new System.Collections.Generic.Dictionary<Transform, Vector3>();
        foreach (var t in actor.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("Skirt_")) rest[t] = t.localScale;
        var lightGo = new GameObject("L"); var l = lightGo.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.5f; lightGo.transform.rotation = Quaternion.Euler(40, 20, 0);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lightGo, scene);
        var camGo = new GameObject("C"); var cam = camGo.AddComponent<Camera>(); cam.scene = scene; cam.backgroundColor = new Color(.55f, .6f, .65f); cam.fieldOfView = 30;
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
        var rt = new RenderTexture(1600, 800, 24); cam.targetTexture = rt;

        AnimationClip Motion(string state) { foreach (var m in player.motions) if (m && m.animatorState == "Base Layer." + state) return m.auxiliaryClip; return null; }
        void Pose(AnimationClip body, AnimationClip skirt, float phase)
        {
            foreach (var kv in rest) kv.Key.localScale = kv.Value;
            body.SampleAnimation(actor, body.length * phase);
            if (skirt) skirt.SampleAnimation(actor, skirt.length * phase);
        }
        void Range(string label, AnimationClip body, AnimationClip skirt)
        {
            float min = 9, max = -9;
            for (int f = 0; f <= 24; f++)
            {
                Pose(body, skirt, f / 24f);
                foreach (var r in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var m = new UnityEngine.Mesh(); r.BakeMesh(m, true);
                    foreach (var v in m.vertices) { float y = r.transform.TransformPoint(v).y; min = Mathf.Min(min, y); max = Mathf.Max(max, y); }
                    Object.DestroyImmediate(m);
                }
            }
            log.AppendLine(label + " " + body.name + " lowest=" + min.ToString("F3") + " highest=" + max.ToString("F3"));
        }
        var clips = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>>();
        over.GetOverrides(clips);
        AnimationClip Get(string baseName) { foreach (var c in clips) if (c.Key.name == baseName) return c.Value ? c.Value : c.Key; return null; }
        var run = Get("Run"); var jump = Get("Mixamo_Running_Jump"); var slide = Get("School_Boy_Slide");
        Range("Run", run, Motion("Run"));
        Range("Jump", jump, Motion("Jump"));
        Range("Slide", slide, Motion("Slide"));
        foreach (var c in clips) if (c.Value == null && c.Key.name != "Run") Range("Shared", c.Key, null);

        Pose(slide, Motion("Slide"), .45f);
        var bones = actor.GetComponent<RiderSkinBinding>();
        log.AppendLine("Slide low: headY=" + bones.head.position.y.ToString("F3") + " hipsY=" + bones.hips.position.y.ToString("F3") + " hipsUp=" + bones.hips.up.ToString("F2") + " rootPos=" + actor.transform.position.ToString("F2"));
        Pose(run, Motion("Run"), .3f);
        log.AppendLine("Run: headY=" + bones.head.position.y.ToString("F3") + " hipsPos=" + bones.hips.position.ToString("F2") + " rootPos=" + actor.transform.position.ToString("F2"));
        var shots = new[] { (run, Motion("Run"), .3f, false), (jump, Motion("Jump"), .5f, false), (slide, Motion("Slide"), .45f, false), (slide, Motion("Slide"), .45f, true) };
        for (int i = 0; i < shots.Length; i++)
        {
            Pose(shots[i].Item1, shots[i].Item2, shots[i].Item3);
            camGo.transform.position = shots[i].Item4 ? new Vector3(3.8f, 1f, 0) : new Vector3(0, 1.5f, -3.8f);
            camGo.transform.LookAt(new Vector3(0, .75f, 0));
            cam.rect = new Rect(i / 4f, 0, .25f, 1);
            cam.clearFlags = i == 0 ? CameraClearFlags.SolidColor : CameraClearFlags.Nothing;
            cam.Render();
        }
        var tex = new Texture2D(1600, 800, TextureFormat.RGB24, false);
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1600, 800), 0, 0); tex.Apply(); RenderTexture.active = null;
        File.WriteAllBytes(png, tex.EncodeToPNG());
        cam.targetTexture = null; rt.Release();
        EditorSceneManager.ClosePreviewScene(scene);
        return log.ToString();
    }
}
