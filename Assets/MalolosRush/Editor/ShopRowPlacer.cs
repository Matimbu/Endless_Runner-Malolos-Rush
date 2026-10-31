#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static MalolosRush.EditorTools.MalolosRoute;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Dresses the route with the Road_Kit frontages (all under "_Environment/Roads/RoadKit_Shops", rebuilt on re-run):
    ///  - MacArthur straight (Zone0, runs +Z): RIGHT side (+X) = buildings, spaced with breathing gaps;
    ///    LEFT side (-X) = the NSCR railway viaduct and the blue construction fence, softened by rows of talisay
    ///    trees with hedges, tidy stall rows, the LUNGSOD NG MALOLOS waiting shed opposite Robinzons, and the new
    ///    green-canopied footbridge (it replaces the old Robinzons_FootBridge model, which is switched off).
    ///    The creek under the Catmon Bridge tile gets water and banks; trees continue left of the flyover.
    ///  - Paseo del Congreso (turn left at z = 455, runs -X): right side (+Z) starts with Puregaling Jr. at the
    ///    corner, then Kalito's Sizzling House, then more shops until a landmark blocks the way. The electric
    ///    posts in front of Puregaling are switched off so the corner stays clean.
    /// Skips crossings, the footbridge, the flyover and anything already occupying a spot.
    /// Menu: Tools/Malolos Rush/Place Shop Rows.
    /// </summary>
    public static class ShopRowPlacer
    {
        const string Kit = "Assets/MalolosRush/Art/RoadKit/";
        static readonly string[] RightPool = { "Shop_MalolosFamilyClinic", "Shop_GulongNgPalad", "Shop_BotikaNiAlingNena",
            "Shop_AlabCollegeStrip", "Shop_SanglaGanda", "Shop_PandesalPanalo", "Shop_StarLightMall", "Shop_ManokMoTo",
            "Shop_IlawMoAutoElectrical", "Shop_Motorlandiya", "Shop_BufecaBuilding", "Shop_BibingkaNiLola" };
        // right side: STI College at the start, Robinzons, the crossings, the Catmon creek, then up to the Paseo junction
        static (float a, float b)[] BaseSkipZ => new[] { (SchoolZ + 15f + CornerClusterLen, 22f),   // bukid from the corner cluster to past STI (DON, 21 Oct)
            (RobinzonsCenterZ - 83f, RobinzonsCenterZ + 82f),
            (CrossingZ[1] - 10f, CrossingZ[1] + 10f), (CrossingZ[2] - 10f, CrossingZ[2] + 10f), (CatmonZ - 10f, CatmonZ + 10f),
            (KantoZ - 10f, KantoZ + 10f), (RightEnd, 9999f) };   // the side street (kanto) at the direction sign
        const float RightEnd = PaseoZ - 14f;
        static List<(float a, float b)> SkipZ;
        const float FrontOff = 15.6f, Gap = 4.5f;
        const float ShedFront = 8.9f;                         // LUNGSOD NG MALOLOS shed, front just behind the sidewalk
        const float TreeX = 16.5f;
        // Malolos Crossing (beside the flyover): the southbound service road + walk end at x -22.8, so the fence
        // moves out to -23.1 and the talisay trees stand behind it, under the NSCR viaduct
        const float CrossFenceX = 23.1f, CrossTreeX = 31f, SideStreetZ0 = FlyoverZ - 25.9f, SideStreetZ1 = FlyoverZ - 12.9f;
        const float PaseoZ0 = PaseoZ - 15f, PaseoZ1 = PaseoZ + 15f;   // Paseo del Congreso crosses under the viaduct here
        // Puregaling starts past the viaduct and the side road beside it (Street View: Puregold, a road, then the NSCR
        // viaduct with stalls under it - moved 12 m west for that road, user 19 Oct)
        const float PaseoRightStartX = -43.5f;

        [MenuItem("Tools/Malolos Rush/Place Shop Rows")]
        public static void Menu() => Place(false);
        public static void Run() => Place(true);

        static Transform holder;
        static List<Bounds> blockers;
        static StringBuilder log;

        static void Place(bool batch)
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/GamePlay.unity", OpenSceneMode.Single);
            var roads = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).First(t => t.name == "Roads");
            var old = roads.Find("RoadKit_Shops");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            // the old Robinzons footbridge model makes way for the new one (switched off, not deleted)
            var oldBridge = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(t => t.name == "Robinzons_FootBridge");
            if (oldBridge != null) oldBridge.gameObject.SetActive(false);
            foreach (var p in roads.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Side_ElectricPost")))
                p.gameObject.SetActive(true);                     // re-enable posts a previous run hid
            holder = new GameObject("RoadKit_Shops").transform;
            holder.SetParent(roads, false);
            var backdrop = roads.parent.Find("Backdrop");            // Fill Ground rebuilds it around the shops afterwards
            blockers = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(r => !r.transform.IsChildOf(roads) && (backdrop == null || !r.transform.IsChildOf(backdrop)) && r.bounds.size.y > .5f)
                .Select(r => r.bounds).ToList();
            log = new StringBuilder();
            int n = 0;
            // Catmon Bridge (Build Route lays its tile at CatmonZ): nothing stands over the creek
            SkipZ = BaseSkipZ.ToList();
            float bz0 = CatmonZ - 7.5f, bz1 = CatmonZ + 7.5f;
            bool catmon = true;
            Creek(holder, bz0, bz1);
            log.AppendLine($"creek under the Catmon Bridge z {bz0:F1}..{bz1:F1}");

            // ---- MacArthur, right side: buildings
            float z = SchoolZ + 15f; int k = 0;
            var used = new HashSet<string>();
            while (z < RightEnd)
            {
                var sk = SkipZ.FirstOrDefault(s => z >= s.a && z < s.b);
                if (sk.b > 0 && z >= sk.a && z < sk.b) { z = sk.b; continue; }
                // the whole frontage must fit before the next gap: take the next shop in the pool that does
                float room = SkipZ.Where(s => s.a > z).Select(s => s.a).DefaultIfEmpty(RightEnd).Min() - z;
                GameObject go = null; float len = 0; int pick = 0;
                for (int pass = 0; pass < 2 && go == null; pass++)          // shops not used yet first, then repeats
                    for (int m = 0; m < RightPool.Length && go == null; m++)
                    {
                        string key = RightPool[(k + m) % RightPool.Length];
                        if (pass == 0 && used.Contains(key)) continue;
                        var g = Spawn(key, Quaternion.Euler(0, -90, 0), out float l);
                        if (l <= room) { go = g; len = l; pick = m; used.Add(key); } else Object.DestroyImmediate(g);
                    }
                if (go == null) { z += 4f; continue; }
                // the road widens on the right before the flyover: those frontages step out with it
                go.transform.position = new Vector3(FrontOff + (z + len > WidenZ0 ? Wide + NorthX : 0f), 0, z + len / 2);
                if (!Accept(go, false)) { z += 4f; continue; }
                log.AppendLine($"R  {go.name} z {z:F0}..{z + len:F0}");
                z += len + Gap; k += pick + 1; n++;
            }
            // ---- MacArthur, left side: railway viaduct + construction fence (no fence over the creek)
            for (float vz = SchoolZ - 30f; vz <= NorthEndZ; vz += 20f)
            {
                // over Paseo del Congreso and School Rd the viaduct spans without a pier (the deck-only piece)
                bool overSchool = Mathf.Abs(vz - SchoolZ) < 15f;
                bool overPaseo = (vz > PaseoZ0 && vz < PaseoZ1) || overSchool;
                var via = Spawn(overPaseo ? "Side_RailViaductDeck" : "Side_RailViaduct", Quaternion.identity, out _);
                via.transform.position = new Vector3(-25f, 0, vz);
                if (Accept(via, false, false)) n++;
                if (vz > PaseoZ0 || vz < SchoolZ + 15f) continue;   // only along the run itself
                bool overCreek = catmon && vz + 10f > bz0 && vz - 10f < bz1;
                bool overSideStreet = vz + 10f > SideStreetZ0 && vz - 10f < SideStreetZ1;
                var fence = Spawn("Side_ConstructionFence", Quaternion.identity, out _);
                fence.transform.position = new Vector3(vz > SideStreetZ1 ? -CrossFenceX : -21f, 0, vz);
                if (Accept(fence, overCreek || overSideStreet, false)) n++;
            }
            // the footbridge now lives in the Robinzons zone prefab (ZoneRoad), so it moves with the block (user, 19 Oct);
            // keep shop rows clear of it
            var rzSite = GameObject.Find("12_Robinzons_Malolos_Site");
            var zoneFb = rzSite != null ? rzSite.transform.Find("ZoneRoad/Footbridge_Malolos") : null;
            if (zoneFb != null) blockers.Add(Bounds(zoneFb.gameObject));
            // waiting shed opposite Robinzons, just BEFORE the footbridge (as on R-9), front at the sidewalk edge
            // the LUNGSOD NG MALOLOS waiting shed now lives in the Robinzons zone prefab (ZoneRoad), so it moves with the block (user, 19 Oct)
            // tidy stall rows (one opposite Robinzons by Fausta Rd)
            foreach (var sz in StallZ)
            {
                var st = Spawn("Shop_RoadsideStalls", Quaternion.Euler(0, 90, 0), out float len);
                st.transform.position = new Vector3(-FrontOff, 0, sz);
                if (Accept(st, false)) { n++; log.AppendLine($"L  stalls z {sz - len / 2:F0}..{sz + len / 2:F0}"); }
            }
            // talisay trees + hedge in front of the fence wherever the verge is free
            for (float tz = SchoolZ + 20f; tz <= FlyoverZ - 30f; tz += 20f)
            {
                bool overCreek = catmon && tz + 10f > bz0 - 1 && tz - 10f < bz1 + 1;
                var tr = Spawn("Side_TalisayTrees", Quaternion.identity, out _);
                tr.transform.position = new Vector3(-TreeX, 0, tz);
                if (Accept(tr, overCreek)) { n++; log.AppendLine($"T  trees z {tz:F0}"); }
            }
            // green trees left of the flyover: behind the fence of the southbound service road, up to the Paseo turn
            for (float tz = FlyoverZ + 9f; tz <= PaseoZ - 25f; tz += 20f)
            {
                var tr = Spawn("Side_TalisayTrees", Quaternion.identity, out _);
                tr.transform.position = new Vector3(-CrossTreeX, 0, tz);
                if (Accept(tr, false)) { n++; log.AppendLine($"T  flyover trees z {tz:F0}"); }
            }
            // ---- Paseo del Congreso, right side (+Z), running -X from the corner
            float x = PaseoRightStartX; k = 0;
            var seq = new List<string> { "Shop_PuregalingJr", "Shop_KalitosSizzlingHouse" };
            Bounds? corner = null;
            int fails = 0;
            while (x > -100f && fails < 8)
            {
                string key = k < seq.Count ? seq[k] : RightPool[(k + 3) % RightPool.Length];
                var go = Spawn(key, Quaternion.Euler(0, 180, 0), out float len, alongX: true);
                go.transform.position = new Vector3(x - len / 2, 0, PaseoZ + FrontOff);
                if (!Accept(go, false)) { x -= 4f; fails++; continue; }
                if (k == 0) corner = Bounds(go);
                log.AppendLine($"P  {go.name} x {x:F0}..{x - len:F0}");
                x -= len + Gap; k++; n++; fails = 0;
            }
            // ---- Paseo left side (-Z): the food stall row right before the Catmon creek bridge (Street View 19 Oct:
            // Alison's / HeiHei / Chooks to Go). Stand-in kit piece until a proper stall row is modelled.
            {
                var fs = Spawn("Shop_RoadsideStalls", Quaternion.identity, out float flen, alongX: true);
                float fx = PaseoBridgeX + PaseoBridgeLen / 2 + 2f + flen / 2;
                fs.transform.position = new Vector3(fx, 0, PaseoZ - FrontOff);
                if (Accept(fs, false)) { n++; log.AppendLine($"P  food stalls x {fx + flen / 2:F0}..{fx - flen / 2:F0}"); }
            }
            // clean corner: hide the electric posts in front of Puregaling Jr.
            if (corner.HasValue)
            {
                var c = corner.Value;
                foreach (var p in roads.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Side_ElectricPost")).ToList())
                    if (p != null && p.position.x <= c.max.x + 4 && p.position.x >= c.min.x - 4 && p.position.z > PaseoZ && p.position.z < PaseoZ + 20f)
                    { log.AppendLine($"removed post at {p.position:F0}"); Object.DestroyImmediate(p.gameObject); }   // user: remove, don't just hide
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/shop_rows.txt", log.ToString());
            Debug.Log("SHOPS_PLACED " + n);
            if (batch) EditorApplication.Exit(0);
        }

        /// <summary>Creek water and earth banks under the Catmon Bridge tile (the tile has no verge there).</summary>
        static void Creek(Transform parent, float z0, float z1)
        {
            var water = Mat("M_Creek_Water", new Color(.33f, .53f, .52f), .8f);
            var bank = Mat("M_Creek_Bank", new Color(.42f, .55f, .27f), .1f);
            void Cube(string name, Vector3 c, Vector3 s, Material m)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name = name;
                Object.DestroyImmediate(g.GetComponent<Collider>());
                g.transform.SetParent(parent, false);
                g.transform.position = c;
                g.transform.localScale = s;
                g.GetComponent<Renderer>().sharedMaterial = m;
                g.isStatic = true;
            }
            Cube("CreekWater", new Vector3(0, -3.1f, (z0 + z1) / 2), new Vector3(90f, .1f, z1 - z0 + 1f), water);
            foreach (float s in new[] { -1f, 1f })
            {
                float zb = s < 0 ? z0 : z1;
                Cube("CreekBank", new Vector3(0, -1.65f, zb - s * .3f), new Vector3(90f, 3f, .6f), bank);
            }
        }

        static Material Mat(string name, Color c, float smooth)
        {
            string p = Kit + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")) { color = c };
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            AssetDatabase.CreateAsset(m, p);
            return m;
        }

        /// <summary>Instantiates a kit prefab at the origin with rotation; len = its length along the road.</summary>
        static GameObject Spawn(string key, Quaternion rot, out float len, bool alongX = false)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{Kit}{key}/Prefabs/{key}.prefab");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, holder);
            go.transform.SetPositionAndRotation(Vector3.zero, rot);
            var b = Bounds(go);
            len = alongX ? b.size.x : b.size.z;
            return go;
        }

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static bool Accept(GameObject go, bool forceReject, bool block = true)
        {
            var b = Bounds(go);
            var test = new Bounds(b.center, b.size * .95f);
            if (forceReject || (block && blockers.Any(x => x.Intersects(test))))
            {
                Object.DestroyImmediate(go);
                return false;
            }
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            if (block) blockers.Add(test);
            return true;
        }
    }
}
#endif
