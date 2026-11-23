// 23 Nov 2026: makes Resources/SkyRun/SkyRunSet.asset for FlyoverSkyRun (Scripts/FlyoverSkyRun.cs): the road jump pad, the three parked
// vehicles and the coin. No scene change. Re-running keeps the asset GUID.
using UnityEditor;
using UnityEngine;

public static class SkyRunBuilder
{
    const string Folder = "Assets/MalolosRush/Resources/SkyRun", Path = Folder + "/SkyRunSet.asset", Veh = "Assets/MalolosRush/Art/Vehicles/GamePrefabs/";

    [MenuItem("Malolos Rush/Build Flyover Sky Run Set")]
    public static string Build()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/MalolosRush/Resources", "SkyRun");
        var set = AssetDatabase.LoadAssetAtPath<SkyRunSet>(Path);
        bool fresh = set == null;
        if (fresh) set = ScriptableObject.CreateInstance<SkyRunSet>();
        var spawner = Object.FindFirstObjectByType<RoadSpawner>();
        if (spawner != null) set.pad = new SerializedObject(spawner).FindProperty("jumpPadPrefab").objectReferenceValue as GameObject;
        set.leftVehicle = AssetDatabase.LoadAssetAtPath<GameObject>(Veh + "04_PiTUPI_G_Bus_Game.prefab");
        set.centreVehicle = AssetDatabase.LoadAssetAtPath<GameObject>(Veh + "06_Container_Hauler_Game.prefab");
        set.rightVehicle = AssetDatabase.LoadAssetAtPath<GameObject>(Veh + "08_Biliwak_Transit_Game.prefab");
        set.ejeepA = AssetDatabase.LoadAssetAtPath<GameObject>(Veh + "01_Saraya_EJeep_Game.prefab");
        set.ejeepB = AssetDatabase.LoadAssetAtPath<GameObject>(Veh + "03_Kismi_EJeep_Game.prefab");
        set.commuter = AssetDatabase.LoadAssetAtPath<GameObject>(Veh + "11_Green_Commuter_Game.prefab");
        set.dyamante = AssetDatabase.LoadAssetAtPath<GameObject>(Veh + "10_Malolos_Dyamante_Game.prefab");
        // the coin: the prefab behind the hand-placed flyover coins
        foreach (var c in Object.FindObjectsByType<CoinCollectible>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var src = PrefabUtility.GetCorrespondingObjectFromSource(c.gameObject);
            if (src != null) { set.coin = src; break; }
        }
        if (fresh) AssetDatabase.CreateAsset(set, Path); else EditorUtility.SetDirty(set);
        AssetDatabase.SaveAssets();
        return "pad=" + set.pad + " L=" + set.leftVehicle + " C=" + set.centreVehicle + " R=" + set.rightVehicle + " coin=" + set.coin;
    }
}
