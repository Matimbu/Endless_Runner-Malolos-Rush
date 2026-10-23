using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using MalolosRush.Riding.SkinSwap;

public static class MotorcycleGameSetup
{
    public const string Root = "Assets/MalolosRush/Art/PowerUps/MotorcycleGameplay";
    public const string RigRoot = "Assets/MalolosRush/Art/PowerUps/MotorcycleSkins";
    public const string Delivery = "C:/Users/DON/Blender Projects/ChatGPT/Motorcycle_GameIntegration_codex_version/Delivery";
    const string MaleRoot = "Assets/MalolosRush/Art/Characters/Skins/Outfits/Default/Male";
    const string ControllerPath = MaleRoot + "/School_Boy.controller";

    static void Require(bool ok, string message) { if (!ok) throw new Exception(message); }
    static void Reference(UnityEngine.Object component, string field, UnityEngine.Object value)
    {
        var serialized = new SerializedObject(component);
        serialized.FindProperty(field).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    static RideFitProfile Profile(string name)
    {
        string path = name == "Student_Riding" ? MaleRoot + "/Student_Riding.asset" : Root + "/Profiles/" + name + ".asset";
        var profile = AssetDatabase.LoadAssetAtPath<RideFitProfile>(path);
        if (profile == null)
        {
            profile = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<RideFitProfile>(RigRoot + "/Profiles/SchoolBoy_Default.asset"));
            AssetDatabase.CreateAsset(profile, path);
        }
        profile.maxTorsoLean = name.StartsWith("Guard") ? 44 : 36;
        EditorUtility.SetDirty(profile);
        return profile;
    }

    static GameObject PrepareCharacter(string modelName, string prefabName, Material material)
    {
        bool student = modelName == "School_Boy_Rounded_Humanoid";
        string path = (student ? MaleRoot : Root) + "/Models/" + modelName + ".fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = false;
        importer.importNormals = ModelImporterNormals.Import;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.isReadable = true; // validation snapshots; disabled in final runtime imports
        importer.SaveAndReimport();
        var avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
        Require(avatar != null && avatar.isValid && avatar.isHuman, modelName + " needs a valid Humanoid avatar");
        var visual = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        visual.name = prefabName;
        if (student) visual.transform.localScale = Vector3.one * 1.5f;
        foreach (var mesh in visual.GetComponentsInChildren<SkinnedMeshRenderer>()) mesh.sharedMaterial = material;
        var animator = visual.GetComponent<Animator>();
        if (animator == null) animator = visual.AddComponent<Animator>();
        animator.avatar = avatar;
        animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
        animator.applyRootMotion = false;
        var binding = visual.AddComponent<RiderSkinBinding>();
        binding.Bake();
        visual.transform.localRotation = Quaternion.FromToRotation(binding.modelForward, Vector3.forward);
        var prefab = PrefabUtility.SaveAsPrefabAsset(visual, (student ? MaleRoot + "/" : Root + "/Prefabs/") + prefabName + ".prefab");
        UnityEngine.Object.DestroyImmediate(visual);
        return prefab;
    }

    public static void WireScene()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/GamePlay.unity", OpenSceneMode.Single);
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
        var manager = UnityEngine.Object.FindFirstObjectByType<PowerUpManager>();
        Require(player != null && manager != null, "GamePlay needs its existing player and power-up manager");
        var position = player.transform.position;
        var scale = player.transform.localScale;
        var capsule = player.GetComponent<CharacterController>();
        float capsuleHeight = capsule.height, capsuleRadius = capsule.radius;
        var skins = player.GetComponent<PlayerSkinController>();
        if (skins == null)
        {
            var previous = player.GetComponentInChildren<Animator>();
            skins = player.gameObject.AddComponent<PlayerSkinController>();
            var mount = new GameObject("PlayerSkinVisual").transform;
            mount.SetParent(player.transform, false);
            skins.visualMount = mount;
            if (previous != null)
            {
                var archived = new GameObject("Previous_Player_Visuals").transform;
                archived.SetParent(player.transform, false);
                previous.transform.SetParent(archived, false);
                archived.gameObject.SetActive(false);
            }
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MaleRoot + "/Player_SchoolBoy_RideReady.prefab"), mount);
            skins.initialSkin = visual.GetComponent<RiderSkinBinding>();
        }
        skins.defaultSkin = AssetDatabase.LoadAssetAtPath<SkinDefinition>("Assets/MalolosRush/Data/Skins/Skin_Student.asset");
        skins.skinCatalog = AssetDatabase.LoadAssetAtPath<SkinCatalog>("Assets/MalolosRush/Data/Skins/SkinCatalog.asset");
        skins.availableSkins = Array.Empty<SkinDefinition>();
        skins.runningController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
        Reference(player, "animator", skins.initialSkin.animator);
        var ride = player.GetComponent<MotorcycleRideController>();
        if (ride == null) ride = player.gameObject.AddComponent<MotorcycleRideController>();
        ride.skins = skins;
        ride.player = player;
        if (ride.bikeRig == null)
        {
            var bike = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(RigRoot + "/Prefabs/Motorcycle_Empty_SkinSwap_Rig.prefab"), player.transform);
            bike.name = "Motorcycle_PowerUp_Ride";
            bike.transform.localPosition = Vector3.zero;
            bike.transform.localRotation = Quaternion.identity;
            ride.bikeRig = bike.GetComponent<BikeRiderRig>();
        }
        ride.bikeRig.returnMount = skins.visualMount;
        ride.bikeRig.gameObject.SetActive(false);
        Reference(manager, "motorcycleRideController", ride);
        EditorUtility.SetDirty(skins); EditorUtility.SetDirty(ride);
        Require(player.transform.position == position && player.transform.localScale == scale &&
            capsule.height == capsuleHeight && capsule.radius == capsuleRadius, "Player collision root changed");
        PrefabUtility.SaveAsPrefabAsset(player.gameObject, Root + "/Validation/Configured_Player_Test.prefab");
        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        EditorSceneManager.SaveScene(player.gameObject.scene);
        AssetDatabase.SaveAssets();
    }

    static void UpdatePickup()
    {
        const string path = "Assets/MalolosRush/Prefabs/PowerUps/PowerUp_Motorcycle.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            foreach (var r in root.GetComponents<MeshRenderer>()) UnityEngine.Object.DestroyImmediate(r);
            foreach (var f in root.GetComponents<MeshFilter>()) UnityEngine.Object.DestroyImmediate(f);
            var previous = root.transform.Find("MotorcyclePickupVisual");
            if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MalolosRush/Art/PowerUps/LocalizedPickups/Prefabs/PowerUp_Motorcycle_SingleMesh.prefab"), root.transform);
            visual.name = "MotorcyclePickupVisual";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one * 2;
            var hover = root.GetComponent<Malolos.PowerUps.Style03.Style03PickupHover>();
            if (hover == null) hover = root.AddComponent<Malolos.PowerUps.Style03.Style03PickupHover>();
            hover.visual = visual.transform;
            var trigger = root.GetComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 1.05f; // 0.525 world metres at the unchanged pickup root scale
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    public static void Build()
    {
        try
        {
            AssetDatabase.Refresh();
            Directory.CreateDirectory(Delivery);
            var studentProfile = Profile("Student_Riding");
            var guardProfile = Profile("Guard_Test_Riding");
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaleRoot + "/M_Default_M.mat");
            string guardMaterialPath = Root + "/Materials/M_Guard_Recovered.mat";
            var guardMaterial = AssetDatabase.LoadAssetAtPath<Material>(guardMaterialPath);
            if (guardMaterial == null)
            { guardMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(guardMaterial, guardMaterialPath); }
            guardMaterial.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/Guard_BaseColor.jpg"));
            guardMaterial.SetFloat("_Smoothness", .25f); EditorUtility.SetDirty(guardMaterial);
            var student = PrepareCharacter("School_Boy_Rounded_Humanoid", "Player_SchoolBoy_RideReady", material);
            var guard = PrepareCharacter("Guard_Recovered", "Guard_RideReady_Test", guardMaterial);
            var definition = AssetDatabase.LoadAssetAtPath<SkinDefinition>("Assets/MalolosRush/Data/Skins/Skin_Student.asset");
            definition.visualPrefab = student;
            definition.motorcycleFit = studentProfile;
            EditorUtility.SetDirty(definition);
            string testPath = Root + "/Validation/Guard_TestSkin.asset";
            var test = AssetDatabase.LoadAssetAtPath<SkinDefinition>(testPath);
            if (test == null) { test = ScriptableObject.CreateInstance<SkinDefinition>(); AssetDatabase.CreateAsset(test, testPath); }
            test.skinId = "_ValidationGuard"; test.displayName = "Guard (rig test only)"; test.ownedByDefault = true;
            test.visualPrefab = guard; test.motorcycleFit = guardProfile; EditorUtility.SetDirty(test);
            var report = new List<string>();
            foreach (var tuple in new[]{(student,studentProfile),(guard,guardProfile)})
            {
                var bike = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RigRoot + "/Prefabs/Motorcycle_Empty_SkinSwap_Rig.prefab"));
                var actor = UnityEngine.Object.Instantiate(tuple.Item1);
                var rig = bike.GetComponent<BikeRiderRig>();
                Require(rig.AttachSkin(actor.GetComponent<RiderSkinBinding>(), tuple.Item2), rig.LastError);
                Require(rig.MaxContactError < .02f, actor.name + " cannot reach contacts: " + rig.MaxContactError);
                report.Add(actor.name + ": valid Humanoid, contact error " + (rig.MaxContactError*1000).ToString("F3") + " mm, torso lean " + rig.ResolvedTorsoLean);
                rig.ExitRide(); UnityEngine.Object.DestroyImmediate(actor); UnityEngine.Object.DestroyImmediate(bike);
            }
            UpdatePickup();
            WireScene();
            File.WriteAllLines(Delivery + "/Setup_Validation.txt", report);
            Debug.Log("MOTORCYCLE_GAME_SETUP_READY");
            EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    public static void InstallScene()
    {
        try { WireScene(); Debug.Log("MOTORCYCLE_LIVE_SCENE_WIRED"); EditorApplication.Exit(0); }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
}
