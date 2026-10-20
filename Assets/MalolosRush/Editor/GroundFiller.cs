#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Fills the empty ground around the Malolos loop (rebuilt on re-run under "_Environment/Backdrop"):
    ///  - a ground surface under the whole map (with a cut-out over the Catmon creek), so the city no longer ends at
    ///    the road verge and the brown horizon is gone;
    ///  - rows of Backdrop_Block house rows behind the frontages of every road, fronts facing the road, kept clear of
    ///    roads, landmarks, shops, lots, the viaduct, the footbridge, the flyover and the creek;
    ///  - tree clumps (mango / coconut) scattered over the remaining open land inside and around the loop.
    /// Everything is static, without colliders. Run after Build Route and Place Shop Rows.
    /// Menu: Tools/Malolos Rush/Fill Ground.
    /// </summary>
    public static class GroundFiller
    {
        const string Kit = "Assets/MalolosRush/Art/RoadKit/";
        static readonly string[] Blocks = { "Backdrop_Block_A", "Backdrop_Block_B", "Backdrop_Block_C", "Backdrop_Block_D" };

        // road centre lines the backdrop keeps clear of: the loop (same corners as RouteBuilder) + side roads
        static Vector3[] Loop => MalolosRoute.Corners.Select(c => c.p).ToArray();
        static (Vector3 a, Vector3 b, float half)[] Extra => new[]
        {
            (new Vector3(MalolosRoute.NorthX, 0, MalolosRoute.PaseoZ), new Vector3(MalolosRoute.NorthX, 0, MalolosRoute.NorthEndZ), 9f), // MacArthur north of Paseo
            (new Vector3(0f, 0, MalolosRoute.FlyoverZ - 15f), new Vector3(0f, 0, MalolosRoute.FlyoverZ + 165f), 6f),          // flyover (on the old centre line)
            (new Vector3(-7.5f, 0, MalolosRoute.FlyoverZ - 15f), new Vector3(-7.5f, 0, MalolosRoute.FlyoverZ + 165f), 5f),    // southbound service road
            (new Vector3(-51.4f, 0, MalolosRoute.FlyoverZ - 18.5f), new Vector3(-9.4f, 0, MalolosRoute.FlyoverZ - 18.5f), 5f), // its side street
            (new Vector3(MalolosRoute.NorthX + 9f, 0, MalolosRoute.WidenZ0), new Vector3(MalolosRoute.NorthX + 9f, 0, MalolosRoute.NorthEndZ), 5f), // the widened right side
            (new Vector3(-36.2f, 0, MalolosRoute.PaseoZ), new Vector3(-36.2f, 0, 760f), 7f),    // side road east of Puregaling (ViaductStreetDresser)
            (new Vector3(18.9f, 0, MalolosRoute.PaseoZ), new Vector3(72f, 0, MalolosRoute.PaseoZ), 8f),   // A. Mabini St (MabiniCornerDresser)
            (new Vector3(-16.2f, 0, MalolosRoute.PaseoZ), new Vector3(-16.2f, 0, 760f), 5f),    // dusty work road east of the viaduct
        };
        static Rect[] Water => new[] { MalolosRoute.CatmonRect, MalolosRoute.RiverRect, MalolosRoute.PaseoCreekRect };   // x, z, w, d

        static List<(Vector3 a, Vector3 b, float half)> roads;
        static List<Bounds> blocked;

        [MenuItem("Tools/Malolos Rush/Fill Ground")]
        public static void Menu() => Fill(false);
        public static void Run() => Fill(true);

        static void Fill(bool batch)
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/GamePlay.unity", OpenSceneMode.Single);
            var log = new StringBuilder();
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
            // the old pre-rebrand bus left standing in the incoming lane (user: switch it off)
            foreach (var bus in scene.GetRootGameObjects().Where(g => g.name == "04_Golden_Grace_Coach_Mobile"))
            {
                bus.SetActive(false);
                log.AppendLine("off: old bus 04_Golden_Grace_Coach_Mobile");
            }
            var env = all.First(t => t.name == "Roads").parent;
            var old = env.Find("Backdrop");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var holder = new GameObject("Backdrop").transform;
            holder.SetParent(env, false);

            roads = new List<(Vector3, Vector3, float)>();
            for (int i = 0; i < Loop.Length; i++) roads.Add((Loop[i], Loop[(i + 1) % Loop.Length], 9f));
            roads.AddRange(Extra);

            // everything already standing in the scene that the backdrop must not cover
            blocked = new List<Bounds>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (r.bounds.size.y < .8f) continue;                                    // flat road pieces, verges
                if (r.bounds.size.x > 400f || r.bounds.size.z > 400f) continue;         // nothing that big is a lot
                var b = r.bounds; b.Expand(new Vector3(6, 0, 6));
                blocked.Add(b);
            }
            log.AppendLine($"{blocked.Count} existing renderers kept clear");

            // ---- ground
            var ground = Mat("M_Backdrop_Ground", new Color(.45f, .56f, .3f), .05f);
            float gx0 = -1200, gx1 = 1000, gz0 = -1100, gz1 = 1500, y = -.11f;
            void Slab(string n, float x0, float x1, float z0, float z1)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name = n;
                Object.DestroyImmediate(g.GetComponent<Collider>());
                g.transform.SetParent(holder, false);
                g.transform.position = new Vector3((x0 + x1) / 2, y, (z0 + z1) / 2);
                g.transform.localScale = new Vector3(x1 - x0, .1f, z1 - z0);
                g.GetComponent<Renderer>().sharedMaterial = ground;
                g.isStatic = true;
            }
            // the ground is cut into cells around the water (Catmon creek, Malolos River) so they stay visible
            var xs = new List<float> { gx0, gx1 }; var zs = new List<float> { gz0, gz1 };
            foreach (var w in Water) { xs.Add(w.xMin); xs.Add(w.xMax); zs.Add(w.yMin); zs.Add(w.yMax); }
            xs = xs.Distinct().OrderBy(v => v).ToList(); zs = zs.Distinct().OrderBy(v => v).ToList();
            for (int ix = 0; ix + 1 < xs.Count; ix++)
                for (int iz = 0; iz + 1 < zs.Count; iz++)
                {
                    var cc = new Vector2((xs[ix] + xs[ix + 1]) / 2, (zs[iz] + zs[iz + 1]) / 2);
                    if (Water.Any(w => w.Contains(cc))) continue;
                    Slab($"Ground_{ix}_{iz}", xs[ix], xs[ix + 1], zs[iz], zs[iz + 1]);
                }

            // ---- house rows behind every road frontage
            var rng = new System.Random(2026);
            int blocks = 0;
            var segs = roads.Where(r => r.half >= 9f).ToList();
            foreach (var (a, b, _) in segs)
            {
                Vector3 d = (b - a).normalized;
                Vector3 right = new Vector3(d.z, 0, -d.x);
                float len = Vector3.Distance(a, b);
                foreach (int side in new[] { 1, -1 })
                    foreach (float off in new[] { 31f, 55f, 79f })
                        for (float s = 22f; s < len - 22f; s += 43f)
                        {
                            Vector3 n = right * side;
                            Vector3 p = a + d * s + n * off;
                            var rot = Quaternion.LookRotation(-n);
                            // footprint: 40 m along the road, from the front wall (3 m yard) to the back (~12 m)
                            var fp = Footprint(p, d, n, 41f, 3.5f, 13f);
                            if (!Clear(fp, 12f)) continue;
                            string key = Blocks[rng.Next(Blocks.Length)];
                            var go = Spawn(key, holder, p, rot);
                            blocked.Add(fp);
                            blocks++;
                        }
            }
            log.AppendLine($"{blocks} house rows");

            // ---- tree clumps over the open land
            int trees = 0;
            for (float x = -720; x <= 440; x += 30f)
                for (float z = -480; z <= 1020; z += 30f)
                {
                    var p = new Vector3(x + (float)(rng.NextDouble() - .5) * 20f, 0, z + (float)(rng.NextDouble() - .5) * 20f);
                    float dr = DistToRoads(p);
                    bool inside = InsideLoop(p);
                    float keep = inside ? .85f : dr < 260f ? .6f : .3f;
                    if (rng.NextDouble() > keep) continue;
                    bool palmy = rng.NextDouble() < .4;
                    var fp = new Bounds(p + Vector3.up * 4, new Vector3(palmy ? 15 : 17, 8, palmy ? 11 : 13));
                    if (!Clear(fp, 16f)) continue;
                    Spawn(palmy ? "Backdrop_TreeClump_Palm" : "Backdrop_TreeClump_Mango", holder, p,
                          Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0));
                    blocked.Add(fp);
                    trees++;
                }
            log.AppendLine($"{trees} tree clumps");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/ground_fill.txt", log.ToString());
            Debug.Log("GROUND_FILLED");
            if (batch) EditorApplication.Exit(0);
        }

        static Bounds Footprint(Vector3 front, Vector3 d, Vector3 n, float width, float frontOut, float depth)
        {
            var pts = new[] { front + d * width / 2 - n * frontOut, front - d * width / 2 - n * frontOut,
                              front + d * width / 2 + n * depth, front - d * width / 2 + n * depth };
            var b = new Bounds(pts[0], Vector3.zero);
            foreach (var q in pts) b.Encapsulate(q);
            b.center += Vector3.up * 6f;
            b.size = new Vector3(b.size.x, 12f, b.size.z);
            return b;
        }

        static bool Clear(Bounds fp, float roadClear)
        {
            if (blocked.Any(b => b.Intersects(fp))) return false;
            foreach (var w in Water)
                if (new Bounds(new Vector3(w.center.x, 0, w.center.y), new Vector3(w.width + 10, 50, w.height + 10)).Intersects(fp)) return false;
            // every corner and the centre of the footprint must be well away from every road
            var c = fp.center; var e = fp.extents;
            foreach (var q in new[] { c, c + new Vector3(e.x, 0, e.z), c + new Vector3(-e.x, 0, e.z), c + new Vector3(e.x, 0, -e.z),
                                      c + new Vector3(-e.x, 0, -e.z), c + new Vector3(e.x, 0, 0), c + new Vector3(-e.x, 0, 0),
                                      c + new Vector3(0, 0, e.z), c + new Vector3(0, 0, -e.z) })
                foreach (var (a, b, half) in roads)
                    if (SegDist(new Vector3(q.x, 0, q.z), a, b) < half + roadClear - 9f) return false;
            return true;
        }

        static float DistToRoads(Vector3 p) => roads.Min(r => SegDist(p, r.a, r.b));

        static float SegDist(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector3.Distance(p, a + ab * t);
        }

        static bool InsideLoop(Vector3 p)
        {
            bool inside = false;
            for (int i = 0, j = Loop.Length - 1; i < Loop.Length; j = i++)
                if ((Loop[i].z > p.z) != (Loop[j].z > p.z) &&
                    p.x < (Loop[j].x - Loop[i].x) * (p.z - Loop[i].z) / (Loop[j].z - Loop[i].z) + Loop[i].x)
                    inside = !inside;
            return inside;
        }

        static GameObject Spawn(string key, Transform parent, Vector3 pos, Quaternion rot)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{Kit}{key}/Prefabs/{key}.prefab");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            go.transform.SetPositionAndRotation(pos, rot);
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            return go;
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
    }
}
#endif
