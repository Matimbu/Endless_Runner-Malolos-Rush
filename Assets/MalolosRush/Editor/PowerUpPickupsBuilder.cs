using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>29 Nov 2026 (Claude Code, DON: "polish ... power-up pickups"): turns the Blender pickups (Art/PowerUps/PowerUpPickups_v02/Models,
/// source build_pickups.py in Blender Projects/.../EventProps_v01_claude_version) into the themed pickup prefabs that PowerUpPickup already
/// loads from Resources "PowerUpThemes_v01/{(int)type}": 5 Jump Boots, 6 Double Pera, 7 Siesta Time, 9 Hint Candle (8 Motorbike is DON's own
/// model and is not touched). With a prefab there, the old code-block placeholder is no longer built. Each prefab spins (PickupSpin).
/// Re-running replaces the prefabs and keeps their GUIDs.</summary>
static class PowerUpPickupsBuilder
{
    const string Root = "Assets/MalolosRush/Art/PowerUps/PowerUpPickups_v02";
    const string Out = "Assets/MalolosRush/Art/PowerUps/MalolosThemes_v01/Resources/PowerUpThemes_v01/";
    static readonly (string model, PowerUpType type)[] Items =
        { ("PU_JumpBoots", PowerUpType.JumpBoots), ("PU_DoublePera", PowerUpType.DoublePera), ("PU_SiestaTime", PowerUpType.SiestaTime), ("PU_HintCandle", PowerUpType.HintCandle) };

    [MenuItem("Tools/Malolos Rush/Power-Up Pickups: Build")]
    public static void Build()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var mats = new Dictionary<string, Material>();
        foreach (var (name, type) in Items)
        {
            string fbx = Root + "/Models/" + name + ".fbx";
            var imp = AssetImporter.GetAtPath(fbx) as ModelImporter;
            if (imp == null) { Debug.LogError("[Pickups] missing " + fbx); continue; }
            if (imp.importAnimation || imp.importCameras || imp.importLights || imp.addCollider)
            { imp.importAnimation = false; imp.importCameras = false; imp.importLights = false; imp.addCollider = false; imp.SaveAndReimport(); }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var go = new GameObject(((int)type).ToString());
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model); inst.transform.SetParent(go.transform, false);
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                var shared = r.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                {
                    var src = shared[i]; if (src == null) continue;
                    if (!mats.TryGetValue(src.name, out var m))
                    {
                        string path = Root + "/Materials/" + src.name + ".mat";
                        m = AssetDatabase.LoadAssetAtPath<Material>(path);
                        Color c = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : Color.white;
                        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
                        m.shader = shader; m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, 1f));
                        m.SetFloat("_Smoothness", src.name.Contains("Gold") || src.name.Contains("Brass") ? .45f : .25f); m.SetFloat("_Metallic", 0f);
                        if (src.name.StartsWith("PU_Flame"))
                        {   // the candle flame glows a little (restrained, ART_DIRECTION: no bloom reliance)
                            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(c.r, c.g, c.b) * .9f);
                            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                        }
                        m.enableInstancing = true; EditorUtility.SetDirty(m);
                        mats[src.name] = m;
                    }
                    shared[i] = m;
                }
                r.sharedMaterials = shared;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            }
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            go.AddComponent<PickupSpin>();
            var b = new Bounds(); bool first = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
            Debug.Log("[Pickups] " + type + " -> " + Out + (int)type + ".prefab, bounds centre " + b.center.ToString("F2") + " size " + b.size.ToString("F2"));
            PrefabUtility.SaveAsPrefabAsset(go, Out + (int)type + ".prefab");
            Object.DestroyImmediate(go);
        }
        AssetDatabase.SaveAssets();
    }
}
