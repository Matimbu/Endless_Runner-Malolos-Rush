using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 10 Nov 2026 (DON: "the random spawned buildings' LOD, LOD1, LOD2 MUST BE THE SAME, it's changing when getting closer, that's bad").
/// The town buildings (shop rows, Old Malolos houses, market shops, Paseo blocks, backdrop blocks, roadside homes) swapped to a
/// much simpler mesh at 55% of screen height (the roadside homes at 18%), so they visibly changed shape as the runner got close.
/// When GamePlay loads, every LOD level of those buildings now shows the LOD0 model; the old LOD1/LOD2 renderers are switched off.
/// The LODGroup still culls the building when it gets tiny, at the same distance as before. Scene, prefabs and FBX files are untouched.
/// Set Enabled = false (or delete this file) to go back to the old LODs.
/// Cost: about 1.8x the triangles of the old LOD1 for buildings in the middle distance (measured 10 Nov: 404 groups, LOD0 1.11M vs
/// LOD1 0.62M triangles for the whole map; only the part in view is drawn).
/// </summary>
public static class UniformBuildingLods
{
    public static bool Enabled = false;   // 10 Nov: DON said revert; did not fix what he sees
    static readonly string[] BuildingNames = { "Regular_", "House", "Shop", "BahayNaBato", "Backdrop_Block", "Paseo_Calm", "Building", "Apartment", "Store" };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        for (int i = 0; i < SceneManager.sceneCount; i++) OnLoaded(SceneManager.GetSceneAt(i), LoadSceneMode.Additive);
    }

    static void OnLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!Enabled || !scene.isLoaded || scene.name != "GamePlay") return;
        int changed = 0, hidden = 0;
        var keep = new HashSet<Renderer>();
        foreach (var root in scene.GetRootGameObjects())
            foreach (var lg in root.GetComponentsInChildren<LODGroup>(true))
            {
                if (!IsBuilding(lg.transform)) continue;
                var lods = lg.GetLODs();
                if (lods.Length < 2 || lods[0].renderers == null || lods[0].renderers.Length == 0) continue;
                var lod0 = lods[0].renderers;
                keep.Clear();
                foreach (var r in lod0) if (r != null) keep.Add(r);
                bool differs = false;
                for (int i = 1; i < lods.Length; i++)
                {
                    foreach (var r in lods[i].renderers)
                        if (r != null && !keep.Contains(r)) { r.enabled = false; hidden++; differs = true; }
                    lods[i].renderers = lod0;
                }
                if (!differs) continue;
                lg.SetLODs(lods);
                changed++;
            }
        if (changed > 0) Debug.Log($"UniformBuildingLods: {changed} buildings now keep their LOD0 model at every distance ({hidden} simpler LOD renderers off).");
    }

    /// <summary>The LODGroup's object or one of its two parents is named like a building kit piece.</summary>
    static bool IsBuilding(Transform t)
    {
        for (int d = 0; d < 3 && t != null; d++, t = t.parent)
            foreach (var key in BuildingNames)
                if (t.name.Contains(key)) return true;
        return false;
    }
}
