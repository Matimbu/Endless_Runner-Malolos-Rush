#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>Checks that RoadSpawner sorts every Public Market prefab into the kind its name promises (3 Nov 2026): J = low (jump), S = high (slide under),
    /// W = wall, T = pit (trip). Uses the spawner's own height and clearance maths on the real prefabs.</summary>
    public static class MarketPaletteCheck
    {
        [MenuItem("Tools/Malolos Rush/Check: Public Market palette")]
        public static void Menu() => Debug.Log(Run());

        public static string Run()
        {
            var profile = AssetDatabase.LoadAssetAtPath<ZoneProfile>("Assets/MalolosRush/Data/ZoneProfiles/ZoneProfile_PublicMarket.asset");
            if (profile == null) return "FAIL no market profile";
            var go = new GameObject("tmpSpawnerPalette"); go.SetActive(false);
            try
            {
                var rs = go.AddComponent<RoadSpawner>();
                var t = typeof(RoadSpawner); const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
                t.GetField("activeProfile", F).SetValue(rs, profile);
                t.GetMethod("BuildPalette", F).Invoke(rs, null);
                var sb = new StringBuilder(); bool ok = true;
                string[] fields = { "palLow", "palHigh", "palWall", "palPit" }; string[] prefix = { "PM_J", "PM_S", "PM_W", "PM_T" };
                int total = 0;
                for (int k = 0; k < 4; k++)
                {
                    var list = (IList)t.GetField(fields[k], F).GetValue(rs);
                    sb.Append(fields[k] + " " + list.Count + ": ");
                    foreach (RoadSpawner.SpawnableItem it in list)
                    {
                        sb.Append(it.prefab.name.Replace("Obs_", "").Replace("_Game", "") + " ");
                        if (!it.prefab.name.StartsWith("Obs_" + prefix[k])) { ok = false; sb.Append("(WRONG KIND) "); }
                    }
                    total += list.Count; sb.AppendLine();
                }
                var band = (IList)t.GetField("palBand", F).GetValue(rs);
                if (total != profile.centerLaneObstacles.Count || band.Count != 0) ok = false;
                sb.AppendLine("sorted " + total + " of " + profile.centerLaneObstacles.Count + ", band " + band.Count + ", incoming vehicles " + profile.incomingLaneVehicles.Count + ", same-way vehicles " + profile.sameDirectionVehicles.Count);
                if (profile.incomingLaneVehicles.Count + profile.sameDirectionVehicles.Count != 0) ok = false;
                return (ok ? "PASS" : "FAIL") + "\n" + sb;
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
#endif
