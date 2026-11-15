#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 15 Nov 2026, gameplay pack 1. Builds Prefabs/JumpPad/Obs_JumpPad.prefab: a flat green pad with white chevrons, a trigger box and six
/// "AirCoin" children (a copy of the game's coin prefab). Menu: Tools > Malolos Rush > Gameplay Pack 1 > Build Jump Pad Prefab.
/// Re-running rebuilds the prefab in place (same GUID), so the RoadSpawner reference survives.
/// </summary>
public static class JumpPadBuilder
{
    const string Dir = "Assets/MalolosRush/Prefabs/JumpPad";
    const string PrefabPath = Dir + "/Obs_JumpPad.prefab";
    const string CoinPrefabPath = "Assets/MalolosRush/Prefabs/Obstacles/Static/Coin_New.prefab";

    [MenuItem("Tools/Malolos Rush/Gameplay Pack 1/Build Jump Pad Prefab")]
    public static GameObject Build()
    {
        Directory.CreateDirectory(Dir);
        var green = Mat("JumpPad_Green", new Color(.25f, .78f, .35f));
        var dark = Mat("JumpPad_Dark", new Color(.12f, .42f, .2f));
        var white = Mat("JumpPad_White", new Color(.97f, .97f, .9f));
        var yellow = Mat("JumpPad_Yellow", new Color(1f, .85f, .2f));

        var root = new GameObject("Obs_JumpPad");
        // slab 2.2 m wide (one lane is ~2.4 m), 3 m long, 0.18 m high; a lower dark base shows the thickness
        Part(root.transform, "Base", new Vector3(0f, .05f, 0f), new Vector3(2.3f, .1f, 3.1f), dark);
        Part(root.transform, "Slab", new Vector3(0f, .15f, 0f), new Vector3(2.1f, .1f, 2.9f), green);
        Part(root.transform, "RimL", new Vector3(-1.08f, .22f, 0f), new Vector3(.12f, .06f, 2.9f), yellow);
        Part(root.transform, "RimR", new Vector3(1.08f, .22f, 0f), new Vector3(.12f, .06f, 2.9f), yellow);
        // three chevrons (>) pointing along the road (+Z): two thin bars each, angled
        for (int i = 0; i < 3; i++)
        {
            float z = -.7f + i * .75f;
            var l = Part(root.transform, "ChevL" + i, new Vector3(-.38f, .22f, z), new Vector3(.18f, .05f, 1.0f), white);
            l.localRotation = Quaternion.Euler(0f, 35f, 0f);
            var r = Part(root.transform, "ChevR" + i, new Vector3(.38f, .22f, z), new Vector3(.18f, .05f, 1.0f), white);
            r.localRotation = Quaternion.Euler(0f, -35f, 0f);
        }

        var box = root.AddComponent<BoxCollider>();
        box.isTrigger = true; box.center = new Vector3(0f, .5f, .3f); box.size = new Vector3(2.0f, 1.2f, 2.2f);
        root.AddComponent<JumpPad>();

        var coin = AssetDatabase.LoadAssetAtPath<GameObject>(CoinPrefabPath);
        for (int i = 0; i < JumpPad.CoinCount; i++)
        {
            GameObject c = coin != null ? (GameObject)PrefabUtility.InstantiatePrefab(coin) : GameObject.CreatePrimitive(PrimitiveType.Sphere);
            c.name = "AirCoin" + i;
            c.transform.SetParent(root.transform, false);
            c.transform.localPosition = new Vector3(0f, 2f + i * .2f, 3f + i * 3f);   // real places are set at runtime (JumpPad.ArrangeAirCoins)
        }

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("[JumpPad] Built " + PrefabPath + (coin == null ? " (coin prefab missing: used spheres)" : ""));
        return prefab;
    }

    static Transform Part(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());   // only the root trigger collides
        go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localScale = scale;
        var r = go.GetComponent<Renderer>(); r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        return go.transform;
    }

    static Material Mat(string name, Color c)
    {
        string path = Dir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        m = new Material(shader);
        m.SetColor("_BaseColor", c); m.color = c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", .2f);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }
}
#endif
