using System.Collections.Generic;
using MalolosRush.EditorTools;
using UnityEditor;
using UnityEngine;

/// <summary>30 Nov 2026 (Claude Code, DON: "improve the environment art" - road + sidewalks, street life).
/// Build Props: the Blender StreetLife_v01 kit (Art/StreetLife_v01/Models) into prefabs under Resources/StreetLife (URP Lit, matte; the
/// runtime bend adapter makes them curve). Place Along Route: walks every leg of MalolosRoute and writes Resources/StreetLife/StreetLife_Layout.json
/// (kind, position, yaw). Sidewalk props sit 10.2 m off the centre line on free spots only (no building, landmark, NoSpawn box or corner),
/// busier on Lucero (market) St; manholes and curb drains go on the asphalt outside the three run lanes. The scene file is never touched:
/// Scripts/StreetLife.cs builds the layout at runtime.</summary>
static class StreetLifeTools
{
    const string Root = "Assets/MalolosRush/Art/StreetLife_v01";
    public static readonly string[] Kinds = { "SL_PlanterBox", "SL_PotCluster", "SL_Bench", "SL_Bicycle", "SL_Scooter", "SL_TrashBin", "SL_VendorCart", "SL_WaterDrum", "SL_Manhole", "SL_DrainGrate", "SL_Crosswalk", "SL_KerbPaint" };

    [MenuItem("Tools/Malolos Rush/Street Life: Build Props")]
    public static void BuildProps()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var mats = new Dictionary<string, Material>();
        foreach (var name in Kinds)
        {
            string fbx = Root + "/Models/" + name + ".fbx";
            var imp = AssetImporter.GetAtPath(fbx) as ModelImporter;
            if (imp == null) { Debug.LogError("[StreetLife] missing " + fbx); continue; }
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
                        m.SetFloat("_Smoothness", src.name == "SL_Steel" || src.name == "SL_Iron" ? .35f : .15f); m.SetFloat("_Metallic", 0f);
                        m.enableInstancing = true; EditorUtility.SetDirty(m); mats[src.name] = m;
                    }
                    shared[i] = m;
                }
                r.sharedMaterials = shared;
                bool flat = name == "SL_Manhole" || name == "SL_DrainGrate" || name == "SL_Crosswalk" || name == "SL_KerbPaint";
                r.shadowCastingMode = flat ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
            }
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            PrefabUtility.SaveAsPrefabAsset(go, Root + "/Resources/StreetLife/" + name + ".prefab");
            Object.DestroyImmediate(go);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[StreetLife] built " + Kinds.Length + " prefabs, " + mats.Count + " materials");
    }

    [System.Serializable] class Item { public int k; public float x, y, z, ry; }
    [System.Serializable] class Layout { public List<Item> items = new List<Item>(); }

    [MenuItem("Tools/Malolos Rush/Street Life: Place Along Route")]
    public static void Place()
    {
        Random.InitState(301126);
        // what already stands in the world: building / prop renderers taller than a kerb, and every NoSpawn box (landmarks, corners)
        var blockers = new List<Bounds>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer) continue;
            var b = r.bounds; if (b.size.y < .35f || b.size.x > 160f || b.size.z > 160f || b.min.y > 2.2f) continue;   // overhead wires and signs do not block the sidewalk
            if (r.name.StartsWith("Ground") || r.name.StartsWith("RoadTile")) continue;
            blockers.Add(b);
        }
        foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            if (c.name.StartsWith("NoSpawn")) blockers.Add(c.bounds);
        var layout = new Layout(); var C = MalolosRoute.Corners; int side = 0, sidewalk = 0, road = 0, skipped = 0;
        int[] calm = { 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 7 };              // planters and pots lead
        int[] market = { 6, 6, 6, 6, 6, 4, 4, 3, 3, 7, 7, 1, 1, 5, 0 };                          // carts, bikes, scooters, drums
        for (int i = 0; i < C.Length; i++)
        {
            string leg = MalolosRoute.LegNames[i];
            if (leg == "MacArthurJog" || leg == "BahayPaaralan") continue;
            Vector3 dir = MalolosRoute.LegDir(i), right = Vector3.Cross(Vector3.up, dir); float len = MalolosRoute.LegLength(i);
            bool isMarket = leg == "LuceroMarket";
            float step = isMarket ? 6f : 13f;
            for (float d = 16f; d < len - 16f; d += step * Random.Range(.8f, 1.25f))
            {
                float s = (side++ % 2 == 0) ? 1f : -1f;
                var p = C[i].p + dir * d + right * (s * Random.Range(9.4f, 9.6f)); p.y = 0f;   // the kerb strip: buildings start ~10 m out
                int kind = isMarket ? market[Random.Range(0, market.Length)] : calm[Random.Range(0, calm.Length)];
                if (Blocked(blockers, p, dir, right, .95f, .42f)) { skipped++; continue; }
                Vector3 face = -right * s;                       // the street side of the prop faces the road
                float yaw = Quaternion.LookRotation(-face, Vector3.up).eulerAngles.y;
                if (kind == 3 || kind == 4) yaw += 90f * (Random.value < .5f ? 1f : -1f);   // bikes and scooters park along the kerb
                else yaw += Random.Range(-6f, 6f);
                layout.items.Add(new Item { k = kind, x = p.x, y = 0f, z = p.z, ry = yaw }); sidewalk++;
            }
            // road detail: a manhole now and then outside the run lanes, drains at the kerb
            for (float d = 25f; d < len - 20f; d += Random.Range(38f, 60f))
            {
                float s = Random.value < .5f ? 1f : -1f;
                var p = C[i].p + dir * d + right * (s * 5.7f); p.y = .005f;
                if (Blocked(blockers, p, dir, right, .6f, .6f)) continue;
                layout.items.Add(new Item { k = 8, x = p.x, y = p.y, z = p.z, ry = Random.Range(0f, 360f) }); road++;
            }
            for (float d = 18f; d < len - 18f; d += Random.Range(26f, 40f))
            {
                float s = Random.value < .5f ? 1f : -1f;
                var p = C[i].p + dir * d + right * (s * 8.35f); p.y = .005f;
                if (Blocked(blockers, p, dir, right, .6f, .3f)) continue;
                layout.items.Add(new Item { k = 9, x = p.x, y = p.y, z = p.z, ry = Quaternion.LookRotation(dir, Vector3.up).eulerAngles.y + 90f }); road++;
            }
        }
        // 30 Nov (DON: "road detail"): a zebra crossing before each corner and yellow / black kerb paint either side of it,
        // only on plain road tiles (never on a bridge, a set piece or an existing crossing)
        int zebra = 0, kerb = 0;
        for (int i = 0; i < C.Length; i++)
        {
            string leg = MalolosRoute.LegNames[i];
            if (leg == "MacArthurJog" || leg == "BahayPaaralan") continue;
            Vector3 dir = MalolosRoute.LegDir(i), right = Vector3.Cross(Vector3.up, dir); float len = MalolosRoute.LegLength(i);
            if (len < 60f) continue;
            float yaw = Quaternion.LookRotation(dir, Vector3.up).eulerAngles.y;
            var zp = C[i].p + dir * (len - 15f);
            if (PlainRoad(zp) && PlainRoad(zp + right * 6f) && PlainRoad(zp - right * 6f)) { layout.items.Add(new Item { k = 10, x = zp.x, y = .004f, z = zp.z, ry = yaw }); zebra++; }
            foreach (float d0 in new[] { len - 9f, 9f })
                for (int k = 0; k < 4; k++)
                {
                    float d = d0 > 10f ? d0 - k * 4f : d0 + k * 4f;
                    foreach (float s in new[] { 1f, -1f })
                    {
                        var kp = C[i].p + dir * d + right * (s * 8.15f);
                        if (!PlainRoad(kp)) continue;
                        layout.items.Add(new Item { k = 11, x = kp.x, y = .004f, z = kp.z, ry = yaw + 90f }); kerb++;
                    }
                }
        }
        Debug.Log("[StreetLife] road paint: " + zebra + " crossings, " + kerb + " kerb stripes");
        string path = Root + "/Resources/StreetLife/StreetLife_Layout.json";
        System.IO.File.WriteAllText(path, JsonUtility.ToJson(layout));
        AssetDatabase.ImportAsset(path);
        Debug.Log("[StreetLife] layout: " + sidewalk + " sidewalk props, " + road + " road details, " + skipped + " spots skipped (something already there)");
    }

    static bool PlainRoad(Vector3 p)
    {   // the topmost thing under the point is an ordinary road tile, not a crossing, bridge or set piece
        var hits = Physics.RaycastAll(p + Vector3.up * 20f, Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore);
        float best = -1e9f; string top = null;
        foreach (var h in hits) if (h.point.y > best) { best = h.point.y; top = h.collider.name; }
        return top != null && top.StartsWith("RoadTile") && !top.Contains("Cross") && !top.Contains("Zebra") && !top.Contains("Bridge") && best < .2f;
    }

    static bool Blocked(List<Bounds> blockers, Vector3 p, Vector3 dir, Vector3 right, float along, float across)
    {   // a slim footprint lined up with the kerb (most streets run along the world axes)
        var half = new Vector3(Mathf.Abs(dir.x) * along + Mathf.Abs(right.x) * across, 1f, Mathf.Abs(dir.z) * along + Mathf.Abs(right.z) * across);
        var probe = new Bounds(p + Vector3.up * 1.05f, half * 2f);
        foreach (var b in blockers) if (b.Intersects(probe)) return true;
        return false;
    }
}
