#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 15 Nov 2026 (DON: "here's the new motorcycle, the exhaust is on the right side to be realistic"). DON's Motorcycle_Right_Exhaust.fbx is the whole bike in ONE mesh,
/// smaller than the old parts (it is exported at about 45% of the rig's size) and centred on its own middle. The riding rig needs Body / FrontWheel / RearWheel apart so
/// the wheels can spin, so this finds the separate pieces of the mesh ("islands"), takes the ones centred on each wheel as that wheel, scales the bike up so its wheels match
/// the rig's wheel size (radius 0.297 m, anchors from ride_info.json), puts it on the ground, saves three meshes beside the FBX, swaps them into
/// Motorcycle_Empty_SkinSwap_Rig.prefab (the scene's bike is an instance of it, so no scene edit) and rebuilds the pickup model.
/// Menu: Tools > Malolos Rush > Gameplay Pack 1 > Apply Right-Exhaust Motorcycle. Old meshes stay in the project; re-running is safe.
/// </summary>
public static class MotorcycleRightExhaustBuilder
{
    const string Dir = "Assets/MalolosRush/Art/PowerUps/MotorcycleSkins/";
    const string Fbx = Dir + "Models/Motorcycle_Right_Exhaust.fbx";
    const string RigPrefab = Dir + "Prefabs/Motorcycle_Empty_SkinSwap_Rig.prefab";
    const float WheelRadius = .2972253f;
    static readonly Vector3 FrontAnchor = new Vector3(0f, .2972253f, .7027748f), RearAnchor = new Vector3(0f, .2972253f, -.6947054f);

    [MenuItem("Tools/Malolos Rush/Gameplay Pack 1/Apply Right-Exhaust Motorcycle")]
    public static void Apply()
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
        var mf = go != null ? go.GetComponentInChildren<MeshFilter>() : null;
        if (mf == null || mf.sharedMesh == null) { Debug.LogError("[RightExhaust] FBX not found or has no mesh."); return; }
        var src = mf.sharedMesh; float s0 = mf.transform.lossyScale.x;
        var v = src.vertices; var t = src.triangles; var nrm = src.normals; var uv = src.uv; var tg = src.tangents;

        // ---- islands: weld vertices by position, then union triangles that share a vertex
        var weld = new Dictionary<Vector3Int, int>(); var rep = new int[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            var key = new Vector3Int(Mathf.RoundToInt(v[i].x * s0 * 1000f), Mathf.RoundToInt(v[i].y * s0 * 1000f), Mathf.RoundToInt(v[i].z * s0 * 1000f));
            if (!weld.TryGetValue(key, out int r)) { r = i; weld[key] = r; }
            rep[i] = r;
        }
        var parent = new int[v.Length]; for (int i = 0; i < parent.Length; i++) parent[i] = i;
        int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
        for (int i = 0; i < t.Length; i += 3) { int a = Find(rep[t[i]]), b = Find(rep[t[i + 1]]), c = Find(rep[t[i + 2]]); parent[b] = a; parent[c] = a; }
        int triCount = t.Length / 3; var triRoot = new int[triCount]; var bounds = new Dictionary<int, Bounds>(); var count = new Dictionary<int, int>();
        for (int i = 0; i < triCount; i++)
        {
            int root = Find(rep[t[i * 3]]); triRoot[i] = root;
            for (int k = 0; k < 3; k++)
            {
                var p = v[t[i * 3 + k]] * s0;
                if (!bounds.TryGetValue(root, out var b)) { b = new Bounds(p, Vector3.zero); count[root] = 0; } else b.Encapsulate(p);
                bounds[root] = b;
            }
            count[root]++;
        }
        // the two biggest islands are the tyres: the front one has the larger z
        var roots = new List<int>(bounds.Keys); roots.Sort((a, b) => count[b].CompareTo(count[a]));
        int tyreA = roots[0], tyreB = roots[1];
        int frontTyre = bounds[tyreA].center.z > bounds[tyreB].center.z ? tyreA : tyreB, rearTyre = frontTyre == tyreA ? tyreB : tyreA;
        Bounds fb = bounds[frontTyre], rb = bounds[rearTyre];
        float radius = (fb.size.y + rb.size.y) * .25f;   // mean of the two tyre half-heights
        float k2 = WheelRadius / radius; float s = s0 * k2;
        Debug.Log("[RightExhaust] islands=" + roots.Count + ", tyre radius in file units " + radius.ToString("F3") + " -> scale x" + k2.ToString("F3") + "; tyre centres front " + fb.center.ToString("F3") + " rear " + rb.center.ToString("F3"));

        // ---- classify every island: centred on a tyre's axle and no bigger than the tyre = that wheel (tyre, rim, hub, disc); everything else = body
        var cls = new Dictionary<int, int>(); int[] wheelTris = new int[3];
        foreach (var r in roots)
        {
            var b = bounds[r]; int c = 0;
            foreach (var (tyre, id) in new[] { (fb, 1), (rb, 2) })
            {
                // the whole piece lies inside the tyre's circle (side view) and within the tyre's width: tyre, rim, spokes, hub, disc
                float far = 0f;
                for (int cy = 0; cy < 2; cy++) for (int cz = 0; cz < 2; cz++)
                {
                    float dy = (cy == 0 ? b.min.y : b.max.y) - tyre.center.y, dz = (cz == 0 ? b.min.z : b.max.z) - tyre.center.z;
                    far = Mathf.Max(far, Mathf.Abs(dy), Mathf.Abs(dz));   // square around the axle (the tyre itself fills it)
                }
                if (far <= radius * 1.04f && b.min.x >= -tyre.size.x * .8f && b.max.x <= tyre.size.x * .8f) c = id;
            }
            cls[r] = c;
        }
        for (int i = 0; i < triCount; i++) wheelTris[cls[triRoot[i]]]++;
        Debug.Log("[RightExhaust] triangles: body " + wheelTris[0] + ", front wheel " + wheelTris[1] + ", rear wheel " + wheelTris[2] + " (the old parts: 4748 / 1188 / 1188)");
        if (Mathf.Abs(wheelTris[1] - 1188) > 80 || Mathf.Abs(wheelTris[2] - 1188) > 80) { Debug.LogError("[RightExhaust] The wheel pieces do not match the old wheels: stopping (nothing was changed)."); return; }

        // ---- place the bike: scaled to the rig's wheel size, wheel centres on the rig's anchors (x stays centred), so the old rider IK targets still fit
        Vector3 fc = fb.center * k2, rc = rb.center * k2;
        var T = new Vector3(0f, (FrontAnchor.y - fc.y + RearAnchor.y - rc.y) * .5f, ((FrontAnchor.z - fc.z) + (RearAnchor.z - rc.z)) * .5f);
        Debug.Log("[RightExhaust] wheel base now " + (fc.z - rc.z).ToString("F3") + " m (rig anchors " + (FrontAnchor.z - RearAnchor.z).ToString("F3") + " m); offset " + T.ToString("F3"));

        var body = Slice(v, nrm, uv, tg, t, triRoot, cls, 0, s, T, Vector3.zero, "Motorcycle_RE_Body");
        var front = Slice(v, nrm, uv, tg, t, triRoot, cls, 1, s, T, FrontAnchor, "Motorcycle_RE_FrontWheel");
        var rear = Slice(v, nrm, uv, tg, t, triRoot, cls, 2, s, T, RearAnchor, "Motorcycle_RE_RearWheel");
        body = Save(body); front = Save(front); rear = Save(rear);
        Debug.Log("[RightExhaust] body bounds " + body.bounds.size.ToString("F2") + " ctr " + body.bounds.center.ToString("F2") + " | wheel bounds " + front.bounds.size.ToString("F2"));

        var content = PrefabUtility.LoadPrefabContents(RigPrefab);
        int changed = 0;
        foreach (var f in content.GetComponentsInChildren<MeshFilter>(true))
        {
            if (f.name == "Body") { f.sharedMesh = body; changed++; }
            else if (f.name == "FrontWheel") { f.sharedMesh = front; changed++; }
            else if (f.name == "RearWheel") { f.sharedMesh = rear; changed++; }
        }
        PrefabUtility.SaveAsPrefabAsset(content, RigPrefab);
        PrefabUtility.UnloadPrefabContents(content);
        Debug.Log("[RightExhaust] rig prefab updated, meshes swapped: " + changed + " (expected 3)");

        MotorbikePickupBuilder.Build(body, front, rear);
        AssetDatabase.SaveAssets();
    }

    static Mesh Slice(Vector3[] v, Vector3[] n, Vector2[] uv, Vector4[] tg, int[] t, int[] triRoot, Dictionary<int, int> cls, int want, float scale, Vector3 shift, Vector3 centre, string name)
    {
        var map = new Dictionary<int, int>(); var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nuv = new List<Vector2>(); var ntg = new List<Vector4>(); var nt = new List<int>();
        for (int tri = 0; tri < triRoot.Length; tri++)
        {
            if (cls[triRoot[tri]] != want) continue;
            for (int k = 0; k < 3; k++)
            {
                int o = t[tri * 3 + k];
                if (!map.TryGetValue(o, out int idx))
                {
                    idx = nv.Count; map[o] = idx;
                    nv.Add(v[o] * scale + shift - centre);
                    if (n != null && n.Length > o) nn.Add(n[o]);
                    if (uv != null && uv.Length > o) nuv.Add(uv[o]);
                    if (tg != null && tg.Length > o) ntg.Add(tg[o]);
                }
                nt.Add(idx);
            }
        }
        var m = new Mesh { name = name, indexFormat = nv.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        m.SetVertices(nv); if (nn.Count == nv.Count) m.SetNormals(nn); if (nuv.Count == nv.Count) m.SetUVs(0, nuv);
        m.SetTriangles(nt, 0);
        if (ntg.Count == nv.Count) m.SetTangents(ntg); else m.RecalculateTangents();
        if (nn.Count != nv.Count) m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    static Mesh Save(Mesh m)
    {
        string path = Dir + "Models/" + m.name + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) { EditorUtility.CopySerialized(m, existing); EditorUtility.SetDirty(existing); return existing; }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }
}
#endif
