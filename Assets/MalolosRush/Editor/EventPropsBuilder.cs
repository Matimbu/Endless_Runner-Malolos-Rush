using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>29 Nov 2026 (Claude Code): turns the Blender event props kit (Art/EventProps_v01/Models, source in
/// Blender Projects/.../Town_Assets/EventProps_v01_claude_version) into prefabs under Art/EventProps_v01/Resources/EventProps,
/// loaded by RunMechanics (gantry, parade floats) and ThemedEvents (Singkaban arch and ribbon). Re-running replaces the prefabs
/// and keeps their GUIDs. Materials: one URP Lit per Blender material (colour taken from the FBX), matte.</summary>
static class EventPropsBuilder
{
    const string Root = "Assets/MalolosRush/Art/EventProps_v01";
    static readonly string[] Models = { "EP_TrafficGantry", "EP_ParadeFloat_Pink", "EP_ParadeFloat_Yellow", "EP_ParadeFloat_Blue", "EP_SingkabanArch", "EP_SingkabanRibbon", "EP_Ensaymada", "EP_Inipit", "EP_DrumPad", "EP_KidCrouch", "EP_Lata", "EP_Tsinelas", "EP_BakaKid0", "EP_BakaKid1", "EP_BakaKid2", "EP_BakaKid3" };

    [MenuItem("Tools/Malolos Rush/Event Props: Build")]
    public static void Build()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var mats = new Dictionary<string, Material>();
        foreach (var name in Models)
        {
            string fbx = Root + "/Models/" + name + ".fbx";
            var imp = AssetImporter.GetAtPath(fbx) as ModelImporter;
            if (imp == null) { Debug.LogError("[EventProps] missing " + fbx); continue; }
            if (imp.importAnimation || imp.importCameras || imp.importLights || imp.addCollider)
            { imp.importAnimation = false; imp.importCameras = false; imp.importLights = false; imp.addCollider = false; imp.SaveAndReimport(); }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var go = new GameObject(name);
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
                        Color c = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src.HasProperty("_Color") ? src.GetColor("_Color") : Color.white;
                        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
                        m.shader = shader; m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, 1f));
                        // 29 Nov: textured models (DON's Meshy Luksong Baka kids) keep their colour map
                        if (src.mainTexture != null) { m.SetTexture("_BaseMap", src.mainTexture); m.SetColor("_BaseColor", Color.white); } m.SetFloat("_Smoothness", src.name == "EP_Steel" || src.name == "EP_Gold" ? .4f : .2f);
                        m.SetFloat("_Metallic", 0f); m.enableInstancing = true; EditorUtility.SetDirty(m);
                        mats[src.name] = m;
                    }
                    shared[i] = m;
                }
                r.sharedMaterials = shared;
                r.shadowCastingMode = name.StartsWith("EP_ParadeFloat") ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = true;
            }
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            var b = new Bounds(); bool first = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
            Debug.Log("[EventProps] " + name + " bounds centre " + b.center.ToString("F2") + " size " + b.size.ToString("F2"));
            PrefabUtility.SaveAsPrefabAsset(go, Root + "/Resources/EventProps/" + name + ".prefab");
            Object.DestroyImmediate(go);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[EventProps] built " + Models.Length + " prefabs, " + mats.Count + " materials");
    }
}
