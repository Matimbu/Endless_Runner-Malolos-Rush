#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static MalolosRush.EditorTools.MalolosRoute;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Old Malolos (Spanish era) heritage street on the straight outer road (x -280, z 480 to -310): cobble road laid over the
    /// generated tiles, bahay na bato / stone houses / shophouses on the east side, a plastered wall with arched gates on the
    /// west, farol lamps, dirt-lane kantos, a short canal with a stone arch bridge behind the east row.
    /// Everything lives in one holder (_Environment/OldMalolos_v01), so deleting it undoes the whole street.
    /// Keeps an existing holder on Build Route; Tools/Malolos Rush/Dress Old Malolos re-lays it.
    /// Kit: Assets/MalolosRush/Art/RoadKit/OldMalolos (Blender: Town_Assets/OldMalolos_v01_claude_version).
    /// </summary>
    public static class OldMalolosDresser
    {
        public const string Root = "Assets/MalolosRush/Art/RoadKit/OldMalolos/";
        const float Walk = 8.4f, S0 = 40f, S1 = 500f;                 // along the outer road (m from its start corner)
        static readonly float[] LaneE = { 120f, 240f, 350f, 470f }, LaneW = { 120f, 385f };   // dirt lanes (kanto), s along road
        const float LaneHalf = 7.0f, BridgeLane = 240f, CanalOff = 8.3f + 36f;

        public const string Root2 = "Assets/MalolosRush/Art/RoadKit/OldMalolos2/";
        // east row (left of the runner): the first kit's houses
        static readonly (string key, float w, float off)[] RowE =
        {
            ("Old_ShopHouse", 12f, 5.9f), ("Old_StoneMansion", 13f, 5.9f), ("Old_BahayNaBato", 15f, 5.9f), ("Old_GableHouse", 14.2f, 9.5f),
            ("Old_ShopHouseB", 11f, 5.9f), ("Old_BahayStone", 16f, 5.9f), ("Old_WallGate", 10f, 5.9f), ("Old_BahayNaBato", 15f, 5.9f),
            ("Old_StoneMansion", 13f, 5.9f), ("Old_ShopHouse", 12f, 5.9f), ("Old_GableHouse", 14.2f, 9.5f), ("Old_BahayStone", 16f, 5.9f),
        };
        // west row (right of the runner): the v02 houses from DON's concept sheets: key, footprint width, facade offset from the road centre.
        // House C carries a 4 m garden fence in front of it, so it sits further back.
        static readonly (string key, float w, float off)[] Row =
        {
            ("Old2_HouseA", 10.8f, 6.0f), ("Old2_HouseD", 11.9f, 6.0f), ("Old2_HouseB", 13.7f, 6.0f), ("Old_WallGate", 10f, 5.9f),
            ("Old2_HouseA_Cream", 10.8f, 6.0f), ("Old2_HouseC", 15f, 10.0f), ("Old2_HouseD_Cream", 11.9f, 6.0f),
            ("Old2_HouseB_Cream", 13.7f, 6.0f), ("Old2_HouseA", 10.8f, 6.0f), ("Old_WallGate", 10f, 5.9f),
            ("Old2_HouseD", 11.9f, 6.0f), ("Old2_HouseB", 13.7f, 6.0f), ("Old2_HouseA_Cream", 10.8f, 6.0f), ("Old2_HouseD_Cream", 11.9f, 6.0f),
        };

        /// <summary>z range of the heritage street: no poles, wires, solar lights or grass verges inside it (DON, 25 Oct).</summary>
        public const float ZoneZ0 = -25f, ZoneZ1 = 455f;
        const string EarthPath = Root + "M_OldMalolos_Earth.mat", RimPath = Root + "M_OldMalolos_EarthRim.mat";

        static Material EarthMat(string path, Color col)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Smoothness", 0f);
            m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }
        public static Material EarthMaterial() => EarthMat(EarthPath, new Color(.62f, .47f, .31f));

        /// <summary>Packed-earth ground and no poles / solar lights / grass verges in the zone, without re-laying the street.</summary>
        [MenuItem("Tools/Malolos Rush/Old Malolos: Earth Ground And Clean Poles")]
        public static string EarthAndClean()
        {
            var env = GameObject.Find("_Environment").transform;
            var holder = env.Find("OldMalolos_v01");
            if (holder == null) return "Old Malolos holder missing\n";
            var old = holder.Find("Earth");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var g = new GameObject("Earth").transform;
            g.SetParent(holder, false);
            var core = EarthMaterial();
            var rim = EarthMat(RimPath, new Color(.50f, .45f, .26f));
            void Slab(string n, float x0, float x1, float z0, float z1, float top, Material m)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                c.name = n; Object.DestroyImmediate(c.GetComponent<Collider>());
                c.transform.SetParent(g, false);
                c.transform.position = new Vector3((x0 + x1) / 2, top - .05f, (z0 + z1) / 2);
                c.transform.localScale = new Vector3(x1 - x0, .1f, z1 - z0);
                c.GetComponent<Renderer>().sharedMaterial = m;
                c.isStatic = true;
            }
            // outer rim first (olive-brown, lower), then the earth core (brown) over it; the road stays on top at y = 0
            Slab("Rim", -360f, -150f, ZoneZ0 - 20f, ZoneZ1 + 20f, -.045f, rim);
            Slab("Core", -345f, -165f, ZoneZ0 - 5f, ZoneZ1 + 5f, -.03f, core);

            // the Backdrop tree clumps carry a green ground pad inside their mesh: cover each one in the zone with an earth patch
            int pads = 0;
            var bd = GameObject.Find("Backdrop");
            if (bd != null)
                foreach (Transform t in bd.transform)
                {
                    var p0 = t.position;
                    if (!t.name.Contains("TreeClump") || p0.x < -345f || p0.x > -150f || p0.z < ZoneZ0 - 15f || p0.z > ZoneZ1 + 15f) continue;
                    Transform lod = null;
                    foreach (var tr in t.GetComponentsInChildren<Transform>()) if (tr.name == "LOD0") { lod = tr; break; }
                    var mf = lod != null ? lod.GetComponent<MeshFilter>() : null;
                    if (mf == null || mf.sharedMesh == null) continue;
                    bool any = false; Vector3 lo = Vector3.zero, hi = Vector3.zero; float top = -9f;
                    foreach (var v in mf.sharedMesh.vertices)
                    {
                        var w = lod.TransformPoint(v);
                        if (w.y > p0.y + .15f) continue;
                        var l = t.InverseTransformPoint(w);
                        if (!any) { lo = hi = l; any = true; } else { lo = Vector3.Min(lo, l); hi = Vector3.Max(hi, l); }
                        top = Mathf.Max(top, w.y);
                    }
                    if (!any) continue;
                    var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    c.name = "PadCover";
                    Object.DestroyImmediate(c.GetComponent<Collider>());
                    c.transform.SetParent(g, false);
                    var centre = t.TransformPoint(new Vector3((lo.x + hi.x) / 2, 0, (lo.z + hi.z) / 2));
                    c.transform.SetPositionAndRotation(new Vector3(centre.x, top + .006f, centre.z), t.rotation);
                    c.transform.localScale = new Vector3(hi.x - lo.x + .8f, .02f, hi.z - lo.z + .8f);
                    c.GetComponent<Renderer>().sharedMaterial = core;
                    c.isStatic = true;
                    pads++;
                }

            int poles = 0, lights = 0, verges = 0;
            var leg = GameObject.Find("Leg_OuterRoad").transform;
            for (int i = leg.childCount - 1; i >= 0; i--)
            {
                var t = leg.GetChild(i);
                if (t.position.z < ZoneZ0 || t.position.z > ZoneZ1) continue;
                if (t.name.StartsWith("Side_ElectricPost")) { Object.DestroyImmediate(t.gameObject); poles++; }
                else if (t.name.StartsWith("Side_SolarStreetLight")) { Object.DestroyImmediate(t.gameObject); lights++; }
                else if (t.name == "Verge") { t.GetComponent<Renderer>().sharedMaterial = core; verges++; }
            }
            AssetDatabase.SaveAssets();
            string msg = $"Old Malolos earth: {poles} poles+wires, {lights} solar lights removed, {verges} verges turned to earth, {pads} tree pads covered\n";
            Debug.Log(msg);
            return msg;
        }

        [MenuItem("Tools/Malolos Rush/Dress Old Malolos")]
        public static void DressMenu() => Dress(GameObject.Find("_Environment").transform, true);

        /// <summary>Re-lays only the street surface (no-sidewalk cobbles), the lamps, the houses and the trees; lanes, canal,
        /// earth and back walls stay as they are.</summary>
        [MenuItem("Tools/Malolos Rush/Old Malolos: Re-lay Road Lamps Houses")]
        public static void RelayMenu() => Debug.Log(RelayStreet(GameObject.Find("_Environment").transform));

        public static string RelayStreet(Transform env)
        {
            var holder = env.Find("OldMalolos_v01");
            if (holder == null) return "Old Malolos holder missing\n";
            foreach (var n in new[] { "Road", "Props" })
            {
                var o = holder.Find(n);
                if (o != null) Object.DestroyImmediate(o.gameObject);
            }
            Transform gRoad = new GameObject("Road").transform, gProp = new GameObject("Props").transform;
            gRoad.SetParent(holder, false); gProp.SetParent(holder, false);
            Vector3 c = Corners[Lucero].p, d = LegDir(Lucero);
            var R = new Vector3(d.z, 0, -d.x);
            Vector3 L = -R;
            int tiles = 0, lamps = 0;
            for (float s = S0 - 10f; s < S1; s += 20f)
            {
                var t = Inst(Root, "Old_CobbleTileFlat", gRoad, c + d * (s + 10f) + Vector3.up * .02f, Quaternion.identity);
                if (t == null) continue;
                var b = new Bounds(); bool first = true;
                foreach (var r in t.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
                if (b.size.x > b.size.z) t.transform.rotation = Quaternion.Euler(0, 90, 0);
                tiles++;
            }
            for (float s = S0 + 10f; s < S1; s += 40f)
            {
                if (!InLane(s, LaneE)) { Inst(Root, "Old_Farol", gProp, c + d * s + L * 5.3f, Quaternion.LookRotation(-L)); lamps++; }
                if (!InLane(s + 20f, LaneW)) { Inst(Root, "Old_Farol", gProp, c + d * (s + 20f) + R * 5.3f, Quaternion.LookRotation(-R)); lamps++; }
            }
            // the generated road tiles under the cobbles keep their colliders but lose their (sidewalk-bearing) visuals
            int hidden = 0;
            var leg = GameObject.Find("Leg_OuterRoad");
            if (leg != null)
                foreach (Transform tile in leg.transform)
                {
                    if (!tile.name.StartsWith("RoadTile_") || tile.position.z < ZoneZ0 || tile.position.z > ZoneZ1) continue;
                    foreach (Transform ch in tile) if (ch.gameObject.activeSelf) { ch.gameObject.SetActive(false); hidden++; }
                }
            return $"Old Malolos street: {tiles} cobble tiles, {lamps} lamps, {hidden} old road visuals hidden. " + SwapHousesAndTrees(env);
        }

        static GameObject Inst(string root, string key, Transform parent, Vector3 pos, Quaternion rot)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{root}{key}/Prefabs/{key}.prefab");
            if (pf == null) { Debug.LogError("Missing Old Malolos piece " + key); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            go.transform.SetPositionAndRotation(pos, rot);
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            return go;
        }

        /// <summary>Re-lays only the east house row (v02 houses) and the trees; the road, lanes, walls, canal and earth stay as they are.</summary>
        [MenuItem("Tools/Malolos Rush/Old Malolos: Swap v02 Houses And Trees")]
        public static void SwapMenu() => Debug.Log(SwapHousesAndTrees(GameObject.Find("_Environment").transform));

        public static string SwapHousesAndTrees(Transform env)
        {
            var holder = env.Find("OldMalolos_v01");
            if (holder == null) return "Old Malolos holder missing\n";
            foreach (var n in new[] { "Houses_East", "Trees" })
            {
                var o = holder.Find(n);
                if (o != null) Object.DestroyImmediate(o.gameObject);
            }
            Transform gHouse = new GameObject("Houses_East").transform, gTree = new GameObject("Trees").transform;
            gHouse.SetParent(holder, false); gTree.SetParent(holder, false);
            Vector3 c = Corners[Lucero].p, d = LegDir(Lucero);
            var R = new Vector3(d.z, 0, -d.x);
            Vector3 L = -R;
            int houses = 0, huts = 0, trees = 0;

            // ---- east side (left): the first kit's houses, facades toward the road; gaps for the lanes
            float cur = S0; int ri = 0;
            while (cur < S1)
            {
                var (key, w, off) = RowE[ri % RowE.Length];
                if (InLane(cur + w / 2, LaneE, LaneHalf, w / 2)) { cur += 2f; continue; }
                if (cur + w > S1) break;
                bool gate = key.Contains("WallGate");
                float spanE = gate ? w : w + 2.6f;   // a house is stretched along the road to fill its gap to the next one
                var he = Inst(Root, key, gHouse, c + d * (cur + spanE / 2) + L * off, Quaternion.LookRotation(-L));
                if (he != null && !gate) he.transform.localScale = new Vector3(spanE / w, 1f, 1f);
                ri++;
                cur += w + 2.6f;
                if (ri % 3 == 0 && !InLane(cur - 6f, LaneE, LaneHalf, 8f) && huts < 6)
                { Inst(Root, "Old_NipaHut", gHouse, c + d * (cur - w / 2 - 3f) + L * (Walk + 20f), Quaternion.LookRotation(-L)); huts++; }
            }

            // ---- west side (right): the v02 houses. Old Backdrop tree clumps in the house band are switched off, not deleted:
            // Tools > Malolos Rush > Old Malolos: Restore Backdrop Trees turns them back on.
            var oldWest = holder.Find("Houses_West");
            if (oldWest != null) Object.DestroyImmediate(oldWest.gameObject);
            var gWest = new GameObject("Houses_West").transform; gWest.SetParent(holder, false);
            var oldW = holder.Find("Walls_West");
            if (oldW != null) Object.DestroyImmediate(oldW.gameObject);
            int hidden = 0;
            var bd0 = GameObject.Find("Backdrop");
            if (bd0 != null)
                foreach (Transform t in bd0.transform)
                {
                    var q = t.position;
                    if (t.gameObject.activeSelf && t.name.Contains("TreeClump") && q.x < -283f && q.x > -314f && q.z > ZoneZ0 - 10f && q.z < ZoneZ1 + 10f)
                    { t.gameObject.SetActive(false); hidden++; }
                }
            float wcur = S0; int wi = 0;
            while (wcur < S1)
            {
                var (key, w, off) = Row[wi % Row.Length];
                if (InLane(wcur + w / 2, LaneW, LaneHalf, w / 2)) { wcur += 2f; continue; }
                if (wcur + w > S1) break;
                bool v1 = key.StartsWith("Old_");
                bool gateW = key.Contains("WallGate");
                float spanW = gateW ? w : w + 3.2f;
                var hw2 = Inst(v1 ? Root : Root2, key, gWest, c + d * (wcur + spanW / 2) + R * off, Quaternion.LookRotation(-R));
                if (hw2 != null && !gateW) hw2.transform.localScale = new Vector3(spanW / w, 1f, 1f);
                if (!v1) houses++;
                wi++;
                wcur += w + 3.2f;
            }

            // ---- no far perimeter walls any more (DON, 26 Oct). Cheap flat house fronts close the end of each side lane instead,
            // so the gaps read as streets with buildings behind them (about 300 triangles each from a distance).
            foreach (var oldName in new[] { "BackWalls", "Facades", "Flats", "EndArch" })
            {
                var oldG = holder.Find(oldName);
                if (oldG != null) Object.DestroyImmediate(oldG.gameObject);
            }
            var gFac = new GameObject("Facades").transform; gFac.SetParent(holder, false);
            int walls = 0;
            string[] fronts = { "Old2_FacadeA", "Old2_FacadeB" };
            for (int i = 0; i < LaneE.Length; i++)
            {
                if (LaneE[i] == BridgeLane) continue;   // that lane ends at the canal
                Inst(Root2, fronts[i % 2], gFac, c + d * LaneE[i] + L * 29.2f, Quaternion.LookRotation(-L)); walls++;
            }
            for (int i = 0; i < LaneW.Length; i++)
            {
                Inst(Root2, fronts[(i + 1) % 2], gFac, c + d * LaneW[i] + R * 29.2f, Quaternion.LookRotation(-R)); walls++;
            }

            // ---- flat illusion houses (2 triangles each): a picture of a real house stood behind both sides of every gap,
            // so the camera sees a building there instead of bare earth. The lane itself stays clear.
            var gFlat = new GameObject("Flats").transform; gFlat.SetParent(holder, false);
            int flatCount = 0;
            var picks = OldMalolosFlatBuilder.Flats;
            void Flat(float lane, int side, Vector3 n, int idx)
            {
                var f = picks[idx % picks.Length];
                float s = lane + side * (3.6f + f.w / 2f);
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(OldMalolosFlatBuilder.PrefabPath(f.key));
                if (pf == null) { Debug.LogError("Missing flat " + f.key + ": run Build Flat Houses"); return; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, gFlat);
                go.transform.SetPositionAndRotation(c + d * s + n * 14.5f, Quaternion.LookRotation(-n));
                foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
                flatCount++;
            }
            int fi = 0;
            foreach (var l in LaneE) if (l != BridgeLane) { Flat(l, -1, L, fi++); Flat(l, 1, L, fi++); }
            foreach (var l in LaneW) { Flat(l, -1, R, fi++); Flat(l, 1, R, fi++); }

            // ---- a flat house behind every wall gate (a gate with bare earth behind it looks like a stage prop), and one behind
            // each open stretch of the east and west rows
            string[] backs = { "Old2_HouseB_Cream", "Old2_HouseA", "Old2_HouseD_Cream", "Old2_HouseB" };
            int bi = 0;
            void Back(Transform row, Vector3 n, float extra)
            {
                foreach (Transform t in row)
                {
                    if (!t.name.StartsWith("Old_WallGate")) continue;
                    var pf = AssetDatabase.LoadAssetAtPath<GameObject>(OldMalolosFlatBuilder.PrefabPath(backs[bi++ % backs.Length]));
                    if (pf == null) continue;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, gFlat);
                    Vector3 pos = t.position + n * extra;
                    go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(-n));
                    foreach (var tr in go.GetComponentsInChildren<Transform>()) tr.gameObject.isStatic = true;
                    flatCount++;
                }
            }
            Back(gHouse, L, 8.5f);
            Back(gWest, R, 8.5f);

            // ---- gateway arch closing the south end of the street, so the modern road beyond reads as "outside the old town"
            var gArch = new GameObject("EndArch").transform; gArch.SetParent(holder, false);
            // the welcome arch stands at the NORTH entrance (the runner arrives heading south), facing the runner; a second one
            // frames the south exit
            foreach (float sa in new[] { S0 - 8f, S1 - 4f })
            {
                var ar = Inst(Root2, "Old2_StreetArch", gArch, c + d * sa, Quaternion.LookRotation(-d));
                if (ar != null) ar.transform.localScale = new Vector3(1f, .78f, 1f);   // a little lower (DON, 26 Oct)
            }
            walls += 2;

            // ---- trees: green against the brown earth and the grey cobbles
            var rnd = new System.Random(26);
            string[] kinds = { "Old2_TreeMango", "Old2_TreeShade", "Old2_TreePalm", "Old2_TreeMangoB", "Old2_TreeShade" };
            void Tree(float s, Vector3 n, float off, string key = null)
            {
                key = key ?? kinds[rnd.Next(kinds.Length)];
                float sc = .9f + (float)rnd.NextDouble() * .3f;
                var t = Inst(Root2, key, gTree, c + d * s + n * off, Quaternion.Euler(0, rnd.Next(360), 0));
                if (t != null) { t.transform.localScale = Vector3.one * sc; trees++; }
            }
            bool NearCanal(float s) => Mathf.Abs(s - BridgeLane) < 55f;
            // east back yards (behind the huts), clear of the canal and the lanes
            for (float s = S0 + 12f; s < S1 - 8f; s += 22f + (float)rnd.NextDouble() * 10f)
            {
                if (InLane(s, LaneE, LaneHalf + 5f)) continue;
                float off = 33f + (float)rnd.NextDouble() * 4f;
                if (NearCanal(s) && off > 36f) off = 33f;
                Tree(s, L, off);
            }
            // flanking each east lane mouth
            foreach (var l in LaneE)
                foreach (int sg in new[] { -1, 1 })
                {
                    if (l == BridgeLane) continue;
                    Tree(l + sg * 4.4f, L, 11.5f, "Old2_TreeShade");
                }
            foreach (var l in LaneW)
                foreach (int sg in new[] { -1, 1 })
                    Tree(l + sg * 4.4f, R, 11.5f, "Old2_TreeShade");
            // both banks of the canal, leaving the bridge clear
            for (float s = BridgeLane - 48f; s <= BridgeLane + 48f; s += 16f)
            {
                if (Mathf.Abs(s - BridgeLane) < 9f) continue;
                Tree(s + (float)rnd.NextDouble() * 4f, L, CanalOff - 6f, rnd.Next(2) == 0 ? "Old2_TreeShade" : "Old2_TreeMango");
                Tree(s + (float)rnd.NextDouble() * 4f, L, CanalOff + 6.5f, "Old2_TreePalm");
            }
            // west back yards, only where no old Backdrop tree clump still stands
            var clumps = new List<Vector3>();
            var bd = GameObject.Find("Backdrop");
            if (bd != null) foreach (Transform t in bd.transform) if (t.name.Contains("TreeClump") && t.gameObject.activeSelf) clumps.Add(t.position);
            for (float s = S0 + 8f; s < S1 - 6f; s += 24f + (float)rnd.NextDouble() * 8f)
            {
                if (InLane(s, LaneW, LaneHalf + 6f)) continue;
                float off = 27f + (float)rnd.NextDouble() * 5f;
                var p = c + d * s + R * off;
                bool taken = false;
                foreach (var q in clumps) if ((new Vector2(q.x, q.z) - new Vector2(p.x, p.z)).magnitude < 9f) { taken = true; break; }
                if (!taken) Tree(s, R, off, rnd.Next(3) == 0 ? "Old2_TreePalm" : "Old2_TreeMango");
            }
            int pruned = PruneHiddenTrees(holder, c, d);
            trees -= pruned;
            return $"Old Malolos: {houses} v02 houses west, v01 row east, {huts} huts, {trees} trees, {walls} lane-end fronts, {flatCount} flat houses, {hidden} old tree clumps switched off, {pruned} unseen trees removed\n";
        }

        [MenuItem("Tools/Malolos Rush/Old Malolos: Restore Backdrop Trees")]
        public static void RestoreTrees()
        {
            int n = 0;
            var bd = GameObject.Find("Backdrop");
            if (bd != null)
                foreach (Transform t in bd.transform)
                    if (!t.gameObject.activeSelf && t.name.Contains("TreeClump") && t.position.x < -283f && t.position.x > -314f && t.position.z > ZoneZ0 - 10f && t.position.z < ZoneZ1 + 10f)
                    { t.gameObject.SetActive(true); n++; }
            Debug.Log("Old Malolos: " + n + " Backdrop tree clumps switched back on");
        }

        /// <summary>Deletes every tree the runner camera can never see: a tree stays only if some camera position along the street
        /// (3.9 m up, 5.8 m behind the runner, 12 deg down, portrait 60 deg) has it inside the view cone with a clear line
        /// to its canopy (house, front and cut-out boxes block the line). Saves draw calls.</summary>
        static int PruneHiddenTrees(Transform holder, Vector3 c, Vector3 d)
        {
            var gTrees = holder.Find("Trees");
            if (gTrees == null) return 0;
            var blockers = new List<Bounds>();
            foreach (var n in new[] { "Houses_East", "Houses_West", "Facades", "Flats", "EndArch" })
            {
                var g = holder.Find(n);
                if (g == null) continue;
                foreach (Transform t in g)
                {
                    var rs = t.GetComponentsInChildren<Renderer>();
                    if (rs.Length == 0) continue;
                    var b = rs[0].bounds;
                    foreach (var r in rs) b.Encapsulate(r.bounds);
                    b.Expand(new Vector3(-.4f, -.4f, -.4f));
                    blockers.Add(b);
                }
            }
            var camGo = new GameObject("TmpPruneCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 60f; cam.aspect = .5625f; cam.nearClipPlane = .3f; cam.farClipPlane = 250f;
            var camPos = new List<Vector3>(); var camRot = new List<Quaternion>();
            var look = Quaternion.LookRotation(d, Vector3.up) * Quaternion.Euler(12f, 0f, 0f);
            for (float s = -10f; s <= 520f; s += 6f) { camPos.Add(c + d * (s - 5.8f) + Vector3.up * 3.9f); camRot.Add(look); }
            int removed = 0;
            for (int i = gTrees.childCount - 1; i >= 0; i--)
            {
                var tr = gTrees.GetChild(i);
                bool seen = false;
                foreach (float h in new[] { 3.5f, 6.5f })
                {
                    Vector3 p = tr.position + Vector3.up * h;
                    for (int k = 0; k < camPos.Count && !seen; k++)
                    {
                        cam.transform.SetPositionAndRotation(camPos[k], camRot[k]);
                        var planes = GeometryUtility.CalculateFrustumPlanes(cam);
                        if (!GeometryUtility.TestPlanesAABB(planes, new Bounds(p, Vector3.one * 2f))) continue;
                        Vector3 dir = p - camPos[k]; float len = dir.magnitude; var ray = new Ray(camPos[k], dir / len);
                        bool blocked = false;
                        foreach (var b in blockers)
                            if (b.IntersectRay(ray, out float dist) && dist < len - 1f) { blocked = true; break; }
                        if (!blocked) seen = true;
                    }
                    if (seen) break;
                }
                if (!seen) { Object.DestroyImmediate(tr.gameObject); removed++; }
            }
            Object.DestroyImmediate(camGo);
            return removed;
        }

        static bool InLane(float s, float[] lanes, float half = LaneHalf, float pad = 0f)
        {
            foreach (var l in lanes) if (s > l - half - pad && s < l + half + pad) return true;
            return false;
        }

        public static string Dress(Transform env, bool force = false)
        {
            var old = env.Find("OldMalolos_v01");
            if (old != null && !force) return $"Old Malolos: kept as edited ({old.childCount} groups)\n";
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var holder = new GameObject("OldMalolos_v01").transform;
            holder.SetParent(env, false);
            Transform Grp(string n) { var g = new GameObject(n).transform; g.SetParent(holder, false); return g; }
            Transform gRoad = Grp("Road"), gLane = Grp("Lanes"), gHouse = Grp("Houses_East"), gWall = Grp("Walls_West"), gProp = Grp("Props"), gCanal = Grp("Canal");

            Vector3 c = Corners[Lucero].p, d = LegDir(Lucero);
            var R = new Vector3(d.z, 0, -d.x);     // runner's right: west
            Vector3 L = -R;                        // east
            int count = 0;

            GameObject Load(string key) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}{key}/Prefabs/{key}.prefab");
            GameObject Make(string key, Transform parent, Vector3 pos, Quaternion rot)
            {
                var pf = Load(key);
                if (pf == null) { Debug.LogError("Missing Old Malolos piece " + key); return null; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
                go.transform.SetPositionAndRotation(pos, rot);
                foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
                count++;
                return go;
            }
            GameObject Put(string key, Transform parent, float s, Vector3 n, float off) =>
                Make(key, parent, c + d * s + n * off, Quaternion.LookRotation(-n));
            bool LongOnX(GameObject go)
            {
                var b = new Bounds(); bool first = true;
                foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
                return b.size.x > b.size.z;
            }

            // ---- cobble road over the generated tiles (visual only; their colliders carry the runner)
            for (float s = S0 - 10f; s < S1; s += 20f)
            {
                var t = Make("Old_CobbleTileFlat", gRoad, c + d * (s + 10f) + Vector3.up * .02f, Quaternion.identity);
                if (t != null && LongOnX(t)) t.transform.rotation = Quaternion.Euler(0, 90, 0);
            }

            // ---- dirt lanes (kanto): from the pavement edge outward, looks only
            void Lane(float s, Vector3 n, int tiles)
            {
                for (int i = 0; i < tiles; i++)
                {
                    var t = Make("Old_DirtLane", gLane, c + d * s + n * (8.3f + 10f + 20f * i) + Vector3.up * .02f, Quaternion.identity);
                    if (t != null && !LongOnX(t)) t.transform.rotation = Quaternion.Euler(0, 90, 0);
                }
            }
            foreach (var s in LaneE) Lane(s, L, s == BridgeLane ? 2 : 1);
            foreach (var s in LaneW) Lane(s, R, 1);

            // ---- canal behind the east row, with the stone arch bridge carrying the east lane at BridgeLane
            for (float s = BridgeLane - 50f; s <= BridgeLane + 50f; s += 20f)
            {
                var t = Make("Old_Canal", gCanal, c + d * s + L * CanalOff, Quaternion.identity);
                if (t != null && LongOnX(t)) t.transform.rotation = Quaternion.Euler(0, 90, 0);
            }
            var br = Make("Old_ArchBridge", gCanal, c + d * BridgeLane + L * CanalOff + Vector3.up * .02f, Quaternion.LookRotation(L));
            if (br != null) br.transform.localScale = new Vector3(.6f, 1f, 1f);

            // ---- west side: plastered wall with arched gates (the existing trees and backdrop houses stay behind it)
            float wcur = S0 + 5f; int wi = 0;
            while (wcur + 10f < S1)
            {
                if (InLane(wcur + 5f, LaneW, LaneHalf, 5f)) { wcur += 2f; continue; }
                Put(wi % 5 == 3 ? "Old_WallGate" : "Old_Wall10", gWall, wcur + 5f, R, Walk + .5f);
                wcur += 10f; wi++;
            }

            // ---- farol lamps both sides, between the existing posts
            for (float s = S0 + 10f; s < S1; s += 40f)
            {
                if (!InLane(s, LaneE)) Put("Old_Farol", gProp, s, L, 5.3f);
                if (!InLane(s + 20f, LaneW)) Put("Old_Farol", gProp, s + 20f, R, 5.3f);
            }

            string msg = $"Old Malolos: {count} pieces\n" + SwapHousesAndTrees(env);
            Debug.Log(msg);
            return msg;
        }
    }
}
#endif
