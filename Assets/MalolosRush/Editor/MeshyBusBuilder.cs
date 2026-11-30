using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>30 Nov 2026 (Claude Code; DON: "new buses so the green and yellow ones are not redundant"): game prefabs for DON's two Meshy
/// buses (baked and made phone-light in Blender, Town_Assets/Buses_v01_claude_version). Each is a copy of 04_PiTUPI_G_Bus_Game - same
/// VehicleMover, collider and root - with the visual swapped: the new model is turned to lie along the old bus's long axis, scaled to the
/// old bus's length and set on the ground. URP Lit materials (the body uses the baked albedo; livery parts keep their FBX colours).</summary>
static class MeshyBusBuilder
{
    const string Root = "Assets/MalolosRush/Art/Vehicles/Meshy_Buses_v01";
    const string Template = "Assets/MalolosRush/Art/Vehicles/GamePrefabs/04_PiTUPI_G_Bus_Game.prefab";
    // flip = turn 180: Meshy put the windscreen at the end that would face away from where the old bus's front faces
    static readonly (string model, string albedo, string prefab, bool flip)[] Buses =
    {
        ("Bus_NorteTransit", "Bus_NorteTransit_Albedo", "13_NorteTransit_Bus_Game", true),
        ("Bus_RedCity", "Bus_RedCity_Albedo", "14_MalolosCityLink_Bus_Game", true),
    };
    public static bool FlipAll;   // tests: set when the windscreen faces the wrong way

    [MenuItem("Tools/Malolos Rush/Meshy Buses: Build")]
    public static void Build()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        foreach (var b in Buses)
        {
            string fbx = Root + "/Models/" + b.model + ".fbx";
            var imp = AssetImporter.GetAtPath(fbx) as ModelImporter;
            if (imp == null) { Debug.LogError("[MeshyBus] missing " + fbx); continue; }
            imp.importAnimation = false; imp.importCameras = false; imp.importLights = false; imp.addCollider = false; imp.SaveAndReimport();
            var timp = AssetImporter.GetAtPath(Root + "/Models/" + b.albedo + ".png") as TextureImporter;
            if (timp != null) { timp.maxTextureSize = 2048; timp.textureCompression = TextureImporterCompression.Compressed; timp.SaveAndReimport(); }
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Models/" + b.albedo + ".png");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);

            var root = PrefabUtility.LoadPrefabContents(Template);
            root.name = b.prefab;
            // the old visual: every child holding renderers
            var oldBounds = new Bounds(); bool first = true; var old = new List<GameObject>();
            foreach (Transform c in root.transform)
            {
                var rs = c.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) continue;
                foreach (var r in rs) { if (first) { oldBounds = r.bounds; first = false; } else oldBounds.Encapsulate(r.bounds); }
                old.Add(c.gameObject);
            }
            foreach (var g in old) Object.DestroyImmediate(g);
            var vis = (GameObject)PrefabUtility.InstantiatePrefab(model); vis.transform.SetParent(root.transform, false); vis.name = "Visual_" + b.model;
            // materials
            foreach (var r in vis.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i]; string nm = src != null ? src.name : "Body";
                    string path = Root + "/Materials/" + b.model + "_" + nm + ".mat";
                    var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
                    m.shader = shader;
                    if (nm.StartsWith("BusBody")) { m.SetTexture("_BaseMap", albedo); m.SetColor("_BaseColor", Color.white); }
                    else { Color c = src != null && src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src != null && src.HasProperty("_Color") ? src.GetColor("_Color") : Color.white; m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, 1f)); }
                    m.SetFloat("_Smoothness", .25f); m.SetFloat("_Metallic", 0f); m.enableInstancing = true; EditorUtility.SetDirty(m);
                    mats[i] = m;
                }
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            // lie along the old bus's long axis, the old length, on the ground, centred like the old one
            bool oldAlongZ = oldBounds.size.z >= oldBounds.size.x;
            var nb = Bounds(vis);
            bool newAlongX = nb.size.x >= nb.size.z;   // (measured after the FBX's own rotation)
            float yaw = (oldAlongZ == newAlongX) ? 90f : 0f;
            if (b.flip ^ FlipAll) yaw += 180f;
            vis.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * vis.transform.localRotation;   // keep the FBX's own up-axis rotation
            nb = Bounds(vis);
            float oldLen = Mathf.Max(oldBounds.size.x, oldBounds.size.z), newLen = Mathf.Max(nb.size.x, nb.size.z);
            vis.transform.localScale *= Mathf.Min(oldLen / newLen, oldBounds.size.y / nb.size.y);   // the old length, but never taller than the old bus
            nb = Bounds(vis);
            var rootPos = root.transform.position;
            vis.transform.position += new Vector3(oldBounds.center.x - nb.center.x, oldBounds.min.y - nb.min.y, oldBounds.center.z - nb.center.z);
            Debug.Log("[MeshyBus] " + b.prefab + " old " + oldBounds.size.ToString("F2") + " new " + Bounds(vis).size.ToString("F2") + " yaw " + yaw);
            PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/" + b.prefab + ".prefab");
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();
    }

    static Bounds Bounds(GameObject g)
    {
        var b = new Bounds(); bool first = true;
        foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
        return b;
    }
}
