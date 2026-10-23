#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static MalolosRush.EditorTools.MalolosRoute;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Dresses Lucero St (the LuceroMarket leg) as the Malolos Public Market, following the user's satellite strips
    /// and Street Views (19 Oct). Along the street from the Cathedral end:
    ///   left:  shophouses all along; a continuous line of vendors' umbrellas at the entrance and the far corner;
    ///   right: shop fronts buried in merchandise (pawnshop, footwear, salon, rotisserie, bank, hardware row), then the
    ///          public market hall (steep two-tier roofs, forecourt of tents and umbrellas, yellow fence, palms), the
    ///          tricycle terminal and more shops; power poles stand on this side only (v02, from DON's Street Views).
    /// No sidewalks: the vendors stand on the street edge (RoadTile_Market), shop fronts right behind them. Rebuilt by Build Route; also Tools/Malolos Rush/Dress Lucero Market on its own.
    /// </summary>
    public static class MarketDresser
    {
        const float Edge = 4.8f, ShopFront = 7.9f;
        const float Start = 9.5f, Corner = 8.3f;
        static readonly (string key, float w)[] ShopCycleL =
        {
            ("Market_Shop_ManokSarap", 11f), ("Market_Shop_PeraAgad", 9f), ("Market_Shop_MabuhayDrug", 8f),
            ("Market_Shop_TapakFootwear", 9f), ("Market_Shop_KaalamanTech", 10f),
        };
        static readonly (string key, float w, float front)[] ShopRowR =
        {
            ("Market_ShopR_Pawnshop", 9f, Edge + 1.8f), ("Market_ShopR_Footwear", 10f, Edge + 1.8f), ("Market_ShopR_Salon", 10f, Edge + 1.8f),
            ("Market_ShopR_Rotisserie", 5f, Edge + 1.8f), ("Market_ShopR_Bank", 10f, Edge + 3.4f), ("Market_HardwareRow", 15f, Edge + 1.0f),
        };

        [MenuItem("Tools/Malolos Rush/Dress Lucero Market")]
        static void Menu()
        {
            var lm = GameObject.Find("Landmarks");
            if (lm == null) { Debug.LogWarning("Open GamePlay first."); return; }
            Dress(lm.transform, true);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(lm.scene);
        }

        /// <summary>Unless forced (the menu), an existing Route_Market is kept as it is, so hand edits survive Build Route.</summary>
        public static string Dress(Transform landmarks, bool force = false)
        {
            var old = landmarks.Find("Route_Market");
            if (old != null && !force) return $"Lucero market: kept as edited ({old.childCount} pieces)\n";
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var holder = new GameObject("Route_Market").transform;
            holder.SetParent(landmarks, false);
            Vector3 d = LegDir(Market), c = Corners[Market].p + d * MarketStart;
            float len = MarketLen, end = len - Corner - .5f;
            var right = new Vector3(d.z, 0, -d.x);
            var log = new System.Text.StringBuilder();
            int count = 0;

            void Put(string key, float s, Vector3 n, float off)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{MarketKitInstaller.Root}{key}/Prefabs/{key}.prefab");
                if (pf == null) { Debug.LogError("Missing market piece " + key); return; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, holder);
                go.transform.SetPositionAndRotation(c + d * s + n * off, Quaternion.LookRotation(-n));   // front (+Z) to the road
                foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
                count++;
            }

            // ---- left side: shophouses all along, vendors dense at the entrance and the far corner, sparse between
            Vector3 L = -right;
            float s0 = Start;
            for (int i = 0; ; i++)
            {
                var (key, w) = ShopCycleL[i % ShopCycleL.Length];
                if (i > 0 && key == "Market_Shop_ManokSarap") { key = "Market_Shop_PeraAgad"; w = 9f; }   // one restaurant, at the entrance
                if (s0 + w > end) break;
                float mid = s0 + w / 2;
                Put(key, mid, L, ShopFront);
                bool dense = mid < 70f || mid > len - 30f, sparse = mid < 125f && i % 2 == 0;
                if (dense || sparse) Put(i % 2 == 0 ? "Market_StallsFruit" : "Market_StallsDry", mid, L, Edge);
                s0 += w + .4f;
            }
            // ---- right side (v02, DON's Street Views): shop fronts buried in goods, the market hall with its forecourt,
            // the tricycle terminal; the billboard tower above the roofs; power poles on this side only
            Vector3 R = right;
            s0 = Start;
            foreach (var (key, w, front) in ShopRowR)
            {
                if (s0 + w > end) break;
                Put(key, s0 + w / 2, R, front);
                s0 += w + .3f;
            }
            Put("Market_PublicMarketHall2", s0 + 20.5f, R, Edge + .1f);
            Put("Market_BillboardTower", s0 + 32f, R, Edge + 30f);
            s0 += 41.5f;
            if (s0 + 11f <= end) { Put("Market_TricycleShed", s0 + 5.6f, R, Edge + .3f); s0 += 11.6f; }
            for (int i = 0; s0 + 9f <= end; i++)
            {
                var (key, w, front) = ShopRowR[i % 3];
                Put(key, s0 + w / 2, R, front);
                s0 += w + .3f;
            }
            // ---- power poles on the right edge every 20 m (each carries cables 10 m either way and across the street)
            for (float s = 4f; s <= len - 2f; s += 20f) Put("Market_WirePoleR", s, R, Edge + .1f);
            log.AppendLine($"Lucero market: {count} pieces along {len:F0} m");
            Debug.Log(log.ToString());
            return log.ToString();
        }
    }
}
#endif
