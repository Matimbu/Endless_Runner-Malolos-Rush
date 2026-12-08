#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Permanent traffic jam on the Flyover (north-bound, z 575..645), 3 Nov 2026 (DON: "this part is no spawn zone, so make permanent obstacles - a traffic jam of e-jeeps,
    /// a bus, motorcycles, potholes and cones"). Hand-placed like the Stopped_12 jeepney: the Game prefab with its VehicleMover off, a solid BoxCollider, tag Obstacle and
    /// HandPlacedItem. Fair by construction: the centre lane only ever holds trips (potholes) and a jumpable cone line; the vehicles queue in the side lanes.
    /// Lanes x 7.9 / 10.6 / 13.3 = the runner's lanes (centre line 10.6, lane distance 2.7). Menu: Flyover Jam: Build / Remove. Build replaces the holder, so it can be re-run.
    /// </summary>
    public static class FlyoverJamBuilder
    {
        const string Holder = "FlyoverJam_Permanent_v01";
        const string Veh = "Assets/MalolosRush/Art/Vehicles/GamePrefabs/";
        const string Obs = "Assets/MalolosRush/Prefabs/Obstacles/Static/";
        const float L = 7.9f, C = 10.6f, R = 13.3f;   // the runner's lanes: road centre x 10.6 (MalolosRoute.NorthX) +- 2.7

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
            var env = GameObject.Find("_Environment"); if (env == null) return "FAIL: no _Environment";
            Remove();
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
            var h = GameObject.Find(Holder); if (h == null) return "nothing to remove";
            Object.DestroyImmediate(h);
            return "flyover jam removed";
        }
    }
}
#endif
