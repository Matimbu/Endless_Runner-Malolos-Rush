#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// 15 Nov 2026: builds the Motorcycle power-up's pickup model from DON's motorcycle (Art/PowerUps/MotorcycleSkins: body + two wheels, M_Motorcycle material)
/// into Resources/PowerUpThemes_v01/8.prefab. PowerUpPickup loads "PowerUpThemes_v01/<enum value>" automatically (Motorbike = 8), so no scene edit is needed.
/// Menu: Tools > Malolos Rush > Gameplay Pack 1 > Build Motorcycle Pickup Model. Safe to re-run (same GUID).
/// </summary>
public static class MotorbikePickupBuilder
{
    const string Models = "Assets/MalolosRush/Art/PowerUps/MotorcycleSkins/Models/";
    const string Mat = "Assets/MalolosRush/Art/PowerUps/MotorcycleSkins/Materials/M_Motorcycle.mat";
    const string Dest = "Assets/MalolosRush/Art/PowerUps/MalolosThemes_v01/Resources/PowerUpThemes_v01/8.prefab";

    /// <summary>Right-exhaust version (15 Nov): the three meshes made by MotorcycleRightExhaustBuilder.</summary>
    public static GameObject Build(Mesh bodyMesh, Mesh frontMesh, Mesh rearMesh)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Mat);
        var root = new GameObject("8");
        var spin = new GameObject("Spin"); spin.transform.SetParent(root.transform, false); spin.AddComponent<PickupSpin>();
        Part(spin.transform, "Body", bodyMesh, Vector3.zero, mat);
        Part(spin.transform, "FrontWheel", frontMesh, new Vector3(0f, .2972f, .7028f), mat);
        Part(spin.transform, "RearWheel", rearMesh, new Vector3(0f, .2972f, -.6947f), mat);
        spin.transform.localScale = Vector3.one * .42f;
        spin.transform.localPosition = new Vector3(0f, -.25f, 0f);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Dest);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("[Motorbike] Built " + Dest + " from the right-exhaust meshes");
        return prefab;
    }

    static void Part(Transform parent, string name, Mesh mesh, Vector3 pos, Material mat)
    {
        var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = pos;
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = g.AddComponent<MeshRenderer>(); if (mat != null) r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    [MenuItem("Tools/Malolos Rush/Gameplay Pack 1/Build Motorcycle Pickup Model")]
    public static GameObject Build()
    {
        var body = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "Motorcycle_Body.fbx");
        var front = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "Motorcycle_FrontWheel.fbx");
        var rear = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "Motorcycle_RearWheel.fbx");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Mat);
        if (body == null || front == null || rear == null) { Debug.LogError("[Motorbike] The motorcycle FBX files were not found."); return null; }

        var root = new GameObject("8");
        var spin = new GameObject("Spin"); spin.transform.SetParent(root.transform, false); spin.AddComponent<PickupSpin>();
        Add(spin.transform, body, Vector3.zero, mat);
        Add(spin.transform, front, new Vector3(0f, .2972f, .7028f), mat);    // wheel anchors from ride_info.json
        Add(spin.transform, rear, new Vector3(0f, .2972f, -.6947f), mat);
        spin.transform.localScale = Vector3.one * .42f;                      // the bike is 2 m long; the pickup shows it about 0.85 m (then the pickup's own 2.2x)
        spin.transform.localPosition = new Vector3(0f, -.25f, 0f);

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Dest);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("[Motorbike] Built " + Dest + (mat == null ? " (material missing: FBX materials used)" : ""));
        return prefab;
    }

    static void Add(Transform parent, GameObject model, Vector3 pos, Material mat)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
        go.transform.SetParent(parent, false); go.transform.localPosition = pos;
        if (mat != null) foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
        foreach (var r in go.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
    }
}
#endif
