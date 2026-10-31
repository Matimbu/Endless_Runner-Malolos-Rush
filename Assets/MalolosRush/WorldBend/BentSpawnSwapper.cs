#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// TEST ONLY (Editor). Spawned traffic, obstacles and coins come from prefabs that still use the plain Lit
/// shader, so they would not bend. This swaps their materials to the bent shader the first time the spawner
/// activates them, using runtime copies. Nothing on disk changes. The shipping version will swap the
/// prefabs' own materials (with a backup) instead of doing it at run time.
/// </summary>
public sealed class BentSpawnSwapper : MonoBehaviour
{
    static readonly Dictionary<Material, Material> Cache = new Dictionary<Material, Material>();
    readonly HashSet<int> done = new HashSet<int>();
    Shader bent;

    void OnEnable()
    {
        bent = Shader.Find("MalolosRush/BentLit");
        PooledObject.EditorVisualActivated += Swap;
    }

    void OnDisable()
    {
        PooledObject.EditorVisualActivated -= Swap;
        Cache.Clear();
    }

    void Swap(GameObject go)
    {
        if (go == null || bent == null || !done.Add(go.GetInstanceID())) return;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials; bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (m == null || m.shader == null || m.shader.name != "Universal Render Pipeline/Lit") continue;
                if (!Cache.TryGetValue(m, out var copy)) Cache[m] = copy = new Material(m) { shader = bent, name = m.name + " (bent)" };
                mats[i] = copy; changed = true;
            }
            if (changed) r.sharedMaterials = mats;
        }
    }
}
#endif
