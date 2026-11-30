using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>30 Nov 2026 (Claude Code, DON: "improve the environment art" - road + sidewalks, street life): builds the street life layout
/// (Resources/StreetLife/StreetLife_Layout.json, written by Tools > Malolos Rush > Street Life: Place Along Route) when GamePlay loads.
/// Planters, pot clusters, benches, parked bikes and scooters, bins, vendor carts, water drums on the sidewalks; manholes and kerb drains on
/// the asphalt outside the run lanes. Decoration only: no colliders. The scene file is not changed. Switch: PlayerPrefs "StreetLife_v01" (1 = on).</summary>
public static class StreetLife
{
    public const string PrefKey = "StreetLife_v01";
    static readonly string[] Kinds = { "SL_PlanterBox", "SL_PotCluster", "SL_Bench", "SL_Bicycle", "SL_Scooter", "SL_TrashBin", "SL_VendorCart", "SL_WaterDrum", "SL_Manhole", "SL_DrainGrate", "SL_Crosswalk", "SL_KerbPaint" };
    [System.Serializable] class Item { public int k; public float x, y, z, ry; }
    [System.Serializable] class Layout { public List<Item> items = new List<Item>(); }
    public static GameObject Holder { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnLoaded; SceneManager.sceneLoaded += OnLoaded;
        OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnLoaded(Scene s, LoadSceneMode mode)
    {
        if (s.name != "GamePlay" || PlayerPrefs.GetInt(PrefKey, 1) != 1 || Holder != null) return;
        var json = Resources.Load<TextAsset>("StreetLife/StreetLife_Layout");
        if (json == null) return;
        var layout = JsonUtility.FromJson<Layout>(json.text);
        var prefabs = new GameObject[Kinds.Length];
        for (int i = 0; i < Kinds.Length; i++) prefabs[i] = Resources.Load<GameObject>("StreetLife/" + Kinds[i]);
        Holder = new GameObject("StreetLife_v01");
        SceneManager.MoveGameObjectToScene(Holder, s);
        Holder.SetActive(false);
        foreach (var it in layout.items)
        {
            if (it.k < 0 || it.k >= prefabs.Length || prefabs[it.k] == null) continue;
            var go = Object.Instantiate(prefabs[it.k], new Vector3(it.x, it.y, it.z), Quaternion.Euler(0f, it.ry, 0f), Holder.transform);
            go.AddComponent<PooledObject>();   // the bend adapter swaps its materials when it shows (curves with the world)
        }
        Holder.SetActive(true);
    }
}
