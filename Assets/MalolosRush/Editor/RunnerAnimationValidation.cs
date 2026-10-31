using System;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MalolosRush.Riding.SkinSwap;

// Runs in an isolated preview scene: no Play-mode changes, scene saves, purchases or PlayerPrefs.
public static class RunnerAnimationValidation
{
    const string Original = "Assets/MalolosRush/Art/Characters/Skins/Outfits/Male/School_Boy.controller";
    const string Gameplay = "Assets/MalolosRush/Resources/GameplayRunner.controller";
    static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    [MenuItem("Tools/Malolos Rush/Validation/Gameplay Runner Animation")]
    public static void Run() => Debug.Log(Validate());

    static void Check(bool success, string message)
    { if (!success) throw new InvalidOperationException(message); }
    static void Invoke(PlayerController p, string method) => typeof(PlayerController).GetMethod(method, Private).Invoke(p, null);
    static void Set(PlayerController p, string field, float value) => typeof(PlayerController).GetField(field, Private).SetValue(p, value);

    public static string Validate()
    {
        Check(!Application.isPlaying, "Run this isolated check in Edit mode.");
        var output = new StringBuilder();
        var source = AssetDatabase.LoadAssetAtPath<AnimatorController>(Original);
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Gameplay);
        Check(source != null && controller != null && source != controller, "Separate gameplay controller missing.");
        foreach (var state in controller.layers[0].stateMachine.states)
        {
            var original = Array.Find(source.layers[0].stateMachine.states, s => s.state.name == state.state.name).state;
            Check(original != null && original.motion == state.state.motion && original.speed == state.state.speed,
                "Shared clip or action timing changed: " + state.state.name);
            if (state.state.name == "Run") Check(state.state.iKOnFeet && state.state.speedParameterActive &&
                state.state.speedParameter == "RunCadence", "Run must use foot IK and its own cadence.");
        }
        output.AppendLine("PASS: separate controller; original clips and Jump/Slide/Caught speeds retained.");
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("RunnerValidation");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<CharacterController>();
            var player = root.AddComponent<PlayerController>();
            player.enabled = false;
            Invoke(player, "Awake"); Invoke(player, "Start");
            Check(Mathf.Abs(player.CurrentForwardSpeed - 19.44f) < .001f, "Start pace is not +8%.");
            Set(player, "totalDistanceTraveled", 5000f); Invoke(player, "HandleSpeedIncrease");
            Check(Mathf.Abs(player.CurrentForwardSpeed - 41.04f) < .001f, "Top pace is not +8%.");
            Set(player, "totalDistanceTraveled", 0f); Invoke(player, "HandleSpeedIncrease");
            output.AppendLine("PASS: forward speed 19.44 -> 41.04, same 5000 m ramp.");
            var helper = root.AddComponent<GameplayRunnerAnimation>();
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:SkinDefinition", new[] { "Assets/MalolosRush/Data/Skins" }))
            {
                var definition = AssetDatabase.LoadAssetAtPath<SkinDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (definition.visualPrefab == null) continue;
                var model = (GameObject)PrefabUtility.InstantiatePrefab(definition.visualPrefab, scene);
                model.transform.SetParent(root.transform, false);
                var binding = model.GetComponent<RiderSkinBinding>();
                var animator = binding.animator;
                animator.enabled = true;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.applyRootMotion = false;
                animator.runtimeAnimatorController = controller;
                float fittedHumanScale = GameplayRunnerAnimation.FitVisual(binding, definition);
                helper.Configure(binding, fittedHumanScale);
                Vector3 scale = model.transform.localScale;
                Vector3 position = model.transform.localPosition;
                Quaternion rotation = model.transform.localRotation;
                binding.RestoreBind();
                float height = MeshHeight(model);
                Check(Mathf.Abs(height - 1.4608f) < .002f, definition.skinId + " height mismatch: " + height);
                animator.Rebind(); animator.Play("Run", 0, 0); animator.Update(0);
                helper.Configure(binding, fittedHumanScale);
                Check(Vector3.Distance(model.transform.localScale, scale) < .0001f, "Repeated configuration rescaled the model.");
                float cadence = animator.GetFloat("RunCadence");
                player.SetSpeedMultiplier(1.2f); helper.Configure(binding, fittedHumanScale);
                Check(animator.GetFloat("RunCadence") > cadence, "Boost did not update cadence.");
                player.SetSpeedMultiplier(1f); helper.Configure(binding, fittedHumanScale);
                float floor = float.PositiveInfinity;
                Vector3 facing = Vector3.zero;
                for (int sample = 0; sample < 128; sample++)
                {
                    animator.Update(.5166667f / (128f * cadence));
                    floor = Mathf.Min(floor, binding.leftFoot.TransformPoint(binding.leftSole).y,
                        binding.rightFoot.TransformPoint(binding.rightSole).y);
                    facing += Vector3.Cross(binding.rightUpperArm.position - binding.leftUpperArm.position,
                        binding.head.position - binding.hips.position).normalized;
                }
                Check(floor >= -.002f, definition.skinId + " shoe penetrates floor: " + floor);
                Check(facing.normalized.z > .8f, definition.skinId + " runs sideways.");
                Check(Vector3.Distance(model.transform.localPosition, position) < .0001f, "Run root creeps.");
                if (definition.motorcycleFit != null)
                {
                    var ride = (GameObject)PrefabUtility.InstantiatePrefab(Resources.Load<GameObject>("KalesaCore/Kalesa_Ride_v01"), scene);
                    var rig = ride.GetComponent<BikeRiderRig>();
                    rig.returnMount = root.transform;
                    Check(rig.AttachSkin(binding, definition.motorcycleFit), "Ride attach failed: " + rig.LastError);
                    rig.ApplyPoseNow(); rig.ExitRide();
                    Check(Vector3.Distance(model.transform.localPosition, position) < .0001f &&
                        Vector3.Distance(model.transform.localScale, scale) < .0001f &&
                        Quaternion.Angle(model.transform.localRotation, rotation) < .01f, "Ride failed to restore the fitted runner.");
                    UnityEngine.Object.DestroyImmediate(ride);
                }
                output.AppendLine("PASS: " + definition.skinId + " height=" + height.ToString("F4") +
                    "m minSole=" + floor.ToString("F4") + "m cadence=" + cadence.ToString("F3") + " facing/boost/ride-restore OK.");
                count++;
                UnityEngine.Object.DestroyImmediate(model);
            }
            Check(count == 9, "Expected nine prepared skins; got " + count);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
        output.AppendLine("PASS: nine skins checked; preview scene removed; no saves or authored scene changes.");
        return output.ToString();
    }

    static float MeshHeight(GameObject model)
    {
        float min = float.PositiveInfinity, max = float.NegativeInfinity;
        foreach (var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var mesh = renderer.sharedMesh;
            var vertices = mesh.vertices; var weights = mesh.boneWeights; var poses = mesh.bindposes;
            var matrices = new Matrix4x4[renderer.bones.Length];
            for (int i = 0; i < matrices.Length; i++) matrices[i] = renderer.bones[i].localToWorldMatrix * poses[i];
            for (int i = 0; i < vertices.Length; i++)
            {
                var w = weights[i]; var v = vertices[i];
                float y = (matrices[w.boneIndex0].MultiplyPoint3x4(v) * w.weight0 +
                    matrices[w.boneIndex1].MultiplyPoint3x4(v) * w.weight1 +
                    matrices[w.boneIndex2].MultiplyPoint3x4(v) * w.weight2 +
                    matrices[w.boneIndex3].MultiplyPoint3x4(v) * w.weight3).y;
                min = Mathf.Min(min, y); max = Mathf.Max(max, y);
            }
        }
        return max - min;
    }
}
