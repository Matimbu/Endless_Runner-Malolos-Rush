#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Permanent traffic jam on the three streets round the Cathedral (West Rd south, South Rd east, East Rd north), 3 Nov 2026. Their NoSpawn boxes cover them end to end,
    /// so nothing spawns there (DON: make permanent obstacles - e-jeeps, a bus, motorcycles, potholes, cones). Same recipe as the Flyover jam: Game prefab, VehicleMover off,
    /// solid collider, tag Obstacle, HandPlacedItem. Placed along each leg from its start corner (s metres) in the runner's lanes: centre line +- 2.7 (left = incoming side).
    /// The centre lane only ever holds potholes (trips) so there is always a way through. DON's two parked Karatigs on East Rd stay. Menu: Cathedral Jam: Build / Remove.
    /// </summary>
    public static class CathedralJamBuilder
    {
        const string Holder = "CathedralJam_Permanent_v01";
        const string Veh = "Assets/MalolosRush/Art/Vehicles/GamePrefabs/";
        const string Obs = "Assets/MalolosRush/Prefabs/Obstacles/Static/";
        const float Lane = 2.7f;
        const int Left = -1, Mid = 0, Right = 1;

        // leg start corner, heading (deg: 0 = +Z, 90 = +X, 180 = -Z)
        static readonly (string name, Vector3 origin, float heading)[] Legs =
        {
            ("West", new Vector3(-893f, 0f, 480f), 180f),
            ("South", new Vector3(-893f, 0f, 416.6f), 90f),
            ("East", new Vector3(-814.2f, 0f, 416.6f), 0f),
        };

        static readonly (int leg, string path, int lane, float s)[] Items =
        {
            // West Rd (63 m): the new Karatig skins, a pair of parked tricycles, a green lorry, motorcycles. Coins weave through (CathedralCoinBuilder).
            (0, Obs + "Obs_ConeLine_Game.prefab", Right, 10f),
            (0, Obs + "Pothole.prefab", Mid, 12f),
            (0, Veh + "05_Malolos_Karatig_Incoming_Festive_Game_v01.prefab", Left, 20f),
            (0, Obs + "Obs_PM_W01_ParkedTricycle_Game.prefab", Right, 24f),
            (0, Obs + "Obs_PM_W01_ParkedTricycle_Game.prefab", Right, 28f),
            (0, Obs + "Obs_PM_W03_GreenMulticab_Game.prefab", Left, 34f),
            (0, Obs + "Pothole.prefab", Mid, 38f),
            (0, Obs + "Obs_PM_W02_MotorcycleRow_Game.prefab", Right, 42f),
            (0, Veh + "05_Malolos_Karatig_Incoming_SilverRed_Game_v01.prefab", Left, 46f),
            (0, Veh + "05_Malolos_Karatig_Incoming_PaleBlue_Game_v01.prefab", Right, 52f),
            (0, Veh + "Tricycle_Green_SideDoor_Incoming_Game_v01.prefab", Left, 56f),
            // South Rd (79 m): the longest queue, tricycles along the kerb
            (1, Obs + "Obs_PM_W02_MotorcycleRow_Game.prefab", Left, 8f),
            (1, Obs + "Obs_PM_W01_ParkedTricycle_Game.prefab", Right, 12f),
            (1, Obs + "Pothole.prefab", Mid, 20f),
            (1, Veh + "05_Malolos_Karatig_Incoming_PaleBlue_Game_v01.prefab", Right, 24f),
            (1, Veh + "05_Malolos_Karatig_Incoming_SilverRed_Game_v01.prefab", Right, 33f),
            (1, Veh + "05_Malolos_Karatig_Incoming_PaleBlue_Game_v01.prefab", Left, 45f),
            (1, Obs + "Obs_PM_W03_GreenMulticab_Game.prefab", Left, 36f),
            (1, Obs + "Obs_ConeBarrier_Game.prefab", Right, 40f),
            (1, Veh + "Tricycle_Green_SideDoor_Incoming_Game_v01.prefab", Right, 44f),
            (1, Obs + "Obs_OB_PotholeTile_Game.prefab", Mid, 52f),
            (1, Veh + "05_Malolos_Karatig_Incoming_SilverRed_Game_v01.prefab", Left, 54f),
            (1, Obs + "Obs_PM_W02_MotorcycleRow_Game.prefab", Right, 62f),
            (1, Obs + "Obs_PM_W01_ParkedTricycle_Game.prefab", Right, 66f),
            (1, Veh + "05_Malolos_Karatig_Incoming_Festive_Game_v01.prefab", Left, 70f),
            // East Rd (63 m): DON's two parked Karatigs are already here (s 20 and 42)
            (2, Obs + "Obs_OB_PotholeTile_Game.prefab", Mid, 10f),
            (2, Obs + "Obs_ConeLine_Game.prefab", Left, 14f),
            (2, Obs + "Pothole.prefab", Mid, 28f),
            (2, Obs + "Obs_PM_W02_MotorcycleRow_Game.prefab", Right, 30f),
            (2, Obs + "Obs_PM_W01_ParkedTricycle_Game.prefab", Right, 34f),
            (2, Obs + "Obs_PM_W03_GreenMulticab_Game.prefab", Right, 46f),
            (2, Veh + "05_Malolos_Karatig_Incoming_Festive_Game_v01.prefab", Right, 18f),
            (2, Veh + "05_Malolos_Karatig_Incoming_PaleBlue_Game_v01.prefab", Left, 44f),
            (2, Obs + "Obs_PM_W01_ParkedTricycle_Game.prefab", Left, 52f),
        };

        [MenuItem("Tools/Malolos Rush/Cathedral Jam: Build")]
        public static void BuildMenu() => Debug.Log(Build());
        [MenuItem("Tools/Malolos Rush/Cathedral Jam: Remove")]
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
                var leg = Legs[it.leg];
                var rot = Quaternion.Euler(0f, leg.heading, 0f);
                var fwd = rot * Vector3.forward; var right = rot * Vector3.right;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder.transform);
                go.name = "Jam_" + leg.name + "_" + prefab.name;
                go.transform.SetPositionAndRotation(leg.origin + fwd * it.s + right * (it.lane * Lane), rot);
                go.tag = "Obstacle";
                var mover = go.GetComponent<VehicleMover>(); if (mover != null) mover.enabled = false;
                if (go.GetComponent<HandPlacedItem>() == null) go.AddComponent<HandPlacedItem>();
                log.AppendLine(go.name + " " + go.transform.position.ToString("F1"));
            }
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(holder.scene);
            return "Cathedral jam built\n" + log;
        }

        public static string Remove()
        {
            var h = GameObject.Find(Holder); if (h == null) return "nothing to remove";
            Object.DestroyImmediate(h);
            return "cathedral jam removed";
        }
    }
}
#endif
