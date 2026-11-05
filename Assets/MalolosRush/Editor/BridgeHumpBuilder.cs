#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// A small real-bridge hump on Lucero St at the San Vicente bridge, just past the Public Market (DON, 3 Nov 2026).
    /// The road tile under the bridge keeps its own look (lane lines, kerbs, sidewalks) but its mesh is subdivided and bent: the whole roadway rises
    /// 0.35 m over the tile's 15 m (smooth ends, about 4.5 degrees at the steepest), and the sidewalks slope back down to the grass. The tile's flat
    /// BoxCollider is replaced by a MeshCollider of the bent mesh, like the Pugon and river bridge decks. A small NoSpawn box keeps obstacles off the slope.
    /// Menu: Bridge Hump: Build / Remove (Remove puts the original meshes and the box collider back).
    /// </summary>
    public static class BridgeHumpBuilder
    {
        const float Height = .35f, FlatHalfWidth = 6.05f, FadeTo = 8.6f;
        const string MeshDir = "Assets/MalolosRush/Art/RoadKit/SanVicente_RightSide_v01/";

        [MenuItem("Tools/Malolos Rush/Bridge Hump: Build At San Vicente Bridge")]
        public static void BuildMenu() => Debug.Log(Build());
        [MenuItem("Tools/Malolos Rush/Bridge Hump: Remove")]
        public static void RemoveMenu() => Debug.Log(Remove());

        static Transform FindTile()
        {
            var bridge = GameObject.Find("Bridge_SanVicente_14m_v01"); if (bridge == null) return null;
            Transform tile = null; float best = 1e9f;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if ((t.name == "RoadTile_Clean" || t.name == "RoadTile_Worn") && t.parent != null && t.parent.name == "Leg_LuceroMarket")
                { float d = Mathf.Abs(t.position.x - bridge.transform.position.x); if (d < best) { best = d; tile = t; } }
            return tile;
        }

        static float Hump(float x, float x0, float len) { float t = Mathf.Clamp01((x - x0) / len); return Height * .5f * (1f - Mathf.Cos(2f * Mathf.PI * t)); }

        public static string Build()
        {
            var tile = FindTile(); if (tile == null) return "FAIL: no road tile at the San Vicente bridge";
            var log = new System.Text.StringBuilder();
            var lods = tile.GetComponentsInChildren<MeshFilter>(true);
            float x0 = 1e9f, x1 = -1e9f;
            foreach (var mf in lods) if (mf.name == "LOD0") foreach (var v in OriginalMesh(mf).vertices) { var w = mf.transform.TransformPoint(v); x0 = Mathf.Min(x0, w.x); x1 = Mathf.Max(x1, w.x); }
            float len = x1 - x0, cz = tile.position.z;
            foreach (var mf in lods)
            {
                var src = OriginalMesh(mf);
                if (src == null) { log.AppendLine("no original mesh for " + mf.name); continue; }
                var m = Bend(src, mf.transform, x0, len, cz, mf.transform, mf.name == "LOD0" ? 2f : mf.name == "LOD1" ? 3f : 5f);   // fewer triangles in the far LODs
                m = Save(m, MeshDir + "BridgeHump_" + mf.name + ".asset");
                mf.sharedMesh = m;
                log.AppendLine($"{mf.name}: {src.triangles.Length / 3} -> {m.triangles.Length / 3} tris");
                if (mf.name == "LOD0")
                {
                    foreach (var bc in tile.GetComponents<BoxCollider>()) Object.DestroyImmediate(bc);
                    foreach (var mc in tile.GetComponents<MeshCollider>()) Object.DestroyImmediate(mc);
                    var cm = Save(Bend(src, mf.transform, x0, len, cz, tile, 2f), MeshDir + "BridgeHump_Collider.asset");   // in tile space, for the collider on the tile root
                    tile.gameObject.AddComponent<MeshCollider>().sharedMesh = cm;
                }
            }
            var holder = GameObject.Find("BridgeHump_SanVicente_v01"); if (holder != null) Object.DestroyImmediate(holder);   // the first (overlay) attempt
            var nsRef = GameObject.Find("NoSpawn_LuceroMarket");
            var oldNs = GameObject.Find("NoSpawn_SanVicenteBridge"); if (oldNs != null) Object.DestroyImmediate(oldNs);
            if (nsRef != null)
            {
                var ns2 = new GameObject("NoSpawn_SanVicenteBridge"); ns2.transform.SetParent(nsRef.transform.parent, false);
                ns2.layer = nsRef.layer; ns2.transform.position = new Vector3(x0 + len / 2f, 1.5f, cz);
                var bc = ns2.AddComponent<BoxCollider>(); var rc = nsRef.GetComponent<Collider>(); bc.isTrigger = rc != null ? rc.isTrigger : true; bc.size = new Vector3(len + 6f, 6f, 30f);
            }
            EditorUtility.SetDirty(tile.gameObject);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(tile.gameObject.scene);
            AssetDatabase.SaveAssets();
            return $"hump on {tile.name} at x {x0:F1}..{x1:F1} (height {Height} m)\n{log}";
        }

        public static string Remove()
        {
            var tile = FindTile(); if (tile == null) return "FAIL: no tile";
            foreach (var mf in tile.GetComponentsInChildren<MeshFilter>(true)) { var o = OriginalMesh(mf); if (o != null) mf.sharedMesh = o; }
            foreach (var mc in tile.GetComponents<MeshCollider>()) Object.DestroyImmediate(mc);
            if (tile.GetComponent<BoxCollider>() == null)
            {
                var bc = tile.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, -.1f, 0f); bc.size = new Vector3(16.6f, .2f, 20f);   // approximate; Build Route restores the exact box
            }
            var ns = GameObject.Find("NoSpawn_SanVicenteBridge"); if (ns != null) Object.DestroyImmediate(ns);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(tile.gameObject.scene);
            return "hump removed";
        }

        static Mesh Save(Mesh m, string path)
        {
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old != null) { EditorUtility.CopySerialized(m, old); return old; }
            AssetDatabase.CreateAsset(m, path); return m;
        }

        // the original (unbent) mesh of a LOD: the model asset it came from
        static Mesh OriginalMesh(MeshFilter mf)
        {
            var cur = mf.sharedMesh; string p = cur != null ? AssetDatabase.GetAssetPath(cur) : "";
            if (p.EndsWith(".fbx")) return cur;
            bool worn = mf.GetComponentInParent<Transform>() != null && mf.transform.parent != null && mf.transform.parent.parent != null && mf.transform.parent.parent.name == "RoadTile_Worn";
            string stem = worn ? "RoadTile_Worn" : "RoadTile_Clean";
            string lod = mf.name == "LOD0" ? stem + ".fbx" : mf.name == "LOD1" ? stem + "_LOD1.fbx" : stem + "_LOD2.fbx";
            return AssetDatabase.LoadAllAssetsAtPath("Assets/MalolosRush/Art/RoadKit/" + stem + "/Models/" + lod).OfType<Mesh>().FirstOrDefault();
        }

        // split every edge longer than MaxEdge (shared midpoints, so no cracks), then bend: y += hump(x), the sidewalks sloping back to 0
        static Mesh Bend(Mesh src, Transform lod, float x0, float len, float cz, Transform space, float maxEdge)
        {
            var P = new List<Vector3>(); var UV = new List<Vector2>();
            var vs = src.vertices; var uvs = src.uv;
            for (int i = 0; i < vs.Length; i++) { P.Add(lod.TransformPoint(vs[i])); UV.Add(uvs[i]); }
            var T = new List<int>(src.triangles);
            for (int pass = 0; pass < 8; pass++)
            {
                var mid = new Dictionary<long, int>(); var nt = new List<int>(T.Count * 2); bool any = false;
                int M(int a, int b)
                {
                    long k = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (mid.TryGetValue(k, out int m)) return m;
                    m = P.Count; P.Add((P[a] + P[b]) * .5f); UV.Add((UV[a] + UV[b]) * .5f); mid[k] = m; return m;
                }
                bool Long(int a, int b) => (P[a] - P[b]).magnitude > maxEdge;
                for (int t = 0; t < T.Count; t += 3)
                {
                    int a = T[t], b = T[t + 1], c = T[t + 2];
                    bool s0 = Long(a, b), s1 = Long(b, c), s2 = Long(c, a);
                    int n = (s0 ? 1 : 0) + (s1 ? 1 : 0) + (s2 ? 1 : 0);
                    if (n == 0 || P.Count > 90000) { nt.Add(a); nt.Add(b); nt.Add(c); continue; }
                    any = true;
                    int m0 = s0 ? M(a, b) : -1, m1 = s1 ? M(b, c) : -1, m2 = s2 ? M(c, a) : -1;
                    if (n == 3) nt.AddRange(new[] { a, m0, m2, m0, b, m1, m2, m1, c, m0, m1, m2 });
                    else if (n == 1)
                    {
                        if (s0) nt.AddRange(new[] { a, m0, c, m0, b, c });
                        else if (s1) nt.AddRange(new[] { a, b, m1, a, m1, c });
                        else nt.AddRange(new[] { a, b, m2, m2, b, c });
                    }
                    else
                    {
                        if (!s2) nt.AddRange(new[] { m0, b, m1, a, m0, m1, a, m1, c });
                        else if (!s0) nt.AddRange(new[] { m1, c, m2, a, b, m1, a, m1, m2 });
                        else nt.AddRange(new[] { a, m0, m2, m0, b, c, m0, c, m2 });
                    }
                }
                T = nt; if (!any) break;
            }
            for (int i = 0; i < P.Count; i++)
            {
                float dz = Mathf.Abs(P[i].z - cz);
                float f = dz <= FlatHalfWidth ? 1f : Mathf.Clamp01(1f - (dz - FlatHalfWidth) / (FadeTo - FlatHalfWidth));
                P[i] += Vector3.up * Hump(P[i].x, x0, len) * f;
            }
            var m2x = new Mesh { name = "BridgeHump_" + lod.name, indexFormat = P.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m2x.SetVertices(P.Select(p => space.InverseTransformPoint(p)).ToList()); m2x.SetUVs(0, UV); m2x.SetTriangles(T, 0);
            m2x.RecalculateNormals(); m2x.RecalculateBounds();
            return m2x;
        }
    }
}
#endif
