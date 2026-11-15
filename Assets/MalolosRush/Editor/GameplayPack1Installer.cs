#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 15 Nov 2026, gameplay pack 1. One-click setup for the Tsinelas Boots and Double Pera pickups:
/// duplicates PowerUp_CoinMagnet.prefab twice, sets the PowerUpType, and adds both to every ZoneProfile's power-up list.
/// Safe to run again: existing prefabs and entries are kept, nothing is added twice. Nothing else in the scene or saves is touched.
/// Menu: Tools > Malolos Rush > Gameplay Pack 1 > Install Boots + Double Pera.
/// </summary>
public static class GameplayPack1Installer
{
    const string SourcePrefab = "Assets/MalolosRush/Prefabs/PowerUps/PowerUp_CoinMagnet.prefab";
    const string Folder = "Assets/MalolosRush/Prefabs/PowerUps/";

    [MenuItem("Tools/Malolos Rush/Gameplay Pack 1/Install Boots + Double Pera")]
    public static void Install()
    {
        var boots = MakePrefab("PowerUp_JumpBoots", PowerUpType.JumpBoots);
        var pera = MakePrefab("PowerUp_DoublePera", PowerUpType.DoublePera);
        if (boots == null || pera == null) { Debug.LogError("[Pack1] Could not create the pickup prefabs (is PowerUp_CoinMagnet.prefab missing?)."); return; }

        int added = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:ZoneProfile"))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var profile = AssetDatabase.LoadAssetAtPath<ZoneProfile>(path);
            if (profile == null || profile.powerUpItems == null || profile.powerUpItems.Count == 0) continue;   // empty list = inherits RoadSpawner's, leave alone
            added += AddIfMissing(profile, boots);
            added += AddIfMissing(profile, pera);
            EditorUtility.SetDirty(profile);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[Pack1] Installed Boots + Double Pera. New zone entries: " + added);
    }

    /// <summary>Pack 2: Siesta Time pickup prefab (RoadSpawner's scene list is edited separately).</summary>
    [MenuItem("Tools/Malolos Rush/Gameplay Pack 1/Create Siesta Time Pickup Prefab")]
    public static void InstallSiesta()
    {
        var siesta = MakePrefab("PowerUp_SiestaTime", PowerUpType.SiestaTime);
        Debug.Log(siesta != null ? "[Pack2] Siesta Time prefab ready: " + AssetDatabase.GetAssetPath(siesta) + " guid=" + AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(siesta)) : "[Pack2] Could not create the Siesta Time prefab.");
        AssetDatabase.SaveAssets();
    }

    /// <summary>Pack 2: Motorcycle (double jump) pickup prefab. The scene list is edited separately.</summary>
    [MenuItem("Tools/Malolos Rush/Gameplay Pack 1/Create Motorcycle Pickup Prefab")]
    public static void InstallMotorbike()
    {
        var bike = MakePrefab("PowerUp_Motorbike", PowerUpType.Motorbike);
        Debug.Log(bike != null ? "[Pack2] Motorcycle prefab ready: " + AssetDatabase.GetAssetPath(bike) + " guid=" + AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(bike)) : "[Pack2] Could not create the Motorcycle prefab.");
        AssetDatabase.SaveAssets();
    }

    /// <summary>Pack 2: Hint Candle pickup prefab (lights up the right answer of the next Tanong Gate). The scene list is edited separately.</summary>
    [MenuItem("Tools/Malolos Rush/Gameplay Pack 1/Create Hint Candle Pickup Prefab")]
    public static void InstallHintCandle()
    {
        var c = MakePrefab("PowerUp_HintCandle", PowerUpType.HintCandle);
        Debug.Log(c != null ? "[Pack2] Hint Candle prefab ready: " + AssetDatabase.GetAssetPath(c) + " guid=" + AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(c)) : "[Pack2] Could not create the Hint Candle prefab.");
        AssetDatabase.SaveAssets();
    }

    static GameObject MakePrefab(string name, PowerUpType type)
    {
        string dest = Folder + name + ".prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(dest);
        if (existing != null) return existing;
        if (!File.Exists(SourcePrefab)) return null;
        if (!AssetDatabase.CopyAsset(SourcePrefab, dest)) return null;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(dest);
        var pickup = prefab.GetComponentInChildren<PowerUpPickup>(true);
        if (pickup == null) return null;
        var so = new SerializedObject(pickup);
        so.FindProperty("powerUpType").enumValueIndex = (int)type;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(prefab);
        return prefab;
    }

    static int AddIfMissing(ZoneProfile profile, GameObject prefab)
    {
        foreach (var it in profile.powerUpItems) if (it != null && it.prefab == prefab) return 0;
        // copy the first existing entry so lane / height / unlock settings match the other power-ups
        var template = profile.powerUpItems[0];
        profile.powerUpItems.Add(new RoadSpawner.SpawnableItem
        {
            prefab = prefab, category = RoadSpawner.SpawnCategory.PowerUp, allowedLane = template.allowedLane,
            weight = 1f, minDistanceToUnlock = template.minDistanceToUnlock, baseSpeed = template.baseSpeed, heightOffset = template.heightOffset
        });
        return 1;
    }
}
#endif
