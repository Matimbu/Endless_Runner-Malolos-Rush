// 8 Nov 2026 (Claude Code, DON: "invent new obstacle"): builds Obs_TarpaulinGate_Game, a slide-under obstacle, and adds it to the
// MacArthur (STI College, Flyover) and Paseo zone profiles. Safe to run again: the prefab is rebuilt and profile entries are not doubled.
using TMPro;
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    public static class TarpaulinGateBuilder
    {
        const string Dir = "Assets/MalolosRush/Prefabs/Obstacles/Static";
        const string PrefabPath = Dir + "/Obs_TarpaulinGate_Game.prefab";
        const string ArtDir = "Assets/MalolosRush/Art/Obstacles/TarpaulinGate_v01";
        // 8 Nov, later: DON chose his Singkaban arch for the slide instead, so the tarp is built but added to no profile.
        static readonly string[] Profiles = { };

        [MenuItem("Tools/Malolos Rush/Obstacles: Build Tarpaulin Gate (8 Nov)")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            if (!AssetDatabase.IsValidFolder(ArtDir)) AssetDatabase.CreateFolder("Assets/MalolosRush/Art/Obstacles", "TarpaulinGate_v01");
            var tarpMat = Lit("M_Tarp", new Color(.95f, .15f, .2f), .35f);
            var stripeMat = Lit("M_TarpStripe", Color.white, .3f);
            var poleMat = Lit("M_TarpPole", new Color(.55f, .42f, .25f), .2f);      // bamboo
            var chevB = AssetDatabase.LoadAssetAtPath<Material>("Assets/MalolosRush/Art/Obstacles/Heritage_v01/FX/FX_Chevron_Blue.mat");
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/MalolosRush/UI/Fonts/BarlowCondensedExtraBold-Chunky SDF.asset")
                    ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/MalolosRush/UI/Fonts/BarlowCondensedExtraBold-SDF.asset");

            var root = new GameObject("Obs_TarpaulinGate_Game");
            try
            {
                root.tag = "Obstacle";
                int obstacleLayer = LayerMask.NameToLayer("Obstacle");
                if (obstacleLayer >= 0) root.layer = obstacleLayer;
                // the only collider: the tarp itself, 1.25-2.75 m up. Slide (1 m tall) passes under, standing or jumping hits it.
                var col = root.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 2.0f, 0f); col.size = new Vector3(2.3f, 1.5f, .3f);

                var visual = new GameObject("Visual").transform; visual.SetParent(root.transform, false);
                // two bamboo poles at the lane edges (no collider: they stand outside the runner's body width)
                foreach (float x in new[] { -1.18f, 1.18f })
                    Box(visual, "Pole", new Vector3(x, 1.45f, 0f), new Vector3(.09f, 2.9f, .09f), poleMat);
                var tarp = Box(visual, "Tarp", new Vector3(0f, 2.0f, 0f), new Vector3(2.3f, 1.45f, .04f), tarpMat);
                var stripe = Box(visual, "Stripe", new Vector3(0f, 1.42f, -.025f), new Vector3(2.3f, .12f, .01f), stripeMat);
                // rope ties at the corners
                foreach (float x in new[] { -1.15f, 1.15f }) foreach (float y in new[] { 1.3f, 2.7f })
                    Box(visual, "Tie", new Vector3(x, y, 0f), new Vector3(.06f, .06f, .08f), poleMat);

                var head = Text(visual, "Headline", new Vector3(0f, 2.22f, -.04f), 2.1f, .62f, 4.2f, font);
                var sub = Text(visual, "Subline", new Vector3(0f, 1.72f, -.04f), 2.0f, .32f, 2.4f, font);

                // blue slide chevrons on the road in front (the same cue as the heritage slide obstacles)
                var fx = new GameObject("FX").transform; fx.SetParent(root.transform, false);
                var chevrons = new Renderer[3];
                for (int i = 0; i < 3; i++)
                {
                    var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Object.DestroyImmediate(q.GetComponent<Collider>());
                    q.name = "Chevron" + i; q.transform.SetParent(fx, false);
                    q.transform.localPosition = new Vector3(0f, .06f, -1.2f - (2 - i) * 1.0f);
                    q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    q.transform.localScale = new Vector3(1.5f, .75f, 1f);
                    var r = q.GetComponent<MeshRenderer>(); r.sharedMaterial = chevB;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                    chevrons[i] = r;
                }
                var hfx = fx.gameObject.AddComponent<HeritageFx>();
                var so = new SerializedObject(hfx);
                var ch = so.FindProperty("chevrons"); ch.arraySize = 3;
                for (int i = 0; i < 3; i++) ch.GetArrayElementAtIndex(i).objectReferenceValue = chevrons[i];
                so.FindProperty("chevronColor").colorValue = new Color(.35f, .75f, 1f);
                so.FindProperty("chevronSpeed").floatValue = 3.2f;
                so.ApplyModifiedPropertiesWithoutUndo();

                var gate = root.AddComponent<TarpaulinGate>();
                var gso = new SerializedObject(gate);
                gso.FindProperty("tarp").objectReferenceValue = tarp;
                gso.FindProperty("stripe").objectReferenceValue = stripe;
                gso.FindProperty("headline").objectReferenceValue = head;
                gso.FindProperty("subline").objectReferenceValue = sub;
                gso.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { Object.DestroyImmediate(root); }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            string added = "";
            foreach (var name in Profiles)
            {
                var guids = AssetDatabase.FindAssets(name + " t:ZoneProfile");
                if (guids.Length == 0) continue;
                var prof = AssetDatabase.LoadAssetAtPath<ZoneProfile>(AssetDatabase.GUIDToAssetPath(guids[0]));
                var so = new SerializedObject(prof);
                var list = so.FindProperty("centerLaneObstacles");
                bool has = false;
                for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).FindPropertyRelative("prefab").objectReferenceValue == prefab) has = true;
                if (has) continue;
                list.arraySize++;
                var e = list.GetArrayElementAtIndex(list.arraySize - 1);
                e.FindPropertyRelative("prefab").objectReferenceValue = prefab;
                e.FindPropertyRelative("category").enumValueIndex = 0;
                e.FindPropertyRelative("allowedLane").enumValueIndex = 3;
                e.FindPropertyRelative("weight").floatValue = 1.5f;
                e.FindPropertyRelative("minDistanceToUnlock").floatValue = 0f;
                e.FindPropertyRelative("baseSpeed").floatValue = 0f;
                e.FindPropertyRelative("heightOffset").floatValue = 0f;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(prof);
                added += " " + name;
            }
            AssetDatabase.SaveAssets();
            return "Tarpaulin gate built at " + PrefabPath + "; added to:" + (added.Length > 0 ? added : " (already in every profile)");
        }

        static Material Lit(string name, Color c, float smooth)
        {
            string path = ArtDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static MeshRenderer Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.name = name; g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = size;
            var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = mat;
            return r;
        }

        static TextMeshPro Text(Transform parent, string name, Vector3 pos, float width, float height, float fontSize, TMP_FontAsset font)
        {
            var g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            var t = g.AddComponent<TextMeshPro>();
            if (font != null) t.font = font;
            t.text = "MALIGAYANG PISTA!";
            t.fontSize = fontSize; t.enableAutoSizing = true; t.fontSizeMin = 1f; t.fontSizeMax = fontSize;
            t.alignment = TextAlignmentOptions.Center; t.fontStyle = FontStyles.Bold;
            t.rectTransform.sizeDelta = new Vector2(width, height);
            t.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }
    }
}
