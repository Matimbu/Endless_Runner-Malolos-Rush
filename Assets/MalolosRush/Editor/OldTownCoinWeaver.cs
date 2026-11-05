#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Re-lays the hand-placed coin lines of the old-town obstacle sets (Jacinto, South St, Casa Real; Set A and Set B) as weaving lines, 4 Nov 2026
    /// (DON: "this coin got no pattern, it only goes straight, boring"). Reads the set's own obstacles (their colliders), then picks a lane for every coin spot with a small
    /// dynamic programme: never in a lane that is walled, a lane change only where both lanes are clear, a change about every 20 m, coins arc over low obstacles and dip under
    /// slide-unders. Coins keep their holder and are Coin_New + HandPlacedItem like before. Menu: Old Town Coins: Weave.
    /// </summary>
    public static class OldTownCoinWeaver
    {
        const string CoinPath = "Assets/MalolosRush/Prefabs/Obstacles/Static/Coin_New.prefab";
        const float Lane = 2.7f, Spacing = 2.4f, BaseY = 1.06f, ArcHeight = 1.25f, ArcHalf = 5.5f, SlideY = .45f;
        enum Kind { Clear = 0, Trip = 1, Jump = 2, Slide = 3, Wall = 4 }
        struct Obst { public float a0, a1, l0, l1; public Kind kind; }

        // holder name, first coin spot, heading, coin run length (m) for Set A and Set B
        static readonly (string street, Vector3 origin, Vector3 fwd, float lenA, float lenB)[] Streets =
        {
            ("Yellow_Jacinto", new Vector3(-879f, 0f, 540f), Vector3.left, 122f, 120f),
            ("Magenta_SouthSt", new Vector3(-986f, 0f, 480f), Vector3.right, 88.8f, 88.8f),
            ("Red_CasaRealSt", new Vector3(-830f, 0f, 596f), Vector3.back, 36f, 36f),
        };
        static readonly string[] Sets = { "Set_A_Fiesta", "Set_B_Roadworks" };

        [MenuItem("Tools/Malolos Rush/Old Town Coins: Weave")]
        public static void Menu() => Debug.Log(Weave());

        public static string Weave()
        {
            Transform root = null;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (t.name == "OldTownObstacleSets_v01") { root = t; break; }
            if (root == null) return "FAIL: no OldTownObstacleSets_v01";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CoinPath); if (prefab == null) return "FAIL: no coin prefab";
            var log = new System.Text.StringBuilder();
            for (int si = 0; si < Sets.Length; si++)
                foreach (var st in Streets)
                {
                    var holder = root.Find(Sets[si] + "/" + st.street + "/Coins");
                    var obstacles = root.Find(Sets[si] + "/" + st.street + "/Obstacles");
                    if (holder == null || obstacles == null) { log.AppendLine("missing " + Sets[si] + "/" + st.street); continue; }
                    log.AppendLine(Sets[si] + "/" + st.street + ": " + Lay(prefab, holder, obstacles, st.origin, st.fwd, si == 0 ? st.lenA : st.lenB, st.street.GetHashCode() + si * 7919));
                }
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            return log.ToString();
        }

        static Vector3[] Corners(Collider c)
        {
            var pts = new Vector3[8];
            if (c is BoxCollider b)
            {
                for (int i = 0; i < 8; i++)
                    pts[i] = c.transform.TransformPoint(b.center + Vector3.Scale(b.size * .5f, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                return pts;
            }
            var bb = c.bounds; if (bb.size.sqrMagnitude < 1e-6f) return null;
            for (int i = 0; i < 8; i++) pts[i] = bb.center + Vector3.Scale(bb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            return pts;
        }

        static string Lay(GameObject prefab, Transform holder, Transform obstacleHolder, Vector3 origin, Vector3 fwd, float length, int seed)
        {
            var side = Quaternion.Euler(0f, 90f, 0f) * fwd;
            // 1. the set's obstacles as boxes in (along, lateral, height)
            var obs = new List<Obst>();
            foreach (var c in obstacleHolder.GetComponentsInChildren<Collider>(true))
            {
                var pts = Corners(c); if (pts == null) continue;
                bool trip = c.GetComponentInParent<StumbleHazard>() != null;
                if (c.isTrigger && !trip) continue;
                float a0 = 1e9f, a1 = -1e9f, l0 = 1e9f, l1 = -1e9f, y0 = 1e9f, y1 = -1e9f;
                foreach (var p in pts)
                {
                    var d = p - origin; float a = Vector3.Dot(d, fwd), l = Vector3.Dot(d, side);
                    a0 = Mathf.Min(a0, a); a1 = Mathf.Max(a1, a); l0 = Mathf.Min(l0, l); l1 = Mathf.Max(l1, l); y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y);
                }
                var kind = trip ? Kind.Trip : y0 >= 1f ? Kind.Slide : y1 <= 1.35f ? Kind.Jump : Kind.Wall;
                obs.Add(new Obst { a0 = a0, a1 = a1, l0 = l0, l1 = l1, kind = kind });
            }
            int n = Mathf.FloorToInt(length / Spacing) + 1;
            var cell = new Kind[n, 3];
            for (int i = 0; i < n; i++)
                for (int ln = 0; ln < 3; ln++)
                {
                    float s = i * Spacing, cl = (ln - 1) * Lane; var worst = Kind.Clear;
                    foreach (var o in obs)
                    {
                        if (o.l1 <= cl - 1f || o.l0 >= cl + 1f) continue;
                        float m = o.kind == Kind.Wall ? 2f : o.kind == Kind.Trip ? 1f : .5f;
                        if (s >= o.a0 - m && s <= o.a1 + m && o.kind > worst) worst = o.kind;
                    }
                    cell[i, ln] = worst;
                }
            bool Clear(int i, int ln) { for (int k = i - 1; k <= i + 2; k++) if (k >= 0 && k < n && cell[k, ln] != Kind.Clear) return false; return true; }

            // 2. DP over (step, lane, run length)
            const int R = 12; const float INF = 1e9f;
            int runFree = length < 60f ? 3 : 7;   // a short street (Casa Real) swings every ~10 m, a long one every ~20 m
            var rng = new System.Random(seed);
            var noise = new float[n, 3]; for (int i = 0; i < n; i++) for (int ln = 0; ln < 3; ln++) noise[i, ln] = (float)rng.NextDouble() * .08f;
            float CellCost(int i, int ln) { var k = cell[i, ln]; return k == Kind.Wall ? INF : k == Kind.Trip ? 4f : k == Kind.Jump ? .2f : k == Kind.Slide ? .3f : 0f; }
            var dp = new float[n, 3, R + 1]; var from = new int[n, 3, R + 1];   // from = previous lane * 16 + previous run
            for (int i = 0; i < n; i++) for (int ln = 0; ln < 3; ln++) for (int r = 0; r <= R; r++) { dp[i, ln, r] = INF; from[i, ln, r] = -1; }
            for (int ln = 0; ln < 3; ln++) { float c = CellCost(0, ln); if (c < INF) dp[0, ln, 1] = c + noise[0, ln] + (ln == 1 ? 0f : .1f); }
            for (int i = 0; i + 1 < n; i++)
                for (int ln = 0; ln < 3; ln++)
                    for (int r = 1; r <= R; r++)
                    {
                        float cur = dp[i, ln, r]; if (cur >= INF) continue;
                        float stay = CellCost(i + 1, ln);
                        if (stay < INF)
                        {
                            int nr = Mathf.Min(R, r + 1); float v = cur + stay + noise[i + 1, ln] + .15f * Mathf.Max(0, nr - runFree);
                            if (v < dp[i + 1, ln, nr]) { dp[i + 1, ln, nr] = v; from[i + 1, ln, nr] = ln * 16 + r; }
                        }
                        if (r < 3) continue;
                        for (int d = -1; d <= 1; d += 2)
                        {
                            int to = ln + d; if (to < 0 || to > 2 || !Clear(i, ln) || !Clear(i, to)) continue;
                            float cc = CellCost(i + 1, to); if (cc >= INF) continue;
                            float v = cur + cc + noise[i + 1, to] + .8f;
                            if (v < dp[i + 1, to, 1]) { dp[i + 1, to, 1] = v; from[i + 1, to, 1] = ln * 16 + r; }
                        }
                    }
            float best = INF; int bl = 1, br = 1;
            for (int ln = 0; ln < 3; ln++) for (int r = 1; r <= R; r++) if (dp[n - 1, ln, r] < best) { best = dp[n - 1, ln, r]; bl = ln; br = r; }
            var lane = new int[n];
            if (best >= INF) { for (int i = 0; i < n; i++) lane[i] = 1; }
            else
            {
                int cl2 = bl, cr = br;
                for (int i = n - 1; i >= 0; i--) { lane[i] = cl2; int f = from[i, cl2, cr]; if (f < 0) break; cl2 = f / 16; cr = f % 16; }
            }

            // 3. lateral (a change eases over two coins), height (arcs over low obstacles, dip under slide-unders)
            var lat = new float[n]; for (int i = 0; i < n; i++) lat[i] = (lane[i] - 1) * Lane;
            int changes = 0;
            for (int i = 0; i + 1 < n; i++)
                if (lane[i] != lane[i + 1])
                {
                    float a = (lane[i] - 1) * Lane, b = (lane[i + 1] - 1) * Lane; lat[i] = Mathf.Lerp(a, b, .2f); lat[i + 1] = Mathf.Lerp(a, b, .8f); changes++; i++;
                }
            for (int k = holder.childCount - 1; k >= 0; k--) Object.DestroyImmediate(holder.GetChild(k).gameObject);
            var rot = Quaternion.LookRotation(fwd);
            int arcs = 0, dips = 0;
            for (int i = 0; i < n; i++)
            {
                float s = i * Spacing, y = BaseY; int near = Mathf.Clamp(Mathf.RoundToInt(lat[i] / Lane) + 1, 0, 2);
                foreach (var o in obs)
                {
                    if (o.l1 <= (near - 1) * Lane - 1f || o.l0 >= (near - 1) * Lane + 1f) continue;
                    float c = (o.a0 + o.a1) * .5f, d = Mathf.Abs(s - c);
                    if (o.kind == Kind.Jump) { float h = ArcHalf + (o.a1 - o.a0) * .5f; if (d < h) { y = Mathf.Max(y, BaseY + ArcHeight * (1f - (d / h) * (d / h))); arcs++; } }
                    else if (o.kind == Kind.Slide && d < 3f + (o.a1 - o.a0) * .5f) { y = Mathf.Min(y, SlideY); dips++; }
                }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder);
                go.name = "Coin_New";
                go.transform.SetPositionAndRotation(origin + fwd * s + side * lat[i] + Vector3.up * y, rot);
                if (go.GetComponent<HandPlacedItem>() == null) go.AddComponent<HandPlacedItem>();
            }
            return n + " coins, " + changes + " lane changes, " + obs.Count + " colliders, arc coins " + arcs + ", dip coins " + dips + (best >= INF ? " (NO FREE PATH: centre line)" : "");
        }
    }
}
#endif
