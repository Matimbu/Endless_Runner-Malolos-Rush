using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 7 Dec 2026 (DON: "what other animations ... so it's not awkward"): the marching band models (OB_MarchingBand2/3) are one static mesh of
/// about 7 musicians. This splits each into one mesh per musician (each body plus the instrument pieces nearest to it), pivoted at its feet,
/// so the Marching Band event can march them in step (BandMarch). Output: Resources/BandSplit/OB_MarchingBand2.prefab (and 3).
/// The original FBX and obstacle prefabs are not touched. Re-running overwrites the output with the same file names.
/// </summary>
public static class BandSplitBuilder
{
    const string Out = "Assets/MalolosRush/Art/Obstacles/Heritage_v01/BandSplit/Resources/BandSplit";

    [MenuItem("Tools/Malolos Rush/Build Band Split (marching musicians)")]
    public static void Build()
    {
        Directory.CreateDirectory(Out);
        foreach (var n in new[] { "Obs_OB_MarchingBand_Left_Game", "Obs_OB_MarchingBandSun_Left_Game" })
        {
            var pre = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MalolosRush/Prefabs/Obstacles/Static/" + n + ".prefab");
            var vis = pre.transform.Find("Visual");
            Split(vis.GetComponent<MeshFilter>().sharedMesh, vis.GetComponent<MeshRenderer>().sharedMaterial);
        }
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
    }

    static void Split(Mesh mesh, Material mat)
    {
        var v = mesh.vertices; var nrm = mesh.normals; var uv = mesh.uv; var col = mesh.colors; var tri = mesh.triangles;
        // islands: vertices welded by position, joined by triangles
        var weld = new Dictionary<Vector3Int, int>(); var p = new int[v.Length];
        for (int i = 0; i < v.Length; i++) p[i] = i;
        int F(int x) { while (p[x] != x) { p[x] = p[p[x]]; x = p[x]; } return x; }
        void U(int a, int b) { a = F(a); b = F(b); if (a != b) p[a] = b; }
        for (int i = 0; i < v.Length; i++) { var k = Vector3Int.RoundToInt(v[i] * 1000f); if (weld.TryGetValue(k, out var j)) U(i, j); else weld[k] = i; }
        for (int t = 0; t < tri.Length; t += 3) { U(tri[t], tri[t + 1]); U(tri[t + 1], tri[t + 2]); }
        var bounds = new Dictionary<int, Bounds>();
        for (int i = 0; i < v.Length; i++) { int r = F(i); if (bounds.TryGetValue(r, out var b)) { b.Encapsulate(v[i]); bounds[r] = b; } else bounds[r] = new Bounds(v[i], Vector3.zero); }
        // bodies = the tall islands; every other piece belongs to the nearest body (by its centre on the ground plane)
        var bodies = new List<int>();
        foreach (var kv in bounds) if (kv.Value.size.y > 1.1f) bodies.Add(kv.Key);
        bodies.Sort((a, b) => bounds[a].center.x.CompareTo(bounds[b].center.x));
        var owner = new Dictionary<int, int>();
        foreach (var kv in bounds)
        {
            int best = 0; float bd = float.MaxValue; var c = kv.Value.center;
            for (int m = 0; m < bodies.Count; m++)
            {
                var bc = bounds[bodies[m]].center; float d = new Vector2(c.x - bc.x, c.z - bc.z).sqrMagnitude;
                if (d < bd) { bd = d; best = m; }
            }
            owner[kv.Key] = best;
        }
        var root = new GameObject(mesh.name);
        for (int m = 0; m < bodies.Count; m++)
        {
            var foot = bounds[bodies[m]].center; foot.y = 0f;
            var map = new Dictionary<int, int>(); var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nu = new List<Vector2>(); var nc = new List<Color>(); var nt = new List<int>();
            for (int t = 0; t < tri.Length; t += 3)
            {
                if (owner[F(tri[t])] != m) continue;
                for (int q = 0; q < 3; q++)
                {
                    int i = tri[t + q];
                    if (!map.TryGetValue(i, out int ni))
                    {
                        ni = nv.Count; map[i] = ni; nv.Add(v[i] - foot);
                        if (nrm.Length > 0) nn.Add(nrm[i]); if (uv.Length > 0) nu.Add(uv[i]); if (col.Length > 0) nc.Add(col[i]);
                    }
                    nt.Add(ni);
                }
            }
            var part = new Mesh { name = mesh.name + "_M" + m };
            part.SetVertices(nv); if (nn.Count > 0) part.SetNormals(nn); if (nu.Count > 0) part.SetUVs(0, nu); if (nc.Count > 0) part.SetColors(nc);
            part.SetTriangles(nt, 0); part.RecalculateBounds(); if (nn.Count == 0) part.RecalculateNormals();
            string path = Out + "/" + part.name + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old != null) { EditorUtility.CopySerialized(part, old); part = old; } else AssetDatabase.CreateAsset(part, path);
            var g = new GameObject("Musician" + m); g.transform.SetParent(root.transform, false); g.transform.localPosition = foot;
            g.AddComponent<MeshFilter>().sharedMesh = part; g.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }
        PrefabUtility.SaveAsPrefabAsset(root, Out + "/" + mesh.name + ".prefab");
        Object.DestroyImmediate(root);
        Debug.Log($"[BandSplit] {mesh.name}: {bodies.Count} musicians from {bounds.Count} pieces");
    }
}
