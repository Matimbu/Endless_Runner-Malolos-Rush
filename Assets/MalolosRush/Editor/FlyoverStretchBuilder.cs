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
    /// Dresses the Malolos Crossing stretch (the one-way road beside the flyover, z 366..436) with a FIXED, hand-designed
    /// run of obstacles, two stopped vehicles and a coin trail along the safe path. Nothing spawns there: the stretch
    /// sits inside NoSpawn_FlyoverRampSplit. Every row leaves a way through, and the run alternates which path is
    /// open so the player keeps switching (paper REQ007: the narrow center path carries the hazards).
    ///
    /// Obstacles use the Road_Kit models with a trigger BoxCollider, tag/layer "Obstacle" (same contract as the
    /// spawned ones). Stopped vehicles are the rebranded game prefabs with their VehicleMover switched off.
    /// Everything carries HandPlacedItem, so coins and smashed obstacles come back for the next lap.
    /// Existing holders are preserved; remove them manually only after reviewing their contents.
    /// Menu: Tools/Malolos Rush/Build Flyover Stretch.
    /// </summary>
    public static class FlyoverStretchBuilder
    {
        const string Kit = "Assets/MalolosRush/Art/RoadKit/";
        const string Fleet = "Assets/MalolosRush/Art/Vehicles/GamePrefabs/";
        const string CoinPrefab = "Assets/MalolosRush/Prefabs/Obstacles/Static/Coin_New.prefab";
        const string Tricycle = "Assets/MalolosRush/Art/Vehicles/FleetMobile/Vehicles/Tricycle_Green_SideDoor/Prefabs/Tricycle_Green_SideDoor_Mobile.prefab";
        const float L = -2.7f + MalolosRoute.NorthX, C = MalolosRoute.NorthX, R = 2.7f + MalolosRoute.NorthX;

        // (z, lane x, item). Read top to bottom while running north; the open path is noted on the right.
        static readonly (float z, float x, string item)[] Layout =
        {
            // calmer first pass (user, 16 Oct: "chill, it's round 1"): three single moments, ~23 m apart, one lane each
            (370f + MalolosRoute.Dz, C, "Obs_TrafficCone"), (371.6f + MalolosRoute.Dz, C, "Obs_TrafficCone"),               // left or right
            (392.5f + MalolosRoute.Dz, R, "jeep:12_Blue_Roof_Jeepney_Game"),                                                // left or center (jeepney loading)
            (416f + MalolosRoute.Dz, L, "Obs_JerseyBarrier"),                                                               // center or right
        };

        // coin trail along the open path: (z from, z to, lane)
        static readonly (float z0, float z1, float x)[] Coins =
        {
            (366f + MalolosRoute.Dz, 368f + MalolosRoute.Dz, C), (374f + MalolosRoute.Dz, 378.5f + MalolosRoute.Dz, R), (381f + MalolosRoute.Dz, 386f + MalolosRoute.Dz, C), (389f + MalolosRoute.Dz, 399f + MalolosRoute.Dz, L),
            (401f + MalolosRoute.Dz, 410f + MalolosRoute.Dz, R), (413f + MalolosRoute.Dz, 422f + MalolosRoute.Dz, R), (425f + MalolosRoute.Dz, 433f + MalolosRoute.Dz, L),
        };

        [MenuItem("Tools/Malolos Rush/Build Flyover Stretch")]
        public static void Menu() => Build(false);
        public static void Run() => Build(true);

        static void Build(bool batch)
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)
            { Debug.LogError("Flyover stretch: open the intended scene in Edit mode first."); return; }
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            var existing = all.Where(t => t.name == "FlyoverStretch_Fixed").ToArray();
            if (existing.Length != 0)
            { Debug.LogWarning("Flyover stretch: existing holders preserved; inspect before rebuilding. Count: " + existing.Length); return; }
            var env = scene.GetRootGameObjects().Where(g => g.name == "_Environment").ToArray();
            if (env.Length != 1) { Debug.LogError("Flyover stretch: expected one _Environment root."); return; }
            var roadsFound = env[0].GetComponentsInChildren<Transform>(true).Where(t => t.name == "Roads" && t.parent == env[0].transform).ToArray();
            if (roadsFound.Length != 1) { Debug.LogError("Flyover stretch: expected one Roads child."); return; }
            var roads = roadsFound[0];
            var paths = Layout.Select(i => i.item.StartsWith("jeep:") ? Fleet + i.item.Substring(5) + ".prefab" : i.item == "trike" ? Tricycle : Kit + i.item + "/Prefabs/" + i.item + ".prefab").Concat(new[] { CoinPrefab }).Distinct();
            var missing = paths.Where(path => AssetDatabase.LoadAssetAtPath<GameObject>(path) == null).ToArray();
            if (missing.Length > 0) { Debug.LogError("Flyover stretch: missing prefabs:\n" + string.Join("\n", missing)); return; }
            var holder = new GameObject("FlyoverStretch_Fixed").transform;
            holder.SetParent(roads, false);
            var log = new StringBuilder();
            int obstacleLayer = LayerMask.NameToLayer("Obstacle");

            foreach (var (z, x, item) in Layout)
            {
                GameObject go;
                if (item.StartsWith("jeep:") || item == "trike")
                {
                    string path = item == "trike" ? Tricycle : Fleet + item.Substring(5) + ".prefab";
                    var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    go = (GameObject)PrefabUtility.InstantiatePrefab(pf, holder);
                    go.transform.SetPositionAndRotation(new Vector3(x, 0, z), pf.transform.rotation);   // faces the running direction
                    foreach (var mover in go.GetComponentsInChildren<VehicleMover>(true)) mover.enabled = false;   // stopped, loading
                    go.name = "Stopped_" + pf.name;
                }
                else
                {
                    var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{Kit}{item}/Prefabs/{item}.prefab");
                    go = (GameObject)PrefabUtility.InstantiatePrefab(pf, holder);
                    go.transform.SetPositionAndRotation(new Vector3(x, 0, z), Quaternion.identity);
                    // the Jersey barrier is modelled lengthwise; turn it across its path
                    if (item == "Obs_JerseyBarrier" && LocalBounds(go).size.z > LocalBounds(go).size.x)
                        go.transform.rotation = Quaternion.Euler(0, 90, 0);
                    var b = LocalBounds(go);
                    var bc = go.AddComponent<BoxCollider>();
                    bc.isTrigger = true;
                    bc.center = b.center;
                    // potholes are flat: give them a short volume to run into; never wider than one path
                    bc.size = new Vector3(Mathf.Min(b.size.x, 2.2f), Mathf.Max(b.size.y, item == "Obs_Pothole" ? .6f : .2f), b.size.z);
                    go.tag = "Obstacle";
                    foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.layer = obstacleLayer;
                    go.name = "Fixed_" + item;
                    if (item == "Obs_Pothole") go.AddComponent<StumbleHazard>();   // trips you, doesn't end the run
                }
                go.AddComponent<HandPlacedItem>();
                log.AppendLine($"{go.name} at z {z:F1} x {x:F1}");
            }

            var coin = AssetDatabase.LoadAssetAtPath<GameObject>(CoinPrefab);
            int coins = 0;
            // a coin in front of an obstacle hides it from the run camera (user, 16 Oct): none within 18 m before one
            var fixedPos = holder.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Fixed_")).Select(t => t.position).ToList();
            int skipped = 0;
            foreach (var (z0, z1, x) in Coins)
                for (float z = z0; z <= z1 + .01f; z += 2.5f)
                {
                    if (fixedPos.Any(o => Mathf.Abs(o.x - x) < 1.3f && o.z - z > -2f && o.z - z < 18f)) { skipped++; continue; }
                    var c = (GameObject)PrefabUtility.InstantiatePrefab(coin, holder);
                    c.transform.SetPositionAndRotation(new Vector3(x, 1f, z), coin.transform.rotation);
                    c.AddComponent<HandPlacedItem>();
                    coins++;
                }
            log.AppendLine($"{coins} coins ({skipped} left out: they would hide an obstacle)");
            EditorSceneManager.MarkSceneDirty(scene);
            // Leave saving to the user: the active scene can contain unrelated edits.
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/flyover_stretch.txt", log.ToString());
            Debug.Log("FLYOVER_STRETCH_BUILT");
            if (batch) EditorApplication.Exit(0);
        }

        /// <summary>Bounds of all meshes under go, in go's local space.</summary>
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

        /// <summary>Runner's-eye and overhead views of the stretch (needs a batch run WITHOUT -nographics).</summary>
        public static void Capture()
        {
            if (UnityEngine.SceneManagement.SceneManager.sceneCount > 0)
            {
                Debug.LogError("Flyover capture disabled: opening a scene can discard unsaved work.");
                return;
            }
            EditorSceneManager.OpenScene("Assets/Scenes/GamePlay.unity", OpenSceneMode.Single);
            var cam = new GameObject("CaptureCam").AddComponent<Camera>();
            cam.fieldOfView = 58; cam.farClipPlane = 1200;
            void Shot(Vector3 from, Vector3 at, string file)
            {
                cam.transform.position = from; cam.transform.LookAt(at);
                var rt = new RenderTexture(1400, 800, 24); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                var tex = new Texture2D(1400, 800, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1400, 800), 0, 0);
                File.WriteAllBytes(file, tex.EncodeToPNG()); RenderTexture.active = null; cam.targetTexture = null;
            }
            Shot(new Vector3(0, 4.2f, 340 + MalolosRoute.Dz), new Vector3(-2, 2, 385 + MalolosRoute.Dz), "Logs/cross_approach.png");
            Shot(new Vector3(0, 4.2f, 362 + MalolosRoute.Dz), new Vector3(0, 1.5f, 400 + MalolosRoute.Dz), "Logs/cross_runner.png");
            Shot(new Vector3(0, 4.2f, 395 + MalolosRoute.Dz), new Vector3(-1, 1.5f, 440 + MalolosRoute.Dz), "Logs/cross_runner2.png");
            Shot(new Vector3(-30, 60, 330 + MalolosRoute.Dz), new Vector3(-8, 0, 410 + MalolosRoute.Dz), "Logs/cross_air.png");
            Shot(new Vector3(-2, 3.2f, 452 + MalolosRoute.Dz), new Vector3(-40, 3f, 457 + MalolosRoute.Dz), "Logs/cross_turn.png");
            EditorApplication.Exit(0);
        }
    }
}
#endif
