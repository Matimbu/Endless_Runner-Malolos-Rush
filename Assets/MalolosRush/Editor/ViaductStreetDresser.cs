#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using static MalolosRush.EditorTools.MalolosRoute;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Dresses the corner where Paseo del Congreso passes under the NSCR railway viaduct (x ~ -25), from the user's
    /// Street Views (19 Oct):
    ///  - east of the viaduct: the grass becomes the dusty work road running north along it, with rusty corrugated
    ///    blue walls and flower planters, workers, a red crawler crane down the line and the traffic light;
    ///  - west of the viaduct: a paved side road between it and Puregaling Jr. (moved west for it), blue walls and
    ///    planters on the viaduct side, parked tricycles and a jeepney.
    /// Lives under Landmarks/Route_ViaductStreet and is kept as edited on Build Route (force from the menu).
    /// Menu: Tools/Malolos Rush/Dress Viaduct Street.
    /// </summary>
    public static class ViaductStreetDresser
    {
        const string Holder = "Route_ViaductStreet";
        const float Z0 = 658.5f, Z1 = 745f;               // from Paseo's north sidewalk up the viaduct
        const float DustX0 = -20.2f, DustX1 = -12.2f;     // viaduct east face .. the southbound service road
        const float SideX0 = -42.5f, SideX1 = -29.8f;     // Puregaling's east side .. the viaduct west face

        [MenuItem("Tools/Malolos Rush/Dress Viaduct Street")]
        static void Menu()
        {
            var lm = GameObject.Find("Landmarks");
            Debug.Log(Dress(lm.transform, true));
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(lm.scene);
        }

        public static string Dress(Transform landmarks, bool force = false)
        {
            var old = landmarks.Find(Holder);
            if (old != null && !force) return $"viaduct street: kept as edited ({old.childCount} pieces)\n";
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var holder = new GameObject(Holder).transform;
            holder.SetParent(landmarks, false);
            int n = 0;

            GameObject Put(string path, Vector3 pos, Vector3 facing)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (pf == null) { Debug.LogError("Missing " + path); return null; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, holder);
                go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(facing));
                foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
                n++;
                return go;
            }
            string Con(string k) => $"{WorksiteDresser.Root}{k}/Prefabs/{k}.prefab";

            Ground("DustyWorkRoad", DustX0, DustX1, Z0, Z1, Mat("M_DustyRoad", new Color(.79f, .71f, .56f), .08f), holder);
            Ground("SideRoad_Puregaling", SideX0, SideX1, Z0, Z1, Mat("M_SideRoadAsphalt", new Color(.36f, .37f, .39f), .15f), holder);
            Ground("UnderDeck", SideX1, DustX0, Z0, Z1, Mat("M_DustyRoad", new Color(.79f, .71f, .56f), .08f), holder);   // bare ground under the viaduct
            n += 3;

            // blue walls along both faces of the viaduct (user, 19 Oct: no vendors - walls, flowers and trees instead),
            // with flower planters in front of them; Corner() closes the Paseo end
            for (float z = 667f; z < Z1 - 2f; z += 4.05f)
            {
                // (the row along the work road's viaduct side was cut - never seen from the run; DON, 19 Oct)
                Put(Con("Con_Hoarding"), new Vector3(SideX1 + .1f, 0, z), Vector3.left);      // facing Puregaling's side road
            }
            for (float z = 669f; z < Z1 - 4f; z += 8.1f)
            {
                Put(Con("Con_Planter"), new Vector3(DustX0 + .7f, 0, z), Vector3.right);
                Put(Con("Con_Planter"), new Vector3(SideX1 - .7f, 0, z + 4f), Vector3.left);
            }
            n += EastWall(holder);
            n += Corner(holder);
            // DON (19 Oct): workers on the southbound road's sidewalk between planters, crane on the viaduct side
            Put(Con("Con_Workers"), new Vector3(-10.4f, .15f, 683.1f), Vector3.right);
            Put(Con("Con_CrawlerCrane"), new Vector3(-16.4f, 0, 673f), Vector3.back);   // behind the Paseo wall: seen from the run
            // DON moved it to the corner (19 Oct); the arm reaches over Paseo, the lamps face the westbound cars
            Put(Con("Con_TrafficLight"), new Vector3(-11.52f, .15f, 657.12f), Vector3.back);
            n += RoadMouth(holder);

            // parked tricycles and a jeepney on the side road
            const string Tri = "Assets/MalolosRush/Art/Vehicles/FleetMobile/Vehicles/Tricycle_Green_SideDoor/Prefabs/Tricycle_Green_SideDoor_Mobile.prefab";
            foreach (float z in new[] { 664f, 668f, 688f }) Put(Tri, new Vector3(-40.4f, 0, z), Vector3.back);
            Put("Assets/MalolosRush/Art/Vehicles/Rebranded/12_Blue_Roof_Jeepney/Prefabs/12_Blue_Roof_Jeepney.prefab",
                new Vector3(-40.0f, 0, 704f), Vector3.back);
            return $"viaduct street: {n} pieces placed\n";
        }

        /// <summary>
        /// Second row of blue walls on the east edge of the work road, facing the southbound service road, with tree
        /// planters on that road's sidewalk (user, 19 Oct: "trees here with blue walls again just like it").
        /// Rebuilds only its own EastWall group, so the rest of the street keeps DON's edits.
        /// </summary>
        public static int EastWall(Transform holder)
        {
            var group = NewGroup(holder, "EastWall");
            int n = 0;
            const float WallX = DustX1 + .1f, SidewalkY = .15f;   // the flyover's west sidewalk starts at x -12
            for (float z = 667f; z < Z1 - 2f; z += 4.05f, n++) Place(group, "Con_Hoarding", new Vector3(WallX, 0, z), Vector3.right);
            for (float z = 671f; z < Z1 - 4f; z += 8.1f, n++) Place(group, "Con_Planter", new Vector3(WallX + .8f, SidewalkY, z), Vector3.right);
            return n;
        }

        /// <summary>
        /// Closes the open Paseo end of the work road and the ground under the deck, as at the real corner (DON's Street
        /// View, 19 Oct): blue walls facing Paseo, yellow water barriers in front, greeting tarps on a frame, a big shade
        /// tree behind the walls and a slim concrete power pole at the corner (DON removed the old post that blocked
        /// the view; Build Route no longer puts it back). Rebuilds only its own Corner group.
        /// </summary>
        public static int Corner(Transform holder)
        {
            var group = NewGroup(holder, "Corner");
            int n = 0;
            // DON (19 Oct): bring it right up to Paseo - barriers on the kerb, tarps and walls on the sidewalk behind them
            const float Kerb = 655.85f, Walk = .15f;                            // Paseo's north kerb; sidewalk top
            const float WallZ = Kerb + 1.25f, X0 = SideX1 + .1f, X1 = DustX1 + .1f;
            const int Panels = 5;
            float step = (X1 - X0 - 4.6f) / (Panels - 1);                     // 4.6 m panels, a little overlap
            for (int k = 0; k < Panels; k++, n++) Place(group, "Con_Hoarding", new Vector3(X0 + 2.3f + k * step, Walk, WallZ), Vector3.back);
            foreach (float z in new[] { WallZ + 2.85f, WallZ + 5.4f })        // close the sides back to the long wall rows (z 664.7)
            {
                Place(group, "Con_Hoarding", new Vector3(X0, 0, z), Vector3.left); n++;
                Place(group, "Con_Hoarding", new Vector3(X1, 0, z), Vector3.right); n++;
            }
            Place(group, "Con_TarpBoard", new Vector3(-17.6f, Walk, WallZ - .35f), Vector3.back); n++;
            var bar = Place(group, "Con_WaterBarrier_Yellow", new Vector3(-20.2f, Walk, Kerb + .05f), Vector3.back);
            float len = bar != null ? Mathf.Max(1f, BoundsOf(bar).size.x) + .06f : 1.6f;
            n++;
            for (float x = -20.2f + len; x < -13.6f; x += len, n++) Place(group, "Con_WaterBarrier_Yellow", new Vector3(x, Walk, Kerb + .05f), Vector3.back);
            Place(group, "Con_ConcretePole", new Vector3(-12.6f, Walk, Kerb + .65f), Vector3.back); n++;
            Place(group, "Con_ShadeTree", new Vector3(-16.4f, 0, WallZ + 3.9f), Vector3.back); n++;
            return n;
        }

        /// <summary>
        /// The southbound service road stopped at z 662.75, short of Paseo (grass and sidewalk in between). Pave the gap
        /// so it runs into Paseo: asphalt over the grass, then a lowered crossing over the sidewalk and a lip at the kerb
        /// (DON, 19 Oct). Rebuilds only its own RoadMouth group.
        /// </summary>
        public static int RoadMouth(Transform holder)
        {
            var group = NewGroup(holder, "RoadMouth");
            var m = Mat("M_SideRoadAsphalt", new Color(.36f, .37f, .39f), .15f);
            const float X0 = -9.75f, X1 = -4.0f, Kerb = 655.85f, WalkEnd = 658.3f, RoadEnd = 662.9f;
            Slab("Mouth_Flat", X0, X1, 661.0f, .015f, RoadEnd, .015f, m, group);
            Slab("Mouth_Ramp", X0, X1, WalkEnd, .16f, 661.0f, .015f, m, group);
            Slab("Mouth_Crossing", X0, X1, Kerb, .16f, WalkEnd, .16f, m, group);
            Slab("Mouth_KerbLip", X0, X1, Kerb - .6f, .005f, Kerb, .16f, m, group);
            // its west sidewalk carries on to Paseo's instead of stopping at the grass
            Slab("Mouth_Sidewalk", -12.0f, X0, WalkEnd - .05f, .15f, RoadEnd - .15f, .15f,
                 Mat("M_SidewalkConcrete", new Color(.74f, .73f, .7f), .1f), group);
            return 5;
        }

        /// <summary>A 10 cm slab whose top runs from height y0 at z0 to y1 at z1 (x0..x1 wide).</summary>
        static void Slab(string name, float x0, float x1, float z0, float y0, float z1, float y1, Material m, Transform parent)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            float dz = z1 - z0, dy = y1 - y0;
            var rot = Quaternion.Euler(-Mathf.Atan2(dy, dz) * Mathf.Rad2Deg, 0, 0);
            g.transform.SetPositionAndRotation(new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2) + rot * new Vector3(0, -.05f, 0), rot);
            g.transform.localScale = new Vector3(x1 - x0, .1f, Mathf.Sqrt(dz * dz + dy * dy));
            g.GetComponent<Renderer>().sharedMaterial = m;
            g.isStatic = true;
        }

        static Transform NewGroup(Transform holder, string name)
        {
            var old = holder.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var group = new GameObject(name).transform;
            group.SetParent(holder, false);
            return group;
        }

        static GameObject Place(Transform group, string key, Vector3 pos, Vector3 facing)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{WorksiteDresser.Root}{key}/Prefabs/{key}.prefab");
            if (pf == null) { Debug.LogError("Missing " + key); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, group);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(facing));
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            return go;
        }

        static Bounds BoundsOf(GameObject go)
        {
            var b = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            return b;
        }

        static void Ground(string name, float x0, float x1, float z0, float z1, Material m, Transform parent)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.position = new Vector3((x0 + x1) / 2, -.03f, (z0 + z1) / 2);
            g.transform.localScale = new Vector3(x1 - x0, .1f, z1 - z0);
            g.GetComponent<Renderer>().sharedMaterial = m;
            g.isStatic = true;
        }

        static Material Mat(string name, Color c, float smooth)
        {
            string path = $"{WorksiteDresser.Root}{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
#endif
