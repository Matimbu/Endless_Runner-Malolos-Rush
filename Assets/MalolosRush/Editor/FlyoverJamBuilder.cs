#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Linq;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Permanent traffic jam on the Flyover (north-bound, z 575..645), 3 Nov 2026 (DON: "this part is no spawn zone, so make permanent obstacles - a traffic jam of e-jeeps,
    /// a bus, motorcycles, potholes and cones"). Hand-placed like the Stopped_12 jeepney: the Game prefab with its VehicleMover off, a solid BoxCollider, tag Obstacle and
    /// HandPlacedItem. Fair by construction: the centre lane only ever holds trips (potholes) and a jumpable cone line; the vehicles queue in the side lanes.
    /// Lanes x 7.9 / 10.6 / 13.3 = the runner's lanes (centre line 10.6, lane distance 2.7). Existing holders are preserved.
    /// </summary>
    public static class FlyoverJamBuilder
    {
        const string Holder = "FlyoverJam_Permanent_v01";
        const string Veh = "Assets/MalolosRush/Art/Vehicles/GamePrefabs/";
        const string Obs = "Assets/MalolosRush/Prefabs/Obstacles/Static/";
        const float L = MalolosRoute.NorthX - 2.7f, C = MalolosRoute.NorthX, R = MalolosRoute.NorthX + 2.7f;

        // prefab, x, z, extra yaw
        static readonly (string path, float x, float z, float yaw)[] Items =
        {
            // left lane: cones, a multicab, (the old jersey barrier at z 611), the bus, cones
            (Obs + "Obs_ConeLine_Game.prefab", L, 578f, 0f),
            (Obs + "Obs_PM_W03_GreenMulticab_Game.prefab", L, 598f, 0f),
            (Veh + "08_Biliwak_Transit_Game.prefab", L, 622f, 180f),
            (Obs + "Obs_ConeBarrier_Game.prefab", L, 637f, 0f),
            // right lane: the queue - pothole, motorcycles, e-jeeps, Karatigs, a tricycle
            (Obs + "Pothole.prefab", R, 582f, 0f),
            (Obs + "Obs_PM_W02_MotorcycleRow_Game.prefab", R, 590f, 0f),
            (Veh + "01_Saraya_EJeep_Game.prefab", R, 602f, 180f),
            (Veh + "05_Malolos_Karatig_Incoming_Game_v01.prefab", R, 612f, 180f),
            (Veh + "03_Kismi_EJeep_Game.prefab", R, 622f, 180f),
            (Veh + "05_Malolos_Karatig_Incoming_SilverRed_Game_v01.prefab", R, 632f, 180f),
            (Obs + "Obs_PM_W01_ParkedTricycle_Game.prefab", R, 640f, 0f),
            // centre lane: only trips and a hop - the way through
            (Obs + "Pothole.prefab", C, 584f, 0f),
            (Obs + "Obs_OB_PotholeTile_Game.prefab", C, 604f, 0f),
            (Obs + "Pothole.prefab", C, 627f, 0f),
            (Obs + "Obs_ConeLine_Game.prefab", C, 641f, 0f),
        };

        [MenuItem("Tools/Malolos Rush/Flyover Jam: Build")]
        public static void BuildMenu() => Debug.Log(Build());
        [MenuItem("Tools/Malolos Rush/Flyover Jam: Remove")]
        public static void RemoveMenu() => Debug.Log(Remove());

        public static string Build()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode) return "FAIL: open the intended scene in Edit mode";
            var roots = scene.GetRootGameObjects();
            var existing = roots.SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Where(t => t.name == Holder).ToArray();
            if (existing.Length > 0) return "Existing jam holders preserved; inspect before rebuilding. Count: " + existing.Length;
            var envs = roots.Where(g => g.name == "_Environment").ToArray();
            if (envs.Length != 1) return "FAIL: expected one _Environment root";
            var missing = Items.Select(i => i.path).Distinct().Where(path => AssetDatabase.LoadAssetAtPath<GameObject>(path) == null).ToArray();
            if (missing.Length > 0) return "FAIL: missing prefabs:\n" + string.Join("\n", missing);
            var env = envs[0];
            var holder = new GameObject(Holder); holder.transform.SetParent(env.transform, false);
            var log = new System.Text.StringBuilder();
            foreach (var it in Items)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(it.path);
                if (prefab == null) { log.AppendLine("missing " + it.path); continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder.transform);
                go.name = "Jam_" + prefab.name;
                go.transform.position = new Vector3(it.x, 0f, it.z);
                go.transform.rotation = prefab.transform.rotation * Quaternion.Euler(0f, it.yaw, 0f);
                go.tag = "Obstacle";
                var mover = go.GetComponent<VehicleMover>(); if (mover != null) mover.enabled = false;
                if (go.GetComponent<HandPlacedItem>() == null) go.AddComponent<HandPlacedItem>();
                log.AppendLine(go.name + " at " + go.transform.position.ToString("F1") + " rot " + go.transform.eulerAngles.y.ToString("F0"));
            }
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(holder.scene);
            return "Flyover jam built\n" + log;
        }

        public static string Remove()
        {
            return "Removal disabled to protect hand-authored changes; inspect before removing manually.";
        }
    }
}
#endif
