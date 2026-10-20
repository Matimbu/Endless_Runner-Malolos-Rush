#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static MalolosRush.EditorTools.MalolosRoute;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Dresses the Paseo del Congreso stretch between Pugon Bridge and Barasoain (DON's Street Views, 19 Oct).
    /// Right side (+Z), from the bridge (the bridge tile has its own striped end posts): a tall street light, ACE
    /// International College, Ninang's Crispy Pata + Petrona Gaas LPG, the San Sebastian Catmon Chapel, the Valenzuela kanto
    /// (leaf mural, Barangay Catmon board), Gamit Depot, Don Benny's, Bayan Savings, the Bangko Pangkaunlaran block,
    /// K-Serbisyo + MetroBayan Bank, the computer shop, then calm cream/grey filler; the crossroads kanto has the blue/green
    /// corner shop on the right and Yoland E-Bike + a church on the left. Left side: ATB Building, the dental clinic, calm
    /// filler, wire poles. Colour is the public market's spotlight; here only the real landmarks carry it. A few of DON's green tricycles at shops / kanto corners; few cars and scooters.
    /// Keeps an existing holder on Build Route (hand edits survive); Tools/Malolos Rush/Dress Paseo Stretch re-lays it.
    /// </summary>
    public static class PaseoStretchDresser
    {
        public const string Root = "Assets/MalolosRush/Art/RoadKit/Paseo/";
        const string TrikePath = "Assets/MalolosRush/Art/Vehicles/FleetMobile/Vehicles/Tricycle_Green_SideDoor/Prefabs/Tricycle_Green_SideDoor_Mobile.prefab";
        // DON 19 Oct: every building touches the sidewalk, no green strip in front. Walk = the sidewalk's outer edge; each
        // piece sits at Walk + how far its awning / sign / wall sticks out in front of its pivot.
        const float Walk = 8.4f;
        const float CollegeOff = Walk + 1.7f;
        const float ShopFront = Walk - .2f, StallOff = 6.9f, PostOff = 7.6f, TrikeOff = 6.4f;
        static float RightEnd => BarasoainAlong - 70f;   // stop at the Barasoain showcase
        const float AtbOff = Walk + 6.3f, DentalOff = Walk + 4.2f, PoleOff = 7.9f;
        // the kanto (side streets, looks only - no turn), DON's satellite marks 19 Oct, in metres past the Pugon Bridge end
        // on a 335 m stretch (scaled by K to the current one). Right: Valenzuela St (after the chapel, per his Street Views),
        // the Sikatuna link, the road to the RCBC / Taverna corner. Left: Looban St, Primero de Mayo - the 2nd-to-last kanto
        // is a crossroads (DON's red marks), so it lines up with the Sikatuna link.
        static readonly float[] KantoR = { 58f, 183f, 271f }, KantoL = { 33f, 183f };
        const float KantoHalf = 9f, KantoDepth = 20f;
        static float B0 => PaseoBridgeAlong0 + PaseoBridgeLen;
        /// <summary>The kanto marks were measured on a 335 m bridge-to-Barasoain stretch; they scale with Paseo.</summary>
        static float K(float k) => k * (BarasoainAlong - PaseoBridgeAlong0 - PaseoBridgeLen) / 335f;
        static float Gap0(float k) => B0 + K(k) - KantoHalf;
        static float Gap1(float k) => B0 + K(k) + KantoHalf;
        /// <summary>First s at or after <paramref name="s"/> where a piece of width w misses every kanto and reserved span.</summary>
        static float Clear(float s, float w, float[] ks, List<Vector2> reserved = null)
        {
            for (int pass = 0; pass < 4; pass++)
            {
                foreach (var k in ks)
                    if (s < Gap1(k) && s + w > Gap0(k)) s = Gap1(k);
                if (reserved != null)
                    foreach (var r in reserved)
                        if (s < r.y && s + w > r.x) s = r.y + .4f;
            }
            return s;
        }
        // calm filler (DON 19 Oct): colour is the public market's spotlight; ordinary Paseo buildings stay quiet
        // (cream / white / beige / grey, small signs, no vendors) so the real landmarks stand out
        static readonly (string key, float w)[] LeftRow =
        {
            ("Paseo_CalmA", 10.2f), ("Paseo_CalmD", 12.2f), ("Paseo_CalmB", 9.2f), ("Paseo_CalmC", 11.2f),
            ("Paseo_CalmB", 9.2f), ("Paseo_CalmA", 10.2f), ("Paseo_CalmC", 11.2f), ("Paseo_CalmD", 12.2f),
        };
        static readonly (string key, float w)[] RightRow =
        {
            ("Paseo_CalmC", 11.2f), ("Paseo_CalmB", 9.2f), ("Paseo_CalmA", 10.2f), ("Paseo_CalmD", 12.2f),
            ("Paseo_CalmA", 10.2f), ("Paseo_CalmC", 11.2f), ("Paseo_CalmD", 12.2f), ("Paseo_CalmB", 9.2f),
        };
        // the real right-side row after the college, in order (key, width), from DON's Street Views
        static readonly (string key, float w, int trikes, float proj)[] RightReal =
        {
            ("Paseo_NinangLPG", 16.8f, 0, .5f), ("Paseo_CatmonChapel", 12.1f, 0, .3f), ("Paseo_GamitDepot", 24.2f, 0, 1.8f),
            ("Paseo_DonBenny", 6.2f, 0, .8f), ("Paseo_BayanSavings", 15f, 0, .1f), ("Paseo_BankBlock", 34f, 0, 1.3f),
            ("Paseo_KServicoMetro", 26f, 0, 1.0f), ("Paseo_ComputerShop", 7.4f, 2, .5f),
        };

        [MenuItem("Tools/Malolos Rush/Dress Paseo Stretch")]
        static void Menu()
        {
            var lm = GameObject.Find("Landmarks");
            if (lm == null) { Debug.LogWarning("Open GamePlay first."); return; }
            Dress(lm.transform, true);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(lm.scene);
        }

        [MenuItem("Tools/Malolos Rush/Install Paseo Kit")]
        static void Install() => MarketKitInstaller.InstallFrom(Root);

        public static string Dress(Transform landmarks, bool force = false)
        {
            var old = landmarks.Find("Route_PaseoStretch");
            if (old != null && !force) return $"Paseo stretch: kept as edited ({old.childCount} pieces)\n";
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var holder = new GameObject("Route_PaseoStretch").transform;
            holder.SetParent(landmarks, false);
            Vector3 c = Corners[Paseo].p, d = LegDir(Paseo);
            var R = new Vector3(d.z, 0, -d.x);
            Vector3 L = -R;
            int count = 0, trikes = 0;

            GameObject Put(string root, string key, float s, Vector3 n, float off)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{root}{key}/Prefabs/{key}.prefab");
                if (pf == null) { Debug.LogError("Missing Paseo piece " + key); return null; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, holder);
                go.transform.SetPositionAndRotation(c + d * s + n * off, Quaternion.LookRotation(-n));   // front to the road
                foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
                count++;
                return go;
            }

            // DON's green tricycle, parked along the kerb: its driving script and collider are stripped on this copy only
            var trikePf = AssetDatabase.LoadAssetAtPath<GameObject>(TrikePath);
            void Trikes(float s, Vector3 n, int k)
            {
                if (trikePf == null) { Debug.LogError("Missing tricycle " + TrikePath); return; }
                for (int i = 0; i < k; i++)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(trikePf, holder);
                    go.name = "Parked_Tricycle";
                    go.transform.SetPositionAndRotation(c + d * (s + (i - (k - 1) / 2f) * 3.6f) + n * TrikeOff,
                        Quaternion.LookRotation(i % 2 == 0 ? d : -d));
                    foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>()) Object.DestroyImmediate(mb);
                    foreach (var col in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);
                    foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
                    trikes++;
                }
            }

            // ---- the kanto stubs: one clean road tile from the sidewalk edge outward, for looks only
            var tilePf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MalolosRush/Art/RoadKit/RoadTile_Clean/Prefabs/RoadTile_Clean.prefab");
            void Kanto(float k, Vector3 n)
            {
                if (tilePf == null) { Debug.LogError("Missing RoadTile_Clean"); return; }
                var t = (GameObject)PrefabUtility.InstantiatePrefab(tilePf, holder);
                t.name = "Kanto_" + (n == R ? "R" : "L") + k.ToString("F0");
                var b = new Bounds();
                foreach (var r in t.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.localBounds);
                bool lengthOnX = b.size.x > b.size.z * 1.05f;
                t.transform.SetPositionAndRotation(c + d * (B0 + K(k)) + n * (8.3f + KantoDepth / 2) + Vector3.up * .01f,
                    Quaternion.LookRotation(n) * (lengthOnX ? Quaternion.Euler(0, 90, 0) : Quaternion.identity));
                t.transform.localScale = lengthOnX ? new Vector3(KantoDepth / 20f, 1, 1) : new Vector3(1, 1, KantoDepth / 20f);
                foreach (var tr in t.GetComponentsInChildren<Transform>()) tr.gameObject.isStatic = true;
                count++;
            }
            foreach (var k in KantoR) Kanto(k, R);
            foreach (var k in KantoL) Kanto(k, L);

            // ---- right side: the real row from the bridge
            Put(Root, "Paseo_StreetLightTall", B0 + 2f, R, PostOff);
            Put(Root, "Paseo_CollegeACE", B0 + 4f + 15f, R, CollegeOff);
            // the Valenzuela corner: the barangay board at the kerb, the leaf mural along the kanto's far edge
            Put(Root, "Paseo_BrgyBoard", Gap1(KantoR[0]) - 2.2f, R, PostOff);
            Trikes(Gap0(KantoR[0]) + 2.5f, R, 1);
            // the crossroads corner shop on the right just before the 2nd kanto (reserved, so the row skips it)
            var resR = new List<Vector2> { new Vector2(Gap0(KantoR[1]) - 11.5f, Gap0(KantoR[1])) };
            Put(Root, "Paseo_PhilCorner", Gap0(KantoR[1]) - 5.8f, R, Walk + .9f);
            Trikes(Gap0(KantoR[1]) - 5.8f, R, 1);
            float s0 = B0 + 36f;
            foreach (var (key, w, tk, proj) in RightReal)
            {
                s0 = Clear(s0, w, KantoR, resR);
                if (s0 + w > RightEnd) break;
                Put(Root, key, s0 + w / 2, R, Walk + proj);
                if (tk > 0) Trikes(s0 + w / 2, R, tk);
                s0 += w + .4f;
            }
            // then calm filler to the Barasoain showcase
            for (int i = 0; ; i++)
            {
                var (key, w) = RightRow[i % RightRow.Length];
                s0 = Clear(s0, w, KantoR, resR);
                if (s0 + w > RightEnd) break;
                float mid = s0 + w / 2;
                Put(Root, key, mid, R, ShopFront);
                s0 += w + .4f;
            }

            // ---- left side: ATB Building with its carport, the dental clinic, then market fronts with vendors and
            // tricycles; Yoland E-Bike and the church at the crossroads kanto; dense wires on concrete poles
            var resL = new List<Vector2> { new Vector2(Gap0(KantoL[1]) - 10.8f, Gap0(KantoL[1])), new Vector2(Gap1(KantoL[1]), Gap1(KantoL[1]) + 23.5f) };
            Put(Root, "Paseo_YolandEBike", Gap0(KantoL[1]) - 5.4f, L, Walk + .4f);
            Trikes(Gap0(KantoL[1]) - 5.4f, L, 1);
            // the Genesis of Life chapel faces the runner (DON 19 Oct): front on the side street's far edge, looking back
            // toward the bridge, its 19 m width running back from the Paseo sidewalk
            var church = Put(Root, "Paseo_CornerChurch", 0f, L, 0f);
            if (church != null)
                church.transform.SetPositionAndRotation(c + d * (Gap1(KantoL[1]) + 1.2f) + L * (Walk + 9.6f), Quaternion.LookRotation(-d));
            s0 = B0 + 3f;
            Put(Root, "Paseo_ATBBuilding", s0 + 10f, L, AtbOff);
            s0 = Clear(s0 + 20.5f, 9f, KantoL, resL);
            Put(Root, "Paseo_DentalClinic", s0 + 4.5f, L, DentalOff);
            s0 += 9.5f;
            for (int i = 0; ; i++)
            {
                var (key, w) = LeftRow[i % LeftRow.Length];
                s0 = Clear(s0, w, KantoL, resL);
                if (s0 + w > RightEnd) break;
                float mid = s0 + w / 2;
                Put(Root, key, mid, L, ShopFront);
                s0 += w + .4f;
            }
            for (float s = B0 + 10f; s <= RightEnd; s += 20f)
                if (Clear(s - 1f, 2f, KantoL) == s - 1f) Put(MarketKitInstaller.Root, "Market_WirePoleR", s, L, PoleOff);
            string msg = $"Paseo stretch: {count} pieces, {trikes} tricycles\n";
            Debug.Log(msg);
            return msg;
        }
    }
}
#endif
