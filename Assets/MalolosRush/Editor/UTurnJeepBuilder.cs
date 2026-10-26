#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// U-turning jeep obstacles (DON, 26 Oct 2026): two prefabs (Pale Blue Karatig starts in the left lane, Silver-Red starts in the right lane)
    /// and two authored patterns, "U-Turn Left+Middle" and "U-Turn Right+Middle", added to the Old Town and Paseo zone profiles.
    /// Not added to the MacArthur highway profiles or the Old Malolos profile (no Karatigs there).
    /// </summary>
    public static class UTurnJeepBuilder
    {
        const string PrefabDir = "Assets/MalolosRush/Prefabs/Obstacles/Static/";
        const string Veh = "Assets/MalolosRush/Art/Vehicles/GamePrefabs/05_Malolos_Karatig_Incoming_";

        [MenuItem("Tools/Malolos Rush/U-Turn Jeep: Build + Add Patterns")]
        public static void BuildMenu() => Debug.Log(Build());

        static GameObject MakePrefab(string skin, float toward)
        {
            string path = PrefabDir + "Obs_UTurnJeep_" + (toward > 0 ? "FromLeft" : "FromRight") + "_Game.prefab";
            var root = new GameObject("Obs_UTurnJeep_" + (toward > 0 ? "FromLeft" : "FromRight") + "_Game");
            root.tag = "Obstacle";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Veh + skin + "_Game_v01.prefab");
            var inner = (GameObject)PrefabUtility.InstantiatePrefab(src, root.transform);
            inner.name = "Jeep";
            inner.transform.localPosition = Vector3.zero;     // keeps its own 180 turn: faces the player
            var mover = inner.GetComponent<VehicleMover>();
            if (mover != null) mover.enabled = false;         // this jeep is driven by UTurnJeep
            var u = root.AddComponent<UTurnJeep>();
            var so = new SerializedObject(u);
            so.FindProperty("turnToward").floatValue = toward;
            so.ApplyModifiedPropertiesWithoutUndo();
            var pf = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return pf;
        }

        public static string Build()
        {
            var log = new System.Text.StringBuilder();
            var left = MakePrefab("PaleBlue", 1f);
            var right = MakePrefab("SilverRed", -1f);

            var sp = Object.FindFirstObjectByType<RoadSpawner>();
            var defaults = new List<RoadSpawner.ObstaclePattern>();
            var so = new SerializedObject(sp);
            var arr = so.FindProperty("obstaclePatterns");
            for (int i = 0; i < arr.arraySize; i++)
            {
                var e = arr.GetArrayElementAtIndex(i);
                var lanes = e.FindPropertyRelative("blockedLanes");
                var l = new List<RoadSpawner.LaneType>();
                for (int k = 0; k < lanes.arraySize; k++) l.Add((RoadSpawner.LaneType)lanes.GetArrayElementAtIndex(k).enumValueIndex);
                defaults.Add(new RoadSpawner.ObstaclePattern
                {
                    name = e.FindPropertyRelative("name").stringValue, blockedLanes = l.ToArray(),
                    weight = e.FindPropertyRelative("weight").floatValue,
                    minDistanceToUnlock = e.FindPropertyRelative("minDistanceToUnlock").floatValue,
                    isHard = e.FindPropertyRelative("isHard").boolValue,
                });
            }
            log.AppendLine("spawner default patterns: " + defaults.Count);

            foreach (var n in new[] { "OldTown", "PaseoDelCongreso" })
            {
                var p = AssetDatabase.LoadAssetAtPath<ZoneProfile>("Assets/MalolosRush/Data/ZoneProfiles/ZoneProfile_" + n + ".asset");
                if (p.obstaclePatterns.Count == 0) p.obstaclePatterns.AddRange(defaults);   // keep the fallback patterns
                p.obstaclePatterns.RemoveAll(x => x.name != null && x.name.StartsWith("U-Turn"));
                // the jeep sits in the side lane; the middle lane is swept by its turn. Hard: breathing room afterwards.
                p.obstaclePatterns.Add(new RoadSpawner.ObstaclePattern { name = "U-Turn Left+Middle", blockedLanes = new[] { RoadSpawner.LaneType.Incoming },
                    weight = 2f, minDistanceToUnlock = 0f, isHard = true, leftItem = left });
                p.obstaclePatterns.Add(new RoadSpawner.ObstaclePattern { name = "U-Turn Right+Middle", blockedLanes = new[] { RoadSpawner.LaneType.SameDirection },
                    weight = 2f, minDistanceToUnlock = 0f, isHard = true, rightItem = right });
                EditorUtility.SetDirty(p);
                log.AppendLine(n + ": patterns " + p.obstaclePatterns.Count);
            }
            AssetDatabase.SaveAssets();
            return log.ToString();
        }
    }
}
#endif
