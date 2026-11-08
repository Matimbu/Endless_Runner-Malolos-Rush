#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Public Market obstacles (DON, 3 Nov 2026): jump (fruit crates, tarp and bamboo, fallen barrier, basins, sacks), slide-under (clothes rack,
    /// umbrella, tarp awning, banner), full-lane walls (tricycle, motorcycles, multicab, vendor cart, fruit stall, jeepney) and loose produce
    /// that trips. Models: Town_Assets/PublicMarketObstacles_v01_claude_version/source/market_build.py. Builds the game prefabs, adds the floor
    /// cues (jump = yellow chevrons, slide = blue, the same style as the heritage obstacles), builds ZoneProfile_PublicMarket and points the
    /// old-town profile at it for the Lucero market stretch. No Karatigs, buses or parked-vehicle columns are in the market profile.
    /// </summary>
    public static class MarketObstacleBuilder
    {
        const string Dir = "Assets/MalolosRush/Art/Obstacles/PublicMarket_v01/";
        const string PrefabDir = "Assets/MalolosRush/Prefabs/Obstacles/Static/";
        const string FxDir = "Assets/MalolosRush/Art/Obstacles/Heritage_v01/FX/";
        const string ProfilesDir = "Assets/MalolosRush/Data/ZoneProfiles/";
        /// <summary>Row lap distance (as RoadSpawner.ApplyProfileFallback measures it) where the Lucero St market starts: seg 0 of the Lucero leg is about 2375,
        /// and the market box starts about 25 m in. Measured in Play on 3 Nov (2575 put the first market row at seg ~200).</summary>
        public const float MarketStartLap = 2400f;
        /// <summary>The market profile hands the road to Old Malolos from here, as the old-town profile did.</summary>
        public const float HandBackLap = 3010f;

        enum Kind { Jump, Slide, Wall, Trip }
        struct Spec { public string key; public Kind kind; public float lo, hi, width, depth, scale; public float weight; public bool cue; }

        static readonly Spec[] Specs =
        {
            new Spec { key = "PM_J01_FruitCrateStack",   kind = Kind.Jump, weight = 1.4f, cue = true },
            new Spec { key = "PM_J02_RolledTarpBamboo",  kind = Kind.Jump, weight = .8f,  cue = true },
            new Spec { key = "PM_J03_FallenYellowBarrier", kind = Kind.Jump, weight = .8f, cue = true },
            new Spec { key = "PM_J04_PlasticBasinRow",   kind = Kind.Jump, weight = .8f,  cue = true },
            new Spec { key = "PM_J05_SackBoxPile",       kind = Kind.Jump, weight = .8f,  cue = true },
            new Spec { key = "PM_S01_HangingClothesRack", kind = Kind.Slide, lo = 1.2f,  hi = 2.09f, width = 2.4f, weight = 1.6f, cue = true },   // the signature slide
            new Spec { key = "PM_S02_LowUmbrellaCanopy",  kind = Kind.Slide, lo = 1.38f, hi = 2.75f, width = 2.6f, weight = .9f, cue = true },
            new Spec { key = "PM_S03_SaggingTarpAwning",  kind = Kind.Slide, lo = 1.32f, hi = 2.05f, width = 2.5f, weight = .9f, cue = true },
            new Spec { key = "PM_S04_HangingBanner",      kind = Kind.Slide, lo = 1.22f, hi = 2.00f, width = 2.3f, weight = .8f, cue = true },
            new Spec { key = "PM_W01_ParkedTricycle",    kind = Kind.Wall, weight = .8f },
            new Spec { key = "PM_W02_MotorcycleRow",     kind = Kind.Wall, weight = .8f },
            new Spec { key = "PM_W03_GreenMulticab",     kind = Kind.Wall, weight = .8f },
            new Spec { key = "PM_W04_LoadedVendorCart",  kind = Kind.Wall, weight = 1.0f },
            new Spec { key = "PM_W05_FruitStallUmbrella", kind = Kind.Wall, width = 2.15f, depth = 1.2f, weight = 1.0f },
            new Spec { key = "PM_W06_ParkedJeepney",     kind = Kind.Wall, weight = .6f },
            new Spec { key = "PM_T01a_BananaPeel",       kind = Kind.Trip, weight = .5f, scale = 1.5f },
            new Spec { key = "PM_T01b_Cabbage",          kind = Kind.Trip, weight = .5f },
            new Spec { key = "PM_T01c_Watermelon",       kind = Kind.Trip, weight = .5f },
            new Spec { key = "PM_T01d_RolledFruit",      kind = Kind.Trip, weight = .5f },
        };

        public static string PrefabPath(string key) => $"{PrefabDir}Obs_{key}_Game.prefab";

        [MenuItem("Tools/Malolos Rush/Public Market: Build Obstacles And Profile")]
        public static void BuildMenu() => Debug.Log(BuildPrefabs() + "\n" + BuildProfile());

        public static string BuildPrefabs()
        {
            var log = new System.Text.StringBuilder();
            string png = Dir + "PublicMarket_BaseColor.png";
            AssetDatabase.ImportAsset(png);
            if (AssetImporter.GetAtPath(png) is TextureImporter ti)
            { ti.sRGBTexture = true; ti.mipmapEnabled = false; ti.filterMode = FilterMode.Bilinear; ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = 512; ti.SaveAndReimport(); }
            string matPath = Dir + "M_PublicMarket.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, matPath); }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(png));
            mat.SetFloat("_Smoothness", .2f); mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            var chevY = LoadFx("FX_Chevron_Yellow.mat"); var chevB = LoadFx("FX_Chevron_Blue.mat");
            if (chevY == null || chevB == null) log.AppendLine("WARNING: heritage chevron materials not found; floor cues skipped");

            foreach (var s in Specs)
            {
                string fbx = Dir + s.key + ".fbx";
                AssetDatabase.ImportAsset(fbx);
                if (AssetImporter.GetAtPath(fbx) is ModelImporter mi)
                { mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importCameras = mi.importLights = mi.importAnimation = false; mi.SaveAndReimport(); }
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                if (model == null) { log.AppendLine("MISSING " + fbx); continue; }
                var root = new GameObject($"Obs_{s.key}_Game");
                root.tag = "Obstacle"; root.layer = LayerMask.NameToLayer("Obstacle");
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                vis.name = "Visual"; vis.transform.localPosition = Vector3.zero; if (s.scale > 0f) vis.transform.localScale = Vector3.one * s.scale;
                vis.transform.localRotation = Quaternion.Euler(0, 180, 0);          // the exporter keeps the front toward +Z: turn it to face the runner
                foreach (var r in vis.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
                var rs = vis.GetComponentsInChildren<Renderer>();
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                var bc = root.AddComponent<BoxCollider>();
                switch (s.kind)
                {
                    case Kind.Slide:    // only the bar region blocks; poles and feet are visual (never in the sliding corridor)
                        bc.size = new Vector3(s.width, s.hi - s.lo, b.size.z); bc.center = new Vector3(b.center.x, (s.lo + s.hi) / 2f, b.center.z); break;
                    case Kind.Trip:     // a trigger, like the pothole: a trip, not a crash
                        bc.isTrigger = true; bc.size = new Vector3(Mathf.Max(1.1f, b.size.x * .95f), .9f, Mathf.Max(1.1f, b.size.z * 1.05f)); bc.center = new Vector3(b.center.x, .45f, b.center.z);
                        root.AddComponent<StumbleHazard>(); break;
                    case Kind.Wall: {
                        float w = s.width > 0f ? s.width : b.size.x * .96f;
                        bc.size = new Vector3(w, b.size.y, s.depth > 0f ? s.depth : b.size.z * .96f);   // the stall: only the table blocks, not the umbrella's reach
                        bc.center = new Vector3(b.center.x, b.min.y + b.size.y / 2f, s.depth > 0f ? 0f : b.center.z); break; }
                    default:            // jump: the box follows what you see
                        bc.size = new Vector3(b.size.x * .96f, b.size.y, b.size.z * .96f); bc.center = new Vector3(b.center.x, b.min.y + b.size.y / 2f, b.center.z); break;
                }
                if (s.cue && chevY != null && chevB != null) AddCue(root.transform, b, s.kind == Kind.Slide ? chevB : chevY, s.kind == Kind.Slide ? new Color(.35f, .75f, 1f) : new Color(1f, .85f, .2f));
                log.AppendLine($"{s.key}: visual {b.size:F2} top {b.max.y:F2}; box {bc.size:F2} at {bc.center:F2}{(bc.isTrigger ? " trigger" : "")}");
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(s.key));
                Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();
            return log.ToString();
        }

        static Material LoadFx(string file) => AssetDatabase.LoadAssetAtPath<Material>(FxDir + file);

        // three pulsing floor chevrons in front of the obstacle (prefab front is -Z), the same component and look as the heritage cues
        static void AddCue(Transform root, Bounds visual, Material mat, Color colour)
        {
            var fx = new GameObject("FX").transform; fx.SetParent(root, false);
            float z0 = visual.min.z - .9f; var list = new Renderer[3];
            for (int i = 0; i < 3; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(g.GetComponent<Collider>());
                g.name = "Chevron" + i; g.transform.SetParent(fx, false);
                g.transform.localPosition = new Vector3(0f, .06f, z0 - (2 - i) * 1.0f); g.transform.localRotation = Quaternion.Euler(90, 0, 0); g.transform.localScale = new Vector3(1.5f, .75f, 1f);
                var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                list[i] = r;
            }
            var f = fx.gameObject.AddComponent<HeritageFx>();
            var so = new SerializedObject(f);
            var c = so.FindProperty("chevrons"); c.arraySize = 3; for (int i = 0; i < 3; i++) c.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            so.FindProperty("chevronColor").colorValue = colour; so.FindProperty("haloPulseSpeed").floatValue = 3.2f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static string BuildProfile()
        {
            var log = new System.Text.StringBuilder();
            string oldTownPath = ProfilesDir + "ZoneProfile_OldTown.asset", path = ProfilesDir + "ZoneProfile_PublicMarket.asset";
            var oldTown = AssetDatabase.LoadAssetAtPath<ZoneProfile>(oldTownPath);
            var oldMalolos = AssetDatabase.LoadAssetAtPath<ZoneProfile>(ProfilesDir + "ZoneProfile_OldMalolos.asset");
            if (oldTown == null || oldMalolos == null) return "MISSING old-town or Old Malolos profile";
            var profile = AssetDatabase.LoadAssetAtPath<ZoneProfile>(path);
            if (profile == null) { AssetDatabase.CopyAsset(oldTownPath, path); profile = AssetDatabase.LoadAssetAtPath<ZoneProfile>(path); }
            profile.zoneLabel = "Lucero St Public Market - jump crates, slide clothes racks, dodge carts. No Karatigs or buses";
            profile.centerLaneObstacles = new List<RoadSpawner.SpawnableItem>();
            foreach (var s in Specs)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(s.key));
                if (prefab == null) { log.AppendLine("no prefab " + s.key); continue; }
                // 7 Nov (DON's overhaul): produce trip hazards are excluded and several variants are scenery only; the prefabs are kept
                if (SpawnPolicy.IsBlockedFromSpawning(prefab.name)) { log.AppendLine("not spawned (excluded produce trip hazard): " + s.key); continue; }
                profile.centerLaneObstacles.Add(new RoadSpawner.SpawnableItem { prefab = prefab, category = RoadSpawner.SpawnCategory.Obstacle, allowedLane = RoadSpawner.LaneType.Any, weight = s.weight });
            }
            profile.incomingLaneVehicles = new List<RoadSpawner.SpawnableItem>();     // never a Karatig, bus or jeepney that drives
            profile.sameDirectionVehicles = new List<RoadSpawner.SpawnableItem>();
            profile.forbidMovingTraffic = true;                  // 7 Nov: no moving traffic in the market, not even from RoadSpawner's default lists
            profile.usePatternDirector = true; profile.patternDirectorSkipZones = new int[0];
            profile.directorZoneOverride = 8;
            profile.patternRestScale = .35f;                     // 3 Nov: DON found the market too empty - busier, every gap still validated
            profile.ignoredNoSpawnVolumes = new[] { "NoSpawn_LuceroMarket" };
            profile.fallbackProfile = null; profile.fallbackAfterLapDistance = 0f;
            profile.redirectProfile = oldMalolos; profile.redirectFromLapDistance = HandBackLap;
            EditorUtility.SetDirty(profile);
            oldTown.redirectProfile = profile; oldTown.redirectFromLapDistance = MarketStartLap;
            EditorUtility.SetDirty(oldTown);
            AssetDatabase.SaveAssets();
            log.AppendLine($"ZoneProfile_PublicMarket: {profile.centerLaneObstacles.Count} obstacles, director zone id 8, hands to Old Malolos at lap {HandBackLap}; old-town profile redirects to it at lap {MarketStartLap}");
            return log.ToString();
        }
    }
}
#endif
