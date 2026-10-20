#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using static MalolosRush.EditorTools.MalolosRoute;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// MacArthur x A. Mabini, the crossing at the Paseo junction (DON's Street Views + festival photos, 19 Oct):
    ///  - MacArthur north of the junction and Mabini are gridlocked (replaces the old TURN LEFT barricade): queued
    ///    jeepneys, vans, cars and a tricycle, two traffic aides waving left (WorksiteLife). The NSCR gantry/sign and
    ///    Singkaban pieces stay in the kit, unplaced;
    ///  - A. Mabini St runs east as the other arm of the crossing (mirrored junction pad + 3 road tiles, ~46 m);
    ///  - the E&amp;R Building with CHOWKENG (fictional rebrand) on the north-east corner.
    /// Kit: Blender Town_Assets/MabiniCorner_v01_claude_version, Unity Art/RoadKit/MabiniCorner.
    /// Lives under Landmarks/Route_MabiniCorner and is kept as edited on Build Route (force from the menu).
    /// Menu: Tools/Malolos Rush/Dress Mabini Corner.
    /// </summary>
    public static class MabiniCornerDresser
    {
        public const string Root = "Assets/MalolosRush/Art/RoadKit/MabiniCorner/";
        const string Holder = "Route_MabiniCorner";
        const float RoadCx = 11.45f, EdgeX = 18.9f;        // MacArthur north: centre line and east edge of the road tile
        const float TileLen = 15.3f;                       // Paseo's tiles (scale z .764)

        [MenuItem("Tools/Malolos Rush/Dress Mabini Corner")]
        static void Menu()
        {
            var lm = GameObject.Find("Landmarks");
            MarketKitInstaller.InstallFrom(Root);
            Debug.Log(Dress(lm.transform, true));
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(lm.scene);
        }

        /// <summary>
        /// MacArthur's grass verge (x 18.9..24.2) runs right through the Mabini junction pad and pokes through its road
        /// (DON, 19 Oct: "fix it to a real looking road"). Cut the verge strips back to the pad's edges (z 639.2 / 660.8).
        /// Build Route regenerates the verges, so this runs on every Dress, even when the holder is kept.
        /// </summary>
        static void TrimVerges()
        {
            const float PadZ0 = 639.2f, PadZ1 = 660.8f;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t.name != "Verge" || t.parent == null || t.parent.name != "Leg_MacArthurNorth") continue;
                var p = t.position; var s = t.localScale;
                if (p.x < EdgeX || p.x > EdgeX + 6f) continue;
                float z0 = p.z - s.z / 2, z1 = p.z + s.z / 2;
                if (z1 <= PadZ0 || z0 >= PadZ1) continue;
                if (z0 < PadZ0) z1 = PadZ0; else if (z1 > PadZ1) z0 = PadZ1; else { Object.DestroyImmediate(t.gameObject); continue; }
                t.position = new Vector3(p.x, p.y, (z0 + z1) / 2);
                t.localScale = new Vector3(s.x, s.y, z1 - z0);
            }
        }

        /// <summary>
        /// MacArthur's east sidewalk (x 16.4..18.9, 0.15 m up) runs straight across the Mabini mouth (DON: "and of course
        /// the sidewalk"). Pave it over between the kerb corners, with short ramps both sides so it reads as the road
        /// running through. Own holder, rebuilt on every Dress (nothing hand-placed in it).
        /// </summary>
        static void SidewalkCut(Transform landmarks)
        {
            const string H = "Route_MabiniSidewalkCut";
            var old = landmarks.Find(H);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var g = new GameObject(H).transform;
            g.SetParent(landmarks, false);
            var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/MalolosRush/Art/RoadKit/FlyoverLines/M_DeckAsphaltPatch.mat");
            const float Z0 = 643.3f, Z1 = 656.7f, W0 = 16.35f, W1 = EdgeX + .05f, Top = .165f;
            void SlabX(string name, float x0, float y0, float x1, float y1)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                c.name = name;
                Object.DestroyImmediate(c.GetComponent<Collider>());
                c.transform.SetParent(g, false);
                float dx = x1 - x0, dy = y1 - y0;
                var rot = Quaternion.Euler(0, 0, Mathf.Atan2(dy, dx) * Mathf.Rad2Deg);
                c.transform.SetPositionAndRotation(new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (Z0 + Z1) / 2) + rot * new Vector3(0, -.05f, 0), rot);
                c.transform.localScale = new Vector3(Mathf.Sqrt(dx * dx + dy * dy), .1f, Z1 - Z0);
                c.GetComponent<Renderer>().sharedMaterial = m;
                c.isStatic = true;
            }
            SlabX("Cut_RampIn", W0 - .7f, .005f, W0, Top);
            SlabX("Cut_Flat", W0, Top, W1, Top);
            SlabX("Cut_RampOut", W1, Top, W1 + .7f, .005f);
        }

        public static string Dress(Transform landmarks, bool force = false)
        {
            TrimVerges();
            SidewalkCut(landmarks);
            var old = landmarks.Find(Holder);
            if (old != null && !force) return $"mabini corner: kept as edited ({old.childCount} pieces)\n";
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var holder = new GameObject(Holder).transform;
            holder.SetParent(landmarks, false);
            int n = 0;

            // the old TURN LEFT barricade goes (the festival closes the road now); its advance sign down the road stays
            var closure = GameObject.Find("Paseo_LeftTurnClosure_v01");
            if (closure != null)
                for (int i = closure.transform.childCount - 1; i >= 0; i--)
                {
                    var c = closure.transform.GetChild(i);
                    if (!c.name.StartsWith("Advance_")) Object.DestroyImmediate(c.gameObject);
                }

            GameObject Put(string path, Vector3 pos, Quaternion rot, Vector3? scale = null)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (pf == null) { Debug.LogError("Missing " + path); return null; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, holder);
                go.transform.SetPositionAndRotation(pos, rot);
                if (scale.HasValue) go.transform.localScale = scale.Value;
                foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
                n++;
                return go;
            }
            string Kit(string k) => $"{Root}{k}/Prefabs/{k}.prefab";
            string Road(string k) => $"Assets/MalolosRush/Art/RoadKit/{k}/Prefabs/{k}.prefab";
            string Con(string k) => $"{WorksiteDresser.Root}{k}/Prefabs/{k}.prefab";
            var back = Quaternion.LookRotation(Vector3.back);

            // A. Mabini St: Paseo's junction pad mirrored onto the east edge, then the road east
            Put(Road("RoadPad_SideJunction"), new Vector3(EdgeX, 0, PaseoZ), Quaternion.Euler(0, 180, 0));
            float x0 = EdgeX + 6.5f;
            for (int k = 0; k < 3; k++)
                Put(Road("RoadTile_Clean"), new Vector3(x0 + TileLen * (k + .5f), 0, PaseoZ), Quaternion.Euler(0, 270, 0), new Vector3(1, 1, .764f));

            // Rush-hour jam: MacArthur north and Mabini are gridlocked, so the runner takes the left into Paseo (DON, 19 Oct,
            // from his Street View of the E&R corner; horn sounds to come). The NSCR gantry/sign and the Singkaban
            // arch/dancers stay in the kit, unplaced.
            void Life(GameObject g, WorksiteLife.Mode mode, float period, float amount)
            {
                if (g == null) return;
                foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = false;
                var so = new SerializedObject(g.AddComponent<WorksiteLife>());
                so.FindProperty("mode").enumValueIndex = (int)mode;
                so.FindProperty("period").floatValue = period;
                so.FindProperty("amount").floatValue = amount;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            const string Reb = "Assets/MalolosRush/Art/Vehicles/Rebranded/", Fleet = "Assets/MalolosRush/Art/Vehicles/FleetMobile/Vehicles/";
            // mostly Malolos Karatig jeeps (DON: "so it's Malolos feel, not Japanese cars"), a few big jeepneys, one tricycle
            string karatig = Fleet + "05_Malolos_Karatig/Prefabs/05_Malolos_Karatig_Mobile.prefab";
            string[] cars =
            {
                karatig, karatig, Reb + "12_Blue_Roof_Jeepney/Prefabs/12_Blue_Roof_Jeepney.prefab",
                karatig, Reb + "03_Kismi_EJeep/Prefabs/03_Kismi_EJeep.prefab", karatig,
            };
            string tricycle = Fleet + "Tricycle_Green_SideDoor/Prefabs/Tricycle_Green_SideDoor_Mobile.prefab";
            float Len(string path) => path == karatig ? 4.2f : path == tricycle ? 3.1f : 7.3f;
            int pick = 0;
            // MacArthur north: three lanes queued bumper to bumper from the turn trigger's north edge (z 654), so the jam
            // is right in the runner's face at the corner (DON, 19 Oct); small random angles so it reads as traffic
            var rnd = new System.Random(19);
            float Jit(float a) => (float)(rnd.NextDouble() * 2 - 1) * a;
            float[] laneX = { 7.6f, 11.4f, 15.2f };
            for (int l = 0; l < laneX.Length; l++)
            {
                float z = 655.2f + (l == 1 ? .5f : 0f);
                for (int k = 0; k < 5; k++)
                {
                    string path = (l == 2 && k == 2) ? tricycle : cars[pick++ % cars.Length];
                    Put(path, new Vector3(laneX[l] + Jit(.25f), 0, z + Len(path) / 2), Quaternion.Euler(0, Jit(4f), 0));
                    z += Len(path) + .6f + Jit(.2f);
                }
            }
            // A. Mabini: the westbound queue noses into the crossing (its first jeep angled, trying to squeeze north);
            // the eastbound queue starts right at the corner
            float xw = 17.8f, xe = 24.0f;
            for (int k = 0; k < 5; k++)
            {
                string w = k == 2 ? tricycle : cars[pick++ % cars.Length];
                float yaw = k == 0 ? -22f : Jit(4f);
                Put(w, new Vector3(xw + Len(w) / 2, 0, 653.4f + (k == 0 ? .6f : 0f)), Quaternion.Euler(0, 270 + yaw, 0));
                xw += Len(w) + .6f;
                if (k < 4)
                {
                    string e = cars[pick++ % cars.Length];
                    Put(e, new Vector3(xe + Len(e) / 2, 0, 646.4f + Jit(.2f)), Quaternion.Euler(0, 90 + Jit(4f), 0));
                    xe += Len(e) + .6f;
                }
            }
            // the jam is scenery: strip the vehicles' solid colliders so the runner's turn can never clip one
            foreach (var c in holder.GetComponentsInChildren<Collider>())
            {
                var root = c.transform;
                while (root.parent != null && root.parent != holder) root = root.parent;
                string rn = root.name;
                if (!c.isTrigger && (rn.Contains("Karatig") || rn.Contains("Jeepney") || rn.Contains("EJeep") || rn.Contains("Tricycle")))
                    Object.DestroyImmediate(c);
            }
            // traffic aides on both corners wave everyone left into Paseo
            Life(Put(Kit("NSCR_Flagman"), new Vector3(5.4f, 0, 658.6f), back), WorksiteLife.Mode.Swing, 2.2f, 14f);
            Life(Put(Kit("NSCR_Flagman"), new Vector3(18.2f, 0, 657.6f), back), WorksiteLife.Mode.Swing, 2.6f, 14f);

            // E&R Building on the north-east corner, facing MacArthur; its chamfered Chowkeng corner on Mabini
            Put(Kit("Shop_ERBuilding"), new Vector3(21.0f, 0, 670f), Quaternion.LookRotation(Vector3.left));
            return $"mabini corner: {n} pieces placed\n";
        }
    }
}
#endif
