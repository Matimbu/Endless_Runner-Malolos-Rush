using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class RunMotorcycleIntegrationChecks
{
    public static void Run()
    {
        const string root = MotorcycleGameSetup.Root;
        foreach (string path in new[]{"Assets/MalolosRush/Art/Characters/Skins/Outfits/Default/Male/Models/School_Boy_Rounded_Humanoid.fbx",root+"/Models/Guard_Recovered.fbx",MotorcycleGameSetup.RigRoot+"/Models/Motorcycle_Body.fbx",MotorcycleGameSetup.RigRoot+"/Models/Motorcycle_FrontWheel.fbx",MotorcycleGameSetup.RigRoot+"/Models/Motorcycle_RearWheel.fbx"})
        { var importer=(ModelImporter)AssetImporter.GetAtPath(path); importer.isReadable=true; importer.SaveAndReimport(); }
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "ValidationGround"; ground.transform.position = new Vector3(0,-.5f,200); ground.transform.localScale=new Vector3(1000,1,1000);
        int groundLayer = LayerMask.NameToLayer("Ground"); ground.layer = groundLayer >= 0 ? groundLayer : 0;
        var player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(root+"/Validation/Configured_Player_Test.prefab"));
        player.transform.position = new Vector3(0,.05f,0); player.transform.rotation=Quaternion.identity;
        var manager = new GameObject("PowerUpManager").AddComponent<PowerUpManager>();
        var serialized = new SerializedObject(manager);
        serialized.FindProperty("playerController").objectReferenceValue=player.GetComponent<PlayerController>();
        serialized.FindProperty("motorcycleRideController").objectReferenceValue=player.GetComponent<MotorcycleRideController>();
        serialized.FindProperty("motorcycleDuration").floatValue=3;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var runner = new GameObject("MotorcycleGameplayValidation").AddComponent<MotorcycleIntegrationChecks>();
        runner.player=player.GetComponent<PlayerController>(); runner.manager=manager;
        runner.pickupPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MalolosRush/Prefabs/PowerUps/PowerUp_Motorcycle.prefab");
        runner.guardTest=AssetDatabase.LoadAssetAtPath<SkinDefinition>(root+"/Validation/Guard_TestSkin.asset");
        runner.outputDirectory=MotorcycleGameSetup.Delivery;
        EditorSceneManager.SaveScene(player.scene, root+"/Validation/Motorcycle_Integration_Checks.unity");
        EditorApplication.EnterPlaymode();
    }
}
