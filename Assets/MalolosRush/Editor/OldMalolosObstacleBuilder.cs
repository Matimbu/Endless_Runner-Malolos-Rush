#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Old Malolos obstacles (DON's Tripo / Meshy models, 26 Oct 2026): carabao cart, market cart, bayong pile, bamboo gate.
    /// Builds the game prefabs (root tagged + layered "Obstacle" with a BoxCollider, visual as a child), a ZoneProfile for the Old
    /// Malolos zone (zone 7) with static obstacles only, and assigns it to that zone alone.
    /// Models: Assets/MalolosRush/Art/Obstacles/OldMalolos (Blender: Town_Assets/OldMalolosObstacles_v01_claude_version).
    /// </summary>
    public static class OldMalolosObstacleBuilder
    {
        const string Dir = "Assets/MalolosRush/Art/Obstacles/OldMalolos/";
        const string PrefabDir = "Assets/MalolosRush/Prefabs/Obstacles/Static/";
        const string ProfilePath = "Assets/MalolosRush/Data/ZoneProfiles/ZoneProfile_OldMalolos.asset";

        struct Spec { public string key; public Vector3 boxCenter, boxSize; public float weight; }

        static readonly Spec[] Specs =
        {
            // 1.2 m high box (the produce above it is soft): jumpable or dodgeable, like the spec's market cart
            new Spec { key = "Old_MarketCart",  boxCenter = new Vector3(0, .6f, 0),   boxSize = new Vector3(1.1f, 1.2f, 1.75f), weight = 1.0f },
            new Spec { key = "Old_CarabaoCart", boxCenter = new Vector3(0, .95f, 0),  boxSize = new Vector3(1.7f, 1.9f, 3.5f),  weight = 0.8f },
            new Spec { key = "Old_BayongPile",  boxCenter = new Vector3(0, .43f, 0),  boxSize = new Vector3(1.8f, .85f, 1.8f),  weight = 1.2f },
            // slide-under bar: its lowest face is 1.25 m, like Obs_SlideBarrier_Game
            new Spec { key = "Old2_CrateStack",  boxCenter = new Vector3(0, .8f, 0),   boxSize = new Vector3(1.8f, 1.6f, 1.55f),  weight = 0.9f },
            new Spec { key = "Old2_Tapayan",     boxCenter = new Vector3(0, .47f, 0),  boxSize = new Vector3(1.8f, .94f, 1.4f),   weight = 1.1f },
            new Spec { key = "Old2_BrokenPlanks", boxCenter = new Vector3(0, .2f, 0),  boxSize = new Vector3(2.3f, .4f, 2.0f),   weight = 0.9f },
            new Spec { key = "Old_BambooGate",  boxCenter = new Vector3(0, 1.85f, 0), boxSize = new Vector3(2.6f, 1.4f, .5f),     weight = 1.0f },
        };

        static string PrefabPath(string key) => $"{PrefabDir}Obs_{key}_Game.prefab";

        [MenuItem("Tools/Malolos Rush/Old Malolos: Build Obstacles")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            var log = new System.Text.StringBuilder();
            Directory.CreateDirectory(PrefabDir);
            foreach (var s in Specs)
            {
                string fbx = Dir + s.key + ".fbx", png = Dir + s.key + "_BaseColor.png";
                if (AssetImporter.GetAtPath(png) is TextureImporter ti)
                {
                    ti.sRGBTexture = true; ti.maxTextureSize = 1024; ti.mipmapEnabled = true;
                    ti.SaveAndReimport();
                }
                if (AssetImporter.GetAtPath(fbx) is ModelImporter mi)
                {
                    mi.materialImportMode = ModelImporterMaterialImportMode.None;
                    mi.importCameras = mi.importLights = mi.importAnimation = false;
                    mi.SaveAndReimport();
                }
                string matPath = Dir + "M_" + s.key + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, matPath); }
                mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(png));
                mat.SetFloat("_Smoothness", .15f); mat.SetFloat("_Metallic", 0f);
                EditorUtility.SetDirty(mat);

                var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                if (model == null) { log.AppendLine("MISSING " + fbx); continue; }
                var root = new GameObject($"Obs_{s.key}_Game");
                root.tag = "Obstacle";
                root.layer = LayerMask.NameToLayer("Obstacle");
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                vis.name = "Visual";
                vis.transform.localPosition = Vector3.zero;
                // models exported by the kit exporter are Z-up (Blender): stand them up, front toward the runner (-Z of travel)
                bool zUp = s.key.StartsWith("Old2_");
                vis.transform.localRotation = zUp ? Quaternion.Euler(0, 180, 0) * Quaternion.Euler(-90, 0, 0) : Quaternion.identity;
                foreach (var r in vis.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }

                // the bamboo trestle carries a separate hanging sign (cream board, red down arrow) in the gap left by the CAUTION sign
                if (s.key == "Old_BambooGate") AddHangingSign(vis.transform);

                // the animal faces the runner: the animal part sits on the near (-Z) side, the cart behind it
                Transform animal = null, cart = null;
                foreach (var t in vis.GetComponentsInChildren<Transform>())
                {
                    if (t.name.EndsWith("_Animal")) animal = t;
                    if (t.name.EndsWith("_Cart")) cart = t;
                }
                if (animal != null && cart != null)
                {
                    if (Centre(animal).z > Centre(cart).z) vis.transform.localRotation = Quaternion.Euler(0, 180, 0);
                    var b = Bounds(animal);
                    // hips = the cart side of the animal, a little above the knees
                    Vector3 hipWorld = new Vector3(b.center.x, b.min.y + b.size.y * .45f, b.max.z - .05f);
                    if (Centre(animal).z > Centre(cart).z) hipWorld.z = b.min.z + .05f;
                    var idle = animal.gameObject.AddComponent<AnimalIdle>();
                    var so = new SerializedObject(idle);
                    so.FindProperty("pivot").vector3Value = animal.InverseTransformPoint(hipWorld);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                var bc = root.AddComponent<BoxCollider>();
                bc.center = s.boxCenter; bc.size = s.boxSize;
                var all = Bounds(vis.transform);
                log.AppendLine($"{s.key}: visual size {all.size:F2} centre {all.center:F2}, box {s.boxSize:F2} at {s.boxCenter:F2}");
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(s.key));
                Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();
            return log.ToString();
        }

        static void AddHangingSign(Transform parent)
        {
            const string fbx = Dir + "Old2_BambooSign.fbx", png = Dir + "Old2_BambooSign_BaseColor.png";
            if (AssetImporter.GetAtPath(png) is TextureImporter ti) { ti.sRGBTexture = true; ti.filterMode = FilterMode.Point; ti.mipmapEnabled = false; ti.SaveAndReimport(); }
            if (AssetImporter.GetAtPath(fbx) is ModelImporter mi) { mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importCameras = mi.importLights = mi.importAnimation = false; mi.SaveAndReimport(); }
            string matPath = Dir + "M_Old2_BambooSign.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, matPath); }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(png));
            mat.SetFloat("_Smoothness", .12f); mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (model == null) { Debug.LogError("Missing " + fbx); return; }
            var sign = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            sign.name = "HangingSign";
            sign.transform.localPosition = new Vector3(0f, 1.58f, -.6f);
            sign.transform.localRotation = Quaternion.Euler(0, 180, 0) * Quaternion.Euler(-90, 0, 0);
            foreach (var r in sign.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
        }

        static Vector3 Centre(Transform t) => Bounds(t).center;
        static Bounds Bounds(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Static obstacles only for the Old Malolos zone: the moving traffic lists are filled with the same static
        /// items, because an empty list would fall back to RoadSpawner's default vehicles.</summary>
        [MenuItem("Tools/Malolos Rush/Old Malolos: Build Zone Profile")]
        public static void ProfileMenu() => Debug.Log(BuildProfile());

        public static string BuildProfile()
        {
            var prof = AssetDatabase.LoadAssetAtPath<ZoneProfile>(ProfilePath);
            if (prof == null) { prof = ScriptableObject.CreateInstance<ZoneProfile>(); AssetDatabase.CreateAsset(prof, ProfilePath); }
            prof.zoneLabel = "Old Malolos (outer road heritage street)";
            prof.centerLaneObstacles.Clear(); prof.incomingLaneVehicles.Clear(); prof.sameDirectionVehicles.Clear();
            foreach (var s in Specs)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(s.key));
                if (pf == null) return "Missing prefab for " + s.key + ": run Build Obstacles first\n";
                if (SpawnPolicy.IsBlockedFromSpawning(pf.name)) continue;   // 7 Nov: the tapayan is scenery only (prefab kept)
                // 7 Nov: carabao cart and broken planks are rare curated encounters (the spawner also spaces them SpawnPolicy.RareSpacingMeters apart)
                float weight = SpawnPolicy.IsRare(pf.name) ? s.weight * .3f : s.weight;
                foreach (var list in new[] { prof.centerLaneObstacles, prof.incomingLaneVehicles, prof.sameDirectionVehicles })
                    list.Add(new RoadSpawner.SpawnableItem
                    {
                        prefab = pf, category = RoadSpawner.SpawnCategory.Obstacle, allowedLane = RoadSpawner.LaneType.Any,
                        weight = weight, minDistanceToUnlock = 0f, heightOffset = 0f,
                    });
            }
            // pacing: a calm, readable street - roughly one row of obstacles every 60-90 m, with breathing room
            prof.overrideDifficulty = true;
            prof.baseObstacleRowChance = .32f; prof.obstacleRowChanceRampPer100Units = .01f; prof.maxObstacleRowChance = .40f;
            prof.clearRowChance = .15f; prof.minRowSpacing = 16f; prof.maxRowSpacing = 28f;
            // everything else = RoadSpawner's own values, so coins and power-ups behave as on the other roads
            var sp = Object.FindFirstObjectByType<RoadSpawner>();
            if (sp != null)
            {
                var so = new SerializedObject(sp);
                prof.coinPatternStartChance = so.FindProperty("coinPatternStartChance").floatValue;
                prof.coinPatternChanceRampPer100Units = so.FindProperty("coinPatternChanceRampPer100Units").floatValue;
                prof.maxCoinPatternStartChance = so.FindProperty("maxCoinPatternStartChance").floatValue;
                prof.powerUpChance = so.FindProperty("powerUpChance").floatValue;
                prof.powerUpChanceRampPer100Units = so.FindProperty("powerUpChanceRampPer100Units").floatValue;
                prof.maxPowerUpChance = so.FindProperty("maxPowerUpChance").floatValue;
                prof.minPowerUpSpacing = so.FindProperty("minPowerUpSpacing").floatValue;
            }
            // authored wave sets (DON's pattern list, 26 Oct). Every row has a way through: a clear lane, or a lane whose
            // obstacle can be jumped (bayong, market cart) or slid under (bamboo). Crates, planks, tapayan and the Kalesa
            // join these sets when their models exist (the Carabao cart stands in for the tall blocks until then).
            GameObject P(string key) => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(key));
            var cara = P("Old_CarabaoCart"); var bam = P("Old_BambooGate"); var bay = P("Old_BayongPile"); var cart = P("Old_MarketCart");
            RoadSpawner.ObstaclePattern Row(GameObject l, GameObject c, GameObject r)
            {
                var lanes = new System.Collections.Generic.List<RoadSpawner.LaneType>();
                if (l != null) lanes.Add(RoadSpawner.LaneType.Incoming);
                if (c != null) lanes.Add(RoadSpawner.LaneType.Center);
                if (r != null) lanes.Add(RoadSpawner.LaneType.SameDirection);
                return new RoadSpawner.ObstaclePattern { name = "Wave", blockedLanes = lanes.ToArray(), weight = 1f, leftItem = l, centerItem = c, rightItem = r };
            }
            RoadSpawner.ObstacleSequence Seq(string n, float weight, float gap, params RoadSpawner.ObstaclePattern[] rows) =>
                new RoadSpawner.ObstacleSequence { name = n, weight = weight, rowGapSeconds = gap, rows = rows, minDistanceToUnlock = 0f };
            prof.obstacleSequences = new System.Collections.Generic.List<RoadSpawner.ObstacleSequence>
            {
                Seq("Duck and Weave", 1.5f, 1.2f, Row(cara, bam, cara), Row(null, bay, null), Row(null, cara, null)),
                Seq("Zig-Zag Sweep", 1.0f, 1.0f, Row(cara, null, null), Row(null, cara, null), Row(null, null, cara)),
                Seq("Double Signage Trap", 1.0f, 1.3f, Row(bam, bam, cara), Row(null, bay, null)),
                Seq("Pinch", 1.0f, 1.4f, Row(cara, null, cara), Row(null, cart, null)),
                Seq("High-Low Gate", 2.0f, 1.5f, Row(bay, bam, bay), Row(bam, bay, bam)),
                Seq("Wall Choice", 1.0f, 1.3f, Row(cara, cara, null), Row(null, cara, cara)),
            };
            prof.overrideSequences = true;
            prof.sequenceChance = .35f; prof.sequenceChanceRampPer100Units = .01f; prof.maxSequenceChance = .45f;
            prof.breathingRowsAfterSequence = 2;
            EditorUtility.SetDirty(prof);
            AssetDatabase.SaveAssets();

            var mgr = Object.FindFirstObjectByType<LandmarkZoneManager>();
            var mso = new SerializedObject(mgr);
            var zone = mso.FindProperty("zones").GetArrayElementAtIndex(7);
            string name = zone.FindPropertyRelative("zoneName").stringValue;
            zone.FindPropertyRelative("profile").objectReferenceValue = prof;
            mso.ApplyModifiedProperties();
            return $"Old Malolos profile built with {Specs.Length} static obstacles and assigned to zone 7 ({name})\n";
        }
    }
}
#endif
