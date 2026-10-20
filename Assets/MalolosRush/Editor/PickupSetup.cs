#if UNITY_EDITOR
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
    /// Puts the Style 03 pickups into the game (re-run safe). Menu: Tools/Malolos Rush/Setup Pickups.
    ///  - Power-ups: the spawner's five power-up prefabs keep their PowerUpPickup logic and collider; the grey
    ///    placeholder mesh is hidden and the Style 03 model (Cobra, Motorcycle, Coin Magnet, Crowd Evasion, Ambulance)
    ///    is added as "Style03Visual".
    ///  - Relics: one per landmark zone (the paper's eight), placed on the route under "_Environment/Roads/Route_Relics"
    ///    with the game's RelicPickup + RelicDefinition and the Style 03 relic model; traffic is kept off each spot.
    ///  - Pothole: the brown placeholder pothole in the spawner is replaced by the Road_Kit pothole (same components).
    /// </summary>
    public static class PickupSetup
    {
        const string Kit = "Assets/MalolosRush/Art/RoadKit/";
        const string RelicKit = "Assets/MalolosRush/Art/Relics/Prefabs/";
        static readonly (string game, string visual)[] PowerUps =
        {
            ("Assets/MalolosRush/Prefabs/PowerUps/PowerUp_Cobra.prefab", "Assets/MalolosRush/Art/PowerUps/LocalizedPickups/Prefabs/PowerUp_Cobra_Pickup.prefab"),
            ("Assets/MalolosRush/Prefabs/PowerUps/PowerUp_Motorcycle.prefab", "Assets/MalolosRush/Art/PowerUps/LocalizedPickups/Prefabs/PowerUp_Motorcycle_Pickup.prefab"),
            ("Assets/MalolosRush/Prefabs/PowerUps/PowerUp_CoinMagnet.prefab", "Assets/MalolosRush/Art/PowerUps/Pickups/Prefabs/Coin_Magnet_Style03_Pickup.prefab"),
            ("Assets/MalolosRush/Prefabs/PowerUps/PowerUp_CrowdEvasion.prefab", "Assets/MalolosRush/Art/PowerUps/Pickups/Prefabs/Crowd_Evasion_Style03_Pickup.prefab"),
            ("Assets/MalolosRush/Prefabs/PowerUps/PowerUp_Ambulance.prefab", "Assets/MalolosRush/Art/PowerUps/Pickups/Prefabs/Ambulance_Style03_Pickup.prefab"),
        };
        // zone index -> Style 03 relic model (the paper's list)
        static readonly string[] RelicModels =
            { "Relic_Student_ID", "Relic_Flyover_Sign", "Relic_Congress_Medal", "Relic_Barasoain_Scroll", "Relic_Printing_Block",
              "Relic_Cathedral_Bell", "Relic_Kababaihan_Petition", "Relic_Elizabeth_Key" };
        const string OldPothole = "Assets/MalolosRush/Prefabs/Obstacles/Static/Pothole.prefab";
        const string NewPothole = Kit + "GamePrefabs/Obs_Pothole_Game.prefab";

        static StringBuilder log;

        [MenuItem("Tools/Malolos Rush/Setup Pickups")]
        public static void Menu() => Setup(false);
        public static void Run() => Setup(true);

        static void Setup(bool batch)
        {
            log = new StringBuilder();
            EnsureAuraMaterials();
            foreach (var (game, visual) in PowerUps) DressPowerUp(game, visual);
            var newPothole = BuildPothole();

            var scene = EditorSceneManager.OpenScene("Assets/Scenes/GamePlay.unity", OpenSceneMode.Single);
            SwapInPools(new SerializedObject(Object.FindFirstObjectByType<RoadSpawner>()), newPothole);
            foreach (var guid in AssetDatabase.FindAssets("t:ZoneProfile"))
            {
                var prof = AssetDatabase.LoadAssetAtPath<ZoneProfile>(AssetDatabase.GUIDToAssetPath(guid));
                if (SwapInPools(new SerializedObject(prof), newPothole)) EditorUtility.SetDirty(prof);
            }
            PlaceRelics(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/pickup_setup.txt", log.ToString());
            Debug.Log("PICKUPS_SETUP");
            if (batch) EditorApplication.Exit(0);
        }

        /// <summary>A visual-only copy of a Style 03 prefab: colliders, rigidbodies and gameplay scripts removed,
        /// hover/spin scripts kept.</summary>
        static GameObject VisualOnly(string path, Transform parent, string name)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (pf == null) { log.AppendLine("MISSING " + path); return null; }
            var v = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            PrefabUtility.UnpackPrefabInstance(v, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            v.name = name;
            foreach (var c in v.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var r in v.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(r);
            foreach (var mb in v.GetComponentsInChildren<MonoBehaviour>(true))
                if (!mb.GetType().Name.Contains("Hover") && !mb.GetType().Name.Contains("Spin")) Object.DestroyImmediate(mb);
            return v;
        }

        // ---- "not a coin" aura: coins are gold, so power-ups glow cyan and relics violet (with a light beam)
        const string Fx = "Assets/MalolosRush/Art/FX/";
        static readonly Color PowerUpAura = new Color(.3f, .9f, 1f), RelicAura = new Color(.75f, .45f, 1f);
        static Material glowMat, ringMat;

        static void EnsureAuraMaterials()
        {
            Directory.CreateDirectory(Fx);
            glowMat = AuraMaterial("M_PickupGlow", Texture("T_SoftGlow", r => Mathf.Pow(Mathf.Clamp01(1f - r), 2.2f)));
            ringMat = AuraMaterial("M_PickupRing", Texture("T_Ring", r => Mathf.Exp(-Mathf.Pow((r - .8f) / .07f, 2f))));
        }

        static Texture2D Texture(string name, System.Func<float, float> alphaAtRadius)
        {
            string path = Fx + name + ".png";
            if (!File.Exists(path))
            {
                const int n = 128;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float r = new Vector2(x - n / 2f + .5f, y - n / 2f + .5f).magnitude / (n / 2f);
                        tex.SetPixel(x, y, new Color(1, 1, 1, r >= 1f ? 0f : alphaAtRadius(r)));
                    }
                File.WriteAllBytes(path, tex.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material AuraMaterial(string name, Texture2D tex)
        {
            string path = Fx + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);                 // transparent
            m.SetFloat("_Blend", 2f);                   // additive
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            EditorUtility.SetDirty(m);
            return m;
        }

        static void AddAura(GameObject go, Color c, bool beam, Transform bounce)
        {
            var a = go.GetComponent<PickupAura>();
            if (a == null) a = go.AddComponent<PickupAura>();
            a.Configure(glowMat, ringMat, c, beam, bounce);
            EditorUtility.SetDirty(a);
        }

        static void DressPowerUp(string gamePath, string visualPath)
        {
            var root = PrefabUtility.LoadPrefabContents(gamePath);
            var old = root.transform.Find("Style03Visual");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var mr = root.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = false;                       // the grey placeholder
            var v = VisualOnly(visualPath, root.transform, "Style03Visual");
            if (v != null)
            {
                v.transform.localPosition = Vector3.zero;     // the model keeps its own upright rotation
                // ...except the three Art/PowerUps/Pickups (PowerUpsStyle03) models, which were exported lying down (Blender Z-up never converted)
                var model = v.transform.Find("Visual");
                if (visualPath.Contains("/Art/PowerUps/Pickups/") && model != null) model.localRotation = Quaternion.Euler(90, 0, 0);
                // keep the pickup about a metre across, whatever the model's own scale (measured from the meshes:
                // renderer bounds are not valid inside a prefab being edited)
                v.transform.localScale = Vector3.one;
                var lb = MeshBounds(v.transform, root.transform);
                float size = Mathf.Max(lb.size.x, lb.size.y, lb.size.z);
                if (size > .001f)
                {
                    float s = 1.1f / size;
                    v.transform.localScale = Vector3.one * s;
                    v.transform.localPosition = -lb.center * s;
                }
                log.AppendLine($"  model size {size:F2} m -> scale {(size > .001f ? 1.1f / size : 1f):F3}");
            }
            AddAura(root, PowerUpAura, false, v != null ? v.transform : null);
            PrefabUtility.SaveAsPrefabAsset(root, gamePath);
            PrefabUtility.UnloadPrefabContents(root);
            log.AppendLine($"power-up {Path.GetFileNameWithoutExtension(gamePath)} <- {Path.GetFileNameWithoutExtension(visualPath)}");
        }

        /// <summary>Bounds of every mesh under `of`, in `space`'s local coordinates.</summary>
        static Bounds MeshBounds(Transform of, Transform space)
        {
            Bounds? acc = null;
            foreach (var mf in of.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                var m = space.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var p = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) != 0 ? 1 : -1, (i & 2) != 0 ? 1 : -1, (i & 4) != 0 ? 1 : -1)));
                    if (acc == null) acc = new Bounds(p, Vector3.zero); else { var a = acc.Value; a.Encapsulate(p); acc = a; }
                }
            }
            foreach (var smr in of.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null) continue;
                var mb = smr.sharedMesh.bounds;
                var m = space.worldToLocalMatrix * smr.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var p = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) != 0 ? 1 : -1, (i & 2) != 0 ? 1 : -1, (i & 4) != 0 ? 1 : -1)));
                    if (acc == null) acc = new Bounds(p, Vector3.zero); else { var a = acc.Value; a.Encapsulate(p); acc = a; }
                }
            }
            return acc ?? new Bounds(Vector3.zero, Vector3.one);
        }

        static GameObject BuildPothole()
        {
            var oldPf = AssetDatabase.LoadAssetAtPath<GameObject>(OldPothole);
            var kitPf = AssetDatabase.LoadAssetAtPath<GameObject>($"{Kit}Obs_Pothole/Prefabs/Obs_Pothole.prefab");
            var root = new GameObject("Obs_Pothole_Game");
            var vis = (GameObject)PrefabUtility.InstantiatePrefab(kitPf, root.transform);
            vis.transform.localPosition = new Vector3(0, .01f, 0);
            if (oldPf != null)
            {
                root.tag = oldPf.tag;
                root.layer = oldPf.layer;
                root.transform.rotation = oldPf.transform.rotation;
                foreach (var comp in oldPf.GetComponents<Component>())
                {
                    if (comp is Transform || comp is MeshFilter || comp is MeshRenderer) continue;
                    var nc = root.AddComponent(comp.GetType());
                    EditorUtility.CopySerialized(comp, nc);
                }
            }
            // fit the collider to the kit pothole (flat, so give it a short body to run into)
            var rs = vis.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            foreach (var bc in root.GetComponents<BoxCollider>())
            {
                bc.center = root.transform.InverseTransformPoint(b.center + Vector3.up * .3f);
                bc.size = new Vector3(Mathf.Min(b.size.x, 2.2f), .6f, Mathf.Min(b.size.z, 2.2f));
            }
            if (root.GetComponent<Collider>() == null)
            {
                var bc = root.AddComponent<BoxCollider>();
                bc.isTrigger = true; bc.center = new Vector3(0, .3f, 0); bc.size = new Vector3(Mathf.Min(b.size.x, 2.2f), .6f, Mathf.Min(b.size.z, 2.2f));
            }
            // a pothole trips you (stumble, guard closes in) instead of ending the run - see StumbleHazard
            foreach (var c in root.GetComponents<Collider>()) c.isTrigger = true;
            if (root.GetComponent<StumbleHazard>() == null) root.AddComponent<StumbleHazard>();
            foreach (var t in root.GetComponentsInChildren<Transform>()) t.gameObject.layer = root.layer;
            Directory.CreateDirectory(Kit + "GamePrefabs");
            var saved = PrefabUtility.SaveAsPrefabAsset(root, NewPothole);
            Object.DestroyImmediate(root);
            log.AppendLine($"pothole: {OldPothole} -> {NewPothole} (components: {string.Join(", ", saved.GetComponents<Component>().Select(c => c.GetType().Name))})");
            return saved;
        }

        static bool SwapInPools(SerializedObject so, GameObject newPothole)
        {
            bool changed = false;
            foreach (var pn in new[] { "centerLaneObstacles", "incomingLaneVehicles", "sameDirectionVehicles" })
            {
                var list = so.FindProperty(pn);
                if (list == null) continue;
                for (int i = 0; i < list.arraySize; i++)
                {
                    var pf = list.GetArrayElementAtIndex(i).FindPropertyRelative("prefab");
                    if (pf.objectReferenceValue != null && AssetDatabase.GetAssetPath(pf.objectReferenceValue) == OldPothole)
                    {
                        pf.objectReferenceValue = newPothole;
                        changed = true;
                    }
                }
            }
            if (changed) { so.ApplyModifiedPropertiesWithoutUndo(); log.AppendLine("pothole swapped in " + so.targetObject.name); }
            return changed;
        }

        static void PlaceRelics(UnityEngine.SceneManagement.Scene scene)
        {
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
            var roads = all.First(t => t.name == "Roads");
            var old = roads.Find("Route_Relics");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var holder = new GameObject("Route_Relics").transform;
            holder.SetParent(roads, false);
            var dbg = all.FirstOrDefault(t => t != null && t.name == "TEST_RelicPickup_Placeholder");
            if (dbg != null) dbg.gameObject.SetActive(false);

            var defs = AssetDatabase.FindAssets("t:RelicDefinition", new[] { "Assets/MalolosRush/Data/Relics" })
                .Select(g => AssetDatabase.LoadAssetAtPath<RelicDefinition>(AssetDatabase.GUIDToAssetPath(g))).Where(d => d != null).ToList();
            Vector3 On(int leg, float along) => Corners[leg].p + LegDir(leg) * along;
            var spots = new (int zone, Vector3 p, Vector3 dir)[]
            {
                (0, new Vector3(0, 0, 60f), Vector3.forward),                                   // SKI College start
                (1, new Vector3(NorthX, 0, PaseoZ - 13f), Vector3.forward),                     // flyover, past the obstacle run
                (2, On(Paseo, 120f), LegDir(Paseo)),
                (3, On(Paseo, BarasoainAlong - 20f), LegDir(Paseo)),                                          // by Barasoain
                (4, On(BankOfCommerce, 50f), LegDir(BankOfCommerce)),                          // by Casa Real
                (5, On(Jacinto, 30f), LegDir(Jacinto)),                                         // by the Cathedral
                (6, On(BahayLeg, 35f), LegDir(BahayLeg)),                                       // by Bahay Paaralan
                (7, On(Lucero, LegLength(Lucero) - 90f), LegDir(Lucero)),                       // by the Saint Elizabeth lots
            };
            int noSpawn = LayerMask.NameToLayer("NoSpawn");
            foreach (var (zone, p, dir) in spots)
            {
                var def = defs.FirstOrDefault(d => d.landmarkZoneIndex == zone);
                if (def == null) { log.AppendLine($"no RelicDefinition for zone {zone}"); continue; }
                var go = new GameObject($"Relic_{zone}_{def.relicId}");
                go.transform.SetParent(holder, false);
                go.transform.SetPositionAndRotation(p + Vector3.up * 1.2f, Quaternion.LookRotation(dir));
                var col = go.AddComponent<SphereCollider>();
                col.isTrigger = true;
                col.radius = .9f;
                var pick = go.AddComponent<RelicPickup>();
                var so = new SerializedObject(pick);
                so.FindProperty("relicData").objectReferenceValue = def;
                so.ApplyModifiedPropertiesWithoutUndo();
                var v = VisualOnly($"{RelicKit}{RelicModels[zone]}_Pickup.prefab", go.transform, "Style03Visual");
                if (v != null) { v.transform.localPosition = Vector3.zero; v.transform.localRotation = Quaternion.identity; }
                AddAura(go, RelicAura, true, v != null ? v.transform : null);
                // keep spawned traffic off the relic
                var ns = new GameObject("NoSpawn_Relic");
                ns.transform.SetParent(go.transform, false);
                ns.transform.localPosition = new Vector3(0, .3f, 0);
                var bc = ns.AddComponent<BoxCollider>();
                bc.isTrigger = true;
                bc.size = new Vector3(4f, 4f, 24f);
                ns.layer = noSpawn;
                ns.AddComponent<NoSpawnZone>();
                log.AppendLine($"relic zone {zone} {def.relicName} ({RelicModels[zone]}) at {p:F1}");
            }
        }
    }
}
#endif
