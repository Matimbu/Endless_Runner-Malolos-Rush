#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Permanent coin lines on Cathedral East Rd and West Rd (DON drew East first, then 'here also' for West), 4 Nov 2026 (DON drew a weaving line through the jam: "put here the coins").
    /// East Rd is covered by NoSpawn_CathedralEastRd, so no random coins come here. The line follows the open lane between the hand-placed jam pieces
    /// (CathedralJamBuilder): right lane, then centre, then left past the potholes/motorcycles/tricycle, then back to the centre. Hand-placed coins like the flyover ones:
    /// Coin_New + HandPlacedItem (a collected coin comes back after the respawn delay, so the next lap finds it again). Menu: Cathedral Coins: Build / Remove.
    /// </summary>
    public static class CathedralCoinBuilder
    {
        const string Holder = "CathedralCoins_Permanent_v01";
        const string CoinPath = "Assets/MalolosRush/Prefabs/Obstacles/Static/Coin_New.prefab";
        const float Lane = 2.7f, Spacing = 2.4f, Y = 1.06f, Swipe = 4.5f;

        // leg start corner, heading (deg), first/last coin s, and lane waypoints: the line is in this lane (-1 left, 0 centre, +1 right) from s onward, easing across Swipe metres
        static readonly (string name, Vector3 origin, float heading, float from, float to, (float s, int lane)[] route)[] Lines =
        {
            // East Rd (north): right lane, centre before the cone line, left past the pothole/motorcycles/tricycle, centre again
            ("East", new Vector3(-814.2f, 0f, 416.6f), 0f, 4f, 60f, new[] { (0f, 1), (9f, 0), (23f, -1), (38f, 0) }),
            // West Rd (south): centre, left past the cones and pothole, centre, right past the multicab, centre to the end
            ("West", new Vector3(-893f, 0f, 480f), 180f, 4f, 58f, new[] { (0f, 0), (7f, -1), (14f, 0), (31f, 1), (39f, 0) }),
        };

        [MenuItem("Tools/Malolos Rush/Cathedral Coins: Build")]
        public static void BuildMenu() => Debug.Log(Build());
        [MenuItem("Tools/Malolos Rush/Cathedral Coins: Remove")]
        public static void RemoveMenu() => Debug.Log(Remove());

        static float Lateral((float s, int lane)[] route, float s)
        {
            float lat = route[0].lane * Lane;
            for (int i = 1; i < route.Length; i++)
            {
                if (s <= route[i].s) break;
                float k = Mathf.Clamp01((s - route[i].s) / Swipe);
                k = k * k * (3f - 2f * k);   // smoothstep
                lat = Mathf.Lerp(route[i - 1].lane * Lane, route[i].lane * Lane, k);
            }
            return lat;
        }

        public static string Build()
        {
            var env = GameObject.Find("_Environment"); if (env == null) return "FAIL: no _Environment";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CoinPath); if (prefab == null) return "FAIL: no coin prefab";
            Remove();
            var holder = new GameObject(Holder); holder.transform.SetParent(env.transform, false);
            int n = 0;
            foreach (var line in Lines)
            {
                var rot = Quaternion.Euler(0f, line.heading, 0f);
                var fwd = rot * Vector3.forward; var right = rot * Vector3.right;
                for (float s = line.from; s <= line.to; s += Spacing)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder.transform);
                    go.name = "Coin_" + line.name + "_" + n++;
                    go.transform.SetPositionAndRotation(line.origin + fwd * s + right * Lateral(line.route, s) + Vector3.up * Y, rot);   // faces along the road like the old-town coins
                    if (go.GetComponent<HandPlacedItem>() == null) go.AddComponent<HandPlacedItem>();
                }
            }
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(holder.scene);
            return "Cathedral coins built: " + n;
        }

        public static string Remove()
        {
            var h = GameObject.Find(Holder); if (h == null) return "nothing to remove";
            Object.DestroyImmediate(h);
            return "cathedral coins removed";
        }
    }
}
#endif
