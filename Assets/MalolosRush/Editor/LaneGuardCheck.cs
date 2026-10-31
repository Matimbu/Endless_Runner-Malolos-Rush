#if UNITY_EDITOR
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>Checks RoadSpawner's rule that a moving vehicle is never planned through a static obstacle in its own lane (29 Oct 2026).</summary>
    public static class LaneGuardCheck
    {
        [MenuItem("Tools/Malolos Rush/Check: vehicle vs obstacle lane guard")]
        public static void Menu() => Debug.Log(Run());

        public static string Run()
        {
            var go = new GameObject("tmpSpawner"); go.SetActive(false);
            try
            {
                var rs = go.AddComponent<RoadSpawner>();
                var t = typeof(RoadSpawner);
                var plan = t.GetMethod("Plan", BindingFlags.NonPublic | BindingFlags.Instance);
                var laneT = t.GetNestedType("LaneType", BindingFlags.NonPublic | BindingFlags.Public);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MalolosRush/Prefabs/Obstacles/Static/Obs_UTurnJeep_FromLeft_Game.prefab");
                RoadSpawner.SpawnableItem Mk(RoadSpawner.SpawnCategory c) { var it = new RoadSpawner.SpawnableItem(); it.category = c; it.prefab = prefab; return it; }
                bool P(RoadSpawner.SpawnCategory c, string lane, float d) => (bool)plan.Invoke(rs, new object[] { Mk(c), System.Enum.Parse(laneT, lane), d });
                var O = RoadSpawner.SpawnCategory.Obstacle; var V = RoadSpawner.SpawnCategory.Vehicle;
                bool a = P(O, "Incoming", 100f), b = P(V, "Incoming", 160f), c = P(V, "SameDirection", 160f);
                bool d = P(O, "SameDirection", 190f), e = P(O, "SameDirection", 240f), f = P(V, "Incoming", 90f);
                bool ok = a && !b && c && !d && e && f;
                return (ok ? "PASS" : "FAIL") + "  obstacle first=" + a + " (T); oncoming car beyond it=" + b + " (F); slow car, clear lane=" + c + " (T); obstacle 30 m ahead of slow car=" + d
                    + " (F); 80 m ahead=" + e + " (T); oncoming car nearer than the obstacle=" + f + " (T)";
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
#endif
