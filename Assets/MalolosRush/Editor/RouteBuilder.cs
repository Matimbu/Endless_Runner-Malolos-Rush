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
    /// Builds the whole Malolos loop from the single layout in MalolosRoute: road tiles for EVERY leg (MacArthur
    /// included: crossings, Catmon Bridge, the right-side widening and the one-way road beside the flyover), the
    /// flyover, rounded corner paving, the side-road pad at the Paseo turn, posts/lights/verges, turn and zone triggers
    /// (the School Rd corner starts each new lap), showcase and no-spawn volumes, zone start distances, debug anchors,
    /// the landmarks and the reserved lots. Retires the old layout (switched off; RoadTileSwap's MacArthur tiles and the
    /// previous backdrop are removed - Fill Ground rebuilds the backdrop).
    ///
    /// Run order: Build Route -> Place Shop Rows -> Build Flyover Stretch -> Fill Ground.
    /// Menu: Tools/Malolos Rush/Build Route.
    /// </summary>
    public static class RouteBuilder
    {
        const string Kit = "Assets/MalolosRush/Art/RoadKit/";
        const string Bld = "Assets/MalolosRush/Art/Buildings/Landmarks/";
        const string SKI = "Assets/MalolosRush/Art/Buildings/Rebranded/07_SKI_College_Campus/Prefabs/07_SKI_College_Campus.prefab";
        const string Lot = Kit + "Lot_Reserved/Prefabs/Lot_Reserved.prefab";
        const float W = 8.3f;                         // road + sidewalk half width (tile outer edge)
        const float SideJunctionX = -6.6f;            // MacArthur's one-way left asphalt edge at the Paseo mouth
        const float SideJunctionDepth = 6.5f;
        const float FrontGap = 9.5f;                  // landmark/lot front fence from the road centre line
        static readonly string[] Cycle = { "RoadTile_Clean", "RoadTile_Worn", "RoadTile_Hatched", "RoadTile_Clean",
                                           "RoadTile_Worn", "RoadTile_Clean", "RoadTile_UTurn", "RoadTile_Hatched" };

        static StringBuilder log;
        static Transform roadsT, routeT, lmT, trigT;
        static List<Bounds> landmarkBounds;
        static Dictionary<string, (Vector3 pos, Quaternion rot)> userOffsets = new Dictionary<string, (Vector3, Quaternion)>();
        static Material grass;

        [MenuItem("Tools/Malolos Rush/Build Route")]
        public static void Menu() => Build(false);
        public static void Run() => Build(true);

        static Vector3 Right(Vector3 d) => new Vector3(d.z, 0, -d.x);
        static float Trim(float turn) => W * Mathf.Tan(Mathf.Abs(turn) * .5f * Mathf.Deg2Rad);

        static void Build(bool batch)
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/GamePlay.unity", OpenSceneMode.Single);
            log = new StringBuilder();
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
            Transform Find(string n) => all.FirstOrDefault(t => t != null && t.name == n);   // skips pieces rebuilt below
            roadsT = Find("Roads");
            routeT = Fresh(roadsT, "Route_Generated");
            // hand adjustments made in the editor (offsets from where this tool last placed each landmark) survive the rebuild
            userOffsets = new Dictionary<string, (Vector3 pos, Quaternion rot)>();
            var oldLm = Find("Landmarks")?.Find("Route_Landmarks");
            if (oldLm != null)
                foreach (Transform o in oldLm)
                {
                    var rp = o.GetComponent<RoutePlacement>();
                    if (rp == null) continue;
                    var inv = Quaternion.Inverse(rp.placedRotation);
                    userOffsets[o.name] = (inv * (o.position - rp.placedPosition), inv * o.rotation);
                }
            lmT = Fresh(Find("Landmarks"), "Route_Landmarks");
            trigT = Fresh(Find("Triggers"), "Route_Triggers");
            landmarkBounds = new List<Bounds>();
            grass = AssetDatabase.LoadAssetAtPath<Material>(Kit + "M_RoadVerge_Grass.mat");

            // ---- retire the old layout (switched off, not deleted)
            foreach (var n in new[] { "LegC_SouthernRoad", "LegD_EastConnector", "Corner_Flyover_TurnLeft", "Corner2_PaseoToSouthern",
                                      "Corner3_SouthernToEast", "Corner4_EastToMacArthur", "PLACEHOLDER_BarasoainChurch",
                                      "PLACEHOLDER_CasaReal", "PLACEHOLDER_MalolosCathedral", "PLACEHOLDER_BahayPaaralan",
                                      "NoSpawn_MalolosCathedral", "NoSpawn_BahayPaaralan" })
            {
                var t = Find(n);
                if (t != null) t.gameObject.SetActive(false);
            }
            var paseoOld = Find("Zone2_PaseoDelCongreso_Road")?.Find("RoadKit_Tiles");
            if (paseoOld != null) paseoOld.gameObject.SetActive(false);
            // MacArthur is generated here now: drop Swap Road Tiles' version (it held the old flyover too)
            var macOld = Find("Zone0_SKICollege_Road")?.Find("RoadKit_Tiles");
            if (macOld != null) Object.DestroyImmediate(macOld.gameObject);
            // the Backdrop holds DON's hand-arranged houses (19 Oct): Build Route keeps it; only Fill Ground rebuilds it

            // ---- geometry checks: every corner's turn must match its two legs
            int nC = Corners.Length;
            var dirs = new Vector3[nC];
            for (int i = 0; i < nC; i++) dirs[i] = LegDir(i);
            for (int i = 0; i < nC; i++)
            {
                float a = Vector3.SignedAngle(dirs[(i + nC - 1) % nC], dirs[i], Vector3.up);
                if (Mathf.Abs(a - Corners[i].turn) > .5f) Debug.LogError($"Route: {Corners[i].name} turns {a:F1}, layout says {Corners[i].turn}");
            }
            var legStart = new float[nC];
            float lapDist = 0f;
            for (int k = 0; k < nC; k++)
            {
                int i = (k + MacArthurLeg) % nC;              // laps start at C10 -> MacArthur
                legStart[i] = lapDist;
                lapDist += LegLength(i);
            }

            // ---- landmarks and lots first (posts in front of them are left out)
            float Mac(float z) => z - SchoolZ;               // MacArthur: distance along from the School Rd corner
            PlaceOn("07_SKI_College_Campus", SKI, MacArthurLeg, Mac(0f), +1);
            PlaceZoneBlock("12_Robinzons_Malolos_Site", Bld + "12_Robinzons_Malolos_Site_v08/Prefabs/12_Robinzons_Malolos_Site_v08.prefab",
                    new Vector3(0, 0, RobinzonsCenterZ), Quaternion.identity);
            PlaceOn("13_Barasoain_Church", Bld + "13_Barasoain_Church/Prefabs/13_Barasoain_Church.prefab", Paseo, BarasoainAlong, +1);
            // Casa Real on the corner of Paseo, on the left of Bank of Commerce Rd (Street View: the museum, then the bridge)
            PlaceOn("15_Casa_Real_Shrine", Bld + "15_Casa_Real_Shrine/Prefabs/15_Casa_Real_Shrine.prefab", BankOfCommerce, 32f, -1);
            // the Cathedral (with its plaza) on the left of Jacinto St right after the fountain, facing Jacinto; the route
            // then wraps round its west side, south end and east side
            PlaceOn("14_Malolos_Cathedral", Bld + "14_Malolos_Cathedral/Prefabs/14_Malolos_Cathedral.prefab", Jacinto, 45f, -1);
            PlaceOn("16_Bahay_Paaralan_Kababaihan", Bld + "16_Bahay_Paaralan_Kababaihan/Prefabs/16_Bahay_Paaralan_Kababaihan.prefab",
                    BahayLeg, 25f, +1);
            PlaceOn("Lot_Reserved_SaintElizabethChurch", Lot, Lucero, LegLength(Lucero) - 100f, -1);
            PlaceOn("Lot_Reserved_SaintElizabethChurch2", Lot, Lucero, LegLength(Lucero) - 78f, -1);

            // ---- road tiles
            for (int i = 0; i < nC; i++)
            {
                var a = Corners[i]; var b = Corners[(i + 1) % nC];
                Vector3 d = dirs[i];
                var holder = new GameObject("Leg_" + LegNames[i]).transform;
                holder.SetParent(routeT, false);
                if (i == MacArthurLeg) { LayMacArthur(holder, a.p.z + Trim(a.turn), b.p.z - Trim(b.turn)); continue; }
                if (i == MacNorth) { LayMacNorth(holder, a.p.z + Trim(a.turn)); continue; }
                float t0 = i == Paseo ? (-SideJunctionX + SideJunctionDepth) : Trim(a.turn);   // Paseo starts past the junction pad
                System.Func<int, int, Vector3, string> pick = (k, n, c) => (k == 0 || k == n - 1) ? "RoadTile_Clean"
                    : Cycle[(k + holder.name.Length) % Cycle.Length];
                if (i == Market)
                {
                    // Lucero St / the public market: no sidewalks, vendors on the street edge, wire spans instead of posts
                    Lay(holder, a.p + d * t0, a.p + d * MarketStart, d, pick);
                    Lay(holder, a.p + d * MarketStart, a.p + d * (MarketStart + MarketLen), d, (k, n, c) => "RoadTile_Market", leftSide: false,
                        verge: false, posts: false);
                    // past the market the street runs on as a normal road to C10 (DON, 21 Oct)
                    Lay(holder, a.p + d * (MarketStart + MarketLen), b.p - d * Trim(b.turn), d, pick);
                    continue;
                }
                if (i == BankOfCommerce)
                {
                    // the small humped bridge over the Malolos River, between Casa Real and the fountain
                    Lay(holder, a.p + d * t0, a.p + d * BridgeAlong0, d, (k, n, c) => "RoadTile_Clean");
                    Lay(holder, a.p + d * BridgeAlong0, a.p + d * (BridgeAlong0 + BridgeLen), d, (k, n, c) => "RoadTile_RiverBridge",
                        verge: false, oneTile: true);
                    Lay(holder, a.p + d * (BridgeAlong0 + BridgeLen), b.p - d * Trim(b.turn), d, (k, n, c) => "RoadTile_Clean");
                    continue;
                }
                if (i == Paseo)
                {
                    // the small Catmon creek bridge just past Puregaling Jr. (Street View, 19 Oct)
                    Lay(holder, a.p + d * t0, a.p + d * PaseoBridgeAlong0, d, pick);
                    Lay(holder, a.p + d * PaseoBridgeAlong0, a.p + d * (PaseoBridgeAlong0 + PaseoBridgeLen), d,
                        (k, n, c) => "RoadTile_PugonBridge", verge: false, oneTile: true);   // Pugon Bridge: Casa Real hump, Street View rail (user, 19 Oct)
                    Lay(holder, a.p + d * (PaseoBridgeAlong0 + PaseoBridgeLen), b.p - d * Trim(b.turn), d, pick);
                    ClearBridgePosts(holder, a.p + d * PaseoBridgeAlong0, d, PaseoBridgeLen);
                    continue;
                }
                Lay(holder, a.p + d * t0, b.p - d * Trim(b.turn), d, pick);
            }
            // the flyover (Paseo passes under it) - pivot = ramp start on the road centre line
            var fly = Spawn("Flyover_MalolosCrossing", routeT, new Vector3(NorthX, 0, FlyoverZ), Quaternion.identity);
            log.AppendLine($"flyover at z {FlyoverZ:F1}");
            // the old direction gantry baked into the flyover was cut out by Codex (FlyoverRightRoadSign_v01) and removed
            // by the user: use the cut meshes so a rebuild never brings it back (user, 19 Oct)
            var lods = fly.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < lods.Length; i++)
            {
                var cut = AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/MalolosRush/Art/Construction/FlyoverRightRoadSign_v01/Generated/Flyover_WithoutOldGantry_{i}.asset");
                if (cut == null) continue;
                var old = lods[i].sharedMesh;
                lods[i].sharedMesh = cut;
                foreach (var mc in fly.GetComponentsInChildren<MeshCollider>(true)) if (mc.sharedMesh == old) mc.sharedMesh = cut;
            }
            Spawn("Plaza_Fountain", routeT, FountainPos, Quaternion.identity);
            log.AppendLine($"fountain at {FountainPos:F1}, bridge at {BridgeCentre:F1}");

            // ---- corner paving
            for (int i = 0; i < nC; i++)
            {
                var c = Corners[i];
                if (i == 0)
                {
                    // Paseo turn: MacArthur carries on north (T junction), so the side road gets a pad, not a corner
                    GroundCollider(Spawn("RoadPad_SideJunction", routeT, new Vector3(c.p.x + SideJunctionX, 0, c.p.z), Quaternion.identity));
                    continue;
                }
                string key = $"RoadCorner_{(c.turn < 0 ? "L" : "R")}{Mathf.RoundToInt(Mathf.Abs(c.turn))}";
                GroundCollider(Spawn(key, routeT, c.p, Quaternion.LookRotation(dirs[(i + nC - 1) % nC])));
                log.AppendLine($"corner {c.name} {key} at {c.p:F1}");
            }

            // ---- triggers: a turn at every corner; zone changes; the lap start
            var zoneAtCorner = new Dictionary<int, int> { { 0, 2 }, { MacArthurLeg, 0 } };
            for (int i = 0; i < nC; i++)
            {
                var c = Corners[i];
                Vector3 inDir = dirs[(i + nC - 1) % nC];
                var t = Volume(trigT, "Turn_" + c.name, c.p + inDir * 2f + Vector3.up * .5f, inDir, new Vector3(28, 3, 4));
                Set(t.gameObject.AddComponent<PathTurnTrigger>(), "turnAngle", c.turn);
                if (zoneAtCorner.TryGetValue(i, out int zi))
                {
                    var z = t.gameObject.AddComponent<ZoneTransitionTrigger>();
                    Set(z, "targetZoneIndex", zi);
                    if (i == MacArthurLeg) Set(z, "startsNewLap", true);
                }
            }
            ZoneMid("Zone_Barasoain", Paseo, BarasoainAlong - 50f, 3, dirs);
            ZoneMid("Zone_CasaReal", BankOfCommerce, 2f, 4, dirs);
            ZoneMid("Zone_Cathedral", Jacinto, 2f, 5, dirs);
            ZoneMid("Zone_BahayPaaralan", BahayLeg, 2f, 6, dirs);
            ZoneMid("Zone_OuterRoad", Lucero, 100f, 7, dirs);
            // the flyover zone change flashed for nothing right before the turn under the flyover (user, 16 Oct): off
            var zFly = Find("ZoneTrigger_Flyover");
            if (zFly != null) zFly.gameObject.SetActive(false);

            // ---- showcases (existing triggers keep their text), >= 60 m apart
            MoveShowcase(Find("Showcase_Barasoain"), Paseo, BarasoainAlong - 35f, "13_Barasoain_Church", dirs);
            MoveShowcase(Find("Showcase_CasaReal"), BankOfCommerce, 4f, "15_Casa_Real_Shrine", dirs);
            MoveShowcase(Find("Showcase_MalolosCathedral"), Jacinto, 4f, "14_Malolos_Cathedral", dirs);
            MoveShowcase(Find("Showcase_BahayPaaralan"), BahayLeg, 3f, "16_Bahay_Paaralan_Kababaihan", dirs);
            AddEarlyShowcases(dirs);

            // ---- no-spawn: the flyover stretch, the Barasoain / Casa Real stretch of Paseo, and the whole twisty old
            // town (hand-dressed only - the corners there come every 60-180 m)
            MoveVolume(Find("NoSpawn_FlyoverRampSplit"), MacNorth, 0f, PaseoZ - 12.5f - JogEndZ, dirs);
            MoveVolume(Find("NoSpawn_BarasoainShowcase"), Paseo, BarasoainAlong - 70f, BarasoainAlong + 40f, dirs);
            // Bank of Commerce Rd (Casa Real, the humped bridge) and the three short streets round the Cathedral block
            MoveVolume(Find("NoSpawn_CasaReal"), BankOfCommerce, 0f, LegLength(BankOfCommerce), dirs);
            NoSpawn("NoSpawn_BahayPaaralan", BahayLeg, 0f, LegLength(BahayLeg), dirs);
            NoSpawn("NoSpawn_SouthStreet", SouthStreet, 0f, LegLength(SouthStreet), dirs);
            NoSpawn("NoSpawn_CathedralWestRd", CathedralWestRd, 0f, LegLength(CathedralWestRd), dirs);
            NoSpawn("NoSpawn_CathedralSouthRd", CathedralSouthRd, 0f, LegLength(CathedralSouthRd), dirs);
            NoSpawn("NoSpawn_CathedralEastRd", CathedralEastRd, 0f, LegLength(CathedralEastRd), dirs);
            // Lucero St is the hand-dressed Public Market (stalls along both sides)
            NoSpawn("NoSpawn_LuceroMarket", Market, MarketStart, MarketStart + MarketLen, dirs);
            // past every corner: rows that would spawn straight on (off the road, into the houses) are blocked
            for (int i = 0; i < nC; i++)
            {
                Vector3 inDir = dirs[(i + nC - 1) % nC];
                // from 12 m BEFORE the corner centre (the player turns there - anything past it can never be reached, and a
                // car spawned there drives off the end of the road) to 70 m past the road's end
                const float before = 12f, past = 70f;
                var t = Volume(trigT, "NoSpawn_PastCorner_" + Corners[i].name,
                               Corners[i].p + inDir * ((W + past - before) * .5f) + Vector3.up * 1.5f, inDir,
                               new Vector3(30, 6, W + past + before));
                t.gameObject.layer = LayerMask.NameToLayer("NoSpawn");
                t.gameObject.AddComponent<NoSpawnZone>();
            }

            // ---- zone start distances (measured from the lap start, C10) + debug anchors
            var zoneDist = new float[] { 0f, legStart[MacNorth] + (PaseoZ - 30.1f - JogEndZ), legStart[Paseo], legStart[Paseo] + 270f, legStart[BankOfCommerce] + 2f,
                                         legStart[Jacinto] + 2f, legStart[BahayLeg] + 2f, legStart[Lucero] + 100f };
            var zm = Object.FindFirstObjectByType<LandmarkZoneManager>();
            var so = new SerializedObject(zm);
            var zones = so.FindProperty("zones");
            var anchors = Find("ZoneTestAnchors");
            for (int z = 0; z < zones.arraySize && z < zoneDist.Length; z++)
            {
                var e = zones.GetArrayElementAtIndex(z);
                e.FindPropertyRelative("startDistance").floatValue = Mathf.Round(zoneDist[z]);
                var (pos, dir) = PointAtLapDistance(zoneDist[z] + 5f, legStart, dirs);
                if (z == 0) { pos = new Vector3(0, 0, PlayerSpawnZ); dir = Vector3.forward; }   // the real start, beside SKI
                var anchor = e.FindPropertyRelative("testStartAnchor").objectReferenceValue as Transform;
                if (anchor == null && anchors != null)
                {
                    anchor = new GameObject($"TestStart_Zone{z}").transform;
                    anchor.SetParent(anchors, false);
                    e.FindPropertyRelative("testStartAnchor").objectReferenceValue = anchor;
                }
                if (anchor != null) anchor.SetPositionAndRotation(pos + Vector3.up * .1f, Quaternion.LookRotation(dir));
                log.AppendLine($"zone {z} {e.FindPropertyRelative("zoneName").stringValue}: lap distance {zoneDist[z]:F0}");
            }
            so.FindProperty("firstLapOffset").floatValue = PlayerSpawnZ - SchoolZ;
            so.ApplyModifiedPropertiesWithoutUndo();
            log.AppendLine($"lap length {lapDist:F0} m, first-lap offset {PlayerSpawnZ - SchoolZ:F0} m");

            log.Append(MarketDresser.Dress(lmT.parent));
            log.Append(ViaductStreetDresser.Dress(lmT.parent));     // under the NSCR viaduct at Paseo (user, 19 Oct)
            log.Append(MabiniCornerDresser.Dress(lmT.parent));      // NSCR closure, A. Mabini St, E&R Building (user, 19 Oct)
            log.Append(FlyoverLines.Build(lmT.parent));             // double yellow centre line on the flyover deck (user, 19 Oct)
            log.Append(PaseoStretchDresser.Dress(lmT.parent));       // Pugon Bridge -> Barasoain (DON, 19 Oct)
            // Preserve the approved construction zone when this route is regenerated.
            CodexConstructionIntegration.ApplyToCurrentScene(false);
            log.Append(WorksiteDresser.Dress());          // the v05 worksite look over Codex's footprint (user, 19 Oct)
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/route_build.txt", log.ToString());
            Debug.Log("ROUTE_BUILT");
            if (batch) EditorApplication.Exit(0);
        }

        /// <summary>MacArthur from School Rd to the stub north of the Paseo junction, in stretches.</summary>
        static void LayMacArthur(Transform holder, float z0, float z1)
        {
            var d = Vector3.forward;
            string Normal(int k, int n, Vector3 c)
            {
                if (CrossingZ.Any(z => Mathf.Abs(c.z - z) < 7.6f)) return "RoadTile_Crosswalk";
                string key = Cycle[(k + 3) % Cycle.Length];
                bool nearFeature = CrossingZ.Any(z => Mathf.Abs(c.z - z) < 30f) || Mathf.Abs(c.z - CatmonZ) < 30f || c.z > WidenZ0 - 30f;
                return key == "RoadTile_UTurn" && nearFeature ? "RoadTile_Clean" : key;
            }
            // the Robinzons stretch is part of the Robinzons prefab; keep the tile pattern either side of it unchanged
            int nA = Mathf.Max(1, Mathf.RoundToInt((RobinzonsRoadZ0 - z0) / 15f));
            int nRz = Mathf.Max(1, Mathf.RoundToInt((RobinzonsRoadZ1 - RobinzonsRoadZ0) / 15f));
            Lay(holder, new Vector3(0, 0, z0), new Vector3(0, 0, RobinzonsRoadZ0), d, Normal);
            Lay(holder, new Vector3(0, 0, RobinzonsRoadZ1), new Vector3(0, 0, CatmonZ - 7.5f), d, Normal, kOffset: nA + nRz);
            Lay(holder, new Vector3(0, 0, CatmonZ - 7.5f), new Vector3(0, 0, CatmonZ + 7.5f), d, (k, n, c) => "RoadTile_CatmonBridge",
                verge: false);
            Lay(holder, new Vector3(0, 0, CatmonZ + 7.5f), new Vector3(0, 0, z1), d, Normal);
        }

        /// <summary>MacArthur north of the jog (x = NorthX): one-way beside the flyover, with a decorative side street.</summary>
        static void LayMacNorth(Transform holder, float z0)
        {
            var d = Vector3.forward;
            // one-way beside the flyover, normal width (the widened right lane was cut, user 19 Oct)
            Lay(holder, new Vector3(NorthX, 0, z0), new Vector3(NorthX, 0, NorthEndZ), d, (k, n, c) => "RoadTile_OneWay", leftSide: false);
            // a side street opening on the right at the direction sign - for looks only, there is no turn trigger
            Lay(holder, new Vector3(NorthX + 8.3f, 0, KantoZ), new Vector3(NorthX + 34f, 0, KantoZ), Vector3.right, (k, n, c) => "RoadTile_Clean");
        }

        // ------------------------------------------------------------------ helpers
        static Transform Fresh(Transform parent, string name)
        {
            var old = parent.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static (Vector3, Vector3) PointAtLapDistance(float s, float[] legStart, Vector3[] dirs)
        {
            for (int i = 0; i < Corners.Length; i++)
                if (s >= legStart[i] && s < legStart[i] + LegLength(i)) return (Corners[i].p + dirs[i] * (s - legStart[i]), dirs[i]);
            return (Corners[MacArthurLeg].p, dirs[MacArthurLeg]);
        }

        /// <summary>No electric pole on a bridge (user, 19 Oct): remove any pole standing on the span and stretch the next
        /// pole's wire (each post's wire runs back to the previous post) over the bridge to the pole before it.
        /// Keyed to the bridge position, so it follows the bridge whenever the route moves.</summary>
        static void ClearBridgePosts(Transform holder, Vector3 start, Vector3 d, float len)
        {
            var posts = holder.Cast<Transform>().Where(t => t.name.StartsWith("Side_ElectricPost"))
                              .OrderBy(t => Vector3.Dot(t.position - start, d)).ToList();
            float Along(Transform t) => Vector3.Dot(t.position - start, d);
            // no solar light on the bridge either (DON removed it by hand, 19 Oct)
            foreach (var l in holder.Cast<Transform>().Where(t => t.name.StartsWith("Side_SolarStreetLight")
                                                                   && Along(t) > -1f && Along(t) < len + 1f).ToList())
            { log.AppendLine($"bridge solar light removed at {l.position:F1}"); Object.DestroyImmediate(l.gameObject); }
            var on =posts.Where(t => Along(t) > -1f && Along(t) < len + 1f).ToList();
            if (on.Count == 0) return;
            var before = posts.LastOrDefault(t => Along(t) <= -1f);
            var after = posts.FirstOrDefault(t => Along(t) >= len + 1f);
            foreach (var t in on) { log.AppendLine($"bridge pole removed at {t.position:F1}"); Object.DestroyImmediate(t.gameObject); }
            if (before != null && after != null)
                after.localScale = new Vector3(1, 1, (Along(after) - Along(before)) / 20f);
        }

        static GameObject Spawn(string key, Transform parent, Vector3 pos, Quaternion rot)
        {
            string dir = key == "RoadTile_Market" || key.StartsWith("Market_") ? MarketKitInstaller.Root : Kit;
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}{key}/Prefabs/{key}.prefab");
            if (pf == null) { Debug.LogError("Missing prefab " + key); log.AppendLine("MISSING " + key); return new GameObject("MISSING_" + key); }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            go.transform.SetPositionAndRotation(pos, rot);
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            return go;
        }

        static Bounds LocalBounds(GameObject go)
        {
            var inv = go.transform.worldToLocalMatrix;
            Bounds? acc = null;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                var m = inv * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var p = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) != 0 ? 1 : -1, (i & 2) != 0 ? 1 : -1, (i & 4) != 0 ? 1 : -1)));
                    if (acc == null) acc = new Bounds(p, Vector3.zero);
                    else { var a = acc.Value; a.Encapsulate(p); acc = a; }
                }
            }
            return acc ?? new Bounds(Vector3.zero, Vector3.one);
        }

        static Bounds WorldBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static void GroundCollider(GameObject go)
        {
            var b = LocalBounds(go);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(b.center.x, -.1f, b.center.z);
            bc.size = new Vector3(b.size.x, .2f, b.size.z);
        }

        /// <summary>Places a prefab beside leg `leg` at distance `along` from its start corner, on side +1 (right) or
        /// -1 (left), its front (prefab +Z, the fence/gate side) facing the road with the front `gap` from the centre.</summary>
        /// <summary>A zone block that carries its own stretch of road (Robinzons): its origin sits on the road centre line.</summary>
        static void PlaceZoneBlock(string name, string path, Vector3 pos, Quaternion rot)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (pf == null) { log.AppendLine("MISSING " + path); Debug.LogError("Missing " + path); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, lmT);
            go.name = name;
            var mark = go.AddComponent<RoutePlacement>();
            mark.placedPosition = pos;
            mark.placedRotation = rot;
            if (userOffsets.TryGetValue(name, out var off)) go.transform.SetPositionAndRotation(pos + rot * off.pos, rot * off.rot);
            else go.transform.SetPositionAndRotation(pos, rot);
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            var site = go.transform.Find("Site");
            var focus = new GameObject("FocusPoint").transform;
            focus.SetParent(go.transform, false);
            focus.position = WorldBounds(site != null ? site.gameObject : go).center + Vector3.up * 2f;
            landmarkBounds.Add(WorldBounds(go));
            log.AppendLine($"{name} zone block at {go.transform.position:F1}");
        }

        static void PlaceOn(string name, string path, int leg, float along, int side, float gap = FrontGap)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (pf == null) { log.AppendLine("MISSING " + path); Debug.LogError("Missing " + path); return; }
            Vector3 d = LegDir(leg);
            Vector3 n = Right(d) * side;                                // from the road out to the lot
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, lmT);
            go.name = name;
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var b = LocalBounds(go);
            var rot = Quaternion.LookRotation(-n);
            Vector3 roadPoint = Corners[leg].p + d * along;
            Vector3 placed = roadPoint + n * (gap + b.max.z) - rot * new Vector3(b.center.x, 0, 0);
            var mark = go.AddComponent<RoutePlacement>();
            mark.placedPosition = placed;
            mark.placedRotation = rot;
            if (userOffsets.TryGetValue(name, out var off))
            {
                go.transform.SetPositionAndRotation(placed + rot * off.pos, rot * off.rot);
                if (off.pos.sqrMagnitude > .01f) log.AppendLine($"  kept your adjustment of {name}: {off.pos:F1}");
            }
            else go.transform.SetPositionAndRotation(placed, rot);
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            // the showcase camera looks here; it is a child, so it follows any hand adjustment
            var focus = new GameObject("FocusPoint").transform;
            focus.SetParent(go.transform, false);
            focus.position = WorldBounds(go).center + Vector3.up * 2f;
            landmarkBounds.Add(WorldBounds(go));
            log.AppendLine($"{name} on leg {LegNames[leg]} at {along:F0} m, side {side}, pos {go.transform.position:F1}, size {b.size:F0}");
        }

        /// <summary>Road tiles (~15 m, squashed to fit) from p0 to p1 along d, with posts, lights and grass verges.</summary>
        static void Lay(Transform holder, Vector3 p0, Vector3 p1, Vector3 d, System.Func<int, int, Vector3, string> pick,
                        float postX = 7.3f, float rightVerge = 10.95f, bool leftSide = true, bool verge = true, bool oneTile = false,
                        bool posts = true, int kOffset = 0)
        {
            float len = Vector3.Dot(p1 - p0, d);
            if (len < 1f) return;
            int n = oneTile ? 1 : Mathf.Max(1, Mathf.RoundToInt(len / 15f));
            float tl = len / n;
            var rot = Quaternion.LookRotation(d);
            Vector3 right = Right(d);
            for (int k = 0; k < n; k++)
            {
                Vector3 c = p0 + d * ((k + .5f) * tl);
                string key = pick(k + kOffset, n, c);
                var tile = Spawn(key, holder, c, rot);
                // the kit's length axis is its longest horizontal side; squash it to the tile length
                var b = LocalBounds(tile);
                bool lengthOnX = !key.Contains("Catmon") && !key.Contains("Wide") && !key.Contains("Bridge") && b.size.x > b.size.z * 1.05f;   // bridges are wide (their water), never turned
                tile.transform.rotation = rot * (lengthOnX ? Quaternion.Euler(0, 90, 0) : Quaternion.identity);
                tile.transform.localScale = lengthOnX ? new Vector3(tl / 20f, 1, 1) : new Vector3(1, 1, tl / 20f);
                if (key.Contains("RiverBridge") || key.Contains("PugonBridge"))   // humped deck: mesh collider
                {
                    var mf = tile.GetComponentsInChildren<MeshFilter>().OrderByDescending(m => m.sharedMesh ? m.sharedMesh.vertexCount : 0).First();
                    mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                }
                else
                {
                    var bc = tile.AddComponent<BoxCollider>();
                    bc.center = new Vector3(b.center.x, -.1f, b.center.z);
                    bc.size = new Vector3(b.size.x, .2f, b.size.z);
                }
                // School Rd: poles on the left, solar lights on the school side (DON, 21 Oct)
                bool swapSides = holder.name == "Leg_" + LegNames[SchoolRdLeg];
                Vector3 postPos = c + right * (swapSides ? -postX : postX);
                bool behindLandmark = landmarkBounds.Any(lb => { var e = lb; e.Expand(new Vector3(4, 0, 4)); return e.Contains(new Vector3(postPos.x, e.center.y, postPos.z)); });
                // DON removed the Paseo pole at the viaduct-street corner (19 Oct); it blocked the view - ViaductStreetDresser
                // puts a cleaner concrete pole there instead
                bool viaductCorner = postPos.x > -8f && postPos.x < 2f && postPos.z > PaseoZ && postPos.z < PaseoZ + 12f;
                // Old Malolos heritage street (DON, 25 Oct): no electric poles / wires, solar lights or grass verges there
                bool oldZone = holder.name == "Leg_" + LegNames[Lucero] && c.z > OldMalolosDresser.ZoneZ0 && c.z < OldMalolosDresser.ZoneZ1;
                if (oldZone) foreach (Transform ch in tile.transform) ch.gameObject.SetActive(false);   // the heritage street lays its own cobbles (no sidewalk); the tile keeps its collider
                if (posts && !behindLandmark && !viaductCorner && !oldZone)
                {
                    var post = Spawn("Side_ElectricPost", holder, postPos, swapSides ? rot * Quaternion.Euler(0, 180, 0) : rot);
                    post.transform.localScale = new Vector3(1, 1, tl / 20f);
                }
                if ((k + kOffset) % 2 == 0 && leftSide && !oldZone)
                    Spawn("Side_SolarStreetLight", holder, c + right * (swapSides ? 7.3f : -7.3f), swapSides ? rot * Quaternion.Euler(0, 180, 0) : rot);   // lamp arm over the road (user fix, 19 Oct)
                if (!verge) continue;
                foreach (int s in new[] { 1, -1 })
                {
                    if (s < 0 && !leftSide) continue;
                    var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    g.name = "Verge";
                    Object.DestroyImmediate(g.GetComponent<Collider>());
                    g.transform.SetParent(holder, false);
                    g.transform.SetPositionAndRotation(c + right * (s > 0 ? rightVerge : -10.95f) + Vector3.up * -.04f, rot);
                    g.transform.localScale = new Vector3(5.3f, .1f, tl);
                    g.GetComponent<Renderer>().sharedMaterial = oldZone ? OldMalolosDresser.EarthMaterial() : grass;
                    g.isStatic = true;
                }
            }
            log.AppendLine($"{holder.name}: {n} x {pick(0, n, p0 + d * tl / 2)} of {tl:F1} m from {p0:F1} to {p1:F1}");
        }

        static Transform Volume(Transform parent, string name, Vector3 centre, Vector3 dir, Vector3 size)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.SetPositionAndRotation(centre, Quaternion.LookRotation(dir));
            var bc = t.gameObject.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = size;
            return t;
        }

        static void Set(Object c, string prop, float v) { var s = new SerializedObject(c); s.FindProperty(prop).floatValue = v; s.ApplyModifiedPropertiesWithoutUndo(); }
        static void Set(Object c, string prop, int v) { var s = new SerializedObject(c); s.FindProperty(prop).intValue = v; s.ApplyModifiedPropertiesWithoutUndo(); }
        static void Set(Object c, string prop, bool v) { var s = new SerializedObject(c); s.FindProperty(prop).boolValue = v; s.ApplyModifiedPropertiesWithoutUndo(); }

        static void NoSpawn(string name, int leg, float a, float b, Vector3[] dirs)
        {
            var t = Volume(trigT, name, Vector3.zero, Vector3.forward, Vector3.one);
            t.gameObject.layer = LayerMask.NameToLayer("NoSpawn");
            t.gameObject.AddComponent<NoSpawnZone>();
            MoveVolume(t, leg, a, b, dirs);
        }

        static void ZoneMid(string name, int leg, float along, int zone, Vector3[] dirs)
        {
            var t = Volume(trigT, name, Corners[leg].p + dirs[leg] * along + Vector3.up * .5f, dirs[leg], new Vector3(28, 3, 4));
            Set(t.gameObject.AddComponent<ZoneTransitionTrigger>(), "targetZoneIndex", zone);
        }

        static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            { "13_Barasoain_Church", "Barasoain Church" }, { "15_Casa_Real_Shrine", "Casa Real de Malolos" },
            { "14_Malolos_Cathedral", "Malolos Cathedral" }, { "16_Bahay_Paaralan_Kababaihan", "Bahay Paaralan ng Kababaihan" },
        };

        /// <summary>The first slow-mo beats of a run: the flyover (about 550 m in) and SKI College (from lap 2; lap 1
        /// starts beside it). Each gets a no-spawn stretch round it, like the old-town landmarks. Also callable on
        /// its own (Tools menu) so it can be added without rebuilding the whole route.</summary>
        static void AddEarlyShowcases(Vector3[] dirs)
        {
            var ski = Showcase("Showcase_SKICollege", "SKI College Malolos",
                "Where our runner's school day starts, on MacArthur Highway. Class is about to begin - and the guard has noticed you are late.");
            // the flyover showcase was removed at the user's request (16 Oct)
            var oldFly = SceneFind("Showcase_MalolosFlyover");
            if (oldFly != null) Object.DestroyImmediate(oldFly.gameObject);
            Transform skiLm = null;
            foreach (Transform c in lmT) if (c.name.Contains("SKI")) { skiLm = c; break; }
            MoveShowcase(ski, MacArthurLeg, 95f, skiLm != null ? skiLm.name : "", dirs);
            foreach (var n in new[] { "NoSpawn_SKICollege", "NoSpawn_Cathedral_Jacinto" })
                for (var old = SceneFind(n); old != null; old = SceneFind(n)) Object.DestroyImmediate(old.gameObject);
            NoSpawn("NoSpawn_SKICollege", MacArthurLeg, 80f, 160f, dirs);
            NoSpawn("NoSpawn_Cathedral_Jacinto", Jacinto, 0f, 90f, dirs);
        }

        static Transform SceneFind(string n) => UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(g => g.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t != null && t.name == n);

        static Transform Showcase(string name, string title, string history)
        {
            var t = SceneFind(name);
            if (t != null) return t;
            t = Volume(trigT, name, Vector3.zero, Vector3.forward, new Vector3(28, 4, 4));
            var so = new SerializedObject(t.gameObject.AddComponent<LandmarkShowcaseTrigger>());
            so.FindProperty("landmarkName").stringValue = title;
            so.FindProperty("history").stringValue = history;
            so.ApplyModifiedPropertiesWithoutUndo();
            return t;
        }

        [MenuItem("Tools/Malolos Rush/Add Early Showcases")]
        public static void AddEarlyShowcasesMenu()
        {
            log = new StringBuilder();
            lmT = SceneFind("Landmarks")?.Find("Route_Landmarks");
            trigT = SceneFind("Triggers")?.Find("Route_Triggers");
            if (lmT == null || trigT == null) { Debug.LogWarning("Run Build Route first."); return; }
            var dirs = new Vector3[Corners.Length];
            for (int i = 0; i < dirs.Length; i++) dirs[i] = LegDir(i);
            AddEarlyShowcases(dirs);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(trigT.gameObject.scene);
            Debug.Log(log.ToString());
        }

        static void MoveShowcase(Transform t, int leg, float along, string landmark, Vector3[] dirs)
        {
            if (t == null) return;
            t.gameObject.SetActive(true);
            t.SetPositionAndRotation(Corners[leg].p + dirs[leg] * along + Vector3.up * .5f, Quaternion.LookRotation(dirs[leg]));
            if (t.GetComponent<BoxCollider>() is BoxCollider bc) { bc.center = Vector3.zero; bc.size = new Vector3(28, 4, 4); }
            var lm = lmT.Find(landmark);
            var focus = lm != null ? lm.Find("FocusPoint") : null;
            var so = new SerializedObject(t.GetComponent<LandmarkShowcaseTrigger>());
            so.FindProperty("focusTarget").objectReferenceValue = focus;
            if (string.IsNullOrEmpty(so.FindProperty("landmarkName").stringValue) && Names.TryGetValue(landmark, out var nice))
                so.FindProperty("landmarkName").stringValue = nice;
            so.ApplyModifiedPropertiesWithoutUndo();
            log.AppendLine($"showcase {t.name} on {LegNames[leg]} at {along:F0} m");
        }

        static void MoveVolume(Transform t, int leg, float a, float b, Vector3[] dirs)
        {
            if (t == null) return;
            t.gameObject.SetActive(true);
            t.SetPositionAndRotation(Corners[leg].p + dirs[leg] * ((a + b) / 2) + Vector3.up * 1.5f, Quaternion.LookRotation(dirs[leg]));
            t.localScale = Vector3.one;
            if (t.GetComponent<BoxCollider>() is BoxCollider bc) { bc.center = Vector3.zero; bc.size = new Vector3(30, 6, b - a); }
        }
    }
}
#endif

