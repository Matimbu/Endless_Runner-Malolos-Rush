using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// A vertex-stage bend can only drop the vertices a mesh has, so a long road or wall (few vertices, very
    /// long edges) stays straight between them while its neighbours curve away. This splits only the edges
    /// longer than a limit, on the visual mesh, and writes the result as a new asset. Originals and
    /// colliders are not touched. Used on the test scene copy first.
    /// </summary>
    public static class BentMeshTools
    {
        public const string OutDir = "Assets/MalolosRush/WorldBend/TestMeshes";

        /// <summary>Returns true if any edge is longer than maxEdge in world units (scale applied).</summary>
        public static bool HasLongEdge(Mesh mesh, Vector3 scale, float maxEdge)
        {
            var v = mesh.vertices;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var t = mesh.GetTriangles(s);
                for (int i = 0; i < t.Length; i += 3)
                    for (int e = 0; e < 3; e++)
                        if (Vector3.Scale(v[t[i + e]] - v[t[i + (e + 1) % 3]], scale).magnitude > maxEdge) return true;
            }
            return false;
        }

        public static Mesh Subdivide(Mesh src, Vector3 scale, float maxEdge, int maxVertices = 150000)
        {
            var verts = new List<Vector3>(src.vertices);
            var normals = new List<Vector3>(); src.GetNormals(normals);
            var tangents = new List<Vector4>(); src.GetTangents(tangents);
            var uv0 = new List<Vector2>(); src.GetUVs(0, uv0);
            var uv1 = new List<Vector2>(); src.GetUVs(1, uv1);
            var colors = new List<Color>(); src.GetColors(colors);
            bool hasN = normals.Count == verts.Count, hasT = tangents.Count == verts.Count,
                 hasU0 = uv0.Count == verts.Count, hasU1 = uv1.Count == verts.Count, hasC = colors.Count == verts.Count;

            var subs = new List<List<int>>();
            for (int s = 0; s < src.subMeshCount; s++) subs.Add(new List<int>(src.GetTriangles(s)));

            for (int pass = 0; pass < 8; pass++)
            {
                bool any = false;
                var mids = new Dictionary<long, int>();
                for (int s = 0; s < subs.Count; s++)
                {
                    var tris = subs[s]; var next = new List<int>(tris.Count);
                    for (int i = 0; i < tris.Count; i += 3)
                    {
                        int[] v = { tris[i], tris[i + 1], tris[i + 2] };
                        bool[] sp = new bool[3]; int count = 0;
                        for (int e = 0; e < 3; e++)
                            if (Vector3.Scale(verts[v[e]] - verts[v[(e + 1) % 3]], scale).magnitude > maxEdge) { sp[e] = true; count++; }
                        if (count == 0) { next.Add(v[0]); next.Add(v[1]); next.Add(v[2]); continue; }
                        any = true;
                        if (verts.Count > maxVertices) return null;

                        int Mid(int a, int b)
                        {
                            long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                            if (mids.TryGetValue(key, out int m)) return m;
                            m = verts.Count; mids[key] = m;
                            verts.Add((verts[a] + verts[b]) * .5f);
                            if (hasN) normals.Add(((normals[a] + normals[b]) * .5f).normalized);
                            if (hasT) tangents.Add((tangents[a] + tangents[b]) * .5f);
                            if (hasU0) uv0.Add((uv0[a] + uv0[b]) * .5f);
                            if (hasU1) uv1.Add((uv1[a] + uv1[b]) * .5f);
                            if (hasC) colors.Add((colors[a] + colors[b]) * .5f);
                            return m;
                        }

                        // rotate so the pattern is: 1 split -> e0; 2 splits -> e0,e1 (e2 whole)
                        int rot = 0;
                        if (count == 1) { while (!sp[(rot) % 3]) rot++; }
                        else if (count == 2) { while (sp[(rot + 2) % 3]) rot++; }
                        int a0 = v[rot % 3], b0 = v[(rot + 1) % 3], c0 = v[(rot + 2) % 3];
                        if (count == 1)
                        {
                            int m0 = Mid(a0, b0);
                            Add(next, a0, m0, c0); Add(next, m0, b0, c0);
                        }
                        else if (count == 2)
                        {
                            int m0 = Mid(a0, b0), m1 = Mid(b0, c0);
                            Add(next, m0, b0, m1); Add(next, a0, m0, m1); Add(next, a0, m1, c0);
                        }
                        else
                        {
                            int m0 = Mid(v[0], v[1]), m1 = Mid(v[1], v[2]), m2 = Mid(v[2], v[0]);
                            Add(next, v[0], m0, m2); Add(next, m0, v[1], m1); Add(next, m2, m1, v[2]); Add(next, m0, m1, m2);
                        }
                    }
                    subs[s] = next;
                }
                if (!any) break;
            }

            var mesh = new Mesh { name = src.name + "_bendsub", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            if (hasN) mesh.SetNormals(normals);
            if (hasT) mesh.SetTangents(tangents);
            if (hasU0) mesh.SetUVs(0, uv0);
            if (hasU1) mesh.SetUVs(1, uv1);
            if (hasC) mesh.SetColors(colors);
            mesh.subMeshCount = subs.Count;
            for (int s = 0; s < subs.Count; s++) mesh.SetTriangles(subs[s], s);
            mesh.RecalculateBounds();
            return mesh;
        }

        static void Add(List<int> l, int a, int b, int c) { l.Add(a); l.Add(b); l.Add(c); }

        /// <summary>Subdivides long-edged visual meshes in one loaded scene. Colliders keep their own meshes.</summary>
        public static string ProcessScene(Scene scene, float maxEdge)
        {
            if (!AssetDatabase.IsValidFolder(OutDir)) AssetDatabase.CreateFolder("Assets/MalolosRush/WorldBend", "TestMeshes");
            var cache = new Dictionary<string, Mesh>();
            int filters = 0, changed = 0, skipped = 0, tooBig = 0, unreadable = 0; long addedVerts = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mesh = mf.sharedMesh; filters++;
                    if (mesh == null) continue;
                    var scale = mf.transform.lossyScale;
                    string key = mesh.GetInstanceID() + "_" + Mathf.Round(scale.x * 10) + "_" + Mathf.Round(scale.y * 10) + "_" + Mathf.Round(scale.z * 10);
                    if (!cache.TryGetValue(key, out var result))
                    {
                        result = null;
                        try
                        {
                            if (HasLongEdge(mesh, scale, maxEdge))
                            {
                                var sub = Subdivide(mesh, scale, maxEdge);
                                if (sub == null) tooBig++;
                                else
                                {
                                    string path = AssetDatabase.GenerateUniqueAssetPath(OutDir + "/" + SafeName(mesh.name) + "_sub.asset");
                                    AssetDatabase.CreateAsset(sub, path);
                                    result = sub; addedVerts += sub.vertexCount - mesh.vertexCount;
                                }
                            }
                        }
                        catch (System.Exception) { unreadable++; }
                        cache[key] = result;
                    }
                    if (result != null) { mf.sharedMesh = result; changed++; } else skipped++;
                }
            AssetDatabase.SaveAssets();
            return "meshFilters=" + filters + " replaced=" + changed + " newMeshAssets=" + CountNonNull(cache) +
                   " addedVertices=" + addedVerts + " tooBigSkipped=" + tooBig + " unreadable=" + unreadable;
        }

        static int CountNonNull(Dictionary<string, Mesh> d) { int n = 0; foreach (var m in d.Values) if (m != null) n++; return n; }
        static string SafeName(string n) { foreach (var c in System.IO.Path.GetInvalidFileNameChars()) n = n.Replace(c, '_'); return n; }
    }
}
